param(
    [string]$ServerInstance = ".\SQLEXPRESS",
    [string]$Database = "ObuvStoreDb",
    [string]$BasePath = "C:\Users\Adminsha\Desktop\2026\new"
)

Add-Type -AssemblyName System.IO.Compression.FileSystem

function Read-XlsxRows {
    param([string]$Path)

    if (-not (Test-Path -LiteralPath $Path)) {
        throw "Файл не найден: $Path"
    }

    $archive = $null
    $archive = [System.IO.Compression.ZipFile]::OpenRead($Path)
    try {
        [xml]$sheetXml = New-Object System.Xml.XmlDocument
        $sheetStream = $archive.GetEntry("xl/worksheets/sheet1.xml").Open()
        $sheetXml.Load($sheetStream)
        $sheetStream.Dispose()

        $sharedStrings = @()
        $sharedEntry = $archive.GetEntry("xl/sharedStrings.xml")
        if ($sharedEntry) {
            [xml]$sharedXml = New-Object System.Xml.XmlDocument
            $sharedStream = $sharedEntry.Open()
            $sharedXml.Load($sharedStream)
            $sharedStream.Dispose()

            $sharedNs = New-Object System.Xml.XmlNamespaceManager($sharedXml.NameTable)
            $sharedNs.AddNamespace("x", "http://schemas.openxmlformats.org/spreadsheetml/2006/main")
            foreach ($node in $sharedXml.SelectNodes("//x:sst/x:si", $sharedNs)) {
                $sharedStrings += ,((($node.SelectNodes(".//x:t", $sharedNs) | ForEach-Object { $_.InnerText }) -join ""))
            }
        }

        $sheetNs = New-Object System.Xml.XmlNamespaceManager($sheetXml.NameTable)
        $sheetNs.AddNamespace("x", "http://schemas.openxmlformats.org/spreadsheetml/2006/main")

        $rows = @()
        foreach ($row in $sheetXml.SelectNodes("//x:sheetData/x:row", $sheetNs)) {
            $map = [ordered]@{ Row = [int]$row.r }
            foreach ($cell in $row.SelectNodes("./x:c", $sheetNs)) {
                $column = $cell.r -replace "\d", ""
                $cellType = $cell.GetAttribute("t")
                $value = ""

                if ($cellType -eq "inlineStr") {
                    $value = (($cell.SelectNodes(".//x:t", $sheetNs) | ForEach-Object { $_.InnerText }) -join "")
                }
                else {
                    $valueNode = $cell.SelectSingleNode("./x:v", $sheetNs)
                    if ($valueNode) {
                        $value = $valueNode.InnerText
                    }

                    if ($cellType -eq "s" -and $value -match "^\d+$") {
                        $value = $sharedStrings[[int]$value]
                    }
                }

                $map[$column] = $value
            }

            $rows += ,([pscustomobject]$map)
        }

        return $rows
    }
    finally {
        if ($archive) {
            $archive.Dispose()
        }
    }
}

function Resolve-ImportFiles {
    param([string]$RootPath)

    $files = Get-ChildItem -LiteralPath $RootPath -Filter "*.xlsx" -File
    $tovarPath = ($files | Where-Object { $_.Name -ieq "Tovar.xlsx" } | Select-Object -First 1).FullName
    $userPath = ($files | Where-Object { $_.Name -ieq "user_import.xlsx" } | Select-Object -First 1).FullName
    $orderPath = $null
    $pickupPath = $null

    foreach ($file in $files | Where-Object { $_.FullName -ne $tovarPath -and $_.FullName -ne $userPath }) {
        $rows = Read-XlsxRows -Path $file.FullName
        $firstRow = $rows | Select-Object -First 1
        if ($firstRow.A -eq "Номер заказа") {
            $orderPath = $file.FullName
        }
        elseif ($firstRow.B -match "^\d+$" -and $firstRow.C) {
            $pickupPath = $file.FullName
        }
    }

    if (-not $tovarPath -or -not $userPath -or -not $orderPath -or -not $pickupPath) {
        throw "Не удалось автоматически определить все исходные xlsx-файлы."
    }

    return [pscustomobject]@{
        TovarPath = $tovarPath
        UserPath = $userPath
        OrderPath = $orderPath
        PickupPath = $pickupPath
    }
}

function Convert-DateValue {
    param([string]$Value)

    if ([string]::IsNullOrWhiteSpace($Value)) {
        throw "Пустое значение даты."
    }

    if ($Value -match "^\d+(\.\d+)?$") {
        return [datetime]::FromOADate([double]$Value).Date
    }

    if ($Value -eq "30.02.2025") {
        return [datetime]"2025-02-28"
    }

    return [datetime]::Parse($Value).Date
}

function New-Command {
    param(
        [System.Data.SqlClient.SqlConnection]$Connection,
        [System.Data.SqlClient.SqlTransaction]$Transaction,
        [string]$Text
    )

    $command = $Connection.CreateCommand()
    $command.Transaction = $Transaction
    $command.CommandText = $Text
    return $command
}

function Add-Parameter {
    param(
        [System.Data.SqlClient.SqlCommand]$Command,
        [string]$Name,
        $Value
    )

    $parameter = $Command.Parameters.AddWithValue($Name, $Value)
    if ($null -eq $Value) {
        $parameter.Value = [DBNull]::Value
    }
}

$importFiles = Resolve-ImportFiles -RootPath $BasePath

$tovarRows = Read-XlsxRows -Path $importFiles.TovarPath
$userRows = Read-XlsxRows -Path $importFiles.UserPath
$orderRows = Read-XlsxRows -Path $importFiles.OrderPath
$pickupRows = Read-XlsxRows -Path $importFiles.PickupPath

$productNameRows = $tovarRows | Where-Object { $_.Row -ge 34 -and $_.Row -le 40 -and $_.A -and $_.B }
$supplierRows = $tovarRows | Where-Object { $_.Row -ge 34 -and $_.Row -le 35 -and $_.D -and $_.E }
$manufacturerRows = $tovarRows | Where-Object { $_.Row -ge 34 -and $_.Row -le 39 -and $_.G -and $_.H }
$categoryRows = $tovarRows | Where-Object { $_.Row -ge 44 -and $_.A -and $_.B }
$productRows = $tovarRows | Where-Object { $_.Row -ge 2 -and $_.Row -le 31 -and $_.A }
$importUsers = $userRows | Where-Object { $_.A -match "^\d+$" -and $_.B }
$orderHeaders = $orderRows | Where-Object { $_.A -match "^\d+$" }
$orderItems = $orderRows | Where-Object { $_.J -match "^\d+$" }
$pickupPoints = @()
$pickupPointIndex = 1
foreach ($pickupRow in $pickupRows) {
    if ($pickupRow.B -and $pickupRow.C) {
        $pickupPoints += [pscustomobject]@{
            PickupPointId = $pickupPointIndex
            PostalCode = [string]$pickupRow.B
            Address = [string]$pickupRow.C
        }
        $pickupPointIndex++
    }
}

$roleMap = @{
    "Администратор" = 1
    "Менеджер" = 2
    "Авторизированный клиент" = 3
}

$statusMap = @{
    "Новый" = 1
    "Новый " = 1
    "Завершен" = 2
}

$userIdByName = @{}
foreach ($user in $importUsers) {
    if (-not $userIdByName.ContainsKey($user.C)) {
        $userIdByName[$user.C] = [int]$user.A
    }
}

$productIdByArticle = @{}
$productId = 1
foreach ($product in $productRows) {
    $productIdByArticle[$product.A] = $productId
    $productId++
}

$connectionString = "Server=$ServerInstance;Database=$Database;Integrated Security=True;Encrypt=False;TrustServerCertificate=True;"
$connection = New-Object System.Data.SqlClient.SqlConnection $connectionString

try {
    $connection.Open()
    $transaction = $connection.BeginTransaction()

    try {
        $cleanupSql = @"
DELETE FROM dbo.OrderItems;
DELETE FROM dbo.Orders;
DELETE FROM dbo.Products;
DELETE FROM dbo.PickupPoints;
DELETE FROM dbo.AppUsers;
DELETE FROM dbo.Categories;
DELETE FROM dbo.Manufacturers;
DELETE FROM dbo.Suppliers;
DELETE FROM dbo.ProductNames;
"@
        $cleanupCommand = New-Command -Connection $connection -Transaction $transaction -Text $cleanupSql
        $cleanupCommand.ExecuteNonQuery() | Out-Null

        foreach ($row in $productNameRows) {
            $command = New-Command -Connection $connection -Transaction $transaction -Text "INSERT INTO dbo.ProductNames (ProductNameId, Name) VALUES (@Id, @Name);"
            Add-Parameter -Command $command -Name "@Id" -Value ([int]$row.A)
            Add-Parameter -Command $command -Name "@Name" -Value ([string]$row.B)
            $command.ExecuteNonQuery() | Out-Null
        }

        foreach ($row in $supplierRows) {
            $command = New-Command -Connection $connection -Transaction $transaction -Text "INSERT INTO dbo.Suppliers (SupplierId, Name) VALUES (@Id, @Name);"
            Add-Parameter -Command $command -Name "@Id" -Value ([int]$row.D)
            Add-Parameter -Command $command -Name "@Name" -Value ([string]$row.E)
            $command.ExecuteNonQuery() | Out-Null
        }

        foreach ($row in $manufacturerRows) {
            $command = New-Command -Connection $connection -Transaction $transaction -Text "INSERT INTO dbo.Manufacturers (ManufacturerId, Name) VALUES (@Id, @Name);"
            Add-Parameter -Command $command -Name "@Id" -Value ([int]$row.G)
            Add-Parameter -Command $command -Name "@Name" -Value ([string]$row.H)
            $command.ExecuteNonQuery() | Out-Null
        }

        foreach ($row in $categoryRows) {
            $command = New-Command -Connection $connection -Transaction $transaction -Text "INSERT INTO dbo.Categories (CategoryId, Name) VALUES (@Id, @Name);"
            Add-Parameter -Command $command -Name "@Id" -Value ([int]$row.A)
            Add-Parameter -Command $command -Name "@Name" -Value ([string]$row.B)
            $command.ExecuteNonQuery() | Out-Null
        }

        foreach ($row in $pickupPoints) {
            $command = New-Command -Connection $connection -Transaction $transaction -Text "INSERT INTO dbo.PickupPoints (PickupPointId, PostalCode, Address) VALUES (@Id, @PostalCode, @Address);"
            Add-Parameter -Command $command -Name "@Id" -Value $row.PickupPointId
            Add-Parameter -Command $command -Name "@PostalCode" -Value $row.PostalCode
            Add-Parameter -Command $command -Name "@Address" -Value $row.Address
            $command.ExecuteNonQuery() | Out-Null
        }

        foreach ($row in $importUsers) {
            $roleName = ([string]$row.B).Trim()
            $command = New-Command -Connection $connection -Transaction $transaction -Text @"
INSERT INTO dbo.AppUsers (UserId, RoleId, FullName, Login, [Password])
VALUES (@UserId, @RoleId, @FullName, @Login, @Password);
"@
            Add-Parameter -Command $command -Name "@UserId" -Value ([int]$row.A)
            Add-Parameter -Command $command -Name "@RoleId" -Value $roleMap[$roleName]
            Add-Parameter -Command $command -Name "@FullName" -Value ([string]$row.C)
            Add-Parameter -Command $command -Name "@Login" -Value ([string]$row.D)
            Add-Parameter -Command $command -Name "@Password" -Value ([string]$row.E)
            $command.ExecuteNonQuery() | Out-Null
        }

        $productId = 1
        foreach ($row in $productRows) {
            $imagePath = $null
            if ($row.K) {
                $imagePath = "Assets\ProductImages\" + [string]$row.K
            }

            $command = New-Command -Connection $connection -Transaction $transaction -Text @"
INSERT INTO dbo.Products
(
    ProductId, Article, ProductNameId, CategoryId, Description,
    ManufacturerId, SupplierId, Price, UnitId, StockQuantity,
    DiscountPercent, ImagePath
)
VALUES
(
    @ProductId, @Article, @ProductNameId, @CategoryId, @Description,
    @ManufacturerId, @SupplierId, @Price, @UnitId, @StockQuantity,
    @DiscountPercent, @ImagePath
);
"@
            Add-Parameter -Command $command -Name "@ProductId" -Value $productId
            Add-Parameter -Command $command -Name "@Article" -Value ([string]$row.A)
            Add-Parameter -Command $command -Name "@ProductNameId" -Value ([int]$row.B)
            Add-Parameter -Command $command -Name "@CategoryId" -Value ([int]$row.G)
            Add-Parameter -Command $command -Name "@Description" -Value ([string]$row.J)
            Add-Parameter -Command $command -Name "@ManufacturerId" -Value ([int]$row.F)
            Add-Parameter -Command $command -Name "@SupplierId" -Value ([int]$row.E)
            Add-Parameter -Command $command -Name "@Price" -Value ([decimal]$row.D)
            Add-Parameter -Command $command -Name "@UnitId" -Value 1
            Add-Parameter -Command $command -Name "@StockQuantity" -Value ([int]$row.I)
            Add-Parameter -Command $command -Name "@DiscountPercent" -Value ([decimal]$row.H)
            Add-Parameter -Command $command -Name "@ImagePath" -Value $imagePath
            $command.ExecuteNonQuery() | Out-Null
            $productId++
        }

        foreach ($row in $orderHeaders) {
            $customerUserId = $null
            if ($userIdByName.ContainsKey([string]$row.E)) {
                $customerUserId = $userIdByName[[string]$row.E]
            }

            $statusId = $statusMap[([string]$row.G).Trim()]
            $command = New-Command -Connection $connection -Transaction $transaction -Text @"
INSERT INTO dbo.Orders
(
    OrderId, CustomerUserId, PickupPointId, StatusId,
    OrderDate, DeliveryDate, ReceiptCode
)
VALUES
(
    @OrderId, @CustomerUserId, @PickupPointId, @StatusId,
    @OrderDate, @DeliveryDate, @ReceiptCode
);
"@
            Add-Parameter -Command $command -Name "@OrderId" -Value ([int]$row.A)
            Add-Parameter -Command $command -Name "@CustomerUserId" -Value $customerUserId
            Add-Parameter -Command $command -Name "@PickupPointId" -Value ([int]$row.D)
            Add-Parameter -Command $command -Name "@StatusId" -Value $statusId
            Add-Parameter -Command $command -Name "@OrderDate" -Value (Convert-DateValue -Value ([string]$row.B))
            Add-Parameter -Command $command -Name "@DeliveryDate" -Value (Convert-DateValue -Value ([string]$row.C))
            Add-Parameter -Command $command -Name "@ReceiptCode" -Value ([string]$row.F)
            $command.ExecuteNonQuery() | Out-Null
        }

        foreach ($row in $orderItems) {
            $command = New-Command -Connection $connection -Transaction $transaction -Text @"
INSERT INTO dbo.OrderItems (OrderItemId, OrderId, ProductId, Quantity)
VALUES (@OrderItemId, @OrderId, @ProductId, @Quantity);
"@
            Add-Parameter -Command $command -Name "@OrderItemId" -Value ([int]$row.J)
            Add-Parameter -Command $command -Name "@OrderId" -Value ([int]$row.K)
            Add-Parameter -Command $command -Name "@ProductId" -Value $productIdByArticle[[string]$row.L]
            Add-Parameter -Command $command -Name "@Quantity" -Value ([int]$row.M)
            $command.ExecuteNonQuery() | Out-Null
        }

        $transaction.Commit()
        Write-Host "Импорт завершен успешно."
        Write-Host "Исправленная дата заказа: 30.02.2025 -> 2025-02-28."
    }
    catch {
        $transaction.Rollback()
        throw
    }
}
finally {
    if ($connection.State -ne [System.Data.ConnectionState]::Closed) {
        $connection.Close()
    }
}

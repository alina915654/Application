using System;
using System.Collections.Generic;
using System.Data;
using Microsoft.Data.SqlClient;
using ObuvStore.WinForms.Infrastructure;
using ObuvStore.WinForms.Models;

namespace ObuvStore.WinForms.Repositories;

internal sealed class ProductRepository
{
    public List<ProductListItem> GetProducts(string? searchText, int? supplierId, string sortMode)
    {
        var items = new List<ProductListItem>();
        var sql = @"
SELECT
    p.ProductId,
    p.Article,
    pn.Name AS ProductName,
    c.Name AS CategoryName,
    p.Description,
    m.Name AS ManufacturerName,
    s.Name AS SupplierName,
    u.Name AS UnitName,
    p.Price,
    p.DiscountPercent,
    CAST(ROUND(p.Price * (1 - p.DiscountPercent / 100.0), 2) AS decimal(10, 2)) AS DiscountedPrice,
    p.StockQuantity,
    p.ImagePath
FROM dbo.Products AS p
INNER JOIN dbo.ProductNames AS pn ON pn.ProductNameId = p.ProductNameId
INNER JOIN dbo.Categories AS c ON c.CategoryId = p.CategoryId
INNER JOIN dbo.Manufacturers AS m ON m.ManufacturerId = p.ManufacturerId
INNER JOIN dbo.Suppliers AS s ON s.SupplierId = p.SupplierId
INNER JOIN dbo.Units AS u ON u.UnitId = p.UnitId
WHERE (@SearchText = N'' OR
       p.Article LIKE @SearchPattern OR
       pn.Name LIKE @SearchPattern OR
       p.Description LIKE @SearchPattern OR
       c.Name LIKE @SearchPattern OR
       m.Name LIKE @SearchPattern OR
       s.Name LIKE @SearchPattern OR
       u.Name LIKE @SearchPattern)
  AND (@SupplierId IS NULL OR p.SupplierId = @SupplierId)
ORDER BY {0}, p.ProductId;";

        var orderBy = "pn.Name";
        if (sortMode == "QuantityAsc")
        {
            orderBy = "p.StockQuantity ASC";
        }
        else if (sortMode == "QuantityDesc")
        {
            orderBy = "p.StockQuantity DESC";
        }

        using (var connection = Database.CreateConnection())
        using (var command = new SqlCommand(string.Format(sql, orderBy), connection))
        {
            command.Parameters.AddWithValue("@SearchText", searchText ?? string.Empty);
            command.Parameters.AddWithValue("@SearchPattern", "%" + (searchText ?? string.Empty) + "%");
            command.Parameters.Add("@SupplierId", SqlDbType.Int).Value = supplierId.HasValue && supplierId.Value > 0
                ? (object)supplierId.Value
                : DBNull.Value;

            connection.Open();

            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    items.Add(new ProductListItem
                    {
                        ProductId = Convert.ToInt32(reader["ProductId"]),
                        Article = Convert.ToString(reader["Article"]) ?? string.Empty,
                        ProductName = Convert.ToString(reader["ProductName"]) ?? string.Empty,
                        CategoryName = Convert.ToString(reader["CategoryName"]) ?? string.Empty,
                        Description = Convert.ToString(reader["Description"]) ?? string.Empty,
                        ManufacturerName = Convert.ToString(reader["ManufacturerName"]) ?? string.Empty,
                        SupplierName = Convert.ToString(reader["SupplierName"]) ?? string.Empty,
                        UnitName = Convert.ToString(reader["UnitName"]) ?? string.Empty,
                        Price = Convert.ToDecimal(reader["Price"]),
                        DiscountPercent = Convert.ToDecimal(reader["DiscountPercent"]),
                        DiscountedPrice = Convert.ToDecimal(reader["DiscountedPrice"]),
                        StockQuantity = Convert.ToInt32(reader["StockQuantity"]),
                        ImagePath = reader["ImagePath"] == DBNull.Value ? null : Convert.ToString(reader["ImagePath"])
                    });
                }
            }
        }

        return items;
    }

    public List<LookupItem> GetProductOptions()
    {
        const string sql = @"
SELECT
    p.ProductId,
    p.Article + N' - ' + pn.Name AS DisplayName
FROM dbo.Products AS p
INNER JOIN dbo.ProductNames AS pn ON pn.ProductNameId = p.ProductNameId
ORDER BY p.Article;";

        var items = new List<LookupItem>();
        using (var connection = Database.CreateConnection())
        using (var command = new SqlCommand(sql, connection))
        {
            connection.Open();
            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    items.Add(new LookupItem(
                        Convert.ToInt32(reader["ProductId"]),
                        Convert.ToString(reader["DisplayName"]) ?? string.Empty));
                }
            }
        }

        return items;
    }

    public ProductEditModel GetProduct(int productId)
    {
        const string sql = @"
SELECT
    p.ProductId,
    p.Article,
    pn.Name AS ProductName,
    p.CategoryId,
    p.Description,
    p.ManufacturerId,
    s.Name AS SupplierName,
    p.Price,
    p.UnitId,
    p.StockQuantity,
    p.DiscountPercent,
    p.ImagePath
FROM dbo.Products AS p
INNER JOIN dbo.ProductNames AS pn ON pn.ProductNameId = p.ProductNameId
INNER JOIN dbo.Suppliers AS s ON s.SupplierId = p.SupplierId
WHERE p.ProductId = @ProductId;";

        using (var connection = Database.CreateConnection())
        using (var command = new SqlCommand(sql, connection))
        {
            command.Parameters.AddWithValue("@ProductId", productId);
            connection.Open();

            using (var reader = command.ExecuteReader())
            {
                if (!reader.Read())
                {
                    throw new InvalidOperationException("Товар не найден.");
                }

                return new ProductEditModel
                {
                    ProductId = Convert.ToInt32(reader["ProductId"]),
                    Article = Convert.ToString(reader["Article"]) ?? string.Empty,
                    ProductName = Convert.ToString(reader["ProductName"]) ?? string.Empty,
                    CategoryId = Convert.ToInt32(reader["CategoryId"]),
                    Description = Convert.ToString(reader["Description"]) ?? string.Empty,
                    ManufacturerId = Convert.ToInt32(reader["ManufacturerId"]),
                    SupplierName = Convert.ToString(reader["SupplierName"]) ?? string.Empty,
                    Price = Convert.ToDecimal(reader["Price"]),
                    UnitId = Convert.ToInt32(reader["UnitId"]),
                    StockQuantity = Convert.ToInt32(reader["StockQuantity"]),
                    DiscountPercent = Convert.ToDecimal(reader["DiscountPercent"]),
                    ImagePath = reader["ImagePath"] == DBNull.Value ? null : Convert.ToString(reader["ImagePath"])
                };
            }
        }
    }

    public int GetNextProductId()
    {
        return GetNextId("dbo.Products", "ProductId");
    }

    public void SaveProduct(ProductEditModel model)
    {
        using (var connection = Database.CreateConnection())
        {
            connection.Open();
            using (var transaction = connection.BeginTransaction())
            {
                var productNameId = GetOrCreateReferenceId(connection, transaction, "dbo.ProductNames", "ProductNameId", model.ProductName);
                var supplierId = GetOrCreateReferenceId(connection, transaction, "dbo.Suppliers", "SupplierId", model.SupplierName);

                if (ProductExists(connection, transaction, model.ProductId))
                {
                    const string updateSql = @"
UPDATE dbo.Products
SET
    Article = @Article,
    ProductNameId = @ProductNameId,
    CategoryId = @CategoryId,
    Description = @Description,
    ManufacturerId = @ManufacturerId,
    SupplierId = @SupplierId,
    Price = @Price,
    UnitId = @UnitId,
    StockQuantity = @StockQuantity,
    DiscountPercent = @DiscountPercent,
    ImagePath = @ImagePath
WHERE ProductId = @ProductId;";

                    using (var command = new SqlCommand(updateSql, connection, transaction))
                    {
                        FillProductParameters(command, model, productNameId, supplierId);
                        command.ExecuteNonQuery();
                    }
                }
                else
                {
                    const string insertSql = @"
INSERT INTO dbo.Products
(
    ProductId,
    Article,
    ProductNameId,
    CategoryId,
    Description,
    ManufacturerId,
    SupplierId,
    Price,
    UnitId,
    StockQuantity,
    DiscountPercent,
    ImagePath
)
VALUES
(
    @ProductId,
    @Article,
    @ProductNameId,
    @CategoryId,
    @Description,
    @ManufacturerId,
    @SupplierId,
    @Price,
    @UnitId,
    @StockQuantity,
    @DiscountPercent,
    @ImagePath
);";

                    using (var command = new SqlCommand(insertSql, connection, transaction))
                    {
                        FillProductParameters(command, model, productNameId, supplierId);
                        command.ExecuteNonQuery();
                    }
                }

                transaction.Commit();
            }
        }
    }

    public void DeleteProduct(int productId)
    {
        const string sql = "DELETE FROM dbo.Products WHERE ProductId = @ProductId;";
        using (var connection = Database.CreateConnection())
        using (var command = new SqlCommand(sql, connection))
        {
            command.Parameters.AddWithValue("@ProductId", productId);
            connection.Open();
            command.ExecuteNonQuery();
        }
    }

    private static void FillProductParameters(SqlCommand command, ProductEditModel model, int productNameId, int supplierId)
    {
        command.Parameters.AddWithValue("@ProductId", model.ProductId);
        command.Parameters.AddWithValue("@Article", model.Article);
        command.Parameters.AddWithValue("@ProductNameId", productNameId);
        command.Parameters.AddWithValue("@CategoryId", model.CategoryId);
        command.Parameters.AddWithValue("@Description", model.Description);
        command.Parameters.AddWithValue("@ManufacturerId", model.ManufacturerId);
        command.Parameters.AddWithValue("@SupplierId", supplierId);
        command.Parameters.AddWithValue("@Price", model.Price);
        command.Parameters.AddWithValue("@UnitId", model.UnitId);
        command.Parameters.AddWithValue("@StockQuantity", model.StockQuantity);
        command.Parameters.AddWithValue("@DiscountPercent", model.DiscountPercent);
        command.Parameters.Add("@ImagePath", SqlDbType.NVarChar, 260).Value = string.IsNullOrWhiteSpace(model.ImagePath)
            ? (object)DBNull.Value
            : model.ImagePath;
    }

    private static bool ProductExists(SqlConnection connection, SqlTransaction transaction, int productId)
    {
        using (var command = new SqlCommand("SELECT COUNT(1) FROM dbo.Products WHERE ProductId = @ProductId;", connection, transaction))
        {
            command.Parameters.AddWithValue("@ProductId", productId);
            return Convert.ToInt32(command.ExecuteScalar()) > 0;
        }
    }

    private static int GetOrCreateReferenceId(SqlConnection connection, SqlTransaction transaction, string tableName, string idColumn, string name)
    {
        var selectSql = $"SELECT {idColumn} FROM {tableName} WHERE Name = @Name;";
        using (var selectCommand = new SqlCommand(selectSql, connection, transaction))
        {
            selectCommand.Parameters.AddWithValue("@Name", name);
            var existingId = selectCommand.ExecuteScalar();
            if (existingId != null && existingId != DBNull.Value)
            {
                return Convert.ToInt32(existingId);
            }
        }

        var nextId = GetNextId(connection, transaction, tableName, idColumn);
        var insertSql = $"INSERT INTO {tableName} ({idColumn}, Name) VALUES (@Id, @Name);";
        using (var insertCommand = new SqlCommand(insertSql, connection, transaction))
        {
            insertCommand.Parameters.AddWithValue("@Id", nextId);
            insertCommand.Parameters.AddWithValue("@Name", name);
            insertCommand.ExecuteNonQuery();
        }

        return nextId;
    }

    private static int GetNextId(string tableName, string idColumn)
    {
        using (var connection = Database.CreateConnection())
        {
            connection.Open();
            return GetNextId(connection, null, tableName, idColumn);
        }
    }

    private static int GetNextId(SqlConnection connection, SqlTransaction? transaction, string tableName, string idColumn)
    {
        var sql = $"SELECT ISNULL(MAX({idColumn}), 0) + 1 FROM {tableName};";
        using (var command = new SqlCommand(sql, connection, transaction))
        {
            return Convert.ToInt32(command.ExecuteScalar());
        }
    }
}

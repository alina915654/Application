USE master;
GO

IF DB_ID(N'ObuvStoreDb') IS NULL
BEGIN
    CREATE DATABASE ObuvStoreDb;
END;
GO

USE ObuvStoreDb;
GO

IF OBJECT_ID(N'dbo.OrderItems', N'U') IS NOT NULL DROP TABLE dbo.OrderItems;
IF OBJECT_ID(N'dbo.Orders', N'U') IS NOT NULL DROP TABLE dbo.Orders;
IF OBJECT_ID(N'dbo.Products', N'U') IS NOT NULL DROP TABLE dbo.Products;
IF OBJECT_ID(N'dbo.AppUsers', N'U') IS NOT NULL DROP TABLE dbo.AppUsers;
IF OBJECT_ID(N'dbo.PickupPoints', N'U') IS NOT NULL DROP TABLE dbo.PickupPoints;
IF OBJECT_ID(N'dbo.ProductNames', N'U') IS NOT NULL DROP TABLE dbo.ProductNames;
IF OBJECT_ID(N'dbo.Suppliers', N'U') IS NOT NULL DROP TABLE dbo.Suppliers;
IF OBJECT_ID(N'dbo.Manufacturers', N'U') IS NOT NULL DROP TABLE dbo.Manufacturers;
IF OBJECT_ID(N'dbo.Categories', N'U') IS NOT NULL DROP TABLE dbo.Categories;
IF OBJECT_ID(N'dbo.Units', N'U') IS NOT NULL DROP TABLE dbo.Units;
IF OBJECT_ID(N'dbo.OrderStatuses', N'U') IS NOT NULL DROP TABLE dbo.OrderStatuses;
IF OBJECT_ID(N'dbo.Roles', N'U') IS NOT NULL DROP TABLE dbo.Roles;
GO

CREATE TABLE dbo.Roles
(
    RoleId int NOT NULL CONSTRAINT PK_Roles PRIMARY KEY,
    Name nvarchar(100) NOT NULL CONSTRAINT UQ_Roles_Name UNIQUE
);

CREATE TABLE dbo.Units
(
    UnitId int NOT NULL CONSTRAINT PK_Units PRIMARY KEY,
    Name nvarchar(50) NOT NULL CONSTRAINT UQ_Units_Name UNIQUE
);

CREATE TABLE dbo.OrderStatuses
(
    StatusId int NOT NULL CONSTRAINT PK_OrderStatuses PRIMARY KEY,
    Name nvarchar(50) NOT NULL CONSTRAINT UQ_OrderStatuses_Name UNIQUE
);

CREATE TABLE dbo.ProductNames
(
    ProductNameId int NOT NULL CONSTRAINT PK_ProductNames PRIMARY KEY,
    Name nvarchar(100) NOT NULL CONSTRAINT UQ_ProductNames_Name UNIQUE
);

CREATE TABLE dbo.Suppliers
(
    SupplierId int NOT NULL CONSTRAINT PK_Suppliers PRIMARY KEY,
    Name nvarchar(150) NOT NULL CONSTRAINT UQ_Suppliers_Name UNIQUE
);

CREATE TABLE dbo.Manufacturers
(
    ManufacturerId int NOT NULL CONSTRAINT PK_Manufacturers PRIMARY KEY,
    Name nvarchar(150) NOT NULL CONSTRAINT UQ_Manufacturers_Name UNIQUE
);

CREATE TABLE dbo.Categories
(
    CategoryId int NOT NULL CONSTRAINT PK_Categories PRIMARY KEY,
    Name nvarchar(100) NOT NULL CONSTRAINT UQ_Categories_Name UNIQUE
);

CREATE TABLE dbo.PickupPoints
(
    PickupPointId int NOT NULL CONSTRAINT PK_PickupPoints PRIMARY KEY,
    PostalCode nvarchar(10) NOT NULL,
    Address nvarchar(200) NOT NULL,
    CONSTRAINT UQ_PickupPoints_Address UNIQUE (PostalCode, Address)
);

CREATE TABLE dbo.AppUsers
(
    UserId int NOT NULL CONSTRAINT PK_AppUsers PRIMARY KEY,
    RoleId int NOT NULL,
    FullName nvarchar(150) NOT NULL,
    Login nvarchar(150) NOT NULL,
    [Password] nvarchar(50) NOT NULL,
    CONSTRAINT FK_AppUsers_Roles FOREIGN KEY (RoleId) REFERENCES dbo.Roles(RoleId),
    CONSTRAINT UQ_AppUsers_Login UNIQUE (Login)
);

CREATE TABLE dbo.Products
(
    ProductId int NOT NULL CONSTRAINT PK_Products PRIMARY KEY,
    Article nvarchar(20) NOT NULL,
    ProductNameId int NOT NULL,
    CategoryId int NOT NULL,
    Description nvarchar(400) NOT NULL,
    ManufacturerId int NOT NULL,
    SupplierId int NOT NULL,
    Price decimal(10, 2) NOT NULL,
    UnitId int NOT NULL,
    StockQuantity int NOT NULL,
    DiscountPercent decimal(5, 2) NOT NULL CONSTRAINT DF_Products_DiscountPercent DEFAULT (0),
    ImagePath nvarchar(260) NULL,
    CONSTRAINT FK_Products_ProductNames FOREIGN KEY (ProductNameId) REFERENCES dbo.ProductNames(ProductNameId),
    CONSTRAINT FK_Products_Categories FOREIGN KEY (CategoryId) REFERENCES dbo.Categories(CategoryId),
    CONSTRAINT FK_Products_Manufacturers FOREIGN KEY (ManufacturerId) REFERENCES dbo.Manufacturers(ManufacturerId),
    CONSTRAINT FK_Products_Suppliers FOREIGN KEY (SupplierId) REFERENCES dbo.Suppliers(SupplierId),
    CONSTRAINT FK_Products_Units FOREIGN KEY (UnitId) REFERENCES dbo.Units(UnitId),
    CONSTRAINT UQ_Products_Article UNIQUE (Article),
    CONSTRAINT CK_Products_Price CHECK (Price >= 0),
    CONSTRAINT CK_Products_StockQuantity CHECK (StockQuantity >= 0),
    CONSTRAINT CK_Products_DiscountPercent CHECK (DiscountPercent >= 0 AND DiscountPercent <= 100)
);

CREATE TABLE dbo.Orders
(
    OrderId int NOT NULL CONSTRAINT PK_Orders PRIMARY KEY,
    CustomerUserId int NULL,
    PickupPointId int NOT NULL,
    StatusId int NOT NULL,
    OrderDate date NOT NULL,
    DeliveryDate date NOT NULL,
    ReceiptCode nvarchar(20) NOT NULL,
    CONSTRAINT FK_Orders_AppUsers FOREIGN KEY (CustomerUserId) REFERENCES dbo.AppUsers(UserId),
    CONSTRAINT FK_Orders_PickupPoints FOREIGN KEY (PickupPointId) REFERENCES dbo.PickupPoints(PickupPointId),
    CONSTRAINT FK_Orders_OrderStatuses FOREIGN KEY (StatusId) REFERENCES dbo.OrderStatuses(StatusId),
    CONSTRAINT UQ_Orders_ReceiptCode UNIQUE (ReceiptCode),
    CONSTRAINT CK_Orders_DeliveryDate CHECK (DeliveryDate >= OrderDate)
);

CREATE TABLE dbo.OrderItems
(
    OrderItemId int NOT NULL CONSTRAINT PK_OrderItems PRIMARY KEY,
    OrderId int NOT NULL,
    ProductId int NOT NULL,
    Quantity int NOT NULL,
    CONSTRAINT FK_OrderItems_Orders FOREIGN KEY (OrderId) REFERENCES dbo.Orders(OrderId) ON DELETE CASCADE,
    CONSTRAINT FK_OrderItems_Products FOREIGN KEY (ProductId) REFERENCES dbo.Products(ProductId),
    CONSTRAINT UQ_OrderItems_Order_Product UNIQUE (OrderId, ProductId),
    CONSTRAINT CK_OrderItems_Quantity CHECK (Quantity > 0)
);
GO

CREATE INDEX IX_Products_SupplierId ON dbo.Products(SupplierId);
CREATE INDEX IX_Products_CategoryId ON dbo.Products(CategoryId);
CREATE INDEX IX_OrderItems_OrderId ON dbo.OrderItems(OrderId);
CREATE INDEX IX_Orders_StatusId ON dbo.Orders(StatusId);
GO

INSERT INTO dbo.Roles (RoleId, Name)
VALUES
    (1, N'Администратор'),
    (2, N'Менеджер'),
    (3, N'Авторизированный клиент');

INSERT INTO dbo.Units (UnitId, Name)
VALUES
    (1, N'шт.');

INSERT INTO dbo.OrderStatuses (StatusId, Name)
VALUES
    (1, N'Новый'),
    (2, N'Завершен');
GO

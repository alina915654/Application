namespace ObuvStore.WinForms.Models;

internal sealed class ProductListItem
{
    public int ProductId { get; set; }

    public string Article { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public string CategoryName { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string ManufacturerName { get; set; } = string.Empty;

    public string SupplierName { get; set; } = string.Empty;

    public string UnitName { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public decimal DiscountPercent { get; set; }

    public decimal DiscountedPrice { get; set; }

    public int StockQuantity { get; set; }

    public string? ImagePath { get; set; }
}

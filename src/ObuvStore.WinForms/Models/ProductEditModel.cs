namespace ObuvStore.WinForms.Models;

internal sealed class ProductEditModel
{
    public int ProductId { get; set; }

    public string Article { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public int CategoryId { get; set; }

    public string Description { get; set; } = string.Empty;

    public int ManufacturerId { get; set; }

    public string SupplierName { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public int UnitId { get; set; }

    public int StockQuantity { get; set; }

    public decimal DiscountPercent { get; set; }

    public string? ImagePath { get; set; }
}

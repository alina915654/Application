namespace ObuvStore.WinForms.Models;

internal sealed class OrderLineEditModel
{
    public int OrderItemId { get; set; }

    public int ProductId { get; set; }

    public string Article { get; set; } = string.Empty;

    public int Quantity { get; set; }
}

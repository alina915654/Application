using System;

namespace ObuvStore.WinForms.Models;

internal sealed class OrderListItem
{
    public int OrderId { get; set; }

    public DateTime OrderDate { get; set; }

    public DateTime DeliveryDate { get; set; }

    public string PickupPointAddress { get; set; } = string.Empty;

    public string? CustomerName { get; set; }

    public string ReceiptCode { get; set; } = string.Empty;

    public string StatusName { get; set; } = string.Empty;

    public string ItemsSummary { get; set; } = string.Empty;
}

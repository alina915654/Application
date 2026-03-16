using System;
using System.Collections.Generic;

namespace ObuvStore.WinForms.Models;

internal sealed class OrderEditModel
{
    public int OrderId { get; set; }

    public int? CustomerUserId { get; set; }

    public string? CustomerName { get; set; }

    public int PickupPointId { get; set; }

    public int StatusId { get; set; }

    public DateTime OrderDate { get; set; }

    public DateTime DeliveryDate { get; set; }

    public string ReceiptCode { get; set; } = string.Empty;

    public List<OrderLineEditModel> Items { get; set; } = new List<OrderLineEditModel>();
}

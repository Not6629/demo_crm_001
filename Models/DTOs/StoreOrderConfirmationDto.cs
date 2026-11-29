#nullable enable

namespace DemoCrm.Models.DTOs;

/// <summary>
/// Anonymous, read-only view of a previously placed storefront order.
/// Only WEB- and B2B- purchase orders are exposed through the public site.
/// </summary>
public sealed class StoreOrderConfirmationDto
{
    public string PurchaseOrderNumber { get; set; } = string.Empty;

    public OrderMode Mode { get; set; }

    public DealStage Stage { get; set; }

    public DateTime PurchaseDate { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public string? CompanyName { get; set; }

    public string? Email { get; set; }

    public decimal Total { get; set; }

    public bool IsStockDeducted { get; set; }

    public string? Notes { get; set; }

    public List<StoreOrderConfirmationLine> Items { get; set; } = [];
}

public sealed class StoreOrderConfirmationLine
{
    public string ItemCode { get; set; } = string.Empty;

    public string ProductName { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal LineTotal => Quantity * UnitPrice;
}

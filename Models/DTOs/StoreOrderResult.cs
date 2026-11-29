#nullable enable

namespace DemoCrm.Models.DTOs;

/// <summary>
/// Confirmation data returned by a successful storefront checkout.
/// </summary>
public sealed class StoreOrderResult
{
    public string PurchaseOrderNumber { get; set; } = string.Empty;

    public OrderMode Mode { get; set; }

    public DealStage Stage { get; set; }

    public decimal Total { get; set; }

    public int ItemCount { get; set; }

    public string CustomerName { get; set; } = string.Empty;

    public string? Email { get; set; }
}

#nullable enable

namespace DemoCrm.Models.DTOs;

/// <summary>
/// One row of the item sales ledger: a single product line on a purchase order.
/// </summary>
public sealed class SalesRecordDto
{
    public int DealItemId { get; init; }

    public string PurchaseOrderNumber { get; init; } = string.Empty;

    public DateTime PurchaseDate { get; init; }

    public string CompanyName { get; init; } = string.Empty;

    public string ProductItemCode { get; init; } = string.Empty;

    public string ProductName { get; init; } = string.Empty;

    public string ProductDisplay => string.IsNullOrEmpty(ProductItemCode)
        ? ProductName
        : $"{ProductItemCode} - {ProductName}";

    public string ProductGroupCode { get; init; } = string.Empty;

    public int Quantity { get; init; }

    public decimal UnitCost { get; init; }

    public decimal UnitSalePrice { get; init; }

    public decimal TotalCost { get; init; }

    public decimal TotalSalePrice { get; init; }
}

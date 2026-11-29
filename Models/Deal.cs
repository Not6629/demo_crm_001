#nullable enable

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DemoCrm.Models;

/// <summary>
/// A purchase order (sales deal) linked to a company and, optionally, a primary contact.
/// </summary>
public sealed class Deal
{
    public int Id { get; set; }

    /// <summary>
    /// Human-readable order number, generated as PO-yyyy-nnnn.
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string PurchaseOrderNumber { get; set; } = string.Empty;

    /// <summary>
    /// Date the purchase order was raised; defaults to the current UTC time.
    /// </summary>
    public DateTime PurchaseDate { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// True when this order's line items have already been removed from stock.
    /// </summary>
    public bool IsStockDeducted { get; set; }

    [Required]
    [MaxLength(200)]
    public string Title { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,2)")]
    public decimal Amount { get; set; }

    /// <summary>
    /// Expected delivery cost used to calculate margin; persisted with the deal.
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal EstimatedCost { get; set; }

    /// <summary>
    /// Revenue left after the estimated cost. Calculated in memory only.
    /// </summary>
    [NotMapped]
    public decimal GrossProfit => Amount - EstimatedCost;

    /// <summary>
    /// Gross margin as a percentage of the deal amount, rounded to one decimal.
    /// </summary>
    [NotMapped]
    public decimal MarginPercentage => Amount > 0
        ? Math.Round((GrossProfit / Amount) * 100m, 1)
        : 0m;

    public DealStage Stage { get; set; } = DealStage.Lead;

    public DateTime? ExpectedCloseDate { get; set; }

    /// <summary>
    /// Customer notes, shipping details and promotions captured by the public
    /// storefront. Kept on the purchase order so staff can review them.
    /// </summary>
    [MaxLength(1000)]
    public string? Notes { get; set; }

    public int CompanyId { get; set; }

    public Company Company { get; set; } = null!;

    public int? ContactId { get; set; }

    public Contact? Contact { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    /// <summary>
    /// Last time the deal header, stage or line items were modified. Used to
    /// flag open deals that have been unnoticed for too long.
    /// </summary>
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Warehouse products ordered on this purchase order.
    /// </summary>
    public ICollection<DealItem> Items { get; set; } = new List<DealItem>();
}

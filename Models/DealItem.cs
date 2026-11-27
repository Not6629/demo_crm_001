#nullable enable

using System.ComponentModel.DataAnnotations.Schema;

namespace DemoCrm.Models;

/// <summary>
/// A product line on a deal (purchase order). Prices are snapshots so historic
/// orders stay accurate when the warehouse catalogue changes.
/// </summary>
public sealed class DealItem
{
    public int Id { get; set; }

    public int DealId { get; set; }

    public Deal Deal { get; set; } = null!;

    public int ProductId { get; set; }

    public Product Product { get; set; } = null!;

    public int Quantity { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal UnitCost { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal UnitSalePrice { get; set; }

    [NotMapped]
    public decimal TotalCost => Quantity * UnitCost;

    [NotMapped]
    public decimal TotalSalePrice => Quantity * UnitSalePrice;
}

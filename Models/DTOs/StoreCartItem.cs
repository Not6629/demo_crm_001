#nullable enable

using System.ComponentModel.DataAnnotations;

namespace DemoCrm.Models.DTOs;

/// <summary>
/// A price/identity snapshot held in the visitor's storefront cart. Keeping a
/// snapshot means the drawer never needs another database round trip.
/// </summary>
public sealed class StoreCartItem
{
    public int ProductId { get; set; }

    [Required]
    public string ItemCode { get; set; } = string.Empty;

    [Required]
    public string Name { get; set; } = string.Empty;

    public string? ImageUrl { get; set; }

    [Range(0, int.MaxValue)]
    public int StockQuantity { get; set; }

    public decimal UnitPrice { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }

    public decimal LineTotal => UnitPrice * Quantity;
}

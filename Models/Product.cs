#nullable enable

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DemoCrm.Models;

/// <summary>
/// A warehouse catalogue item that can be sold on a deal (purchase order).
/// </summary>
public sealed class Product
{
    public int Id { get; set; }

    /// <summary>
    /// Stable warehouse identifier, e.g. PRD-1001.
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string ItemCode { get; set; } = string.Empty;

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    public int ProductGroupId { get; set; }

    public ProductGroup ProductGroup { get; set; } = null!;

    [Column(TypeName = "decimal(18,2)")]
    public decimal DefaultUnitCost { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal DefaultSalePrice { get; set; }

    public int StockQuantity { get; set; }

    /// <summary>
    /// Number of months a filter cartridge lasts before replacement, e.g. 6 or 12.
    /// </summary>
    public int? FilterLifespanMonths { get; set; }

    /// <summary>
    /// For a filtration device, the matching replacement cartridge product.
    /// </summary>
    public int? ReplacementProductId { get; set; }

    /// <summary>
    /// The matching replacement cartridge for a filtration device.
    /// </summary>
    public Product? ReplacementProduct { get; set; }

    // ---- Public storefront metadata ----

    [MaxLength(2000)]
    public string? Description { get; set; }

    [MaxLength(500)]
    public string? ImageUrl { get; set; }

    /// <summary>
    /// JSON array of additional gallery image URLs. The primary
    /// <see cref="ImageUrl"/> is always shown first.
    /// </summary>
    [MaxLength(2000)]
    public string? GalleryImagesJson { get; set; }

    public bool IsStorefrontVisible { get; set; } = true;

    public ICollection<DealItem> DealItems { get; set; } = new List<DealItem>();
}

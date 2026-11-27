#nullable enable

using System.ComponentModel.DataAnnotations;

namespace DemoCrm.Models;

/// <summary>
/// A catalogue category that groups warehouse products, e.g. hardware or software.
/// </summary>
public sealed class ProductGroup
{
    public int Id { get; set; }

    /// <summary>
    /// Short stable identifier shown on sales records, e.g. GRP-HW.
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string GroupCode { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string Name { get; set; } = string.Empty;

    public ICollection<Product> Products { get; set; } = new List<Product>();
}

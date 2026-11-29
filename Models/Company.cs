#nullable enable

using System.ComponentModel.DataAnnotations;

namespace DemoCrm.Models;

/// <summary>
/// A customer or prospect organisation.
/// </summary>
public sealed class Company
{
    public int Id { get; set; }

    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Industry { get; set; }

    [MaxLength(200)]
    public string? Website { get; set; }

    [MaxLength(50)]
    public string? Phone { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }

    /// <summary>
    /// Optional tax identifier collected on B2B storefront quotes.
    /// </summary>
    [MaxLength(50)]
    public string? TaxId { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public ICollection<Contact> Contacts { get; set; } = new List<Contact>();

    public ICollection<Deal> Deals { get; set; } = new List<Deal>();
}

#nullable enable

using System.ComponentModel.DataAnnotations;

namespace DemoCrm.Models;

/// <summary>
/// A person associated with a company and its activities.
/// </summary>
public sealed class Contact
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [EmailAddress]
    [MaxLength(256)]
    public string? Email { get; set; }

    [MaxLength(50)]
    public string? Phone { get; set; }

    [MaxLength(100)]
    public string? JobTitle { get; set; }

    public int? CompanyId { get; set; }

    public Company? Company { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public ICollection<Activity> Activities { get; set; } = new List<Activity>();
}

#nullable enable

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace DemoCrm.Models;

/// <summary>
/// A local CRM account. Only the PasswordHasher hash is ever persisted.
/// </summary>
public sealed class AppUser
{
    public int Id { get; set; }

    [Required]
    [MaxLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [MaxLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string PasswordHash { get; set; } = string.Empty;

    /// <summary>
    /// Determines whether the account can administer other users.
    /// </summary>
    public UserRole Role { get; set; } = UserRole.SalesRep;

    /// <summary>
    /// Optional job title shown on the user's profile.
    /// </summary>
    [MaxLength(100)]
    public string? JobTitle { get; set; }

    /// <summary>
    /// Monthly revenue target used for quota attainment reporting.
    /// </summary>
    [Column(TypeName = "decimal(18,2)")]
    public decimal MonthlySalesQuota { get; set; } = 50000m;

    public DateTime CreatedAtUtc { get; set; }
}

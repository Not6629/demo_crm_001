#nullable enable

using System.ComponentModel.DataAnnotations;

namespace DemoCrm.Models;

/// <summary>
/// A call, email, meeting or note recorded for a contact.
/// </summary>
public sealed class Activity
{
    public int Id { get; set; }

    public ActivityType Type { get; set; } = ActivityType.Note;

    [Required]
    [MaxLength(200)]
    public string Subject { get; set; } = string.Empty;

    public string? Notes { get; set; }

    public DateTime? DueDate { get; set; }

    public bool IsCompleted { get; set; }

    public int ContactId { get; set; }

    public Contact Contact { get; set; } = null!;

    public DateTime CreatedAtUtc { get; set; }
}

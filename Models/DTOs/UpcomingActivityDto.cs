#nullable enable

namespace DemoCrm.Models.DTOs;

/// <summary>
/// An open task preview with the related contact's name resolved.
/// </summary>
public sealed class UpcomingActivityDto
{
    public int Id { get; set; }

    public string Subject { get; set; } = string.Empty;

    public string ContactName { get; set; } = string.Empty;

    public ActivityType Type { get; set; }

    public DateTime? DueDate { get; set; }

    public string? Notes { get; set; }

    public bool IsCompleted { get; set; }

    public int ContactId { get; set; }
}

#nullable enable

namespace DemoCrm.Models.DTOs;

/// <summary>
/// A recent deal preview with its company name resolved.
/// </summary>
public sealed class RecentDealDto
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string CompanyName { get; set; } = string.Empty;

    public decimal Amount { get; set; }

    public DealStage Stage { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime UpdatedAtUtc { get; set; }
}

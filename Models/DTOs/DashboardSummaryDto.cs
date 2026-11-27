#nullable enable

using DemoCrm.Models;

namespace DemoCrm.Models.DTOs;

/// <summary>
/// Aggregated figures and preview lists shown on the CRM dashboard.
/// </summary>
public sealed class DashboardSummaryDto
{
    public int TotalCompanies { get; set; }

    public int TotalContacts { get; set; }

    public decimal OpenPipelineValue { get; set; }

    public decimal WonRevenue { get; set; }

    public Dictionary<DealStage, int> DealsByStage { get; set; } = new();

    public List<RecentDealDto> RecentDeals { get; set; } = new();

    public List<UpcomingActivityDto> UpcomingActivities { get; set; } = new();
}

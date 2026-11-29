#nullable enable

using DemoCrm.Models;

namespace DemoCrm.Models.DTOs;

/// <summary>
/// Aggregated sales metrics and chart data for the reports page.
/// </summary>
public sealed class SalesReportDto
{
    /// <summary>
    /// Percentage of closed deals that were won (0-100).
    /// </summary>
    public decimal WinRatePercentage { get; set; }

    public decimal AverageDealSize { get; set; }

    /// <summary>
    /// Total value of deals that are still in the pipeline (not closed).
    /// </summary>
    public decimal TotalPipelineValue { get; set; }

    public decimal TotalWonRevenue { get; set; }

    public Dictionary<DealStage, int> DealsByStage { get; set; } = new();
    
    public int ClosedWonCount { get; set; }

    public int ClosedLostCount { get; set; }

    /// <summary>
    /// Won revenue grouped by year-month for the selected reporting period.
    /// </summary>
    public List<MonthlyRevenueItemDto> MonthlyRevenue { get; set; } = new();

    /// <summary>
    /// Total deal value by stage for the selected reporting period.
    /// </summary>
    public Dictionary<DealStage, decimal> RevenueByStage { get; set; } = new();

    /// <summary>
    /// Top companies ranked by won deal revenue in the selected reporting period.
    /// </summary>
    public List<TopCompanyRevenueDto> TopCompaniesByRevenue { get; set; } = new();
}

public sealed class MonthlyRevenueItemDto
{
    public int Year { get; set; }

    public int Month { get; set; }

    /// <summary>
    /// Display label such as "Jan 2026".
    /// </summary>
    public string Label { get; set; } = string.Empty;

    public decimal Amount { get; set; }
}

public sealed class TopCompanyRevenueDto
{
    public string CompanyName { get; set; } = string.Empty;

    public decimal Revenue { get; set; }
}

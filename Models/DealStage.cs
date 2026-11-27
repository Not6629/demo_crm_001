#nullable enable

namespace DemoCrm.Models;

/// <summary>
/// Progress of a deal through the sales pipeline.
/// </summary>
public enum DealStage
{
    Lead,
    Qualified,
    Proposal,
    Negotiation,
    ClosedWon,
    ClosedLost
}

#nullable enable

namespace DemoCrm.Models;

/// <summary>
/// Checkout workflow used by the public storefront.
/// </summary>
public enum OrderMode
{
    /// <summary>Instant retail purchase; stock is deducted immediately.</summary>
    B2C,

    /// <summary>Business bulk quote; stock is untouched until CRM approval.</summary>
    B2B
}

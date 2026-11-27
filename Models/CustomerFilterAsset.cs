#nullable enable

using System.ComponentModel.DataAnnotations;

namespace DemoCrm.Models;

/// <summary>
/// A filtration system installed at a customer site and the lifecycle of its
/// replaceable filter cartridge.
/// </summary>
public sealed class CustomerFilterAsset
{
    public int Id { get; set; }

    public int CompanyId { get; set; }

    public Company? Company { get; set; }

    public int? ContactId { get; set; }

    public Contact? Contact { get; set; }

    /// <summary>
    /// The installed filtration device product.
    /// </summary>
    public int DeviceProductId { get; set; }

    public Product? DeviceProduct { get; set; }

    /// <summary>
    /// The replacement cartridge that fits the installed device.
    /// </summary>
    public int ReplacementProductId { get; set; }

    public Product? ReplacementProduct { get; set; }

    public DateTime InstalledDate { get; set; }

    public DateTime LastFilterChangedDate { get; set; }

    public DateTime NextFilterDueDate { get; set; }

    public bool IsActive { get; set; } = true;
}

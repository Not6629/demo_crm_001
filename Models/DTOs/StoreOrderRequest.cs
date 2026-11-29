#nullable enable

using System.ComponentModel.DataAnnotations;

namespace DemoCrm.Models.DTOs;

/// <summary>
/// Payload sent from the public checkout to <c>PlaceStorefrontOrderAsync</c>.
/// Email, phone and address requirements are enforced per order mode in the
/// service so one form can serve both B2C and B2B workflows.
/// </summary>
public sealed class StoreOrderRequest
{
    public OrderMode Mode { get; set; } = OrderMode.B2C;

    [MaxLength(100)]
    public string? FullName { get; set; }

    [EmailAddress]
    [MaxLength(256)]
    public string? Email { get; set; }

    [MaxLength(50)]
    public string? Phone { get; set; }

    [MaxLength(500)]
    public string? ShippingAddress { get; set; }

    [MaxLength(200)]
    public string? CompanyName { get; set; }

    [MaxLength(50)]
    public string? TaxId { get; set; }

    [MaxLength(100)]
    public string? ContactName { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }

    /// <summary>Optional storefront promotion applied to every line.</summary>
    [MaxLength(50)]
    public string? PromoCode { get; set; }

    [Required]
    [MinLength(1, ErrorMessage = "Your cart is empty.")]
    public List<StoreOrderLineRequest> Items { get; set; } = [];
}

/// <summary>
/// One cart line submitted for a storefront order. Prices are always read from
/// the catalogue again on the server, never trusted from the browser.
/// </summary>
public sealed class StoreOrderLineRequest
{
    [Range(1, int.MaxValue)]
    public int ProductId { get; set; }

    [Range(1, int.MaxValue)]
    public int Quantity { get; set; }
}

#nullable enable

using System.ComponentModel.DataAnnotations;

namespace DemoCrm.Models.DTOs;

/// <summary>
/// Checkout form model. Data annotations cover shared fields; mode-specific
/// requirements are validated through <see cref="IValidatableObject"/>.
/// </summary>
public sealed class StoreCheckoutForm : IValidatableObject
{
    public OrderMode Mode { get; set; } = OrderMode.B2C;

    [EmailAddress]
    [MaxLength(256)]
    public string? Email { get; set; }

    [MaxLength(50)]
    public string? Phone { get; set; }

    [MaxLength(100)]
    public string? FullName { get; set; }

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

    public string? PromoCode { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Email))
        {
            yield return new ValidationResult("Email is required.", [nameof(Email)]);
        }

        if (string.IsNullOrWhiteSpace(Phone))
        {
            yield return new ValidationResult("Phone is required.", [nameof(Phone)]);
        }

        if (Mode == OrderMode.B2C)
        {
            if (string.IsNullOrWhiteSpace(FullName))
            {
                yield return new ValidationResult("Full name is required for an instant purchase.", [nameof(FullName)]);
            }

            if (string.IsNullOrWhiteSpace(ShippingAddress))
            {
                yield return new ValidationResult("Shipping address is required for an instant purchase.", [nameof(ShippingAddress)]);
            }
        }
        else
        {
            if (string.IsNullOrWhiteSpace(CompanyName))
            {
                yield return new ValidationResult("Company name is required for a bulk quote.", [nameof(CompanyName)]);
            }

            if (string.IsNullOrWhiteSpace(ContactName))
            {
                yield return new ValidationResult("Contact name is required for a bulk quote.", [nameof(ContactName)]);
            }
        }
    }

    public StoreOrderRequest ToRequest(IEnumerable<StoreCartItem> items) => new()
    {
        Mode = Mode,
        FullName = FullName?.Trim(),
        Email = Email?.Trim(),
        Phone = Phone?.Trim(),
        ShippingAddress = ShippingAddress?.Trim(),
        CompanyName = CompanyName?.Trim(),
        TaxId = TaxId?.Trim(),
        ContactName = ContactName?.Trim(),
        Notes = Notes?.Trim(),
        PromoCode = PromoCode?.Trim(),
        Items = items.Select(item => new StoreOrderLineRequest
        {
            ProductId = item.ProductId,
            Quantity = item.Quantity
        }).ToList()
    };
}

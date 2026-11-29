#nullable enable

using DemoCrm.Models;
using DemoCrm.Models.DTOs;

namespace DemoCrm.Services;

/// <summary>
/// Circuit-scoped shopping cart shared by the storefront layout, product
/// detail page and checkout. All totals are computed here so the drawer badge
/// and checkout summary can never disagree.
/// </summary>
public sealed class StoreCartService
{
    public const string HydratePromoCode = "HYDRATE5";
    private const decimal HydrateDiscountRate = 0.05m;

    private readonly List<StoreCartItem> _items = [];

    public IReadOnlyList<StoreCartItem> Items => _items.AsReadOnly();

    public int ItemCount => _items.Sum(item => item.Quantity);

    public decimal Subtotal => Math.Round(_items.Sum(item => item.LineTotal), 2);

    public decimal Discount => IsHydratePromoApplied
        ? Math.Round(_items.Sum(item => Math.Round(item.UnitPrice * HydrateDiscountRate, 2) * item.Quantity), 2)
        : 0m;

    public decimal Total => Math.Round(Subtotal - Discount, 2);

    public bool IsHydratePromoApplied => string.Equals(
        PromoCode,
        HydratePromoCode,
        StringComparison.OrdinalIgnoreCase);

    public string? PromoCode { get; private set; }

    public bool IsOpen { get; private set; }

    public event Action? Changed;

    /// <summary>
    /// Adds a catalogue product, clamping the request to available stock.
    /// </summary>
    public void Add(Product product, int quantity = 1)
    {
        ArgumentNullException.ThrowIfNull(product);

        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be positive.");
        }

        if (product.StockQuantity <= 0)
        {
            throw new InvalidOperationException($"{product.Name} is out of stock.");
        }

        var existing = _items.FirstOrDefault(item => item.ProductId == product.Id);
        var requested = (existing?.Quantity ?? 0) + quantity;
        var accepted = Math.Min(requested, product.StockQuantity);

        if (accepted <= 0)
        {
            throw new InvalidOperationException($"Only {product.StockQuantity} unit(s) of {product.Name} are available.");
        }

        if (existing is null)
        {
            _items.Add(new StoreCartItem
            {
                ProductId = product.Id,
                ItemCode = product.ItemCode,
                Name = product.Name,
                ImageUrl = product.ImageUrl,
                StockQuantity = product.StockQuantity,
                UnitPrice = product.DefaultSalePrice,
                Quantity = accepted
            });
        }
        else
        {
            existing.StockQuantity = product.StockQuantity;
            existing.Quantity = accepted;
        }

        NotifyChanged();
    }

    public void SetQuantity(int productId, int quantity)
    {
        var item = _items.FirstOrDefault(i => i.ProductId == productId);
        if (item is null)
        {
            return;
        }

        item.Quantity = Math.Clamp(quantity, 0, Math.Max(0, item.StockQuantity));
        if (item.Quantity == 0)
        {
            _items.Remove(item);
        }

        NotifyChanged();
    }

    public void Remove(int productId)
    {
        var removed = _items.RemoveAll(item => item.ProductId == productId);
        if (removed > 0)
        {
            NotifyChanged();
        }
    }

    /// <summary>
    /// Applies HYDRATE5 for a 5% discount. Any other code clears the discount
    /// and returns false so the UI can show a helpful message.
    /// </summary>
    public bool ApplyPromo(string? code)
    {
        var normalized = code?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(normalized))
        {
            PromoCode = null;
            NotifyChanged();
            return false;
        }

        PromoCode = normalized;
        NotifyChanged();
        return IsHydratePromoApplied;
    }

    public void Clear()
    {
        _items.Clear();
        PromoCode = null;
        IsOpen = false;
        NotifyChanged();
    }

    public void Open()
    {
        if (IsOpen)
        {
            return;
        }

        IsOpen = true;
        NotifyChanged();
    }

    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        IsOpen = false;
        NotifyChanged();
    }

    public void Toggle()
    {
        if (IsOpen)
        {
            Close();
        }
        else
        {
            Open();
        }
    }

    private void NotifyChanged() => Changed?.Invoke();
}

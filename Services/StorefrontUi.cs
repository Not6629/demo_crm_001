#nullable enable

using System.Text.Json;

namespace DemoCrm.Services;

/// <summary>
/// Small presentation helpers shared by the public storefront pages.
/// </summary>
public static class StorefrontUi
{
    /// <summary>
    /// Builds the gallery image list, always putting the primary product image
    /// first and ignoring malformed or blank JSON entries.
    /// </summary>
    public static IReadOnlyList<string> BuildGallery(string? primaryImageUrl, string? galleryImagesJson)
    {
        var images = new List<string>();
        if (!string.IsNullOrWhiteSpace(primaryImageUrl))
        {
            images.Add(primaryImageUrl.Trim());
        }

        if (!string.IsNullOrWhiteSpace(galleryImagesJson))
        {
            try
            {
                var parsed = JsonSerializer.Deserialize<string[]>(galleryImagesJson);
                if (parsed is not null)
                {
                    images.AddRange(parsed
                        .Where(url => !string.IsNullOrWhiteSpace(url))
                        .Select(url => url.Trim()));
                }
            }
            catch (JsonException)
            {
                // A bad catalogue value should never break the storefront page.
            }
        }

        return images.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>
    /// Reference "was" price used for the storefront discount badge.
    /// </summary>
    public static decimal ReferencePrice(decimal salePrice) =>
        Math.Round(salePrice / 0.9m, 2);

    /// <summary>
    /// Safe image source for catalogue rows created before storefront media
    /// existed.
    /// </summary>
    public static string PrimaryImage(string? imageUrl) =>
        string.IsNullOrWhiteSpace(imageUrl)
            ? "/images/storefront/hydration-lifestyle.svg"
            : imageUrl.Trim();
}

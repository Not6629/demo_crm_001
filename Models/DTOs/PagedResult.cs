#nullable enable

namespace DemoCrm.Models.DTOs;

/// <summary>
/// One page of entities plus the counts needed to render pagination controls.
/// </summary>
/// <typeparam name="T">The entity type being paged.</typeparam>
public sealed class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();

    public int TotalCount { get; init; }

    public int Page { get; init; }

    public int PageSize { get; init; }

    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    public bool HasPrevious => Page > 1;

    public bool HasNext => Page < TotalPages;
}

namespace ParcelTrackingAPI.Application.DTOs.Common;

public class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; init; } = [];
    public int TotalCount { get; init; }
    public int PageSize { get; init; }
    public string? Cursor { get; init; }
    public string? NextCursor { get; init; }
    public bool HasNextPage => NextCursor is not null;
}

namespace B2B.Application.Common;

public class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();
    public int TotalCount { get; init; }
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);

    public static int NormalizePageSize(int requested) => requested switch
    {
        20 => 20,
        50 => 50,
        100 => 100,
        _ => 20
    };
}

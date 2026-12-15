namespace VocabVault.Application.Common.Pagination;
public sealed record PagedList<T>(IReadOnlyList<T> Items, int PageIndex, int PageSize, int TotalCount)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    public int TotalCount = TotalCount;
    public int PageSize = PageSize;
    public int PageIndex = PageIndex;
    public PagedList<TOut> Map<TOut>(Func<T, TOut> map) =>
        new(Items.Select(map).ToList(), PageIndex, PageSize, TotalCount);
}


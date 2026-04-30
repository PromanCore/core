namespace ProMan.Application.Common.Models;

public class PagedResponse<T> : ApiResponse<IReadOnlyList<T>>
{
    public PaginationMeta Pagination { get; set; } = default!;

    public static PagedResponse<T> Create(IReadOnlyList<T> items, int page, int pageSize, int totalCount)
    {
        return new PagedResponse<T>
        {
            Data = items,
            Pagination = new PaginationMeta
            {
                Page = page,
                PageSize = pageSize,
                TotalCount = totalCount,
                TotalPages = (int)Math.Ceiling(totalCount / (double)pageSize)
            }
        };
    }
}

public class PaginationMeta
{
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
}
// Pagination wrapper

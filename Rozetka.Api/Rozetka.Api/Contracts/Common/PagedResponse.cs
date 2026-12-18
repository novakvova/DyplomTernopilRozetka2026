using Rozetka.Application.Common;

namespace Rozetka.Api.Contracts.Common
{
    public sealed record PagedResponse<T>(
        IReadOnlyList<T> Items,
        int TotalCount,
        int Page,
        int PageSize,
        int TotalPages,
        bool HasPreviousPage,
        bool HasNextPage)
    {
        public static PagedResponse<T> From<TSource>(PagedResult<TSource> result, Func<TSource, T> map) =>
            new(
                result.Items.Select(map).ToArray(),
                result.TotalCount,
                result.Page,
                result.PageSize,
                result.TotalPages,
                result.HasPreviousPage,
                result.HasNextPage);
    }
}

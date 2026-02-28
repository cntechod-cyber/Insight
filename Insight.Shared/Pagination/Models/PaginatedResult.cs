namespace Insight.Shared.Pagination.Models
{
    /// <summary>
    /// 分页结果实现类，包含分页数据的具体实现。
    /// </summary>
    /// <typeparam name="T">数据项类型</typeparam>
    public class PaginatedResult<T> : Interfaces.IPaginatedResult<T>
    {
        /// <summary>
        /// 数据项列表。
        /// </summary>
        public IReadOnlyList<T> Items { get; }

        /// <summary>
        /// 当前页索引。
        /// </summary>
        public int PageIndex { get; }

        /// <summary>
        /// 每页大小。
        /// </summary>
        public int PageSize { get; }

        /// <summary>
        /// 总记录数。
        /// </summary>
        public long TotalCount { get; }

        /// <summary>
        /// 总页数。
        /// </summary>
        public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);

        /// <summary>
        /// 是否有上一页。
        /// </summary>
        public bool HasPreviousPage => PageIndex > 0;

        /// <summary>
        /// 是否有下一页。
        /// </summary>
        public bool HasNextPage => PageIndex < TotalPages - 1;

        /// <summary>
        /// 初始化分页结果实例。
        /// </summary>
        /// <param name="items">数据项列表</param>
        /// <param name="pageIndex">当前页索引</param>
        /// <param name="pageSize">每页大小</param>
        /// <param name="totalCount">总记录数</param>
        public PaginatedResult(
            IReadOnlyList<T> items,
            int pageIndex,
            int pageSize,
            long totalCount)
        {
            Items = items ?? throw new ArgumentNullException(nameof(items));
            PageIndex = pageIndex;
            PageSize = pageSize;
            TotalCount = totalCount;
        }

        /// <summary>
        /// 创建一个空的分页结果。
        /// </summary>
        /// <typeparam name="T">数据项类型</typeparam>
        /// <returns>空的分页结果</returns>
        public static PaginatedResult<T> Empty()
        {
            return new PaginatedResult<T>(
                Array.Empty<T>(),
                0,
                0,
                0);
        }
    }
}

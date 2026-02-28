namespace Insight.Shared.Pagination.Interfaces
{
    /// <summary>
    /// 分页结果接口，定义分页数据的标准结构。
    /// </summary>
    /// <typeparam name="T">数据项类型</typeparam>
    public interface IPaginatedResult<out T>
    {
        /// <summary>
        /// 数据项列表。
        /// </summary>
        IReadOnlyList<T> Items { get; }

        /// <summary>
        /// 当前页索引（从 0 开始）。
        /// </summary>
        int PageIndex { get; }

        /// <summary>
        /// 每页大小。
        /// </summary>
        int PageSize { get; }

        /// <summary>
        /// 总记录数。
        /// </summary>
        long TotalCount { get; }

        /// <summary>
        /// 总页数。
        /// </summary>
        int TotalPages { get; }

        /// <summary>
        /// 是否有上一页。
        /// </summary>
        bool HasPreviousPage { get; }

        /// <summary>
        /// 是否有下一页。
        /// </summary>
        bool HasNextPage { get; }
    }
}

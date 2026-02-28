namespace Insight.Shared.Pagination.Models
{
    /// <summary>
    /// 分页请求参数类，用于传递分页查询参数。
    /// </summary>
    public class PaginatedRequest
    {
        /// <summary>
        /// 页索引，从 0 开始，默认为 0。
        /// </summary>
        public int PageIndex { get; set; } = 0;

        /// <summary>
        /// 每页大小，默认值为 10。
        /// </summary>
        public int PageSize { get; set; } = 10;

        /// <summary>
        /// 排序字段。
        /// </summary>
        public string? SortField { get; set; }

        /// <summary>
        /// 排序方向，默认为升序。
        /// </summary>
        public SortDirection SortDirection { get; set; } = SortDirection.Ascending;

        /// <summary>
        /// 验证分页请求参数是否有效。
        /// </summary>
        /// <returns>验证结果</returns>
        public (bool IsValid, string? ErrorMessage) Validate()
        {
            if (PageIndex < 0)
            {
                return (false, "页索引不能小于 0");
            }

            if (PageSize <= 0)
            {
                return (false, "每页大小必须大于 0");
            }

            if (PageSize > 100)
            {
                return (false, "每页大小不能超过 100");
            }

            return (true, null);
        }
    }

    /// <summary>
    /// 排序方向枚举。
    /// </summary>
    public enum SortDirection
    {
        /// <summary>
        /// 升序。
        /// </summary>
        Ascending = 0,

        /// <summary>
        /// 降序。
        /// </summary>
        Descending = 1
    }
}

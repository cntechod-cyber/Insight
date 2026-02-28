using Insight.Shared.Pagination.Interfaces;
using Insight.Shared.Pagination.Models;

namespace Insight.Shared.Extensions
{
    /// <summary>
    /// 集合扩展方法类，提供集合操作的便捷方法。
    /// </summary>
    public static class EnumerableExtensions
    {
        /// <summary>
        /// 判断集合是否为 null 或不包含任何元素。
        /// </summary>
        /// <typeparam name="T">集合元素类型</typeparam>
        /// <param name="source">要检查的集合</param>
        /// <returns>如果为 null 或空返回 true，否则返回 false</returns>
        public static bool IsNullOrEmpty<T>(this IEnumerable<T>? source)
        {
            return source == null || !source.Any();
        }

        /// <summary>
        /// 判断集合是否包含任何元素。
        /// </summary>
        /// <typeparam name="T">集合元素类型</typeparam>
        /// <param name="source">要检查的集合</param>
        /// <returns>如果包含元素返回 true，否则返回 false</returns>
        public static bool HasItems<T>(this IEnumerable<T>? source)
        {
            return source != null && source.Any();
        }

        /// <summary>
        /// 将集合转换为分页结果。
        /// </summary>
        /// <typeparam name="T">集合元素类型</typeparam>
        /// <param name="source">要分页的集合</param>
        /// <param name="pageIndex">页索引（从 0 开始）</param>
        /// <param name="pageSize">每页大小</param>
        /// <returns>分页结果</returns>
        public static IPaginatedResult<T> ToPaginatedList<T>(
            this IEnumerable<T> source,
            int pageIndex,
            int pageSize)
        {
            var totalCount = source.Count();
            var items = source.Skip(pageIndex * pageSize).Take(pageSize).ToList();

            return new PaginatedResult<T>(
                items,
                pageIndex,
                pageSize,
                totalCount);
        }

        /// <summary>
        /// 异步将集合转换为分页结果。
        /// </summary>
        /// <typeparam name="T">集合元素类型</typeparam>
        /// <param name="source">要分页的集合</param>
        /// <param name="pageIndex">页索引（从 0 开始）</param>
        /// <param name="pageSize">每页大小</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>分页结果</returns>
        public static async Task<IPaginatedResult<T>> ToPaginatedListAsync<T>(
            this IAsyncEnumerable<T> source,
            int pageIndex,
            int pageSize,
            CancellationToken cancellationToken = default)
        {
            var items = new List<T>();
            await foreach (var item in source.WithCancellation(cancellationToken))
            {
                items.Add(item);
            }

            var totalCount = items.Count;
            var pagedItems = items.Skip(pageIndex * pageSize).Take(pageSize).ToList();

            return new PaginatedResult<T>(
                pagedItems,
                pageIndex,
                pageSize,
                totalCount);
        }

        /// <summary>
        /// 对集合的每个元素执行指定操作。
        /// </summary>
        /// <typeparam name="T">集合元素类型</typeparam>
        /// <param name="source">要操作的集合</param>
        /// <param name="action">要执行的操作</param>
        public static void ForEach<T>(this IEnumerable<T> source, Action<T> action)
        {
            foreach (var item in source)
            {
                action(item);
            }
        }

        /// <summary>
        /// 异步对集合的每个元素执行指定操作。
        /// </summary>
        /// <typeparam name="T">集合元素类型</typeparam>
        /// <param name="source">要操作的集合</param>
        /// <param name="action">要执行的操作</param>
        /// <param name="cancellationToken">取消令牌</param>
        public static async Task ForEachAsync<T>(
            this IEnumerable<T> source,
            Func<T, Task> action,
            CancellationToken cancellationToken = default)
        {
            foreach (var item in source)
            {
                await action(item);
            }
        }

        /// <summary>
        /// 根据条件对集合进行分组。
        /// </summary>
        /// <typeparam name="T">集合元素类型</typeparam>
        /// <param name="source">要分组的集合</param>
        /// <param name="condition">分组条件</param>
        /// <returns>分组后的字典</returns>
        public static Dictionary<bool, List<T>> GroupByCondition<T>(
            this IEnumerable<T> source,
            Func<T, bool> condition)
        {
            return source.GroupBy(x => condition(x))
                .ToDictionary(g => g.Key, g => g.ToList());
        }

        /// <summary>
        /// 获取集合中的随机元素。
        /// </summary>
        /// <typeparam name="T">集合元素类型</typeparam>
        /// <param name="source">要获取随机元素的集合</param>
        /// <returns>随机元素，如果集合为空则返回 default</returns>
        public static T? Random<T>(this IList<T> source)
        {
            if (source.IsNullOrEmpty())
            {
                return default;
            }

            var random = new Random();
            return source[random.Next(source.Count)];
        }

        /// <summary>
        /// 将集合转换为逗号分隔的字符串。
        /// </summary>
        /// <typeparam name="T">集合元素类型</typeparam>
        /// <param name="source">要转换的集合</param>
        /// <param name="separator">分隔符，默认为逗号</param>
        /// <returns>逗号分隔的字符串</returns>
        public static string ToCommaSeparatedString<T>(this IEnumerable<T> source, string separator = ",")
        {
            return string.Join(separator, source);
        }
    }
}

using System;

namespace Insight.Shared.Extensions;

/// <summary>
/// 字符串扩展方法类，提供字符串操作的便捷方法。
/// </summary>
    public static class StringExtensions
    {
        /// <summary>
        /// 判断字符串是否为 null 或空字符串。
        /// </summary>
        /// <param name="value">要检查的字符串</param>
        /// <returns>如果为 null 或空返回 true，否则返回 false</returns>
        public static bool IsNullOrEmpty(this string? value)
        {
            return string.IsNullOrEmpty(value);
        }

        /// <summary>
        /// 判断字符串是否为 null、空或仅包含空白字符。
        /// </summary>
        /// <param name="value">要检查的字符串</param>
        /// <returns>如果为 null、空或空白返回 true，否则返回 false</returns>
        public static bool IsNullOrWhiteSpace(this string? value)
        {
            return string.IsNullOrWhiteSpace(value);
        }

        /// <summary>
        /// 如果字符串为空则返回 null，否则返回原字符串。
        /// </summary>
        /// <param name="value">要检查的字符串</param>
        /// <returns>空字符串返回 null，否则返回原字符串</returns>
        public static string? NullIfEmpty(this string? value)
        {
            return string.IsNullOrEmpty(value) ? null : value;
        }

        /// <summary>
        /// 如果字符串为空或仅包含空白字符则返回 null。
        /// </summary>
        /// <param name="value">要检查的字符串</param>
        /// <returns>空或空白字符串返回 null，否则返回原字符串</returns>
        public static string? NullIfWhiteSpace(this string? value)
        {
            return string.IsNullOrWhiteSpace(value) ? null : value;
        }

        /// <summary>
        /// 安全地将字符串转换为整数，转换失败返回默认值。
        /// </summary>
        /// <param name="value">要转换的字符串</param>
        /// <param name="defaultValue">转换失败时的默认值</param>
        /// <returns>转换后的整数或默认值</returns>
        public static int ToIntOrDefault(this string value, int defaultValue = 0)
        {
            return int.TryParse(value, out var result) ? result : defaultValue;
        }

        /// <summary>
        /// 安全地将字符串转换为长整数，转换失败返回默认值。
        /// </summary>
        /// <param name="value">要转换的字符串</param>
        /// <param name="defaultValue">转换失败时的默认值</param>
        /// <returns>转换后的长整数或默认值</returns>
        public static long ToLongOrDefault(this string value, long defaultValue = 0)
        {
            return long.TryParse(value, out var result) ? result : defaultValue;
        }

        /// <summary>
        /// 安全地将字符串转换为 Guid，转换失败返回 Guid.Empty。
        /// </summary>
        /// <param name="value">要转换的字符串</param>
        /// <returns>转换后的 Guid 或 Guid.Empty</returns>
        public static Guid ToGuidOrDefault(this string value)
        {
            return Guid.TryParse(value, out var result) ? result : Guid.Empty;
        }

        /// <summary>
        /// 将字符串首字母转换为大写。
        /// </summary>
        /// <param name="value">要转换的字符串</param>
        /// <returns>首字母大写的字符串</returns>
        public static string Capitalize(this string value)
        {
            if (value.IsNullOrEmpty())
            {
                return value;
            }

            return char.ToUpper(value[0]) + value[1..];
        }

        /// <summary>
        /// 将字符串首字母转换为小写。
        /// </summary>
        /// <param name="value">要转换的字符串</param>
        /// <returns>首字母小写的字符串</returns>
        public static string Uncapitalize(this string value)
        {
            if (value.IsNullOrEmpty())
            {
                return value;
            }

            return char.ToLower(value[0]) + value[1..];
        }

        /// <summary>
        /// 截断字符串到指定长度，超出部分使用省略号代替。
        /// </summary>
        /// <param name="value">要截断的字符串</param>
        /// <param name="maxLength">最大长度</param>
        /// <returns>截断后的字符串</returns>
        public static string Truncate(this string value, int maxLength)
        {
            if (value.IsNullOrEmpty() || value.Length <= maxLength)
            {
                return value;
            }

            return value[..(maxLength - 3)] + "...";
        }

        /// <summary>
        /// 格式化字符串，使用参数替换占位符。
        /// </summary>
        /// <param name="format">格式化字符串</param>
        /// <param name="args">格式化参数</param>
        /// <returns>格式化后的字符串</returns>
        public static string FormatWith(this string format, params object[] args)
        {
            return string.Format(format, args);
        }
    }

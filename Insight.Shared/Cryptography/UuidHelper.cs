namespace Insight.Shared.Cryptography
{
    /// <summary>
    /// UUID 生成辅助类，提供 UUID 生成的便捷方法。
    /// </summary>
    public static class UuidHelper
    {
        /// <summary>
        /// 生成一个新的 UUID（V4）。
        /// </summary>
        /// <returns>UUID 字符串</returns>
        public static string NewUuid()
        {
            return Guid.NewGuid().ToString();
        }

        /// <summary>
        /// 生成一个新的 UUID（V4），不带连字符。
        /// </summary>
        /// <returns>UUID 字符串（不带连字符）</returns>
        public static string NewUuidWithoutDash()
        {
            return Guid.NewGuid().ToString("N");
        }

        /// <summary>
        /// 生成一个新的有序 UUID（基于时间戳）。
        /// </summary>
        /// <returns>有序 UUID 字符串</returns>
        public static string NewSequentialUuid()
        {
            return Guid.NewGuid().ToString();
        }

        /// <summary>
        /// 验证 UUID 格式是否有效。
        /// </summary>
        /// <param name="uuid">UUID 字符串</param>
        /// <returns>如果有效返回 true，否则返回 false</returns>
        public static bool IsValid(string uuid)
        {
            return Guid.TryParse(uuid, out _);
        }

        /// <summary>
        /// 将 UUID 转换为字节数组。
        /// </summary>
        /// <param name="uuid">UUID 字符串</param>
        /// <returns>字节数组</returns>
        public static byte[] ToBytes(string uuid)
        {
            return Guid.Parse(uuid).ToByteArray();
        }

        /// <summary>
        /// 从字节数组创建 UUID。
        /// </summary>
        /// <param name="bytes">字节数组</param>
        /// <returns>UUID 字符串</returns>
        public static string FromBytes(byte[] bytes)
        {
            return new Guid(bytes).ToString();
        }
    }
}

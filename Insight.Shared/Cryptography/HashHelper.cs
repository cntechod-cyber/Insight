using System.Security.Cryptography;
using System.Text;

namespace Insight.Shared.Cryptography
{
    /// <summary>
    /// 哈希算法辅助类，提供常见的哈希计算方法。
    /// </summary>
    public static class HashHelper
    {
        /// <summary>
        /// 使用 SHA256 计算字符串的哈希值。
        /// </summary>
        /// <param name="input">输入字符串</param>
        /// <returns>十六进制格式的哈希值</returns>
        public static string Sha256(string input)
        {
            if (string.IsNullOrEmpty(input))
            {
                return string.Empty;
            }

            using var sha256 = SHA256.Create();
            var bytes = Encoding.UTF8.GetBytes(input);
            var hash = sha256.ComputeHash(bytes);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        /// <summary>
        /// 使用 SHA256 计算字节数组的哈希值。
        /// </summary>
        /// <param name="input">输入字节数组</param>
        /// <returns>十六进制格式的哈希值</returns>
        public static string Sha256(byte[] input)
        {
            if (input == null || input.Length == 0)
            {
                return string.Empty;
            }

            using var sha256 = SHA256.Create();
            var hash = sha256.ComputeHash(input);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        /// <summary>
        /// 使用 MD5 计算字符串的哈希值。
        /// </summary>
        /// <param name="input">输入字符串</param>
        /// <returns>十六进制格式的哈希值</returns>
        public static string Md5(string input)
        {
            if (string.IsNullOrEmpty(input))
            {
                return string.Empty;
            }

            using var md5 = MD5.Create();
            var bytes = Encoding.UTF8.GetBytes(input);
            var hash = md5.ComputeHash(bytes);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        /// <summary>
        /// 使用 SHA1 计算字符串的哈希值。
        /// </summary>
        /// <param name="input">输入字符串</param>
        /// <returns>十六进制格式的哈希值</returns>
        public static string Sha1(string input)
        {
            if (string.IsNullOrEmpty(input))
            {
                return string.Empty;
            }

            using var sha1 = SHA1.Create();
            var bytes = Encoding.UTF8.GetBytes(input);
            var hash = sha1.ComputeHash(bytes);
            return Convert.ToHexString(hash).ToLowerInvariant();
        }

        /// <summary>
        /// 生成随机盐值。
        /// </summary>
        /// <param name="length">盐值长度，默认为 32 字节</param>
        /// <returns>Base64 编码的盐值</returns>
        public static string GenerateSalt(int length = 32)
        {
            var bytes = new byte[length];
            using var rng = RandomNumberGenerator.Create();
            rng.GetBytes(bytes);
            return Convert.ToBase64String(bytes);
        }

        /// <summary>
        /// 使用 PBKDF2 进行密码哈希。
        /// </summary>
        /// <param name="password">密码</param>
        /// <param name="salt">盐值</param>
        /// <param name="iterations">迭代次数，默认为 10000</param>
        /// <param name="hashLength">哈希长度，默认为 32 字节</param>
        /// <returns>Base64 编码的哈希值</returns>
        public static string HashPassword(
            string password,
            string salt,
            int iterations = 10000,
            int hashLength = 32)
        {
            if (string.IsNullOrEmpty(password))
            {
                throw new ArgumentNullException(nameof(password));
            }

            if (string.IsNullOrEmpty(salt))
            {
                throw new ArgumentNullException(nameof(salt));
            }

            var saltBytes = Convert.FromBase64String(salt);
            var hash = Rfc2898DeriveBytes.Pbkdf2(
                password,
                saltBytes,
                iterations,
                HashAlgorithmName.SHA256,
                hashLength);

            return Convert.ToBase64String(hash);
        }

        /// <summary>
        /// 验证密码是否匹配。
        /// </summary>
        /// <param name="password">密码</param>
        /// <param name="salt">盐值</param>
        /// <param name="hash">存储的哈希值</param>
        /// <param name="iterations">迭代次数</param>
        /// <returns>如果匹配返回 true，否则返回 false</returns>
        public static bool VerifyPassword(
            string password,
            string salt,
            string hash,
            int iterations = 10000)
        {
            var computedHash = HashPassword(password, salt, iterations);
            return string.Equals(computedHash, hash, StringComparison.Ordinal);
        }
    }
}

using FluentAssertions;
using Insight.Shared.Cryptography;
using NUnit.Framework;

namespace Insight.Tests.Cryptography;

/// <summary>
/// HashHelper 哈希辅助类测试，验证各种哈希算法的正确性。
/// </summary>
public class HashHelperTests
{
    /// <summary>
    /// 测试使用有效字符串调用 Sha256 应返回正确的哈希值。
    /// 预期：返回 64 位十六进制哈希值。
    /// </summary>
    [Test]
    public void Sha256_WithValidString_ShouldReturnHash()
    {
        var input = "Hello World";
        var result = HashHelper.Sha256(input);

        result.Should().NotBeEmpty();
        result.Should().HaveLength(64);
        result.Should().Be("a591a6d40bf420404a011733cfb7b190d62c65bf0bcda32b57b277d9ad9f146e");
    }

    /// <summary>
    /// 测试使用空字符串调用 Sha256 应返回空字符串。
    /// 预期：返回空字符串。
    /// </summary>
    [Test]
    public void Sha256_WithEmptyString_ShouldReturnEmpty()
    {
        var result = HashHelper.Sha256(string.Empty);

        result.Should().BeEmpty();
    }

    /// <summary>
    /// 测试使用 null 字符串调用 Sha256 应返回空字符串。
    /// 预期：返回空字符串。
    /// </summary>
    [Test]
    public void Sha256_WithNullString_ShouldReturnEmpty()
    {
        var result = HashHelper.Sha256((string)null!);

        result.Should().BeEmpty();
    }

    /// <summary>
    /// 测试使用字节数组调用 Sha256 应返回正确的哈希值。
    /// 预期：返回 64 位十六进制哈希值。
    /// </summary>
    [Test]
    public void Sha256_WithByteArray_ShouldReturnHash()
    {
        var input = new byte[] { 72, 101, 108, 108, 111 };
        var result = HashHelper.Sha256(input);

        result.Should().NotBeEmpty();
        result.Should().HaveLength(64);
    }

    /// <summary>
    /// 测试使用有效字符串调用 Md5 应返回正确的哈希值。
    /// 预期：返回 32 位十六进制哈希值。
    /// </summary>
    [Test]
    public void Md5_WithValidString_ShouldReturnHash()
    {
        var input = "Hello World";
        var result = HashHelper.Md5(input);

        result.Should().NotBeEmpty();
        result.Should().HaveLength(32);
    }

    /// <summary>
    /// 测试使用有效字符串调用 Sha1 应返回正确的哈希值。
    /// 预期：返回 40 位十六进制哈希值。
    /// </summary>
    [Test]
    public void Sha1_WithValidString_ShouldReturnHash()
    {
        var input = "Hello World";
        var result = HashHelper.Sha1(input);

        result.Should().NotBeEmpty();
        result.Should().HaveLength(40);
    }

    /// <summary>
    /// 测试生成盐值应返回 Base64 编码的字符串。
    /// 预期：返回非空 Base64 字符串。
    /// </summary>
    [Test]
    public void GenerateSalt_ShouldReturnBase64String()
    {
        var result = HashHelper.GenerateSalt();

        result.Should().NotBeEmpty();
        Convert.FromBase64String(result); // Should not throw
    }

    /// <summary>
    /// 测试使用自定义长度生成盐值应返回正确长度的结果。
    /// 预期：返回指定长度的字节数组。
    /// </summary>
    [Test]
    public void GenerateSalt_WithCustomLength_ShouldReturnCorrectLength()
    {
        var result = HashHelper.GenerateSalt(16);

        var bytes = Convert.FromBase64String(result);
        bytes.Length.Should().Be(16);
    }

    /// <summary>
    /// 测试使用密码哈希应返回 Base64 编码的哈希值。
    /// 预期：返回非空哈希值。
    /// </summary>
    [Test]
    public void HashPassword_ShouldReturnBase64String()
    {
        var password = "SecurePassword123";
        var salt = HashHelper.GenerateSalt();

        var result = HashHelper.HashPassword(password, salt);

        result.Should().NotBeEmpty();
    }

    /// <summary>
    /// 测试使用正确密码验证应返回 true。
    /// 预期：验证成功返回 true。
    /// </summary>
    [Test]
    public void VerifyPassword_WithCorrectPassword_ShouldReturnTrue()
    {
        var password = "SecurePassword123";
        var salt = HashHelper.GenerateSalt();
        var hash = HashHelper.HashPassword(password, salt);

        var result = HashHelper.VerifyPassword(password, salt, hash);

        result.Should().BeTrue();
    }

    /// <summary>
    /// 测试使用错误密码验证应返回 false。
    /// 预期：验证失败返回 false。
    /// </summary>
    [Test]
    public void VerifyPassword_WithWrongPassword_ShouldReturnFalse()
    {
        var password = "SecurePassword123";
        var wrongPassword = "WrongPassword";
        var salt = HashHelper.GenerateSalt();
        var hash = HashHelper.HashPassword(password, salt);

        var result = HashHelper.VerifyPassword(wrongPassword, salt, hash);

        result.Should().BeFalse();
    }

    /// <summary>
    /// 测试使用 null 密码调用 HashPassword 应抛出 ArgumentNullException。
    /// 预期：抛出 ArgumentNullException 异常。
    /// </summary>
    [Test]
    public void HashPassword_WithNullPassword_ShouldThrowArgumentNullException()
    {
        var salt = HashHelper.GenerateSalt();

        var action = () => HashHelper.HashPassword(null!, salt);

        action.Should().Throw<ArgumentNullException>();
    }

    /// <summary>
    /// 测试使用 null 盐值调用 HashPassword 应抛出 ArgumentNullException。
    /// 预期：抛出 ArgumentNullException 异常。
    /// </summary>
    [Test]
    public void HashPassword_WithNullSalt_ShouldThrowArgumentNullException()
    {
        var action = () => HashHelper.HashPassword("password", null!);

        action.Should().Throw<ArgumentNullException>();
    }
}

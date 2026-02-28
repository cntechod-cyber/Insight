using FluentAssertions;
using Insight.Shared.Cryptography;
using NUnit.Framework;

namespace Insight.Tests.Cryptography;

/// <summary>
/// UuidHelper UUID 辅助类测试，验证 UUID 生成和转换的正确性。
/// </summary>
public class UuidHelperTests
{
    /// <summary>
    /// 测试生成新的 UUID 应返回有效的 GUID 格式。
    /// 预期：返回非空且可解析为 GUID 的字符串。
    /// </summary>
    [Test]
    public void NewUuid_ShouldReturnValidGuid()
    {
        var result = UuidHelper.NewUuid();

        result.Should().NotBeEmpty();
        Guid.TryParse(result, out _).Should().BeTrue();
    }

    /// <summary>
    /// 测试生成不带连字符的 UUID 应返回 32 位字符串。
    /// 预期：返回不包含连字符且长度为 32 的字符串。
    /// </summary>
    [Test]
    public void NewUuidWithoutDash_ShouldReturnValidGuidWithoutDash()
    {
        var result = UuidHelper.NewUuidWithoutDash();

        result.Should().NotContain("-");
        result.Should().HaveLength(32);
    }

    /// <summary>
    /// 测试生成有序 UUID 应返回有效的 GUID 格式。
    /// 预期：返回非空且可解析为 GUID 的字符串。
    /// </summary>
    [Test]
    public void NewSequentialUuid_ShouldReturnValidGuid()
    {
        var result = UuidHelper.NewSequentialUuid();

        result.Should().NotBeEmpty();
        Guid.TryParse(result, out _).Should().BeTrue();
    }

    /// <summary>
    /// 测试验证 UUID 格式应返回正确的结果。
    /// 预期：有效 UUID 返回 true，无效 UUID 返回 false。
    /// </summary>
    [TestCase("00000000-0000-0000-0000-000000000000", true)]
    [TestCase("12345678-1234-1234-1234-123456789012", true)]
    [TestCase("invalid", false)]
    [TestCase("", false)]
    public void IsValid_ShouldReturnCorrectResult(string input, bool expected)
    {
        var result = UuidHelper.IsValid(input);
        result.Should().Be(expected);
    }

    /// <summary>
    /// 测试将 UUID 转换为字节数组应返回 16 字节数组。
    /// 预期：返回长度为 16 的字节数组。
    /// </summary>
    [Test]
    public void ToBytes_ShouldReturnByteArray()
    {
        var uuid = "12345678-1234-1234-1234-123456789012";
        var result = UuidHelper.ToBytes(uuid);

        result.Should().NotBeEmpty();
        result.Length.Should().Be(16);
    }

    /// <summary>
    /// 测试从字节数组创建 UUID 应返回有效的 UUID 字符串。
    /// 预期：返回非空且可解析为 GUID 的字符串。
    /// </summary>
    [Test]
    public void FromBytes_ShouldReturnUuidString()
    {
        var bytes = new byte[] 
        { 
            0x12, 0x34, 0x56, 0x78, 0x12, 0x34, 0x12, 0x34,
            0x12, 0x34, 0x12, 0x34, 0x12, 0x34, 0x56, 0x78 
        };
        
        var result = UuidHelper.FromBytes(bytes);

        result.Should().NotBeEmpty();
        Guid.TryParse(result, out _).Should().BeTrue();
    }
}

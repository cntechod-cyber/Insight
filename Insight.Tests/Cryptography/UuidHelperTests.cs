using FluentAssertions;
using Insight.Shared.Cryptography;
using NUnit.Framework;

namespace Insight.Tests.Cryptography;

public class UuidHelperTests
{
    [Test]
    public void NewUuid_ShouldReturnValidGuid()
    {
        var result = UuidHelper.NewUuid();

        result.Should().NotBeEmpty();
        Guid.TryParse(result, out _).Should().BeTrue();
    }

    [Test]
    public void NewUuidWithoutDash_ShouldReturnValidGuidWithoutDash()
    {
        var result = UuidHelper.NewUuidWithoutDash();

        result.Should().NotContain("-");
        result.Should().HaveLength(32);
    }

    [Test]
    public void NewSequentialUuid_ShouldReturnValidGuid()
    {
        var result = UuidHelper.NewSequentialUuid();

        result.Should().NotBeEmpty();
        Guid.TryParse(result, out _).Should().BeTrue();
    }

    [TestCase("00000000-0000-0000-0000-000000000000", true)]
    [TestCase("12345678-1234-1234-1234-123456789012", true)]
    [TestCase("invalid", false)]
    [TestCase("", false)]
    public void IsValid_ShouldReturnCorrectResult(string input, bool expected)
    {
        var result = UuidHelper.IsValid(input);
        result.Should().Be(expected);
    }

    [Test]
    public void ToBytes_ShouldReturnByteArray()
    {
        var uuid = "12345678-1234-1234-1234-123456789012";
        var result = UuidHelper.ToBytes(uuid);

        result.Should().NotBeEmpty();
        result.Length.Should().Be(16);
    }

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

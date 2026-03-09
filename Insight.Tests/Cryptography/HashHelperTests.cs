using FluentAssertions;
using Insight.Shared.Cryptography;
using NUnit.Framework;

namespace Insight.Tests.Cryptography;

[TestFixture]
public class HashHelperTests
{
    [Test]
    public void Should_ReturnEmpty_When_Sha256InputEmpty()
    {
        HashHelper.Sha256(string.Empty).Should().BeEmpty();
        HashHelper.Sha256(Array.Empty<byte>()).Should().BeEmpty();
    }

    [Test]
    public void Should_ReturnHash_For_Sha256AndMd5AndSha1()
    {
        HashHelper.Sha256("abc").Should().NotBeNullOrWhiteSpace();
        HashHelper.Md5("abc").Should().NotBeNullOrWhiteSpace();
        HashHelper.Sha1("abc").Should().NotBeNullOrWhiteSpace();
    }

    [Test]
    public void Should_GenerateSalt_And_HashPassword()
    {
        var salt = HashHelper.GenerateSalt(16);
        var hash = HashHelper.HashPassword("password", salt, 100, 16);

        salt.Should().NotBeNullOrWhiteSpace();
        hash.Should().NotBeNullOrWhiteSpace();
    }

    [Test]
    public void Should_VerifyPassword()
    {
        var salt = HashHelper.GenerateSalt(16);
        var hash = HashHelper.HashPassword("password", salt);

        HashHelper.VerifyPassword("password", salt, hash).Should().BeTrue();
        HashHelper.VerifyPassword("wrong", salt, hash).Should().BeFalse();
    }

    [Test]
    public void Should_Throw_When_HashPasswordInputInvalid()
    {
        Action action1 = () => HashHelper.HashPassword("", "salt", 100, 16);
        Action action2 = () => HashHelper.HashPassword("password", "", 100, 16);

        action1.Should().Throw<ArgumentNullException>();
        action2.Should().Throw<ArgumentNullException>();
    }
}

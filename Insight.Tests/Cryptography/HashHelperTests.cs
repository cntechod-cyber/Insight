using FluentAssertions;
using Insight.Shared.Cryptography;
using NUnit.Framework;

namespace Insight.Tests.Cryptography;

public class HashHelperTests
{
    [Test]
    public void Sha256_WithValidString_ShouldReturnHash()
    {
        var input = "Hello World";
        var result = HashHelper.Sha256(input);

        result.Should().NotBeEmpty();
        result.Should().HaveLength(64);
        result.Should().Be("a591a6d40bf420404a011733cfb7b190d62c65bf0bcda32b57b277d9ad9f146e");
    }

    [Test]
    public void Sha256_WithEmptyString_ShouldReturnEmpty()
    {
        var result = HashHelper.Sha256(string.Empty);

        result.Should().BeEmpty();
    }

    [Test]
    public void Sha256_WithNullString_ShouldReturnEmpty()
    {
        var result = HashHelper.Sha256((string)null!);

        result.Should().BeEmpty();
    }

    [Test]
    public void Sha256_WithByteArray_ShouldReturnHash()
    {
        var input = new byte[] { 72, 101, 108, 108, 111 };
        var result = HashHelper.Sha256(input);

        result.Should().NotBeEmpty();
        result.Should().HaveLength(64);
    }

    [Test]
    public void Md5_WithValidString_ShouldReturnHash()
    {
        var input = "Hello World";
        var result = HashHelper.Md5(input);

        result.Should().NotBeEmpty();
        result.Should().HaveLength(32);
    }

    [Test]
    public void Sha1_WithValidString_ShouldReturnHash()
    {
        var input = "Hello World";
        var result = HashHelper.Sha1(input);

        result.Should().NotBeEmpty();
        result.Should().HaveLength(40);
    }

    [Test]
    public void GenerateSalt_ShouldReturnBase64String()
    {
        var result = HashHelper.GenerateSalt();

        result.Should().NotBeEmpty();
        Convert.FromBase64String(result); // Should not throw
    }

    [Test]
    public void GenerateSalt_WithCustomLength_ShouldReturnCorrectLength()
    {
        var result = HashHelper.GenerateSalt(16);

        var bytes = Convert.FromBase64String(result);
        bytes.Length.Should().Be(16);
    }

    [Test]
    public void HashPassword_ShouldReturnBase64String()
    {
        var password = "SecurePassword123";
        var salt = HashHelper.GenerateSalt();

        var result = HashHelper.HashPassword(password, salt);

        result.Should().NotBeEmpty();
    }

    [Test]
    public void VerifyPassword_WithCorrectPassword_ShouldReturnTrue()
    {
        var password = "SecurePassword123";
        var salt = HashHelper.GenerateSalt();
        var hash = HashHelper.HashPassword(password, salt);

        var result = HashHelper.VerifyPassword(password, salt, hash);

        result.Should().BeTrue();
    }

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

    [Test]
    public void HashPassword_WithNullPassword_ShouldThrowArgumentNullException()
    {
        var salt = HashHelper.GenerateSalt();

        var action = () => HashHelper.HashPassword(null!, salt);

        action.Should().Throw<ArgumentNullException>();
    }

    [Test]
    public void HashPassword_WithNullSalt_ShouldThrowArgumentNullException()
    {
        var action = () => HashHelper.HashPassword("password", null!);

        action.Should().Throw<ArgumentNullException>();
    }
}

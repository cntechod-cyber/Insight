using FluentAssertions;
using Insight.Application.Core.Services;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Insight.Tests.Services;

[TestFixture]
public class SensitiveDataMaskerTests
{
    [Test]
    public void MaskText_Should_ReturnOriginal_When_InputIsNullOrWhitespace()
    {
        SensitiveDataMasker.MaskText(null).Should().BeNull();
        SensitiveDataMasker.MaskText("").Should().Be("");
        SensitiveDataMasker.MaskText("   ").Should().Be("   ");
    }

    [Test]
    public void MaskText_Should_MaskJsonProperties_When_KeysAreSensitive()
    {
        var json = new
        {
            ApiKey = "secret-123",
            AdminKey = "admin-secret",
            Normal = "visible"
        };
        string input = JsonSerializer.Serialize(json);

        string? result = SensitiveDataMasker.MaskText(input);

        result.Should().NotBeNull();
        JsonNode? node = JsonNode.Parse(result!);
        node!["ApiKey"]!.GetValue<string>().Should().Be("******");
        node!["AdminKey"]!.GetValue<string>().Should().Be("******");
        node!["Normal"]!.GetValue<string>().Should().Be("visible");
    }

    [Test]
    public void MaskText_Should_MaskNestedJsonProperties()
    {
        var json = new
        {
            Nested = new
            {
                Password = "my-password",
                Other = "value"
            }
        };
        string input = JsonSerializer.Serialize(json);

        string? result = SensitiveDataMasker.MaskText(input);

        result.Should().NotBeNull();
        JsonNode? node = JsonNode.Parse(result!);
        node!["Nested"]!["Password"]!.GetValue<string>().Should().Be("******");
        node!["Nested"]!["Other"]!.GetValue<string>().Should().Be("value");
    }

    [Test]
    public void MaskText_Should_MaskJsonArrayElements()
    {
        var json = new[]
        {
            new { Token = "token-1" },
            new { Token = "token-2" }
        };
        string input = JsonSerializer.Serialize(json);

        string? result = SensitiveDataMasker.MaskText(input);

        result.Should().NotBeNull();
        JsonNode? node = JsonNode.Parse(result!);
        JsonArray array = node!.AsArray();
        array[0]!["Token"]!.GetValue<string>().Should().Be("******");
        array[1]!["Token"]!.GetValue<string>().Should().Be("******");
    }

    [Test]
    public void MaskText_Should_MaskRegexPatterns_When_InputIsNotJson()
    {
        const string input = "ApiKey: secret-key, Password=my-pass";

        string? result = SensitiveDataMasker.MaskText(input);

        result.Should().Contain("ApiKey: ******");
        result.Should().Contain("Password=******");
        result.Should().NotContain("secret-key");
        result.Should().NotContain("my-pass");
    }

    [Test]
    public void MaskText_Should_NotMask_When_NoSensitivePatternFound()
    {
        const string input = "Hello World";

        string? result = SensitiveDataMasker.MaskText(input);

        result.Should().Be(input);
    }

    [Test]
    public void MaskText_Should_NotLogWarning_When_InputIsPlainText()
    {
        var logger = new Mock<ILogger>();

        string? result = SensitiveDataMasker.MaskText("Hello World", logger.Object);

        result.Should().Be("Hello World");
        logger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Never);
    }

    [Test]
    public void MaskObject_Should_ReturnNull_When_InputIsNull()
    {
        SensitiveDataMasker.MaskObject(null).Should().BeNull();
    }

    [Test]
    public void MaskObject_Should_MaskSensitiveProperties()
    {
        var input = new
        {
            Secret = "hidden",
            Public = "visible"
        };

        object? result = SensitiveDataMasker.MaskObject(input);

        result.Should().NotBeNull();
        JsonNode? node = result as JsonNode;
        node.Should().NotBeNull();
        node!["Secret"]!.GetValue<string>().Should().Be("******");
        node!["Public"]!.GetValue<string>().Should().Be("visible");
    }

    [Test]
    public void MaskObject_Should_HandleComplexObjects()
    {
        var input = new
        {
            User = new
            {
                Id = 1,
                Password = "pwd"
            },
            Tags = new[] { "tag1" }
        };

        object? result = SensitiveDataMasker.MaskObject(input);

        JsonNode? node = result as JsonNode;
        node!["User"]!["Password"]!.GetValue<string>().Should().Be("******");
        node!["User"]!["Id"]!.GetValue<int>().Should().Be(1);
    }

    [Test]
    public void MaskTextList_Should_ReturnNull_When_InputIsNull()
    {
        SensitiveDataMasker.MaskTextList(null).Should().BeNull();
    }

    [Test]
    public void MaskTextList_Should_MaskEachItem()
    {
        string[] input =
        {
            "ApiKey: 123",
            "Nothing here",
            "Token=abc"
        };

        IReadOnlyList<string>? result = SensitiveDataMasker.MaskTextList(input);

        result.Should().HaveCount(3);
        result![0].Should().Be("ApiKey: ******");
        result[1].Should().Be("Nothing here");
        result[2].Should().Be("Token=******");
    }

    [Test]
    public void MaskObject_Should_ReturnOriginalValue_When_SerializationFails()
    {
        var parent = new CircularParent();
        var child = new CircularChild { Parent = parent };
        parent.Child = child;

        object? result = SensitiveDataMasker.MaskObject(parent);

        result.Should().BeSameAs(parent);
    }

    [Test]
    public void MaskObject_Should_LogWarning_When_SerializationFails()
    {
        var parent = new CircularParent();
        var child = new CircularChild { Parent = parent };
        parent.Child = child;
        var logger = new Mock<ILogger>();

        object? result = SensitiveDataMasker.MaskObject(parent, logger.Object);

        result.Should().BeSameAs(parent);
        logger.Verify(
            x => x.Log(
                LogLevel.Warning,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((state, _) => state.ToString()!.Contains("failed to serialize value to JSON node")),
                It.IsAny<JsonException>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }
}

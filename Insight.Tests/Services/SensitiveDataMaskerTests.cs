using System.Text.Json;
using System.Text.Json.Nodes;
using FluentAssertions;
using Insight.Application.Services;
using NUnit.Framework;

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
        var input = JsonSerializer.Serialize(json);
        
        var result = SensitiveDataMasker.MaskText(input);
        
        result.Should().NotBeNull();
        var node = JsonNode.Parse(result!);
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
        var input = JsonSerializer.Serialize(json);

        var result = SensitiveDataMasker.MaskText(input);

        result.Should().NotBeNull();
        var node = JsonNode.Parse(result!);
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
        var input = JsonSerializer.Serialize(json);

        var result = SensitiveDataMasker.MaskText(input);

        result.Should().NotBeNull();
        var node = JsonNode.Parse(result!);
        var array = node!.AsArray();
        array[0]!["Token"]!.GetValue<string>().Should().Be("******");
        array[1]!["Token"]!.GetValue<string>().Should().Be("******");
    }

    [Test]
    public void MaskText_Should_MaskRegexPatterns_When_InputIsNotJson()
    {
        var input = "ApiKey: secret-key, Password=my-pass";
        
        var result = SensitiveDataMasker.MaskText(input);

        result.Should().Contain("ApiKey: ******");
        result.Should().Contain("Password=******");
        result.Should().NotContain("secret-key");
        result.Should().NotContain("my-pass");
    }

    [Test]
    public void MaskText_Should_NotMask_When_NoSensitivePatternFound()
    {
        var input = "Hello World";
        var result = SensitiveDataMasker.MaskText(input);
        result.Should().Be(input);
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

        var result = SensitiveDataMasker.MaskObject(input);

        result.Should().NotBeNull();
        var node = result as JsonNode;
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

        var result = SensitiveDataMasker.MaskObject(input);

        var node = result as JsonNode;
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
        var input = new[]
        {
            "ApiKey: 123",
            "Nothing here",
            "Token=abc"
        };

        var result = SensitiveDataMasker.MaskTextList(input);

        result.Should().HaveCount(3);
        result![0].Should().Be("ApiKey: ******");
        result![1].Should().Be("Nothing here");
        result![2].Should().Be("Token=******");
    }

    [Test]
    public void MaskObject_Should_ReturnOriginalValue_When_SerializationFails()
    {
        // It's hard to make JsonSerializer.SerializeToNode fail for standard objects unless they have circular references
        // or throw in getters.
        // But the code catches exception and returns value.
        // We can try a circular reference if System.Text.Json detects it (it usually throws JsonException).
        
        // Circular reference support depends on options. Default is to detect and throw.
        var parent = new CircularParent();
        var child = new CircularChild { Parent = parent };
        parent.Child = child;

        // By default JsonSerializer detects cycle and throws.
        // SensitiveDataMasker uses default options? 
        // code: node = JsonSerializer.SerializeToNode(value);
        // This should throw for circular reference.
        
        var result = SensitiveDataMasker.MaskObject(parent);
        
        // Should return original object because of catch block
        result.Should().BeSameAs(parent);
    }

    private class CircularParent
    {
        public CircularChild? Child { get; set; }
    }

    private class CircularChild
    {
        public CircularParent? Parent { get; set; }
    }
}

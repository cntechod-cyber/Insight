using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Insight.Application.Services;

public static class SensitiveDataMasker
{
    private const string MaskToken = "******";
    private static readonly HashSet<string> SensitiveNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "ApiKey",
        "AdminKey",
        "RecoveryToken",
        "LicenseKey",
        "HardwareFingerprint",
        "KeyHash",
        "Salt",
        "Token",
        "Signature",
        "Authorization",
        "X-Auth-Key",
        "UserId"
    };
    private static readonly string[] SensitiveFragments =
    {
        "key",
        "token",
        "secret",
        "password",
        "fingerprint",
        "hash",
        "signature"
    };
    private static readonly Regex SensitivePattern = new(
        @"(?i)(?<key>\b(?:key|token|password|secret|fingerprint|hash|signature|adminkey|apikey|licensekey|recoverytoken|hardwarefingerprint|userid)\b\s*[:=]\s*)(?<value>[^\s,;]+)",
        RegexOptions.Compiled);

    public static object? MaskObject(object? value)
    {
        if (value == null)
        {
            return null;
        }

        JsonNode? node;
        try
        {
            node = JsonSerializer.SerializeToNode(value);
        }
        catch
        {
            return value;
        }

        if (node == null)
        {
            return null;
        }

        MaskNode(node);
        return node;
    }

    public static string? MaskText(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return text;
        }

        string? maskedJson = TryMaskJson(text);
        if (maskedJson != null)
        {
            return maskedJson;
        }

        return SensitivePattern.Replace(text, match => $"{match.Groups["key"].Value}{MaskToken}");
    }

    public static IReadOnlyList<string>? MaskTextList(IReadOnlyList<string>? values)
    {
        if (values == null)
        {
            return null;
        }

        return values.Select(value => MaskText(value) ?? string.Empty).ToArray();
    }

    private static string? TryMaskJson(string text)
    {
        try
        {
            JsonNode? node = JsonNode.Parse(text);
            if (node == null)
            {
                return null;
            }

            MaskNode(node);
            return node.ToJsonString();
        }
        catch
        {
            return null;
        }
    }

    private static void MaskNode(JsonNode node)
    {
        if (node is JsonObject obj)
        {
            foreach (var property in obj.ToList())
            {
                if (property.Value == null)
                {
                    continue;
                }

                if (IsSensitiveName(property.Key))
                {
                    obj[property.Key] = JsonValue.Create(MaskToken);
                    continue;
                }

                MaskNode(property.Value);
            }

            return;
        }

        if (node is JsonArray array)
        {
            foreach (var item in array)
            {
                if (item != null)
                {
                    MaskNode(item);
                }
            }
        }
    }

    private static bool IsSensitiveName(string name)
    {
        if (SensitiveNames.Contains(name))
        {
            return true;
        }

        return SensitiveFragments.Any(fragment => name.Contains(fragment, StringComparison.OrdinalIgnoreCase));
    }
}

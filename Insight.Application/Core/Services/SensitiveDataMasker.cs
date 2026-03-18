using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace Insight.Application.Core.Services;

/// <summary>
/// 敏感数据脱敏工具，提供对象与文本的敏感信息掩码能力。
/// </summary>
public static class SensitiveDataMasker
{
    /// <summary>
    /// 固定脱敏标记。
    /// </summary>
    private const string MaskToken = "******";

    /// <summary>
    /// 精确敏感字段名称集合。
    /// </summary>
    private static readonly HashSet<string> SensitiveNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "ApiKey",
        "AdminKey",
        "RecoveryToken",
        "HardwareFingerprint",
        "KeyHash",
        "Salt",
        "Token",
        "Signature",
        "Authorization",
        "X-Auth-Key",
        "UserId"
    };

    /// <summary>
    /// 模糊敏感字段片段集合。
    /// </summary>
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

    /// <summary>
    /// 文本敏感键值匹配表达式。
    /// </summary>
    private static readonly Regex SensitivePattern = new(
        @"(?i)(?<key>\b(?:key|token|password|secret|fingerprint|hash|signature|adminkey|apikey|recoverytoken|hardwarefingerprint|userid)\b\s*[:=]\s*)(?<value>[^\s,;]+)",
        RegexOptions.Compiled);

    /// <summary>
    /// 对对象执行敏感字段脱敏并返回 JSON 节点结果。
    /// </summary>
    /// <param name="value">待脱敏对象。</param>
    /// <param name="logger">日志记录器，用于记录脱敏过程中的序列化异常。</param>
    /// <returns>脱敏后的对象表示。</returns>
    public static object? MaskObject(object? value, ILogger? logger = null)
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
        catch (JsonException ex)
        {
            logger?.LogWarning(ex, "SensitiveDataMasker failed to serialize value to JSON node.");
            return value;
        }
        catch (NotSupportedException ex)
        {
            logger?.LogWarning(ex, "SensitiveDataMasker encountered an unsupported value while serializing.");
            return value;
        }

        if (node == null)
        {
            return null;
        }

        MaskNode(node);
        return node;
    }

    /// <summary>
    /// 对文本执行敏感信息脱敏。
    /// </summary>
    /// <param name="text">待脱敏文本。</param>
    /// <param name="logger">日志记录器，用于记录 JSON 脱敏过程中的异常。</param>
    /// <returns>脱敏后的文本。</returns>
    public static string? MaskText(string? text, ILogger? logger = null)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return text;
        }

        string? maskedJson = TryMaskJson(text, logger);
        if (maskedJson != null)
        {
            return maskedJson;
        }

        return SensitivePattern.Replace(text, match => $"{match.Groups["key"].Value}{MaskToken}");
    }

    /// <summary>
    /// 对文本集合执行敏感信息脱敏。
    /// </summary>
    /// <param name="values">待脱敏文本集合。</param>
    /// <param name="logger">日志记录器，用于记录集合项脱敏过程中的异常。</param>
    /// <returns>脱敏后的文本集合。</returns>
    public static IReadOnlyList<string>? MaskTextList(IReadOnlyList<string>? values, ILogger? logger = null)
    {
        if (values == null)
        {
            return null;
        }

        return values.Select(value => MaskText(value, logger) ?? string.Empty).ToArray();
    }

    private static string? TryMaskJson(string text, ILogger? logger)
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
        catch (JsonException)
        {
            return null;
        }
        catch (NotSupportedException ex)
        {
            logger?.LogWarning(ex, "SensitiveDataMasker failed to mask JSON text.");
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

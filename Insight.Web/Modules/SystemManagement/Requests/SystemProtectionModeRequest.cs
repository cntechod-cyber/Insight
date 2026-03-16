using Insight.Application.Modules.FeatureFlags.Models;
using Insight.Models.Enums;

namespace Insight.Web.Modules.SystemManagement.Requests;

/// <summary>
/// 系统保护模式变更请求模型。
/// </summary>
public sealed class SystemProtectionModeRequest
{
    /// <summary>
    /// 模式变更原因。
    /// </summary>
    public string Reason { get; init; } = string.Empty;

    /// <summary>
    /// 触发变更的操作人。
    /// </summary>
    public string? ChangedBy { get; init; }

    /// <summary>
    /// 目标系统保护模式。
    /// </summary>
    public SystemProtectionMode Mode { get; init; } = SystemProtectionMode.Normal;
}




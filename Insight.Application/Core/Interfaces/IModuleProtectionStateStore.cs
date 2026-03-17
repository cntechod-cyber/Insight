using Insight.Application.Core.Enums;
using Insight.Application.Core.Models;

namespace Insight.Application.Core.Interfaces;

/// <summary>
/// 模块保护状态存储接口。
/// </summary>
public interface IModuleProtectionStateStore
{
    /// <summary>
    /// 获取模块当前保护状态。
    /// </summary>
    /// <param name="moduleName">模块名称。</param>
    /// <returns>模块保护状态快照。</returns>
    ModuleProtectionStateSnapshot GetCurrent(string moduleName);

    /// <summary>
    /// 获取全部模块保护状态。
    /// </summary>
    /// <returns>模块保护状态快照集合。</returns>
    IReadOnlyCollection<ModuleProtectionStateSnapshot> GetAll();

    /// <summary>
    /// 设置模块保护模式。
    /// </summary>
    /// <param name="moduleName">模块名称。</param>
    /// <param name="mode">目标保护模式。</param>
    /// <param name="reason">变更原因。</param>
    /// <param name="updatedAtUtc">变更时间。</param>
    /// <param name="changedBy">变更执行人。</param>
    void SetMode(string moduleName, ModuleProtectionMode mode, string reason, DateTime updatedAtUtc, string? changedBy = null);
}

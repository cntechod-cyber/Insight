using Insight.Application.Core.Models;

namespace Insight.Application.Modules.SystemManagement.Models;

/// <summary>
/// 运行时保护总览快照。
/// </summary>
/// <param name="SystemProtection">当前系统保护状态。</param>
/// <param name="ModuleProtections">当前模块保护状态集合。</param>
/// <param name="Components">运行时组件健康快照集合。</param>
/// <param name="Events">最近运行时保护事件集合。</param>
/// <param name="GeneratedAtUtc">生成时间（UTC）。</param>
public sealed record RuntimeProtectionOverview(
    SystemProtectionStateSnapshot SystemProtection,
    IReadOnlyCollection<ModuleProtectionStateSnapshot> ModuleProtections,
    IReadOnlyCollection<RuntimeComponentHealthSnapshot> Components,
    IReadOnlyCollection<RuntimeProtectionEventEntry> Events,
    DateTime GeneratedAtUtc);

using Insight.Application.Core.Models;

namespace Insight.Application.Core.Interfaces;

/// <summary>
/// 组件恢复注册表接口。
/// </summary>
public interface IComponentRecoveryRegistry
{
    /// <summary>
    /// 注册组件恢复信息。
    /// </summary>
    /// <param name="registration">组件恢复注册信息。</param>
    void Register(ComponentRecoveryRegistration registration);

    /// <summary>
    /// 获取组件恢复注册信息。
    /// </summary>
    /// <param name="componentName">组件名称。</param>
    /// <returns>组件恢复注册信息。</returns>
    ComponentRecoveryRegistration? Get(string componentName);
}

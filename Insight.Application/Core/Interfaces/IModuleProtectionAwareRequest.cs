namespace Insight.Application.Core.Interfaces;

/// <summary>
/// 模块保护感知请求接口。
/// </summary>
public interface IModuleProtectionAwareRequest
{
    /// <summary>
    /// 当前请求所属模块名称。
    /// </summary>
    string ModuleName { get; }
}

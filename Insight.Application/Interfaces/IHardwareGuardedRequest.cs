namespace Insight.Application.Interfaces;

/// <summary>
/// 需要硬件指纹校验的请求接口。
/// </summary>
public interface IHardwareGuardedRequest
{
    /// <summary>
    /// 当前请求提交的硬件指纹。
    /// </summary>
    string HardwareFingerprint { get; }

    /// <summary>
    /// 是否启用硬件指纹校验。
    /// </summary>
    bool RequireHardwareValidation { get; }
}

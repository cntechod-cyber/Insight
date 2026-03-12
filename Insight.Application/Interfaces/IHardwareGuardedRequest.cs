namespace Insight.Application.Interfaces;

/// <summary>
/// 需要硬件指纹校验的请求接口。
/// 服务器硬件指纹由服务端通过 IServerHardwareDetector 检测获取，不依赖客户端请求。
/// </summary>
public interface IHardwareGuardedRequest
{
    /// <summary>
    /// 是否启用硬件指纹校验。
    /// 当启用时，服务器将验证当前硬件指纹与许可证绑定的硬件指纹是否一致，防止许可证被转移到其他服务器。
    /// </summary>
    bool RequireHardwareValidation { get; }
}

namespace Insight.Application.Interfaces;

/// <summary>
/// 需要服务器硬件保护的请求接口。
/// 服务器硬件指纹由服务端通过 IServerHardwareDetector 检测获取，不依赖客户端请求。
/// </summary>
public interface IHardwareGuardedRequest
{
    /// <summary>
    /// 是否启用硬件保护检查。
    /// 当启用时，服务器将验证当前硬件状态是否安全，防止在被破坏或入侵的环境中执行请求。
    /// </summary>
    bool RequireHardwareValidation { get; }
}

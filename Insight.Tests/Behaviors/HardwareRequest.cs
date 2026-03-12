using Insight.Application.Interfaces;

namespace Insight.Tests.Behaviors;

/// <summary>
/// 硬件校验测试请求，包含硬件验证开关。
/// 注：硬件指纹由服务端通过 IServerHardwareDetector 检测获取，不再从请求中接收。
/// </summary>
public sealed record HardwareRequest(bool RequireHardwareValidation) : IHardwareGuardedRequest;

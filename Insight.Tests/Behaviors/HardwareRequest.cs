using Insight.Application.Interfaces;

namespace Insight.Tests.Behaviors;

/// <summary>
/// 硬件校验测试请求，包含硬件指纹与校验开关。
/// </summary>
public sealed record HardwareRequest(string HardwareFingerprint, bool RequireHardwareValidation) : IHardwareGuardedRequest;

using Insight.Application.Interfaces;

namespace Insight.Tests.Behaviors;

public sealed record HardwareRequest(string HardwareFingerprint, bool RequireHardwareValidation) : IHardwareGuardedRequest;

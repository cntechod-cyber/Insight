namespace Insight.Tests.Behaviors;

public class SensitiveTestRequest
{
    public string AdminKey { get; set; } = string.Empty;
    public string LicenseKey { get; set; } = string.Empty;
    public string HardwareFingerprint { get; set; } = string.Empty;
    public SensitiveNestedPayload Payload { get; set; } = new();
}

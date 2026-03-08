using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Insight.Tests.Web;

internal sealed class TestHealthCheckService : HealthCheckService
{
    private readonly HealthCheckResult _result;

    public TestHealthCheckService(HealthCheckResult result)
    {
        _result = result;
    }

    public override Task<HealthReport> CheckHealthAsync(Func<HealthCheckRegistration, bool>? predicate, CancellationToken cancellationToken = default)
    {
        Dictionary<string, HealthReportEntry> entries = new()
        {
            ["test"] = new HealthReportEntry(_result.Status, _result.Description ?? string.Empty, TimeSpan.Zero, _result.Exception, _result.Data)
        };
        HealthReport report = new(entries, TimeSpan.Zero);
        return Task.FromResult(report);
    }
}

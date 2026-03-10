namespace Insight.Application.Modules.Auth.Options;

public sealed class SsoOptions
{
    public bool Enabled { get; set; }

    public string SharedSecret { get; set; } = string.Empty;

    public int TokenLifetimeMinutes { get; set; } = 10;
}

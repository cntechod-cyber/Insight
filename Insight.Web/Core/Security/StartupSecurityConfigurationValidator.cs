using Insight.Web.Core.Observability;
using Microsoft.Extensions.Options;

namespace Insight.Web.Core.Security;

/// <summary>
/// 启动安全配置校验器。
/// </summary>
public sealed class StartupSecurityConfigurationValidator
{
    /// <summary>
    /// 主机环境信息，用于区分开发与非开发环境。
    /// </summary>
    private readonly IHostEnvironment _hostEnvironment;
    /// <summary>
    /// 认证配置选项，用于读取 API Key。
    /// </summary>
    private readonly HeaderAuthenticationOptions _authenticationOptions;
    /// <summary>
    /// 启动安全配置选项，用于定义安全策略。
    /// </summary>
    private readonly StartupSecurityOptions _startupSecurityOptions;
    /// <summary>
    /// 日志记录器。
    /// </summary>
    private readonly ILogger<StartupSecurityConfigurationValidator> _logger;

    /// <summary>
    /// 初始化启动安全配置校验器。
    /// </summary>
    /// <param name="hostEnvironment">主机环境信息。</param>
    /// <param name="authenticationOptions">认证配置选项。</param>
    /// <param name="startupSecurityOptions">启动安全配置选项。</param>
    /// <param name="logger">日志记录器。</param>
    public StartupSecurityConfigurationValidator(IHostEnvironment hostEnvironment, IOptions<HeaderAuthenticationOptions> authenticationOptions, StartupSecurityOptions startupSecurityOptions, ILogger<StartupSecurityConfigurationValidator> logger)
    {
        _hostEnvironment = hostEnvironment ?? throw new ArgumentNullException(nameof(hostEnvironment));
        _authenticationOptions = authenticationOptions?.Value ?? throw new ArgumentNullException(nameof(authenticationOptions));
        _startupSecurityOptions = startupSecurityOptions ?? throw new ArgumentNullException(nameof(startupSecurityOptions));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// 校验启动阶段的认证安全配置。
    /// </summary>
    /// <exception cref="InvalidOperationException">当非开发环境下配置不满足安全要求时抛出。</exception>
    public void Validate()
    {
        bool isDevelopment = _hostEnvironment.IsDevelopment();
        bool enforceStrict = _startupSecurityOptions.EnforceStrictApiKeyInNonDevelopment && !isDevelopment;
        string[] failures = ValidateApiKey().ToArray();
        if (failures.Length == 0)
        {
            return;
        }

        string message = $"startup security validation failed: {string.Join("; ", failures)}";
        if (enforceStrict)
        {
            throw new InvalidOperationException(message);
        }

        _logger.LogWarning("{Message}", message);
    }

    private IEnumerable<string> ValidateApiKey()
    {
        if (string.IsNullOrWhiteSpace(_authenticationOptions.ApiKey))
        {
            yield return "authentication api key is missing";
            yield break;
        }

        string apiKey = _authenticationOptions.ApiKey.Trim();
        if (apiKey.Length < _startupSecurityOptions.MinimumApiKeyLength)
        {
            yield return $"authentication api key length must be at least {_startupSecurityOptions.MinimumApiKeyLength}";
        }

        if (_startupSecurityOptions.DisallowedApiKeys.Any(x => string.Equals(x, apiKey, StringComparison.OrdinalIgnoreCase)))
        {
            yield return "authentication api key uses a disallowed value";
        }
    }
}




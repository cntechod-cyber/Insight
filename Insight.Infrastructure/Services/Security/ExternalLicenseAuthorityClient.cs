using System.Net.Http.Json;
using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Infrastructure.Options;
using Microsoft.Extensions.Options;

namespace Insight.Infrastructure.Services.Security;

/// <summary>
/// 外部许可证授权中心客户端。
/// </summary>
public sealed class ExternalLicenseAuthorityClient : IExternalLicenseAuthorityClient
{
    private readonly HttpClient _httpClient;
    private readonly ExternalLicenseAuthorityOptions _options;

    /// <summary>
    /// 初始化外部许可证授权中心客户端。
    /// </summary>
    /// <param name="httpClient">HTTP 客户端。</param>
    /// <param name="options">外部授权中心配置。</param>
    public ExternalLicenseAuthorityClient(HttpClient httpClient, IOptions<ExternalLicenseAuthorityOptions> options)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
    }

    /// <inheritdoc />
    public async Task<ExternalLicenseHeartbeatResponse> ValidateHeartbeatAsync(ExternalLicenseHeartbeatRequest request, CancellationToken cancellationToken = default)
    {
        if (!_options.Enabled)
        {
            return new ExternalLicenseHeartbeatResponse
            {
                Authorized = true,
                Status = "Disabled",
                Message = "外部许可证授权心跳未启用。",
                CheckedAtUtc = DateTime.UtcNow
            };
        }

        if (string.IsNullOrWhiteSpace(_options.BaseUrl))
        {
            return new ExternalLicenseHeartbeatResponse
            {
                Authorized = false,
                Status = "ConfigurationInvalid",
                Message = "未配置外部许可证授权中心地址。",
                CheckedAtUtc = DateTime.UtcNow
            };
        }

        using HttpRequestMessage message = new(HttpMethod.Post, "api/v1/issuer/heartbeats/validate")
        {
            Content = JsonContent.Create(request)
        };
        if (!string.IsNullOrWhiteSpace(_options.HeartbeatApiKey))
        {
            message.Headers.TryAddWithoutValidation("X-Heartbeat-Key", _options.HeartbeatApiKey);
        }

        try
        {
            using HttpResponseMessage response = await _httpClient.SendAsync(message, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                string error = await response.Content.ReadAsStringAsync(cancellationToken);
                return new ExternalLicenseHeartbeatResponse
                {
                    Authorized = false,
                    Status = "RemoteRejected",
                    Message = string.IsNullOrWhiteSpace(error) ? "外部许可证授权心跳失败。" : error,
                    CheckedAtUtc = DateTime.UtcNow
                };
            }

            ExternalLicenseHeartbeatResponse? payload = await response.Content.ReadFromJsonAsync<ExternalLicenseHeartbeatResponse>(cancellationToken: cancellationToken);
            return payload ?? new ExternalLicenseHeartbeatResponse
            {
                Authorized = false,
                Status = "InvalidResponse",
                Message = "外部许可证授权中心返回了无效响应。",
                CheckedAtUtc = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            return new ExternalLicenseHeartbeatResponse
            {
                Authorized = false,
                Status = "RequestFailed",
                Message = ex.Message,
                CheckedAtUtc = DateTime.UtcNow
            };
        }
    }
}
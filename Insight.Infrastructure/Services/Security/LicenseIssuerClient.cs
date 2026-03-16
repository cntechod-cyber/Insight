using System.Net.Http.Json;
using Insight.Application.Interfaces;
using Insight.Application.Models;
using Insight.Infrastructure.Options;
using Microsoft.Extensions.Options;

namespace Insight.Infrastructure.Services.Security;

/// <summary>
/// 开发商许可证签发服务客户端。
/// </summary>
public sealed class LicenseIssuerClient : ILicenseIssuerClient
{
    private readonly HttpClient _httpClient;
    private readonly ExternalLicenseAuthorityOptions _options;

    /// <summary>
    /// 初始化签发服务客户端。
    /// </summary>
    /// <param name="httpClient">HTTP 客户端。</param>
    /// <param name="options">外部授权中心配置。</param>
    public LicenseIssuerClient(HttpClient httpClient, IOptions<ExternalLicenseAuthorityOptions> options)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
    }

    /// <inheritdoc />
    public async Task<LicenseIssuerIssueResult> IssueAsync(LicenseIssuerIssueRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(_options.BaseUrl))
        {
            return new LicenseIssuerIssueResult
            {
                Success = false,
                ErrorCode = "LICENSE_ISSUER_BASE_URL_MISSING",
                ErrorMessage = "未配置开发商许可证签发服务地址。"
            };
        }

        if (string.IsNullOrWhiteSpace(_options.IssueApiKey))
        {
            return new LicenseIssuerIssueResult
            {
                Success = false,
                ErrorCode = "LICENSE_ISSUER_API_KEY_MISSING",
                ErrorMessage = "未配置开发商许可证签发服务接口密钥。"
            };
        }

        using HttpRequestMessage message = new(HttpMethod.Post, "api/v1/issuer/licenses/issue")
        {
            Content = JsonContent.Create(request)
        };
        message.Headers.TryAddWithoutValidation("X-Issuer-Key", _options.IssueApiKey);

        try
        {
            using HttpResponseMessage response = await _httpClient.SendAsync(message, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                string error = await response.Content.ReadAsStringAsync(cancellationToken);
                return new LicenseIssuerIssueResult
                {
                    Success = false,
                    ErrorCode = "LICENSE_ISSUER_REQUEST_FAILED",
                    ErrorMessage = string.IsNullOrWhiteSpace(error) ? "开发商许可证签发服务调用失败。" : error
                };
            }

            LicenseIssuerIssueResponse? payload = await response.Content.ReadFromJsonAsync<LicenseIssuerIssueResponse>(cancellationToken: cancellationToken);
            if (payload == null)
            {
                return new LicenseIssuerIssueResult
                {
                    Success = false,
                    ErrorCode = "LICENSE_ISSUER_RESPONSE_INVALID",
                    ErrorMessage = "开发商许可证签发服务返回了无效响应。"
                };
            }

            return new LicenseIssuerIssueResult
            {
                Success = true,
                Response = payload
            };
        }
        catch (Exception ex)
        {
            return new LicenseIssuerIssueResult
            {
                Success = false,
                ErrorCode = "LICENSE_ISSUER_REQUEST_EXCEPTION",
                ErrorMessage = ex.Message
            };
        }
    }
}
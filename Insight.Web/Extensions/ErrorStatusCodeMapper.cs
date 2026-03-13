namespace Insight.Web.Extensions;

/// <summary>
/// 错误码到 HTTP 状态码的映射器
/// </summary>
public static class ErrorStatusCodeMapper
{
    /// <summary>
    /// 根据错误码返回对应的 HTTP 状态码
    /// </summary>
    /// <param name="errorCode">错误码字符串</param>
    /// <returns>对应的 HTTP 状态码</returns>
    public static int Map(string? errorCode)
    {
        if (string.IsNullOrWhiteSpace(errorCode))
        {
            return 400;
        }

        return errorCode switch
        {
            "UNAUTHORIZED" => 401,
            "FORBIDDEN" => 403,
            "NOT_FOUND" => 404,
            "TOO_MANY_REQUESTS" => 429,
            "VALIDATION_ERROR" => 400,
            "VALIDATION_FAILED" => 400,
            "BUSINESS_RULE_VIOLATION" => 409,
            "IDEMPOTENCY_IN_PROGRESS" => 409,
            "LICENSE_ENTITLEMENT_NOT_FOUND" => 403,
            "LICENSE_MODULE_NOT_LICENSED" => 403,
            "LICENSE_FEATURE_NOT_LICENSED" => 403,
            "LICENSE_MAX_NODES_EXCEEDED" => 409,
            "LICENSE_MAX_CONCURRENT_SESSIONS_EXCEEDED" => 409,
            "LICENSE_DAILY_QUOTA_EXCEEDED" => 429,
            "SYSTEM_EMERGENCY_LOCKED" => 423,
            "SYSTEM_READ_ONLY_DEGRADED" => 503,
            "SYSTEM_RECOVERY_MODE" => 503,
            "SYSTEM_ROLLBACK_MODE" => 503,
            "INTERNAL_ERROR" => 500,
            _ => 400
        };
    }
}

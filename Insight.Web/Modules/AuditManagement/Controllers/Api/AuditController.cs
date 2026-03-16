using Insight.Application.Core.Interfaces;
using Insight.Application.Modules.AuditManagement.Models;
using Insight.Application.Modules.AuditManagement.Queries;
using Insight.Shared.Pagination.Interfaces;
using Insight.Web.Core.Extensions;
using Microsoft.AspNetCore.Mvc;
using System.Security;
using System.Text;

namespace Insight.Web.Modules.AuditManagement.Controllers.Api;

[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
[Route("api/v1/audits")]
[Route("api/audits")]
/// <summary>
/// 审计日志查询与导出控制器。
/// </summary>
public sealed class AuditController : ControllerBase
{
    /// <summary>
    /// 查询总线，用于获取审计日志数据。
    /// </summary>
    private readonly IQueryBus _queryBus;
    /// <summary>
    /// 默认导出字段集合。
    /// </summary>
    private static readonly IReadOnlyList<AuditCsvField> DefaultFields =
    [
        new AuditCsvField("Id", item => item.Id.ToString()),
        new AuditCsvField("OutboxId", item => item.OutboxId.ToString()),
        new AuditCsvField("EventType", item => item.EventType),
        new AuditCsvField("LoggedAtUtc", item => item.LoggedAtUtc.ToString("O")),
        new AuditCsvField("Payload", item => item.Payload),
        new AuditCsvField("PayloadHash", item => item.PayloadHash),
        new AuditCsvField("PreviousChainHash", item => item.PreviousChainHash),
        new AuditCsvField("ChainHash", item => item.ChainHash),
        new AuditCsvField("Signature", item => item.Signature),
        new AuditCsvField("SignatureAlgorithm", item => item.SignatureAlgorithm)
    ];
    /// <summary>
    /// 导出字段名称映射表。
    /// </summary>
    private static readonly IReadOnlyDictionary<string, AuditCsvField> FieldMap =
        DefaultFields.ToDictionary(field => field.Header, field => field, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// 初始化审计控制器实例。
    /// </summary>
    /// <param name="queryBus">查询总线。</param>
    public AuditController(IQueryBus queryBus)
    {
        _queryBus = queryBus ?? throw new ArgumentNullException(nameof(queryBus));
    }

    [HttpGet("roles")]
    /// <summary>
    /// 查询角色审计日志。
    /// </summary>
    /// <param name="fromUtc">起始时间（UTC）。</param>
    /// <param name="toUtc">结束时间（UTC）。</param>
    /// <param name="keyword">关键字。</param>
    /// <param name="eventType">事件类型。</param>
    /// <param name="userId">用户标识。</param>
    /// <param name="traceId">链路标识。</param>
    /// <param name="page">页码。</param>
    /// <param name="pageSize">每页大小。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>角色审计日志分页结果。</returns>
    public async Task<IActionResult> GetRoleAuditsAsync([FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc, [FromQuery] string? keyword, [FromQuery] string? eventType, [FromQuery] string? userId, [FromQuery] string? traceId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        IPaginatedResult<AuditLogSummary>? result = await _queryBus.SendAsync<
            GetRoleAuditLogsQuery,
            IPaginatedResult<AuditLogSummary>>(
            new GetRoleAuditLogsQuery
            {
                FromUtc = fromUtc,
                ToUtc = toUtc,
                Keyword = keyword,
                EventType = eventType,
                UserId = userId,
                TraceId = traceId,
                Page = page,
                PageSize = pageSize
            },
            cancellationToken);
        return this.OkApiResponse(result);
    }

    [HttpGet("permissions")]
    /// <summary>
    /// 查询权限审计日志。
    /// </summary>
    /// <param name="fromUtc">起始时间（UTC）。</param>
    /// <param name="toUtc">结束时间（UTC）。</param>
    /// <param name="keyword">关键字。</param>
    /// <param name="eventType">事件类型。</param>
    /// <param name="userId">用户标识。</param>
    /// <param name="traceId">链路标识。</param>
    /// <param name="page">页码。</param>
    /// <param name="pageSize">每页大小。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>权限审计日志分页结果。</returns>
    public async Task<IActionResult> GetPermissionAuditsAsync([FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc, [FromQuery] string? keyword, [FromQuery] string? eventType, [FromQuery] string? userId, [FromQuery] string? traceId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        IPaginatedResult<AuditLogSummary>? result = await _queryBus.SendAsync<
            GetPermissionAuditLogsQuery,
            IPaginatedResult<AuditLogSummary>>(
            new GetPermissionAuditLogsQuery
            {
                FromUtc = fromUtc,
                ToUtc = toUtc,
                Keyword = keyword,
                EventType = eventType,
                UserId = userId,
                TraceId = traceId,
                Page = page,
                PageSize = pageSize
            },
            cancellationToken);
        return this.OkApiResponse(result);
    }

    [HttpGet("operations")]
    /// <summary>
    /// 查询操作审计日志。
    /// </summary>
    /// <param name="fromUtc">起始时间（UTC）。</param>
    /// <param name="toUtc">结束时间（UTC）。</param>
    /// <param name="keyword">关键字。</param>
    /// <param name="eventType">事件类型。</param>
    /// <param name="userId">用户标识。</param>
    /// <param name="traceId">链路标识。</param>
    /// <param name="page">页码。</param>
    /// <param name="pageSize">每页大小。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>操作审计日志分页结果。</returns>
    public async Task<IActionResult> GetOperationAuditsAsync([FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc, [FromQuery] string? keyword, [FromQuery] string? eventType, [FromQuery] string? userId, [FromQuery] string? traceId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        IPaginatedResult<AuditLogSummary>? result = await _queryBus.SendAsync<
            GetOperationAuditLogsQuery,
            IPaginatedResult<AuditLogSummary>>(
            new GetOperationAuditLogsQuery
            {
                FromUtc = fromUtc,
                ToUtc = toUtc,
                Keyword = keyword,
                EventType = eventType,
                UserId = userId,
                TraceId = traceId,
                Page = page,
                PageSize = pageSize
            },
            cancellationToken);
        return this.OkApiResponse(result);
    }

    [HttpGet("logins")]
    /// <summary>
    /// 查询登录审计日志。
    /// </summary>
    /// <param name="fromUtc">起始时间（UTC）。</param>
    /// <param name="toUtc">结束时间（UTC）。</param>
    /// <param name="keyword">关键字。</param>
    /// <param name="eventType">事件类型。</param>
    /// <param name="userId">用户标识。</param>
    /// <param name="traceId">链路标识。</param>
    /// <param name="page">页码。</param>
    /// <param name="pageSize">每页大小。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>登录审计日志分页结果。</returns>
    public async Task<IActionResult> GetLoginAuditsAsync([FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc, [FromQuery] string? keyword, [FromQuery] string? eventType, [FromQuery] string? userId, [FromQuery] string? traceId, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken cancellationToken = default)
    {
        IPaginatedResult<AuditLogSummary>? result = await _queryBus.SendAsync<
            GetLoginAuditLogsQuery,
            IPaginatedResult<AuditLogSummary>>(
            new GetLoginAuditLogsQuery
            {
                FromUtc = fromUtc,
                ToUtc = toUtc,
                Keyword = keyword,
                EventType = eventType,
                UserId = userId,
                TraceId = traceId,
                Page = page,
                PageSize = pageSize
            },
            cancellationToken);
        return this.OkApiResponse(result);
    }

    [HttpGet("logins/export")]
    /// <summary>
    /// 导出登录审计日志。
    /// </summary>
    /// <param name="fromUtc">起始时间（UTC）。</param>
    /// <param name="toUtc">结束时间（UTC）。</param>
    /// <param name="keyword">关键字。</param>
    /// <param name="eventType">事件类型。</param>
    /// <param name="userId">用户标识。</param>
    /// <param name="traceId">链路标识。</param>
    /// <param name="fields">导出字段列表。</param>
    /// <param name="page">页码。</param>
    /// <param name="pageSize">每页大小。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>导出文件。</returns>
    public async Task<IActionResult> ExportLoginAuditsAsync([FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc, [FromQuery] string? keyword, [FromQuery] string? eventType, [FromQuery] string? userId, [FromQuery] string? traceId, [FromQuery] string? fields, [FromQuery] int page = 1, [FromQuery] int pageSize = 1000, CancellationToken cancellationToken = default)
    {
        if (!TryResolveFields(fields, out IReadOnlyList<AuditCsvField> exportFields, out string? errorMessage))
        {
            return this.BadRequestApiResponse(errorMessage ?? "导出字段非法。", "EXPORT_FIELDS_INVALID");
        }

        IPaginatedResult<AuditLogSummary>? result = await _queryBus.SendAsync<
            GetLoginAuditLogsQuery,
            IPaginatedResult<AuditLogSummary>>(
            new GetLoginAuditLogsQuery
            {
                FromUtc = fromUtc,
                ToUtc = toUtc,
                Keyword = keyword,
                EventType = eventType,
                UserId = userId,
                TraceId = traceId,
                Page = page,
                PageSize = pageSize
            },
            cancellationToken);

        string format = ResolveExportFormat();
        if (string.Equals(format, "excel", StringComparison.OrdinalIgnoreCase) || string.Equals(format, "xlsx", StringComparison.OrdinalIgnoreCase))
        {
            string excel = BuildAuditExcel(result?.Items ?? Array.Empty<AuditLogSummary>(), exportFields, "LoginAudits");
            byte[] excelBytes = Encoding.UTF8.GetBytes(excel);
            return File(excelBytes, "application/vnd.ms-excel", "login-audits.xls");
        }

        return CreateCsvFileResult(result?.Items ?? Array.Empty<AuditLogSummary>(), exportFields, "login-audits.csv");
    }

    [HttpGet("operations/export")]
    /// <summary>
    /// 导出操作审计日志。
    /// </summary>
    /// <param name="fromUtc">起始时间（UTC）。</param>
    /// <param name="toUtc">结束时间（UTC）。</param>
    /// <param name="keyword">关键字。</param>
    /// <param name="eventType">事件类型。</param>
    /// <param name="userId">用户标识。</param>
    /// <param name="traceId">链路标识。</param>
    /// <param name="fields">导出字段列表。</param>
    /// <param name="page">页码。</param>
    /// <param name="pageSize">每页大小。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>导出文件。</returns>
    public async Task<IActionResult> ExportOperationAuditsAsync([FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc, [FromQuery] string? keyword, [FromQuery] string? eventType, [FromQuery] string? userId, [FromQuery] string? traceId, [FromQuery] string? fields, [FromQuery] int page = 1, [FromQuery] int pageSize = 1000, CancellationToken cancellationToken = default)
    {
        if (!TryResolveFields(fields, out IReadOnlyList<AuditCsvField> exportFields, out string? errorMessage))
        {
            return this.BadRequestApiResponse(errorMessage ?? "导出字段非法。", "EXPORT_FIELDS_INVALID");
        }

        IPaginatedResult<AuditLogSummary>? result = await _queryBus.SendAsync<
            GetOperationAuditLogsQuery,
            IPaginatedResult<AuditLogSummary>>(
            new GetOperationAuditLogsQuery
            {
                FromUtc = fromUtc,
                ToUtc = toUtc,
                Keyword = keyword,
                EventType = eventType,
                UserId = userId,
                TraceId = traceId,
                Page = page,
                PageSize = pageSize
            },
            cancellationToken);

        string format = ResolveExportFormat();
        if (string.Equals(format, "excel", StringComparison.OrdinalIgnoreCase) || string.Equals(format, "xlsx", StringComparison.OrdinalIgnoreCase))
        {
            string excel = BuildAuditExcel(result?.Items ?? Array.Empty<AuditLogSummary>(), exportFields, "OperationAudits");
            byte[] excelBytes = Encoding.UTF8.GetBytes(excel);
            return File(excelBytes, "application/vnd.ms-excel", "operation-audits.xls");
        }

        return CreateCsvFileResult(result?.Items ?? Array.Empty<AuditLogSummary>(), exportFields, "operation-audits.csv");
    }

    [HttpGet("permissions/export")]
    /// <summary>
    /// 导出权限审计日志。
    /// </summary>
    /// <param name="fromUtc">起始时间（UTC）。</param>
    /// <param name="toUtc">结束时间（UTC）。</param>
    /// <param name="keyword">关键字。</param>
    /// <param name="eventType">事件类型。</param>
    /// <param name="userId">用户标识。</param>
    /// <param name="traceId">链路标识。</param>
    /// <param name="fields">导出字段列表。</param>
    /// <param name="page">页码。</param>
    /// <param name="pageSize">每页大小。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>导出文件。</returns>
    public async Task<IActionResult> ExportPermissionAuditsAsync([FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc, [FromQuery] string? keyword, [FromQuery] string? eventType, [FromQuery] string? userId, [FromQuery] string? traceId, [FromQuery] string? fields, [FromQuery] int page = 1, [FromQuery] int pageSize = 1000, CancellationToken cancellationToken = default)
    {
        if (!TryResolveFields(fields, out IReadOnlyList<AuditCsvField> exportFields, out string? errorMessage))
        {
            return this.BadRequestApiResponse(errorMessage ?? "导出字段非法。", "EXPORT_FIELDS_INVALID");
        }

        IPaginatedResult<AuditLogSummary>? result = await _queryBus.SendAsync<
            GetPermissionAuditLogsQuery,
            IPaginatedResult<AuditLogSummary>>(
            new GetPermissionAuditLogsQuery
            {
                FromUtc = fromUtc,
                ToUtc = toUtc,
                Keyword = keyword,
                EventType = eventType,
                UserId = userId,
                TraceId = traceId,
                Page = page,
                PageSize = pageSize
            },
            cancellationToken);

        string format = ResolveExportFormat();
        if (string.Equals(format, "excel", StringComparison.OrdinalIgnoreCase) || string.Equals(format, "xlsx", StringComparison.OrdinalIgnoreCase))
        {
            string excel = BuildAuditExcel(result?.Items ?? Array.Empty<AuditLogSummary>(), exportFields, "PermissionAudits");
            byte[] excelBytes = Encoding.UTF8.GetBytes(excel);
            return File(excelBytes, "application/vnd.ms-excel", "permission-audits.xls");
        }

        return CreateCsvFileResult(result?.Items ?? Array.Empty<AuditLogSummary>(), exportFields, "permission-audits.csv");
    }

    [HttpGet("roles/export")]
    /// <summary>
    /// 导出角色审计日志。
    /// </summary>
    /// <param name="fromUtc">起始时间（UTC）。</param>
    /// <param name="toUtc">结束时间（UTC）。</param>
    /// <param name="keyword">关键字。</param>
    /// <param name="eventType">事件类型。</param>
    /// <param name="userId">用户标识。</param>
    /// <param name="traceId">链路标识。</param>
    /// <param name="fields">导出字段列表。</param>
    /// <param name="page">页码。</param>
    /// <param name="pageSize">每页大小。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>导出文件。</returns>
    public async Task<IActionResult> ExportRoleAuditsAsync([FromQuery] DateTime? fromUtc, [FromQuery] DateTime? toUtc, [FromQuery] string? keyword, [FromQuery] string? eventType, [FromQuery] string? userId, [FromQuery] string? traceId, [FromQuery] string? fields, [FromQuery] int page = 1, [FromQuery] int pageSize = 1000, CancellationToken cancellationToken = default)
    {
        if (!TryResolveFields(fields, out IReadOnlyList<AuditCsvField> exportFields, out string? errorMessage))
        {
            return this.BadRequestApiResponse(errorMessage ?? "导出字段非法。", "EXPORT_FIELDS_INVALID");
        }

        IPaginatedResult<AuditLogSummary>? result = await _queryBus.SendAsync<
            GetRoleAuditLogsQuery,
            IPaginatedResult<AuditLogSummary>>(
            new GetRoleAuditLogsQuery
            {
                FromUtc = fromUtc,
                ToUtc = toUtc,
                Keyword = keyword,
                EventType = eventType,
                UserId = userId,
                TraceId = traceId,
                Page = page,
                PageSize = pageSize
            },
            cancellationToken);

        string format = ResolveExportFormat();
        if (string.Equals(format, "excel", StringComparison.OrdinalIgnoreCase) || string.Equals(format, "xlsx", StringComparison.OrdinalIgnoreCase))
        {
            string excel = BuildAuditExcel(result?.Items ?? Array.Empty<AuditLogSummary>(), exportFields, "RoleAudits");
            byte[] excelBytes = Encoding.UTF8.GetBytes(excel);
            return File(excelBytes, "application/vnd.ms-excel", "role-audits.xls");
        }

        return CreateCsvFileResult(result?.Items ?? Array.Empty<AuditLogSummary>(), exportFields, "role-audits.csv");
    }

    private FileContentResult CreateCsvFileResult(IReadOnlyCollection<AuditLogSummary> items, IReadOnlyList<AuditCsvField> fields, string fileName)
    {
        string csv = BuildAuditCsv(items, fields);
        byte[] preamble = Encoding.UTF8.GetPreamble();
        byte[] csvBytes = Encoding.UTF8.GetBytes(csv);
        byte[] content = new byte[preamble.Length + csvBytes.Length];
        Buffer.BlockCopy(preamble, 0, content, 0, preamble.Length);
        Buffer.BlockCopy(csvBytes, 0, content, preamble.Length, csvBytes.Length);
        return File(content, "text/csv", fileName);
    }

    private string ResolveExportFormat()
    {
        if (Request?.Query == null)
        {
            return string.Empty;
        }

        return Request.Query.TryGetValue("format", out var value)
            ? value.ToString().Trim()
            : string.Empty;
    }

    private static string BuildAuditCsv(IReadOnlyCollection<AuditLogSummary> items, IReadOnlyList<AuditCsvField> fields)
    {
        var builder = new StringBuilder();
        builder.AppendLine(string.Join(',', fields.Select(field => field.Header)));
        foreach (AuditLogSummary item in items)
        {
            builder.AppendLine(string.Join(',', fields.Select(field => EscapeCsv(field.ValueSelector(item)))));
        }

        return builder.ToString();
    }

    private static bool TryResolveFields(string? fields, out IReadOnlyList<AuditCsvField> resolved, out string? errorMessage)
    {
        if (string.IsNullOrWhiteSpace(fields))
        {
            resolved = DefaultFields;
            errorMessage = null;
            return true;
        }

        string[] tokens = fields.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (tokens.Length == 0)
        {
            resolved = DefaultFields;
            errorMessage = null;
            return true;
        }

        List<AuditCsvField> selected = new();
        HashSet<string> seen = new(StringComparer.OrdinalIgnoreCase);
        List<string> unknown = new();
        foreach (string token in tokens)
        {
            if (!FieldMap.TryGetValue(token, out AuditCsvField? field))
            {
                unknown.Add(token);
                continue;
            }

            if (seen.Add(field.Header))
            {
                selected.Add(field);
            }
        }

        if (unknown.Count > 0)
        {
            resolved = Array.Empty<AuditCsvField>();
            errorMessage = $"导出字段非法: {string.Join(", ", unknown)}";
            return false;
        }

        if (selected.Count == 0)
        {
            resolved = DefaultFields;
            errorMessage = null;
            return true;
        }

        resolved = selected;
        errorMessage = null;
        return true;
    }

    private static string EscapeCsv(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        bool mustQuote = value.Contains(',') || value.Contains('"') || value.Contains('\r') || value.Contains('\n');
        string escaped = value.Replace("\"", "\"\"");
        return mustQuote ? $"\"{escaped}\"" : escaped;
    }

    private static string BuildAuditExcel(IReadOnlyCollection<AuditLogSummary> items, IReadOnlyList<AuditCsvField> fields, string sheetName)
    {
        var builder = new StringBuilder();
        builder.Append("<?xml version=\"1.0\"?>");
        builder.Append("<Workbook xmlns=\"urn:schemas-microsoft-com:office:spreadsheet\" ");
        builder.Append("xmlns:ss=\"urn:schemas-microsoft-com:office:spreadsheet\">");
        builder.Append($"<Worksheet ss:Name=\"{EscapeXml(sheetName)}\"><Table>");
        builder.Append("<Row>");
        foreach (AuditCsvField field in fields)
        {
            builder.Append($"<Cell><Data ss:Type=\"String\">{EscapeXml(field.Header)}</Data></Cell>");
        }

        builder.Append("</Row>");
        foreach (AuditLogSummary item in items)
        {
            builder.Append("<Row>");
            foreach (AuditCsvField field in fields)
            {
                builder.Append($"<Cell><Data ss:Type=\"String\">{EscapeXml(field.ValueSelector(item))}</Data></Cell>");
            }

            builder.Append("</Row>");
        }

        builder.Append("</Table></Worksheet></Workbook>");
        return builder.ToString();
    }

    private static string EscapeXml(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return SecurityElement.Escape(value) ?? string.Empty;
    }

    private sealed record AuditCsvField(string Header, Func<AuditLogSummary, string> ValueSelector);
}




using Insight.Application.Modules.UserManagement.Commands;
using Insight.Application.Modules.UserManagement.Models;
using Insight.Application.Modules.UserManagement.Queries;
using Insight.Web.Core.Extensions;
using Microsoft.AspNetCore.Mvc;
using System.Security;
using System.Text;
using System.Xml.Linq;

namespace Insight.Web.Modules.UserManagement.Controllers.Api;

/// <summary>
/// 用户管理 API 控制器。
/// </summary>
[ApiController]
[ApiExplorerSettings(GroupName = "v1")]
[Route("api/v1/users")]
[Route("api/users")]
public class UserController : ControllerBase
{
    /// <summary>
    /// 命令总线。
    /// </summary>
    private readonly ICommandBus _commandBus;

    /// <summary>
    /// 查询总线。
    /// </summary>
    private readonly IQueryBus _queryBus;

    /// <summary>
    /// 初始化用户管理控制器实例。
    /// </summary>
    /// <param name="commandBus">命令总线。</param>
    /// <param name="queryBus">查询总线。</param>
    public UserController(ICommandBus commandBus, IQueryBus queryBus)
    {
        _commandBus = commandBus ?? throw new ArgumentNullException(nameof(commandBus));
        _queryBus = queryBus ?? throw new ArgumentNullException(nameof(queryBus));
    }

    /// <summary>
    /// 创建用户。
    /// </summary>
    /// <param name="request">创建用户请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>创建结果。</returns>
    [HttpPost]
    public async Task<IActionResult> CreateAsync([FromBody] CreateUserRequest request, CancellationToken cancellationToken)
    {
        CreateUserCommand command = request.ToCommand();
        object result = await _commandBus.SendAsync<CreateUserCommand, UserSummary>(command, cancellationToken);
        return this.ToCommandActionResult<UserSummary>(result, "create user failed");
    }

    /// <summary>
    /// 更新用户信息。
    /// </summary>
    /// <param name="userId">用户标识。</param>
    /// <param name="request">更新用户请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>更新结果。</returns>
    [HttpPut("{userId}")]
    public async Task<IActionResult> UpdateAsync([FromRoute] string userId, [FromBody] UpdateUserRequest request, CancellationToken cancellationToken)
    {
        UpdateUserCommand command = request.ToCommand(userId);
        object result = await _commandBus.SendAsync<UpdateUserCommand, UserSummary>(command, cancellationToken);
        return this.ToCommandActionResult<UserSummary>(result, "update user failed");
    }

    /// <summary>
    /// 解除用户角色绑定。
    /// </summary>
    /// <param name="userId">用户标识。</param>
    /// <param name="request">解除角色请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>解除结果。</returns>
    [HttpPost("{userId}/roles/unassign")]
    public async Task<IActionResult> UnassignRoleAsync([FromRoute] string userId, [FromBody] UnassignUserRoleRequest request, CancellationToken cancellationToken)
    {
        UnassignUserRoleCommand command = request.ToCommand(userId);
        object result = await _commandBus.SendAsync<UnassignUserRoleCommand, UserSummary>(command, cancellationToken);
        return this.ToCommandActionResult<UserSummary>(result, "unassign user role failed");
    }

    [HttpPost("{userId}/disable")]
    /// <summary>
    /// 禁用用户。
    /// </summary>
    /// <param name="userId">用户标识。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>禁用结果。</returns>
    public async Task<IActionResult> DisableAsync([FromRoute] string userId, CancellationToken cancellationToken)
    {
        DisableUserCommand command = new()
        {
            UserId = userId
        };
        object result = await _commandBus.SendAsync<DisableUserCommand, UserSummary>(command, cancellationToken);
        return this.ToCommandActionResult<UserSummary>(result, "disable user failed");
    }

    [HttpPost("{userId}/enable")]
    /// <summary>
    /// 启用用户。
    /// </summary>
    /// <param name="userId">用户标识。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>启用结果。</returns>
    public async Task<IActionResult> EnableAsync([FromRoute] string userId, CancellationToken cancellationToken)
    {
        BatchEnableUsersCommand command = new()
        {
            UserIds = new[] { userId }
        };
        object result = await _commandBus.SendAsync<BatchEnableUsersCommand, int>(command, cancellationToken);
        return this.ToCommandActionResult<int>(result, "enable user failed");
    }

    [HttpDelete("{userId}")]
    /// <summary>
    /// 删除用户。
    /// </summary>
    /// <param name="userId">用户标识。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>删除结果。</returns>
    public async Task<IActionResult> DeleteAsync([FromRoute] string userId, CancellationToken cancellationToken)
    {
        DeleteUserCommand command = new()
        {
            UserId = userId
        };
        object result = await _commandBus.SendAsync<DeleteUserCommand, UserSummary>(command, cancellationToken);
        return this.ToCommandActionResult<UserSummary>(result, "delete user failed");
    }

    [HttpPost("batch/enable")]
    /// <summary>
    /// 批量启用用户。
    /// </summary>
    /// <param name="request">批量用户标识请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>启用数量。</returns>
    public async Task<IActionResult> BatchEnableAsync([FromBody] BatchUserIdsRequest request, CancellationToken cancellationToken)
    {
        BatchEnableUsersCommand command = new()
        {
            UserIds = request.UserIds
        };
        object result = await _commandBus.SendAsync<BatchEnableUsersCommand, int>(command, cancellationToken);
        return this.ToCommandActionResult<int>(result, "batch enable users failed");
    }

    [HttpPost("batch/disable")]
    /// <summary>
    /// 批量禁用用户。
    /// </summary>
    /// <param name="request">批量用户标识请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>禁用数量。</returns>
    public async Task<IActionResult> BatchDisableAsync([FromBody] BatchUserIdsRequest request, CancellationToken cancellationToken)
    {
        BatchDisableUsersCommand command = new()
        {
            UserIds = request.UserIds
        };
        object result = await _commandBus.SendAsync<BatchDisableUsersCommand, int>(command, cancellationToken);
        return this.ToCommandActionResult<int>(result, "batch disable users failed");
    }

    [HttpPost("import")]
    /// <summary>
    /// 导入用户数据。
    /// </summary>
    /// <param name="request">导入用户请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>导入结果。</returns>
    public async Task<IActionResult> ImportAsync([FromBody] ImportUsersRequest request, CancellationToken cancellationToken)
    {
        ImportUsersCommand command = new()
        {
            Users = request.Users.Select(item => new ImportUserItem(
                item.UserId,
                item.DisplayName,
                item.Email,
                item.Roles,
                item.PhoneNumber,
                item.AvatarUrl,
                item.DepartmentId,
                item.Password)).ToArray()
        };
        object result = await _commandBus.SendAsync<ImportUsersCommand, IReadOnlyCollection<UserSummary>>(command, cancellationToken);
        return this.ToCommandActionResult<IReadOnlyCollection<UserSummary>>(result, "import users failed");
    }

    [HttpPost("import/excel")]
    [Consumes("multipart/form-data")]
    /// <summary>
    /// 从 Excel 文件导入用户数据。
    /// </summary>
    /// <param name="request">导入文件请求。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>导入结果。</returns>
    public async Task<IActionResult> ImportExcelAsync([FromForm] ImportUsersExcelRequest request, CancellationToken cancellationToken)
    {
        if (request?.File == null || request.File.Length == 0)
        {
            return this.BadRequestApiResponse("import file required", "IMPORT_FILE_REQUIRED");
        }

        IReadOnlyList<ImportUserItemRequest> items;
        IReadOnlyList<string> errors;
        bool headerInvalid;
        try
        {
            using Stream stream = request.File.OpenReadStream();
            items = ParseUserExcel(stream, out errors, out headerInvalid);
        }
        catch (Exception)
        {
            return this.BadRequestApiResponse("import file invalid", "IMPORT_FILE_INVALID");
        }

        if (headerInvalid)
        {
            return this.BadRequestApiResponse("import headers invalid", "USER_IMPORT_HEADERS_INVALID");
        }

        if (errors.Count > 0)
        {
            return this.BadRequestApiResponse("import rows invalid", "USER_IMPORT_ROWS_INVALID", errors);
        }

        if (items.Count == 0)
        {
            return this.BadRequestApiResponse("导入用户为空。", "USER_IMPORT_EMPTY");
        }

        ImportUsersCommand command = new()
        {
            Users = items.Select(item => new ImportUserItem(
                item.UserId,
                item.DisplayName,
                item.Email,
                item.Roles,
                item.PhoneNumber,
                item.AvatarUrl,
                item.DepartmentId,
                item.Password)).ToArray()
        };
        object result = await _commandBus.SendAsync<ImportUsersCommand, IReadOnlyCollection<UserSummary>>(command, cancellationToken);
        return this.ToCommandActionResult<IReadOnlyCollection<UserSummary>>(result, "import users failed");
    }

    [HttpGet("export")]
    /// <summary>
    /// 导出用户列表。
    /// </summary>
    /// <param name="activeOnly">是否仅导出启用用户。</param>
    /// <param name="departmentId">部门标识。</param>
    /// <param name="keyword">搜索关键字。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>导出文件。</returns>
    public async Task<IActionResult> ExportAsync([FromQuery] bool activeOnly, [FromQuery] int? departmentId, [FromQuery] string? keyword, CancellationToken cancellationToken)
    {
        IReadOnlyList<UserSummary>? users = await _queryBus.SendAsync<GetUserListQuery, IReadOnlyList<UserSummary>>(
            activeOnly.ToGetUserListQuery(departmentId, keyword),
            cancellationToken);
        string format = ResolveExportFormat();
        if (string.Equals(format, "excel", StringComparison.OrdinalIgnoreCase) || string.Equals(format, "xlsx", StringComparison.OrdinalIgnoreCase))
        {
            string excel = BuildUserExcel(users ?? Array.Empty<UserSummary>());
            byte[] excelBytes = Encoding.UTF8.GetBytes(excel);
            return File(excelBytes, "application/vnd.ms-excel", "users.xls");
        }

        string csv = BuildUserCsv(users ?? Array.Empty<UserSummary>());
        byte[] preamble = Encoding.UTF8.GetPreamble();
        byte[] csvBytes = Encoding.UTF8.GetBytes(csv);
        byte[] content = new byte[preamble.Length + csvBytes.Length];
        Buffer.BlockCopy(preamble, 0, content, 0, preamble.Length);
        Buffer.BlockCopy(csvBytes, 0, content, preamble.Length, csvBytes.Length);
        return File(content, "text/csv", "users.csv");
    }

    /// <summary>
    /// 根据用户标识查询用户信息。
    /// </summary>
    /// <param name="userId">用户标识。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>查询结果。</returns>
    [HttpGet("{userId}")]
    public async Task<IActionResult> GetByUserIdAsync([FromRoute] string userId, CancellationToken cancellationToken)
    {
        GetUserByUserIdQuery query = userId.ToGetUserByUserIdQuery();
        UserSummary? summary = await _queryBus.SendAsync<GetUserByUserIdQuery, UserSummary>(query, cancellationToken);
        if (summary == null)
        {
            return this.NotFoundApiResponse("user not found", "USER_NOT_FOUND");
        }

        return this.OkApiResponse(summary);
    }

    /// <summary>
    /// 查询用户列表。
    /// </summary>
    /// <param name="activeOnly">是否仅返回启用用户。</param>
    /// <param name="departmentId">部门标识。</param>
    /// <param name="keyword">搜索关键字。</param>
    /// <param name="cancellationToken">取消令牌。</param>
    /// <returns>用户列表。</returns>
    [HttpGet]
    public async Task<IActionResult> GetListAsync([FromQuery] bool activeOnly, [FromQuery] int? departmentId, [FromQuery] string? keyword, CancellationToken cancellationToken)
    {
        IReadOnlyList<UserSummary>? users = await _queryBus.SendAsync<GetUserListQuery, IReadOnlyList<UserSummary>>(
            activeOnly.ToGetUserListQuery(departmentId, keyword),
            cancellationToken);
        return this.OkApiResponse(users);
    }

    private static string BuildUserCsv(IReadOnlyCollection<UserSummary> users)
    {
        var builder = new StringBuilder();
        builder.AppendLine("UserId,DisplayName,Email,Status,Roles,CreatedAtUtc");
        foreach (UserSummary user in users)
        {
            string roles = SanitizeSpreadsheetValue(string.Join("|", user.Roles));
            builder.Append(EscapeCsv(user.UserId)).Append(',')
                .Append(EscapeCsv(user.DisplayName)).Append(',')
                .Append(EscapeCsv(user.Email)).Append(',')
                .Append(EscapeCsv(user.Status)).Append(',')
                .Append(EscapeCsv(roles)).Append(',')
                .Append(user.CreatedAtUtc.ToString("O"))
                .AppendLine();
        }

        return builder.ToString();
    }

    private static string BuildUserExcel(IReadOnlyCollection<UserSummary> users)
    {
        var builder = new StringBuilder();
        builder.Append("<?xml version=\"1.0\"?>");
        builder.Append("<Workbook xmlns=\"urn:schemas-microsoft-com:office:spreadsheet\" ");
        builder.Append("xmlns:ss=\"urn:schemas-microsoft-com:office:spreadsheet\">");
        builder.Append("<Worksheet ss:Name=\"Users\"><Table>");
        builder.Append("<Row>");
        builder.Append("<Cell><Data ss:Type=\"String\">UserId</Data></Cell>");
        builder.Append("<Cell><Data ss:Type=\"String\">DisplayName</Data></Cell>");
        builder.Append("<Cell><Data ss:Type=\"String\">Email</Data></Cell>");
        builder.Append("<Cell><Data ss:Type=\"String\">Status</Data></Cell>");
        builder.Append("<Cell><Data ss:Type=\"String\">Roles</Data></Cell>");
        builder.Append("<Cell><Data ss:Type=\"String\">CreatedAtUtc</Data></Cell>");
        builder.Append("</Row>");

        foreach (UserSummary user in users)
        {
            string roles = SanitizeSpreadsheetValue(string.Join("|", user.Roles));
            builder.Append("<Row>");
            builder.Append($"<Cell><Data ss:Type=\"String\">{EscapeXml(user.UserId)}</Data></Cell>");
            builder.Append($"<Cell><Data ss:Type=\"String\">{EscapeXml(user.DisplayName)}</Data></Cell>");
            builder.Append($"<Cell><Data ss:Type=\"String\">{EscapeXml(user.Email)}</Data></Cell>");
            builder.Append($"<Cell><Data ss:Type=\"String\">{EscapeXml(user.Status)}</Data></Cell>");
            builder.Append($"<Cell><Data ss:Type=\"String\">{EscapeXml(roles)}</Data></Cell>");
            builder.Append($"<Cell><Data ss:Type=\"String\">{user.CreatedAtUtc:O}</Data></Cell>");
            builder.Append("</Row>");
        }

        builder.Append("</Table></Worksheet></Workbook>");
        return builder.ToString();
    }

    private static IReadOnlyList<ImportUserItemRequest> ParseUserExcel(Stream stream, out IReadOnlyList<string> errors, out bool headerInvalid)
    {
        var errorList = new List<string>();
        var users = new List<ImportUserItemRequest>();
        headerInvalid = false;
        XDocument document = XDocument.Load(stream);
        XNamespace ss = "urn:schemas-microsoft-com:office:spreadsheet";
        List<XElement> rows = document.Descendants(ss + "Row").ToList();
        if (rows.Count == 0)
        {
            headerInvalid = true;
            errors = errorList;
            return users;
        }

        List<string> headers = ReadRowValues(rows[0], ss);
        Dictionary<string, int> headerIndex = headers
            .Select((value, index) => new { value, index })
            .Where(item => !string.IsNullOrWhiteSpace(item.value))
            .GroupBy(item => item.value.Trim(), StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First().index, StringComparer.OrdinalIgnoreCase);

        string[] requiredHeaders = { "UserId", "DisplayName", "Email" };
        if (requiredHeaders.Any(header => !headerIndex.ContainsKey(header)))
        {
            headerInvalid = true;
            errors = errorList;
            return users;
        }

        for (int i = 1; i < rows.Count; i++)
        {
            List<string> values = ReadRowValues(rows[i], ss);
            string userId = GetValue(values, headerIndex["UserId"]);
            string displayName = GetValue(values, headerIndex["DisplayName"]);
            string email = GetValue(values, headerIndex["Email"]);
            if (string.IsNullOrWhiteSpace(userId) && string.IsNullOrWhiteSpace(displayName) && string.IsNullOrWhiteSpace(email))
            {
                continue;
            }

            List<string> rowErrors = new();
            if (string.IsNullOrWhiteSpace(userId))
            {
                rowErrors.Add("UserId");
            }
            if (string.IsNullOrWhiteSpace(displayName))
            {
                rowErrors.Add("DisplayName");
            }
            if (string.IsNullOrWhiteSpace(email))
            {
                rowErrors.Add("Email");
            }

            if (rowErrors.Count > 0)
            {
                errorList.Add($"row {i + 1}: {string.Join(",", rowErrors)} required");
                continue;
            }

            string rolesValue = headerIndex.TryGetValue("Roles", out int rolesIndex)
                ? GetValue(values, rolesIndex)
                : string.Empty;
            string[] roles = rolesValue
                .Split(new[] { '|', ',' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            string phoneNumber = headerIndex.TryGetValue("PhoneNumber", out int phoneIndex)
                ? GetValue(values, phoneIndex)
                : string.Empty;
            string avatarUrl = headerIndex.TryGetValue("AvatarUrl", out int avatarIndex)
                ? GetValue(values, avatarIndex)
                : string.Empty;
            string departmentValue = headerIndex.TryGetValue("DepartmentId", out int departmentIndex)
                ? GetValue(values, departmentIndex)
                : string.Empty;
            int? departmentId = null;
            if (!string.IsNullOrWhiteSpace(departmentValue))
            {
                if (int.TryParse(departmentValue, out int parsed))
                {
                    departmentId = parsed;
                }
                else
                {
                    errorList.Add($"row {i + 1}: DepartmentId invalid");
                    continue;
                }
            }

            string password = headerIndex.TryGetValue("Password", out int passwordIndex)
                ? GetValue(values, passwordIndex)
                : string.Empty;

            users.Add(new ImportUserItemRequest
            {
                UserId = userId,
                DisplayName = displayName,
                Email = email,
                Roles = roles,
                PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber,
                AvatarUrl = string.IsNullOrWhiteSpace(avatarUrl) ? null : avatarUrl,
                DepartmentId = departmentId,
                Password = string.IsNullOrWhiteSpace(password) ? null : password
            });
        }

        errors = errorList;
        return users;
    }

    private static List<string> ReadRowValues(XElement row, XNamespace ns)
    {
        var values = new List<string>();
        foreach (XElement cell in row.Elements(ns + "Cell"))
        {
            int targetIndex = values.Count;
            XAttribute? indexAttribute = cell.Attribute(ns + "Index");
            if (indexAttribute != null && int.TryParse(indexAttribute.Value, out int indexValue))
            {
                targetIndex = Math.Max(indexValue - 1, 0);
            }

            string value = cell.Element(ns + "Data")?.Value?.Trim() ?? string.Empty;
            while (values.Count < targetIndex)
            {
                values.Add(string.Empty);
            }

            if (values.Count == targetIndex)
            {
                values.Add(value);
            }
            else
            {
                values[targetIndex] = value;
            }
        }

        return values;
    }

    private static string GetValue(IReadOnlyList<string> values, int index)
    {
        return index >= 0 && index < values.Count ? values[index].Trim() : string.Empty;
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

    private static string EscapeCsv(string? value)
    {
        string sanitized = SanitizeSpreadsheetValue(value);
        if (string.IsNullOrEmpty(sanitized))
        {
            return string.Empty;
        }

        bool mustQuote = sanitized.Contains(',') || sanitized.Contains('"') || sanitized.Contains('\r') || sanitized.Contains('\n');
        string escaped = sanitized.Replace("\"", "\"\"");
        return mustQuote ? $"\"{escaped}\"" : escaped;
    }

    private static string EscapeXml(string? value)
    {
        string sanitized = SanitizeSpreadsheetValue(value);
        if (string.IsNullOrEmpty(sanitized))
        {
            return string.Empty;
        }

        return SecurityElement.Escape(sanitized) ?? string.Empty;
    }

    private static string SanitizeSpreadsheetValue(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return IsSpreadsheetFormulaPrefix(value[0]) ? $"'{value}" : value;
    }

    private static bool IsSpreadsheetFormulaPrefix(char value)
    {
        return value == '=' || value == '+' || value == '-' || value == '@';
    }
}





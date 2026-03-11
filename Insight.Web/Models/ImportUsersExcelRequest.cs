using Microsoft.AspNetCore.Http;

namespace Insight.Web.Models;

/// <summary>
/// Excel 导入用户请求。
/// </summary>
public sealed class ImportUsersExcelRequest
{
    /// <summary>
    /// 导入文件。
    /// </summary>
    public IFormFile File { get; init; } = default!;
}

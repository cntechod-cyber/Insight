using Microsoft.AspNetCore.Mvc;

namespace Insight.Web.Modules.PermissionManagement.Controllers.Pages;

/// <summary>
/// 权限管理页面控制器。
/// </summary>
[ApiExplorerSettings(IgnoreApi = true)]
[Route("pages/permissions")]
public sealed class PermissionsController : Controller
{
    /// <summary>
    /// 返回权限管理首页。
    /// </summary>
    /// <returns>权限管理视图。</returns>
    [HttpGet("")]
    public IActionResult Index()
    {
        return View();
    }
}



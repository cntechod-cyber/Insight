using Microsoft.AspNetCore.Mvc;

namespace Insight.Web.Modules.RoleManagement.Controllers.Pages;

/// <summary>
/// 角色管理页面控制器。
/// </summary>
[ApiExplorerSettings(IgnoreApi = true)]
[Route("pages/roles")]
public sealed class RolesController : Controller
{
    /// <summary>
    /// 返回角色管理首页。
    /// </summary>
    /// <returns>角色管理视图。</returns>
    [HttpGet("")]
    public IActionResult Index()
    {
        return View();
    }
}



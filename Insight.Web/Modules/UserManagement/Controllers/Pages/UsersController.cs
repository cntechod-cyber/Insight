using Microsoft.AspNetCore.Mvc;

namespace Insight.Web.Modules.UserManagement.Controllers.Pages;

/// <summary>
/// 用户管理页面控制器。
/// </summary>
[ApiExplorerSettings(IgnoreApi = true)]
[Route("pages/users")]
public sealed class UsersController : Controller
{
    /// <summary>
    /// 返回用户管理首页。
    /// </summary>
    /// <returns>用户管理视图。</returns>
    [HttpGet("")]
    public IActionResult Index()
    {
        return View();
    }
}



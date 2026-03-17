using Microsoft.AspNetCore.Mvc;

namespace Insight.Web.Modules.Auth.Controllers.Pages;

/// <summary>
/// 登录页面控制器。
/// </summary>
[ApiExplorerSettings(IgnoreApi = true)]
[Route("pages/login")]
public sealed class LoginController : Controller
{
    /// <summary>
    /// 返回登录页面。
    /// </summary>
    /// <returns>登录视图。</returns>
    [HttpGet("")]
    public IActionResult Index()
    {
        return View();
    }
}



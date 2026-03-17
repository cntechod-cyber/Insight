using Microsoft.AspNetCore.Mvc;

namespace Insight.Web.Modules.SystemManagement.Controllers.Pages;

/// <summary>
/// 系统运维页面控制器。
/// </summary>
[ApiExplorerSettings(IgnoreApi = true)]
[Route("pages/systems")]
public sealed class SystemsController : Controller
{
    /// <summary>
    /// 返回系统运维首页。
    /// </summary>
    /// <returns>系统运维视图。</returns>
    [HttpGet("")]
    public IActionResult Index()
    {
        return View();
    }
}



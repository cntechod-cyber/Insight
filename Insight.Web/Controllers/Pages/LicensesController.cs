using Microsoft.AspNetCore.Mvc;

namespace Insight.Web.Controllers.Pages;

/// <summary>
/// 授权管理页面控制器。
/// </summary>
[Route("pages/licenses")]
public sealed class LicensesController : Controller
{
    /// <summary>
    /// 返回授权管理首页。
    /// </summary>
    /// <returns>授权管理视图。</returns>
    [HttpGet("")]
    public IActionResult Index()
    {
        return View();
    }
}

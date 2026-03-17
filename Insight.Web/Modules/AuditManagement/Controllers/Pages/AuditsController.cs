using Microsoft.AspNetCore.Mvc;

namespace Insight.Web.Modules.AuditManagement.Controllers.Pages;

/// <summary>
/// 审计日志页面控制器。
/// </summary>
[ApiExplorerSettings(IgnoreApi = true)]
[Route("pages/audits")]
public sealed class AuditsController : Controller
{
    /// <summary>
    /// 返回审计日志首页。
    /// </summary>
    /// <returns>审计日志视图。</returns>
    [HttpGet("")]
    public IActionResult Index()
    {
        return View();
    }
}



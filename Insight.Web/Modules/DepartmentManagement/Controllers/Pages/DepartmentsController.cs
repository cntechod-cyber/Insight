using Microsoft.AspNetCore.Mvc;

namespace Insight.Web.Modules.DepartmentManagement.Controllers.Pages;

/// <summary>
/// 部门管理页面控制器。
/// </summary>
[ApiExplorerSettings(IgnoreApi = true)]
[Route("pages/departments")]
public sealed class DepartmentsController : Controller
{
    /// <summary>
    /// 返回部门管理首页。
    /// </summary>
    /// <returns>部门管理视图。</returns>
    [HttpGet("")]
    public IActionResult Index()
    {
        return View();
    }
}



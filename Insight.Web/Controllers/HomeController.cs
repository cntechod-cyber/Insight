using Insight.Web.Models;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;

namespace Insight.Web.Controllers;

/// <summary>
/// 首页控制器。
/// </summary>
public class HomeController : Controller
{
    /// <summary>
    /// 返回首页视图。
    /// </summary>
    /// <returns>首页视图结果。</returns>
    public IActionResult Index()
    {
        return View();
    }

    /// <summary>
    /// 返回隐私页视图。
    /// </summary>
    /// <returns>隐私页视图结果。</returns>
    public IActionResult Privacy()
    {
        return View();
    }

    /// <summary>
    /// 返回错误页视图。
    /// </summary>
    /// <returns>错误页视图结果。</returns>
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    /// <summary>
    /// 方法定义。
    /// </summary>
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}


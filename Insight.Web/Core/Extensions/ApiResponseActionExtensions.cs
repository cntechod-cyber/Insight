using Insight.Shared.Results.Interfaces;
using Insight.Shared.Results.Models;
using Microsoft.AspNetCore.Mvc;

namespace Insight.Web.Core.Extensions;

/// <summary>
/// API 响应动作结果扩展方法。
/// </summary>
public static class ApiResponseActionExtensions
{
    /// <summary>
    /// 将命令处理结果转换为统一的动作结果。
    /// </summary>
    /// <typeparam name="T">命令结果数据类型。</typeparam>
    /// <param name="controller">控制器实例。</param>
    /// <param name="result">命令处理结果。</param>
    /// <param name="defaultErrorMessage">默认错误消息。</param>
    /// <returns>统一动作结果。</returns>
    public static IActionResult ToCommandActionResult<T>(this ControllerBase controller, object result, string defaultErrorMessage)
    {
        if (result is IResult<T> typedResult && typedResult.IsSuccess)
        {
            return controller.OkApiResponse(typedResult.Value);
        }

        string errorMessage = result is IResult<T> failedResult
            ? failedResult.ErrorMessage ?? defaultErrorMessage
            : defaultErrorMessage;
        string? errorCode = result is IResult<T> failedCodeResult
            ? failedCodeResult.ErrorCode
            : null;
        int statusCode = ErrorStatusCodeMapper.Map(errorCode);
        ApiResponse response = ApiResponseFactory.Failure(controller.HttpContext.TraceIdentifier, errorMessage, errorCode);
        return new ObjectResult(response)
        {
            StatusCode = statusCode
        };
    }

    /// <summary>
    /// 创建成功响应动作结果。
    /// </summary>
    /// <param name="controller">控制器实例。</param>
    /// <param name="data">响应数据。</param>
    /// <param name="message">响应消息。</param>
    /// <returns>成功动作结果。</returns>
    public static IActionResult OkApiResponse(this ControllerBase controller, object? data = null, string message = "ok")
    {
        return controller.Ok(ApiResponseFactory.Success(controller.HttpContext.TraceIdentifier, data, message));
    }

    /// <summary>
    /// 创建错误请求响应动作结果。
    /// </summary>
    /// <param name="controller">控制器实例。</param>
    /// <param name="message">错误消息。</param>
    /// <param name="code">错误码。</param>
    /// <param name="errors">错误列表。</param>
    /// <returns>错误请求动作结果。</returns>
    public static IActionResult BadRequestApiResponse(this ControllerBase controller, string message, string? code = null, IReadOnlyList<string>? errors = null)
    {
        return controller.BadRequest(ApiResponseFactory.Failure(controller.HttpContext.TraceIdentifier, message, code, errors));
    }

    /// <summary>
    /// 创建未找到响应动作结果。
    /// </summary>
    /// <param name="controller">控制器实例。</param>
    /// <param name="message">错误消息。</param>
    /// <param name="code">错误码。</param>
    /// <returns>未找到动作结果。</returns>
    public static IActionResult NotFoundApiResponse(this ControllerBase controller, string message, string? code = null)
    {
        return controller.NotFound(ApiResponseFactory.Failure(controller.HttpContext.TraceIdentifier, message, code));
    }
}



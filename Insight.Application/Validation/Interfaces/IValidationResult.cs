namespace Insight.Application.Core.Validation.Interfaces;

using Insight.Application.Core.Validation.Models;

/// <summary>
/// 验证结果接口，包含验证是否成功和相关错误信息。
/// </summary>
public interface IValidationResult
{
    /// <summary>
    /// 验证是否成功。
    /// </summary>
    bool IsValid { get; }

    /// <summary>
    /// 验证错误列表。
    /// </summary>
    IReadOnlyList<ValidationError> Errors { get; }

    /// <summary>
    /// 添加验证错误。
    /// </summary>
    /// <param name="error">验证错误</param>
    void AddError(ValidationError error);

    /// <summary>
    /// 获取所有错误消息。
    /// </summary>
    /// <returns>错误消息列表</returns>
    IReadOnlyList<string> GetErrorMessages();
}



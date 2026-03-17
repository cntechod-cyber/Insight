namespace Insight.SharedPackages;

/// <summary>
/// 共享依赖包统一管理项目
/// 
/// 本项目集中管理所有项目共用的 NuGet 包版本，确保依赖版本一致性，避免因版本差异导致的兼容性问题。
/// 
/// 使用方式：
/// 在其他项目中添加 ProjectReference 即可自动获取所有共享包的依赖
/// 
/// 已包含的包类型：
/// - 验证：FluentValidation
/// - 消息总线：MediatR、RabbitMQ.Client
/// - 数据访问：Entity Framework Core
/// - 分布式追踪：OpenTelemetry
/// - 弹性处理：Polly
/// - 身份认证：Microsoft.IdentityModel.Tokens、System.IdentityModel.Tokens.Jwt
/// - 通用扩展：Microsoft.Extensions.* 系列
/// </summary>
public static class SharedPackagesInfo
{
    public const string Description = "统一管理共享依赖包的版本";
}

using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Insight.Web.Services.Filters;

/// <summary>
/// Swagger 请求头过滤器，为接口文档补充网关透传请求头定义。
/// </summary>
public sealed class SwaggerHeaderOperationFilter : IOperationFilter
{
    /// <summary>
    /// 向 Swagger 操作描述添加用户上下文相关请求头参数。
    /// </summary>
    /// <param name="operation">Swagger 操作定义。</param>
    /// <param name="context">操作过滤上下文。</param>
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        operation.Parameters ??= new List<IOpenApiParameter>();

        if (operation.Parameters.All(x => !string.Equals(x.Name, "X-User-Id", StringComparison.OrdinalIgnoreCase)))
        {
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "X-User-Id",
                In = ParameterLocation.Header,
                Required = false,
                Schema = new OpenApiSchema { Type = JsonSchemaType.String }
            });
        }

        if (operation.Parameters.All(x => !string.Equals(x.Name, "X-User-Roles", StringComparison.OrdinalIgnoreCase)))
        {
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "X-User-Roles",
                In = ParameterLocation.Header,
                Required = false,
                Schema = new OpenApiSchema { Type = JsonSchemaType.String }
            });
        }
    }
}

using Insight.Infrastructure.Core.Data;
using Insight.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Modules.UserProfileManagement.Handlers;

/// <summary>
/// 用户扩展资料字段编码解析器。
/// </summary>
internal static class UserProfileFieldCodeResolver
{
    /// <summary>
    /// 将业务模块字段编码或别名编码解析为标准字段编码。
    /// </summary>
    public static async Task<string> ResolveAsync(AppDbContext dbContext, string moduleName, string requestedFieldCode, CancellationToken cancellationToken)
    {
        UserProfileFieldAlias? alias = await dbContext.UserProfileFieldAliases
            .AsNoTracking()
            .FirstOrDefaultAsync(
                item => item.ModuleName == moduleName
                    && item.AliasCode == requestedFieldCode
                    && item.IsEnabled
                    && !item.IsDeleted,
                cancellationToken);
        return alias?.FieldCode ?? requestedFieldCode;
    }
}

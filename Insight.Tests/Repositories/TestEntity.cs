using Insight.Models.Entities;

namespace Insight.Tests.Repositories;

/// <summary>
/// 数据仓储测试实体。
/// </summary>
public class TestEntity : BaseEntity
{
    /// <summary>
    /// 实体名称。
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// 实体描述。
    /// </summary>
    public string? Description { get; set; }
}

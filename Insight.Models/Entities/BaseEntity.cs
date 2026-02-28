namespace Insight.Models.Entities
{
    /// <summary>
    /// 基础实体类，所有领域实体应继承此类。
    /// </summary>
    public abstract class BaseEntity
    {
        /// <summary>
        /// 主键标识。
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// 创建时间（UTC）。
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// 创建人标识。
        /// </summary>
        public string CreatedBy { get; set; } = string.Empty;

        /// <summary>
        /// 最后修改时间（UTC）。
        /// </summary>
        public DateTime? UpdatedAt { get; set; }

        /// <summary>
        /// 最后修改人标识。
        /// </summary>
        public string? UpdatedBy { get; set; }

        /// <summary>
        /// 是否已删除（逻辑删除）。
        /// </summary>
        public bool IsDeleted { get; set; }

        /// <summary>
        /// 删除时间（UTC）。
        /// </summary>
        public DateTime? DeletedAt { get; set; }
    }
}

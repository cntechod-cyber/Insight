namespace Insight.Models.DTOs
{
    /// <summary>
    /// 基础 DTO 类，定义所有数据传输对象的通用属性。
    /// </summary>
    public abstract class BaseDto
    {
        /// <summary>
        /// 实体标识。
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// 创建时间。
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// 创建人。
        /// </summary>
        public string CreatedBy { get; set; } = string.Empty;

        /// <summary>
        /// 最后修改时间。
        /// </summary>
        public DateTime? UpdatedAt { get; set; }

        /// <summary>
        /// 最后修改人。
        /// </summary>
        public string? UpdatedBy { get; set; }
    }
}

namespace Insight.Models.ValueObjects
{
    /// <summary>
    /// 用户/用户身份值对象。
    /// </summary>
    public record Identity(int Id, string Name, string Email)
    {
        /// <summary>
        /// 验证身份是否有效。
        /// </summary>
        /// <returns>身份是否有效</returns>
        public bool IsValid()
        {
            return Id > 0 && !string.IsNullOrWhiteSpace(Name) && !string.IsNullOrWhiteSpace(Email);
        }
    }
}

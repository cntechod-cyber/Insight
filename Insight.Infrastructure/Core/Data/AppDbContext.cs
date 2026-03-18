using Insight.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace Insight.Infrastructure.Core.Data
{
    /// <summary>
    /// 应用程序数据库上下文，管理实体与数据库的映射关系。
    /// </summary>
    public class AppDbContext : DbContext
    {
        /// <summary>
        /// 初始化数据库上下文实例。
        /// </summary>
        /// <param name="options">数据库上下文配置选项</param>
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        /// <summary>
        /// 硬件画像集合。
        /// </summary>
        public DbSet<HardwareProfile> HardwareProfiles { get; set; } = null!;

        /// <summary>
        /// 审计 Outbox 集合。
        /// </summary>
        public DbSet<AuditLogOutbox> AuditLogOutboxes { get; set; } = null!;

        /// <summary>
        /// 幂等记录集合。
        /// </summary>
        public DbSet<IdempotencyRecord> IdempotencyRecords { get; set; } = null!;

        /// <summary>
        /// 安全审计日志集合。
        /// </summary>
        public DbSet<SecurityAuditLog> SecurityAuditLogs { get; set; } = null!;

        /// <summary>
        /// 管理员密钥集合。
        /// </summary>
        public DbSet<AdminKey> AdminKeys { get; set; } = null!;

        /// <summary>
        /// 系统恢复令牌集合。
        /// </summary>
        public DbSet<RecoveryToken> RecoveryTokens { get; set; } = null!;

        /// <summary>
        /// 用户账户集合。
        /// </summary>
        public DbSet<UserAccount> UserAccounts { get; set; } = null!;

        /// <summary>
        /// 用户会话集合。
        /// </summary>
        public DbSet<UserSession> UserSessions { get; set; } = null!;

        /// <summary>
        /// 用户扩展资料字段定义集合。
        /// </summary>
        public DbSet<UserProfileFieldDefinition> UserProfileFieldDefinitions { get; set; } = null!;

        /// <summary>
        /// 用户扩展资料字段模块授权集合。
        /// </summary>
        public DbSet<UserProfileFieldGrant> UserProfileFieldGrants { get; set; } = null!;

        /// <summary>
        /// 用户扩展资料字段别名映射集合。
        /// </summary>
        public DbSet<UserProfileFieldAlias> UserProfileFieldAliases { get; set; } = null!;

        /// <summary>
        /// 用户扩展资料值集合。
        /// </summary>
        public DbSet<UserProfileValue> UserProfileValues { get; set; } = null!;

        /// <summary>
        /// 用户扩展资料值历史集合。
        /// </summary>
        public DbSet<UserProfileValueHistory> UserProfileValueHistories { get; set; } = null!;

        /// <summary>
        /// 用户扩展资料值引用集合。
        /// </summary>
        public DbSet<UserProfileValueReference> UserProfileValueReferences { get; set; } = null!;

        /// <summary>
        /// 密码重置令牌集合。
        /// </summary>
        public DbSet<PasswordResetToken> PasswordResetTokens { get; set; } = null!;

        /// <summary>
        /// 部门集合。
        /// </summary>
        public DbSet<Department> Departments { get; set; } = null!;

        /// <summary>
        /// 登录挑战集合。
        /// </summary>
        public DbSet<LoginChallenge> LoginChallenges { get; set; } = null!;

        /// <summary>
        /// 角色权限绑定集合。
        /// </summary>
        public DbSet<RolePermissionBinding> RolePermissionBindings { get; set; } = null!;

        /// <summary>
        /// 角色定义集合。
        /// </summary>
        public DbSet<RoleDefinition> RoleDefinitions { get; set; } = null!;

        /// <summary>
        /// 权限资源集合。
        /// </summary>
        public DbSet<PermissionResource> PermissionResources { get; set; } = null!;

        /// <summary>
        /// 系统保护状态集合。
        /// </summary>
        public DbSet<SystemProtectionState> SystemProtectionStates { get; set; } = null!;

        /// <summary>
        /// 系统保护状态历史集合。
        /// </summary>
        public DbSet<SystemProtectionStateHistory> SystemProtectionStateHistories { get; set; } = null!;


        /// <summary>
        /// 配置实体模型映射。
        /// </summary>
        /// <param name="modelBuilder">模型构建器</param>
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<HardwareProfile>(builder =>
            {
                builder.HasKey(entity => entity.Id);
                builder.Property(entity => entity.Fingerprint).IsRequired().HasMaxLength(128);
                builder.HasIndex(entity => entity.Fingerprint).IsUnique();
                builder.Property(entity => entity.MachineName).IsRequired().HasMaxLength(128);
                builder.Property(entity => entity.CreatedBy).HasMaxLength(64);
                builder.Property(entity => entity.UpdatedBy).HasMaxLength(64);
            });

            modelBuilder.Entity<AuditLogOutbox>(builder =>
            {
                builder.HasKey(entity => entity.Id);
                builder.Property(entity => entity.EventType).IsRequired().HasMaxLength(128);
                builder.Property(entity => entity.Payload).IsRequired();
                builder.Property(entity => entity.LastError).HasMaxLength(1024);
                builder.Property(entity => entity.CreatedBy).HasMaxLength(64);
                builder.Property(entity => entity.UpdatedBy).HasMaxLength(64);
                builder.HasIndex(entity => new { entity.Status, entity.CreatedAtUtc });
            });

            modelBuilder.Entity<IdempotencyRecord>(builder =>
            {
                builder.HasKey(entity => entity.Id);
                builder.Property(entity => entity.RequestKey).IsRequired().HasMaxLength(128);
                builder.Property(entity => entity.ResponsePayload).IsRequired();
                builder.Property(entity => entity.CreatedBy).HasMaxLength(64);
                builder.Property(entity => entity.UpdatedBy).HasMaxLength(64);
                builder.HasIndex(entity => entity.RequestKey).IsUnique();
            });

            modelBuilder.Entity<SecurityAuditLog>(builder =>
            {
                builder.HasKey(entity => entity.Id);
                builder.Property(entity => entity.EventType).IsRequired().HasMaxLength(128);
                builder.Property(entity => entity.Payload).IsRequired();
                builder.Property(entity => entity.PayloadHash).IsRequired().HasMaxLength(64);
                builder.Property(entity => entity.PreviousChainHash).IsRequired().HasMaxLength(64);
                builder.Property(entity => entity.ChainHash).IsRequired().HasMaxLength(64);
                builder.Property(entity => entity.Signature).IsRequired().HasMaxLength(64);
                builder.Property(entity => entity.SignatureAlgorithm).IsRequired().HasMaxLength(32);
                builder.Property(entity => entity.CreatedBy).HasMaxLength(64);
                builder.Property(entity => entity.UpdatedBy).HasMaxLength(64);
                builder.HasIndex(entity => entity.OutboxId).IsUnique();
                builder.HasIndex(entity => entity.ChainHash).IsUnique();
                builder.HasIndex(entity => entity.LoggedAtUtc);
                builder.HasIndex(entity => new { entity.EventType, entity.LoggedAtUtc });
            });

            modelBuilder.Entity<AdminKey>(builder =>
            {
                builder.HasKey(entity => entity.Id);
                builder.Property(entity => entity.KeyHash).IsRequired().HasMaxLength(256);
                builder.Property(entity => entity.Salt).IsRequired().HasMaxLength(128);
                builder.Property(entity => entity.CreatedBy).HasMaxLength(64);
                builder.Property(entity => entity.UpdatedBy).HasMaxLength(64);
                builder.Property(entity => entity.RevokedBy).HasMaxLength(64);
                builder.HasIndex(entity => new { entity.IsRevoked, entity.ExpiresAt });
            });

            modelBuilder.Entity<RecoveryToken>(builder =>
            {
                builder.HasKey(entity => entity.Id);
                builder.Property(entity => entity.TokenHash).IsRequired().HasMaxLength(128);
                builder.Property(entity => entity.CreatedBy).HasMaxLength(64);
                builder.Property(entity => entity.UpdatedBy).HasMaxLength(64);
                builder.Property(entity => entity.ConsumedBy).HasMaxLength(64);
                builder.HasIndex(entity => new { entity.TokenHash, entity.ConsumedAt, entity.ExpiresAt });
            });

            modelBuilder.Entity<UserAccount>(builder =>
            {
                builder.HasKey(entity => entity.Id);
                builder.Property(entity => entity.UserId).IsRequired().HasMaxLength(64);
                builder.Property(entity => entity.DisplayName).IsRequired().HasMaxLength(128);
                builder.Property(entity => entity.Email).IsRequired().HasMaxLength(256);
                builder.Property(entity => entity.PhoneNumber).HasMaxLength(32);
                builder.Property(entity => entity.AvatarUrl).HasMaxLength(512);
                builder.Property(entity => entity.Roles).IsRequired().HasMaxLength(512);
                builder.Property(entity => entity.PasswordHash).HasMaxLength(256);
                builder.Property(entity => entity.PasswordSalt).HasMaxLength(128);
                builder.Property(entity => entity.CreatedBy).HasMaxLength(64);
                builder.Property(entity => entity.UpdatedBy).HasMaxLength(64);
                builder.HasIndex(entity => entity.UserId).IsUnique();
                builder.HasIndex(entity => entity.Email).IsUnique();
                builder.HasIndex(entity => entity.DepartmentId);
            });

            modelBuilder.Entity<UserSession>(builder =>
            {
                builder.HasKey(entity => entity.Id);
                builder.Property(entity => entity.UserId).IsRequired().HasMaxLength(64);
                builder.Property(entity => entity.TokenHash).IsRequired().HasMaxLength(256);
                builder.Property(entity => entity.TokenSalt).IsRequired().HasMaxLength(128);
                builder.Property(entity => entity.SessionVersion).IsRequired().HasMaxLength(64);
                builder.Property(entity => entity.UserAgent).HasMaxLength(256);
                builder.Property(entity => entity.ClientIp).HasMaxLength(64);
                builder.Property(entity => entity.CreatedBy).HasMaxLength(64);
                builder.Property(entity => entity.UpdatedBy).HasMaxLength(64);
                builder.HasIndex(entity => entity.UserId);
                builder.HasIndex(entity => entity.TokenHash).IsUnique();
            });

            modelBuilder.Entity<UserProfileFieldDefinition>(builder =>
            {
                builder.HasKey(entity => entity.Id);
                builder.Property(entity => entity.FieldCode).IsRequired().HasMaxLength(64);
                builder.Property(entity => entity.DisplayName).IsRequired().HasMaxLength(128);
                builder.Property(entity => entity.ValueType).HasConversion<int>();
                builder.Property(entity => entity.RegexPattern).HasMaxLength(512);
                builder.Property(entity => entity.OptionItemsSerialized).HasMaxLength(2048);
                builder.Property(entity => entity.GroupName).HasMaxLength(64);
                builder.Property(entity => entity.Description).HasMaxLength(256);
                builder.Property(entity => entity.CreatedBy).HasMaxLength(64);
                builder.Property(entity => entity.UpdatedBy).HasMaxLength(64);
                builder.HasIndex(entity => entity.FieldCode).IsUnique();
            });

            modelBuilder.Entity<UserProfileFieldGrant>(builder =>
            {
                builder.HasKey(entity => entity.Id);
                builder.Property(entity => entity.ModuleName).IsRequired().HasMaxLength(64);
                builder.Property(entity => entity.FieldCode).IsRequired().HasMaxLength(64);
                builder.Property(entity => entity.CreatedBy).HasMaxLength(64);
                builder.Property(entity => entity.UpdatedBy).HasMaxLength(64);
                builder.HasIndex(entity => new { entity.ModuleName, entity.FieldCode }).IsUnique();
            });

            modelBuilder.Entity<UserProfileFieldAlias>(builder =>
            {
                builder.HasKey(entity => entity.Id);
                builder.Property(entity => entity.ModuleName).IsRequired().HasMaxLength(64);
                builder.Property(entity => entity.AliasCode).IsRequired().HasMaxLength(64);
                builder.Property(entity => entity.FieldCode).IsRequired().HasMaxLength(64);
                builder.Property(entity => entity.CreatedBy).HasMaxLength(64);
                builder.Property(entity => entity.UpdatedBy).HasMaxLength(64);
                builder.HasIndex(entity => new { entity.ModuleName, entity.AliasCode }).IsUnique();
            });

            modelBuilder.Entity<UserProfileValue>(builder =>
            {
                builder.HasKey(entity => entity.Id);
                builder.Property(entity => entity.UserId).IsRequired().HasMaxLength(64);
                builder.Property(entity => entity.FieldCode).IsRequired().HasMaxLength(64);
                builder.Property(entity => entity.Value).IsRequired().HasMaxLength(2048);
                builder.Property(entity => entity.CreatedBy).HasMaxLength(64);
                builder.Property(entity => entity.UpdatedBy).HasMaxLength(64);
                builder.HasIndex(entity => new { entity.UserId, entity.FieldCode }).IsUnique();
            });

            modelBuilder.Entity<UserProfileValueHistory>(builder =>
            {
                builder.HasKey(entity => entity.Id);
                builder.Property(entity => entity.UserId).IsRequired().HasMaxLength(64);
                builder.Property(entity => entity.FieldCode).IsRequired().HasMaxLength(64);
                builder.Property(entity => entity.Value).IsRequired().HasMaxLength(2048);
                builder.Property(entity => entity.ChangeReason).IsRequired().HasMaxLength(64);
                builder.Property(entity => entity.CreatedBy).HasMaxLength(64);
                builder.Property(entity => entity.UpdatedBy).HasMaxLength(64);
                builder.HasIndex(entity => new { entity.UserId, entity.FieldCode, entity.Version }).IsUnique();
            });

            modelBuilder.Entity<UserProfileValueReference>(builder =>
            {
                builder.HasKey(entity => entity.Id);
                builder.Property(entity => entity.ModuleName).IsRequired().HasMaxLength(64);
                builder.Property(entity => entity.UserId).IsRequired().HasMaxLength(64);
                builder.Property(entity => entity.FieldCode).IsRequired().HasMaxLength(64);
                builder.Property(entity => entity.BusinessType).IsRequired().HasMaxLength(64);
                builder.Property(entity => entity.BusinessId).IsRequired().HasMaxLength(128);
                builder.Property(entity => entity.CreatedBy).HasMaxLength(64);
                builder.Property(entity => entity.UpdatedBy).HasMaxLength(64);
                builder.HasIndex(entity => new { entity.ModuleName, entity.UserId, entity.FieldCode, entity.BusinessType, entity.BusinessId }).IsUnique();
            });

            modelBuilder.Entity<PasswordResetToken>(builder =>
            {
                builder.HasKey(entity => entity.Id);
                builder.Property(entity => entity.UserId).IsRequired().HasMaxLength(64);
                builder.Property(entity => entity.TokenHash).IsRequired().HasMaxLength(256);
                builder.Property(entity => entity.TokenSalt).IsRequired().HasMaxLength(128);
                builder.Property(entity => entity.CreatedBy).HasMaxLength(64);
                builder.Property(entity => entity.UpdatedBy).HasMaxLength(64);
                builder.HasIndex(entity => entity.UserId);
                builder.HasIndex(entity => entity.TokenHash).IsUnique();
            });

            modelBuilder.Entity<LoginChallenge>(builder =>
            {
                builder.HasKey(entity => entity.Id);
                builder.Property(entity => entity.UserId).IsRequired().HasMaxLength(64);
                builder.Property(entity => entity.TokenHash).IsRequired().HasMaxLength(256);
                builder.Property(entity => entity.CodeHash).IsRequired().HasMaxLength(256);
                builder.Property(entity => entity.CreatedBy).HasMaxLength(64);
                builder.Property(entity => entity.UpdatedBy).HasMaxLength(64);
                builder.HasIndex(entity => entity.UserId);
                builder.HasIndex(entity => entity.TokenHash).IsUnique();
            });

            modelBuilder.Entity<Department>(builder =>
            {
                builder.HasKey(entity => entity.Id);
                builder.Property(entity => entity.DepartmentCode).IsRequired().HasMaxLength(64);
                builder.Property(entity => entity.Name).IsRequired().HasMaxLength(128);
                builder.Property(entity => entity.CreatedBy).HasMaxLength(64);
                builder.Property(entity => entity.UpdatedBy).HasMaxLength(64);
                builder.HasIndex(entity => entity.DepartmentCode).IsUnique();
                builder.HasIndex(entity => entity.ParentId);
            });

            modelBuilder.Entity<RolePermissionBinding>(builder =>
            {
                builder.HasKey(entity => entity.Id);
                builder.Property(entity => entity.RoleName).IsRequired().HasMaxLength(64);
                builder.Property(entity => entity.PermissionName).IsRequired().HasMaxLength(128);
                builder.Property(entity => entity.ResourceId);
                builder.Property(entity => entity.CreatedBy).HasMaxLength(64);
                builder.Property(entity => entity.UpdatedBy).HasMaxLength(64);
                builder.HasIndex(entity => new { entity.RoleName, entity.PermissionName }).IsUnique();
                builder.HasIndex(entity => new { entity.RoleName, entity.ResourceId }).IsUnique();
                builder.HasIndex(entity => entity.ResourceId);
                builder.HasOne<PermissionResource>()
                    .WithMany()
                    .HasForeignKey(entity => entity.ResourceId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<RoleDefinition>(builder =>
            {
                builder.HasKey(entity => entity.Id);
                builder.Property(entity => entity.RoleName).IsRequired().HasMaxLength(64);
                builder.Property(entity => entity.Description).HasMaxLength(256);
                builder.Property(entity => entity.DataScope).HasConversion<int>();
                builder.Property(entity => entity.CreatedBy).HasMaxLength(64);
                builder.Property(entity => entity.UpdatedBy).HasMaxLength(64);
                builder.HasIndex(entity => entity.RoleName).IsUnique();
            });

            modelBuilder.Entity<PermissionResource>(builder =>
            {
                builder.HasKey(entity => entity.Id);
                builder.Property(entity => entity.ResourceKey).IsRequired().HasMaxLength(128);
                builder.Property(entity => entity.Name).IsRequired().HasMaxLength(128);
                builder.Property(entity => entity.DisplayName).IsRequired().HasMaxLength(256);
                builder.Property(entity => entity.Module).IsRequired().HasMaxLength(64);
                builder.Property(entity => entity.PermissionName).HasMaxLength(128);
                builder.Property(entity => entity.CreatedBy).HasMaxLength(64);
                builder.Property(entity => entity.UpdatedBy).HasMaxLength(64);
                builder.HasIndex(entity => entity.ResourceKey).IsUnique();
                builder.HasIndex(entity => new { entity.Module, entity.ResourceType });
                builder.HasIndex(entity => entity.ParentId);
                builder.HasOne<PermissionResource>()
                    .WithMany()
                    .HasForeignKey(entity => entity.ParentId)
                    .OnDelete(DeleteBehavior.Restrict);
            });

            modelBuilder.Entity<SystemProtectionState>(builder =>
            {
                builder.HasKey(entity => entity.Id);
                builder.Property(entity => entity.Name).IsRequired().HasMaxLength(32);
                builder.Property(entity => entity.Reason).IsRequired().HasMaxLength(256);
                builder.Property(entity => entity.Mode).HasConversion<int>();
                builder.Property(entity => entity.CreatedBy).HasMaxLength(64);
                builder.Property(entity => entity.UpdatedBy).HasMaxLength(64);
                builder.HasIndex(entity => entity.Name).IsUnique();
            });

            modelBuilder.Entity<SystemProtectionStateHistory>(builder =>
            {
                builder.HasKey(entity => entity.Id);
                builder.Property(entity => entity.Reason).IsRequired().HasMaxLength(256);
                builder.Property(entity => entity.ChangedBy).IsRequired().HasMaxLength(64);
                builder.Property(entity => entity.Mode).HasConversion<int>();
                builder.Property(entity => entity.CreatedBy).HasMaxLength(64);
                builder.Property(entity => entity.UpdatedBy).HasMaxLength(64);
                builder.HasIndex(entity => entity.ChangedAtUtc);
            });

            base.OnModelCreating(modelBuilder);
        }
    }
}



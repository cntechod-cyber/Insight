namespace Insight.Web.Core.Observability;

/// <summary>
/// 系统完整性检测配置选项。
/// </summary>
public sealed class SystemIntegrityOptions
{
    /// <summary>
    /// 配置节名称。
    /// </summary>
    public const string SectionName = "SystemIntegrity";

    /// <summary>
    /// 是否启用系统完整性检测。
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// 检测轮询间隔秒数。
    /// </summary>
    public int EvaluationIntervalSeconds { get; set; } = 60;

    /// <summary>
    /// 相同告警抑制窗口秒数。
    /// </summary>
    public int SuppressionWindowSeconds { get; set; } = 300;

    /// <summary>
    /// 策略文件存储路径。
    /// </summary>
    public string PolicyStoragePath { get; set; } = "App_Data/system-integrity-policy.json";

    /// <summary>
    /// 需要监控的配置节名称列表。
    /// </summary>
    public string[] ProtectedConfigurationSections { get; set; } =
    {
        "Authentication",
        "StartupSecurity",
        "SystemProtectionAutomation"
    };

    /// <summary>
    /// 需要监控的关键文件路径列表。
    /// </summary>
    public string[] ProtectedFilePaths { get; set; } =
    {
        "appsettings.json",
        "appsettings.Development.json"
    };

    /// <summary>
    /// 需要监控的关键表名称列表。
    /// </summary>
    public string[] ProtectedTables { get; set; } =
    {
        "AdminKeys",
        "RoleDefinitions",
        "RolePermissionBindings",
        "PermissionResources",
        "SystemProtectionStates"
    };

    /// <summary>
    /// 允许变更的配置节白名单。
    /// </summary>
    public string[] AllowedConfigurationChanges { get; set; } = Array.Empty<string>();

    /// <summary>
    /// 允许变更的文件白名单。
    /// </summary>
    public string[] AllowedFileChanges { get; set; } = Array.Empty<string>();

    /// <summary>
    /// 允许变更的关键表白名单。
    /// </summary>
    public string[] AllowedTableChanges { get; set; } = Array.Empty<string>();

    /// <summary>
    /// 维护窗口配置列表。
    /// </summary>
    public IntegrityMaintenanceWindowOptions[] MaintenanceWindows { get; set; } = Array.Empty<IntegrityMaintenanceWindowOptions>();
}

# 数据库迁移与回滚执行说明

## 前置条件

1. 在仓库根目录执行 `dotnet tool restore`
2. 使用 .NET 10 SDK
3. 具备对目标数据库的读写权限

## 开发环境执行

在仓库根目录执行：

```powershell
pwsh -ExecutionPolicy Bypass -File ./scripts/database/update-database.ps1 -Environment Development
```

## 指定连接串执行

```powershell
pwsh -ExecutionPolicy Bypass -File ./scripts/database/update-database.ps1 -ConnectionString "Data Source=insight.custom.db"
```

## 回滚到上一版

```powershell
pwsh -ExecutionPolicy Bypass -File ./scripts/database/rollback-database.ps1 -Environment Development
```

## 回滚到指定迁移

```powershell
pwsh -ExecutionPolicy Bypass -File ./scripts/database/rollback-database.ps1 -TargetMigration 0 -ConnectionString "Data Source=insight.custom.db"
```

## 说明

- 默认启动项目：`Insight.Web/Insight.Web.csproj`
- 默认迁移项目：`Insight.Infrastructure/Insight.Infrastructure.csproj`
- 默认上下文：`AppDbContext`
- `-TargetMigration 0` 表示回滚到初始状态

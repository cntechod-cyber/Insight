## 变更摘要

- 

## 测试与验证

- [ ] 已执行 `dotnet build`
- [ ] 已执行 `dotnet test`
- [ ] 已补充或更新相关自动化测试

## 风险与回滚

- 风险说明：
- 回滚方案：

## 核心流程专项检查（涉及核心链路时必填）

- [ ] 变更遵循 `docs/operations/core-flow-baseline.md`
- [ ] 命令处理器未直接使用 DbContext 写接口
- [ ] 命令处理器显式依赖 `IUnitOfWork`
- [ ] `ExecuteUpdateAsync` 使用符合白名单规则
- [ ] 服务目录直接写入仅出现在白名单文件
- [ ] 已通过 `CommandHandlerPersistenceConventionTests`

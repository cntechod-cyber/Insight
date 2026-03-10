# 批量授权协议（角色权限）

接口：`POST /api/v1/permissions/roles/{roleName}/batch`

## 请求字段

- `permissionNames`：权限名集合。
- `resourceKeys`：资源键集合，支持模块节点与子节点联动。
- `mode`：分配模式，支持 `replace`、`add`、`remove`。
- `inverseSelection`：是否在 `resourceKeys` 资源范围内反选。

## 语义说明

- `replace`：将角色权限替换为目标集合。
- `add`：将目标集合增量并入角色权限。
- `remove`：从角色权限中移除目标集合。
- `inverseSelection=true`：目标集合按资源范围求补集后参与 `mode` 计算。
- `inverseSelection=true` 且 `resourceKeys` 为空时，返回 `RESOURCE_SCOPE_REQUIRED`。
- `mode` 非法值不再回退，返回 `MODE_NOT_SUPPORTED`。
- `resourceKeys` 支持 `module:`、`menu:`、`button:`、`data:`、`permission:` 前缀资源。

## 资源配置说明

- 按钮/数据资源可通过 `POST /api/v1/permissions/resources` 进行配置。

## 推荐前端交互映射

- 树节点全选：传递 `resourceKeys`，`inverseSelection=false`，`mode=add`。
- 树节点反选：传递 `resourceKeys` + 当前已选权限到 `permissionNames`，`inverseSelection=true`，`mode=replace`。
- 树节点取消勾选：传递节点范围到 `resourceKeys`，`inverseSelection=false`，`mode=remove`。

## 请求示例

全量替换：

```json
{
  "permissionNames": ["users.read", "roles.read"],
  "resourceKeys": [],
  "mode": "replace",
  "inverseSelection": false
}
```

资源范围反选并覆盖：

```json
{
  "permissionNames": ["users.read"],
  "resourceKeys": ["module:UserManagement"],
  "mode": "replace",
  "inverseSelection": true
}
```

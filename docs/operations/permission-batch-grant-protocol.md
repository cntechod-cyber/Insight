# 批量授权协议（角色权限）

接口：`POST /api/v1/permissions/roles/{roleName}/batch`
配套查询：`GET /api/v1/permissions/roles/{roleName}/tree`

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
- `resourceKeys` 指向的范围未解析到任何权限时，返回 `RESOURCE_SCOPE_EMPTY`。
- `permissionNames` 包含未知权限时，优先返回 `PERMISSION_NOT_FOUND`。
- `mode` 非法值不再回退，返回 `MODE_NOT_SUPPORTED`。
- `mode` 为空字符串或空白时，默认按 `replace` 处理。
- `resourceKeys` 支持 `module:`、`menu:`、`button:`、`data:`、`permission:` 前缀资源。
- 混合输入时以 `permissionNames ∪ resourceKeys 解析结果` 作为 `mode` 计算目标集合。

## 资源配置说明

- 按钮/数据资源可通过 `POST /api/v1/permissions/resources` 进行配置。

## 推荐前端交互映射

- 首次加载：调用 `GET /api/v1/permissions/roles/{roleName}/tree`，使用节点 `selected/indeterminate` 回显勾选态。
- 树节点全选：传递 `resourceKeys`，`inverseSelection=false`，`mode=add`。
- 树节点反选：传递 `resourceKeys` + 当前已选权限到 `permissionNames`，`inverseSelection=true`，`mode=replace`。
- 树节点取消勾选：传递节点范围到 `resourceKeys`，`inverseSelection=false`，`mode=remove`。
- 节点范围无可分配权限时：提示“当前范围无可分配权限”，避免重复提交。
- 全选→反选→取消勾选序列已由后端测试回放验证，行为与映射规则一致。
- 角色树回显→提交批量授权→再次回显的一致性已由控制器契约测试验证。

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

## 错误回包示例

资源范围为空：

```json
{
  "success": false,
  "traceId": "trace-perm-batch-resource-empty",
  "error": {
    "code": "RESOURCE_SCOPE_EMPTY",
    "message": "资源范围内未找到可分配权限。"
  }
}
```

## 错误码前端提示映射

- `REQUEST_BODY_REQUIRED`：请求体为空，请刷新页面后重试。
- `MODE_NOT_SUPPORTED`：分配模式无效，请重新选择后提交。
- `RESOURCE_SCOPE_REQUIRED`：反选操作需要先选择资源范围。
- `RESOURCE_SCOPE_EMPTY`：当前范围无可分配权限，请调整勾选范围。
- `PERMISSION_NOT_FOUND`：权限项不存在，请刷新权限树后重试。

前端可直接复用常量示例（TypeScript）：

```ts
export const BATCH_GRANT_ERROR_MESSAGE_MAP: Record<string, string> = {
  REQUEST_BODY_REQUIRED: "请求体为空，请刷新页面后重试。",
  MODE_NOT_SUPPORTED: "分配模式无效，请重新选择后提交。",
  RESOURCE_SCOPE_REQUIRED: "反选操作需要先选择资源范围。",
  RESOURCE_SCOPE_EMPTY: "当前范围无可分配权限，请调整勾选范围。",
  PERMISSION_NOT_FOUND: "权限项不存在，请刷新权限树后重试。",
};
```

## 前端提示策略（按场景）

- 参数问题：`REQUEST_BODY_REQUIRED`、`MODE_NOT_SUPPORTED`，使用页面级提示并阻止重复提交。
- 范围问题：`RESOURCE_SCOPE_REQUIRED`、`RESOURCE_SCOPE_EMPTY`，在树控件附近提示并保留当前勾选状态。
- 数据一致性问题：`PERMISSION_NOT_FOUND`，提示后触发权限树刷新并引导用户重新选择。

前端可直接复用策略示例（TypeScript）：

```ts
export const BATCH_GRANT_ERROR_CATEGORY_MAP: Record<string, "request" | "scope" | "consistency"> = {
  REQUEST_BODY_REQUIRED: "request",
  MODE_NOT_SUPPORTED: "request",
  RESOURCE_SCOPE_REQUIRED: "scope",
  RESOURCE_SCOPE_EMPTY: "scope",
  PERMISSION_NOT_FOUND: "consistency",
};
```

统一展示函数示例（TypeScript）：

```ts
type BatchGrantErrorCategory = "request" | "scope" | "consistency";

type BatchGrantErrorPresentation = {
  message: string;
  category: BatchGrantErrorCategory;
  suggestRefreshTree: boolean;
  blockResubmit: boolean;
};

export function resolveBatchGrantErrorPresentation(code?: string): BatchGrantErrorPresentation {
  const normalized = (code ?? "").trim().toUpperCase();
  const message = BATCH_GRANT_ERROR_MESSAGE_MAP[normalized] ?? "授权失败，请稍后重试。";
  const category = BATCH_GRANT_ERROR_CATEGORY_MAP[normalized] ?? "request";

  return {
    message,
    category,
    suggestRefreshTree: category === "consistency",
    blockResubmit: category === "request",
  };
}
```

存在未知权限：

```json
{
  "success": false,
  "traceId": "trace-perm-batch-permission-missing",
  "error": {
    "code": "PERMISSION_NOT_FOUND",
    "message": "权限不存在。"
  }
}
```

请求体缺失：

```json
{
  "success": false,
  "traceId": "trace-perm-batch-null-body",
  "error": {
    "code": "REQUEST_BODY_REQUIRED",
    "message": "request body is required"
  }
}
```

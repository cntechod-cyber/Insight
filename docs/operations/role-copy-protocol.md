# 角色复制联动协议

接口：`POST /api/v1/roles/{roleName}/copy`

## 请求字段

- `roleName`：路径参数，源角色名称。
- `newRoleName`：目标角色名称。
- `description`：目标角色描述，为空时继承源角色描述。

## 返回语义

- 成功时返回目标角色摘要（`roleName`、`status`、`dataScope`、`description`、`createdAtUtc`）。
- 目标角色会继承源角色状态、数据范围与权限绑定。

## 错误码约定

- `ROLE_NAME_REQUIRED`：源角色或目标角色名称为空。
- `ROLE_NOT_FOUND`：源角色不存在。
- `ROLE_NAME_CONFLICT`：目标角色已存在。
- `ROLE_COPY_SAME_NAME`：源角色与目标角色相同（忽略大小写）。
- `INTERNAL_ERROR`：服务器内部错误。

## 前端联动建议

- 提交前先校验 `newRoleName` 非空，避免无效请求。
- 当返回 `ROLE_COPY_SAME_NAME` 时提示“目标角色不能与源角色同名”。
- 当返回 `ROLE_NAME_CONFLICT` 时提示“目标角色已存在，请更换名称”。
- 成功后刷新角色列表并可使用返回的 `dataScope` 回显详情。

## 错误码前端提示映射

- `ROLE_NAME_REQUIRED`：请填写目标角色名称。
- `ROLE_NOT_FOUND`：源角色不存在或已被删除。
- `ROLE_NAME_CONFLICT`：目标角色已存在，请更换名称。
- `ROLE_COPY_SAME_NAME`：目标角色不能与源角色同名。
- `INTERNAL_ERROR`：角色复制失败，请稍后重试。

前端可直接复用常量示例（TypeScript）：

```ts
export const ROLE_COPY_ERROR_MESSAGE_MAP: Record<string, string> = {
  ROLE_NAME_REQUIRED: "请填写目标角色名称。",
  ROLE_NOT_FOUND: "源角色不存在或已被删除。",
  ROLE_NAME_CONFLICT: "目标角色已存在，请更换名称。",
  ROLE_COPY_SAME_NAME: "目标角色不能与源角色同名。",
  INTERNAL_ERROR: "角色复制失败，请稍后重试。",
};
```

## 前端提示策略（按场景）

- 参数问题：`ROLE_NAME_REQUIRED`、`ROLE_COPY_SAME_NAME`，使用表单字段提示并阻止重复提交。
- 资源冲突：`ROLE_NAME_CONFLICT`，提示后保持输入焦点并建议更名。
- 数据一致性：`ROLE_NOT_FOUND`，提示后刷新角色列表并引导重新选择源角色。
- 系统异常：`INTERNAL_ERROR`，使用页面级提示并保留当前输入。

前端可直接复用策略示例（TypeScript）：

```ts
export const ROLE_COPY_ERROR_CATEGORY_MAP: Record<string, "request" | "conflict" | "consistency" | "system"> = {
  ROLE_NAME_REQUIRED: "request",
  ROLE_COPY_SAME_NAME: "request",
  ROLE_NAME_CONFLICT: "conflict",
  ROLE_NOT_FOUND: "consistency",
  INTERNAL_ERROR: "system",
};
```

统一展示函数示例（TypeScript）：

```ts
type RoleCopyErrorCategory = "request" | "conflict" | "consistency" | "system";

type RoleCopyErrorPresentation = {
  message: string;
  category: RoleCopyErrorCategory;
  suggestRefreshList: boolean;
  blockResubmit: boolean;
};

export function resolveRoleCopyErrorPresentation(code?: string): RoleCopyErrorPresentation {
  const normalized = (code ?? "").trim().toUpperCase();
  const message = ROLE_COPY_ERROR_MESSAGE_MAP[normalized] ?? "角色复制失败，请稍后重试。";
  const category = ROLE_COPY_ERROR_CATEGORY_MAP[normalized] ?? "system";

  return {
    message,
    category,
    suggestRefreshList: category === "consistency",
    blockResubmit: category === "request",
  };
}
```

## 请求示例

```json
{
  "newRoleName": "auditor-copy",
  "description": "审计角色复制"
}
```

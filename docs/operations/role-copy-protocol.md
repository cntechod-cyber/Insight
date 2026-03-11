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

## 前端联动建议

- 提交前先校验 `newRoleName` 非空，避免无效请求。
- 当返回 `ROLE_COPY_SAME_NAME` 时提示“目标角色不能与源角色同名”。
- 当返回 `ROLE_NAME_CONFLICT` 时提示“目标角色已存在，请更换名称”。
- 成功后刷新角色列表并可使用返回的 `dataScope` 回显详情。

## 请求示例

```json
{
  "newRoleName": "auditor-copy",
  "description": "审计角色复制"
}
```

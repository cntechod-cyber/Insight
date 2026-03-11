# 用户批量与导入导出协议

接口：

- `POST /api/v1/users/batch/enable`
- `POST /api/v1/users/batch/disable`
- `POST /api/v1/users/import`
- `POST /api/v1/users/import/excel`
- `GET /api/v1/users/export`

## 批量启用/禁用

请求字段：

- `userIds`：用户标识数组。

请求示例：

```json
{
  "userIds": ["u-1001", "u-1002"]
}
```

返回语义：

- 成功时返回受影响数量。

错误码约定：

- `USER_IDS_REQUIRED`：用户标识为空。

## 用户导入

请求字段：

- `users`：导入用户数组。
- `users[].userId`：用户标识。
- `users[].displayName`：显示名称。
- `users[].email`：邮箱。
- `users[].roles`：角色集合。
- `users[].phoneNumber`：手机号，可选。
- `users[].avatarUrl`：头像地址，可选。
- `users[].departmentId`：部门标识，可选。
- `users[].password`：初始密码，可选。

请求示例：

```json
{
  "users": [
    {
      "userId": "u-1001",
      "displayName": "示例用户",
      "email": "u1001@test.local",
      "roles": ["admin"],
      "phoneNumber": "13800000000",
      "departmentId": 10,
      "password": "Temp@1234"
    }
  ]
}
```

错误码约定：

- `USER_IMPORT_EMPTY`：导入用户为空。
- `USER_IMPORT_DUPLICATE_ID`：导入数据中存在重复用户标识。
- `USER_IMPORT_DUPLICATE_EMAIL`：导入数据中存在重复邮箱。
- `USER_IMPORT_USERID_CONFLICT`：用户标识已被占用。
- `USER_IMPORT_EMAIL_CONFLICT`：邮箱已被占用。
- `DEPARTMENT_NOT_FOUND`：存在无效部门。

导入说明：

- JSON 接口接受 JSON payload。
- Excel 接口接受 `multipart/form-data`，字段名 `file`。

## 用户导出

查询参数：

- `activeOnly`：仅导出启用用户。
- `departmentId`：按部门筛选。
- `keyword`：按用户标识/显示名称/邮箱模糊检索。
- `format`：导出格式，默认 `csv`；传入 `excel` 或 `xlsx` 返回 Excel 文件（`.xls`）。

返回语义：

- `csv`：UTF-8 CSV 文件，文件名 `users.csv`。
- `excel/xlsx`：XML 格式 Excel 文件，文件名 `users.xls`。

## Excel 导入模板

建议表头（大小写不敏感，顺序可调整）：

- `UserId`（必填）
- `DisplayName`（必填）
- `Email`（必填）
- `Roles`（可选，多个角色用 `|` 分隔）
- `PhoneNumber`（可选）
- `AvatarUrl`（可选）
- `DepartmentId`（可选，整数）
- `Password`（可选）

说明：

- 支持导出文件作为模板（多余列会被忽略）。
- 行数据缺少必填字段时返回 `USER_IMPORT_ROWS_INVALID`。

Excel 导入错误码：

- `IMPORT_FILE_REQUIRED`：未上传文件。
- `IMPORT_FILE_INVALID`：文件格式无法解析。
- `USER_IMPORT_HEADERS_INVALID`：缺少必填表头。
- `USER_IMPORT_ROWS_INVALID`：存在必填字段缺失或字段值非法。

## ADDED Requirements

### Requirement: REQ-AUTH-014 后台用户列表查询

系统 MUST 提供 `GET /api/admin/users` 后台用户列表接口，仅允许账户状态正常且持有 `RBAC_MANAGE` 权限的调用者访问；拒绝时 MUST 返回 403 并写入失败审计（`ModuleCode = RBAC`、`ActionCode = ACCESS_DENIED`、`ResourceType = USER`、`ActionResult = Failure`）。接口 MUST 支持分页、关键字搜索、账户状态筛选与白名单排序，非法参数 MUST 返回 400；列表项中的登录身份 MUST 仅返回脱敏值。

#### Scenario: 管理员查询用户列表

- **GIVEN** 管理员持有启用角色 `PLATFORM_ADMIN`（含 `RBAC_MANAGE` 权限），平台存在多个用户
- **WHEN** 调用 `GET /api/admin/users?pageNumber=1&pageSize=20`
- **THEN** 返回 200 与分页结果，包含用户总数与用户项
- **AND** 用户项包含用户 ID、用户编号、昵称、账户状态、脱敏登录身份、后台角色编码、注册时间、最近登录时间与更新时间
- **AND** 登录身份不返回明文、密文或摘要

#### Scenario: 按完整手机号精确检索用户

- **GIVEN** 某用户绑定登录身份手机号 `13911112222`
- **WHEN** 管理员以 `keyword=13911112222` 查询
- **THEN** 返回该用户且身份值展示为 `139****2222`
- **WHEN** 管理员以不完整片段 `1391111` 查询
- **THEN** 不因手机号命中该用户

#### Scenario: 按状态筛选与排序

- **GIVEN** 平台存在正常与禁用状态的用户
- **WHEN** 管理员按 `userStatus=2` 筛选并按 `createdAt` 排序
- **THEN** 仅返回禁用状态用户且按指定方向有序
- **AND** 未指定排序时默认按 `id desc` 排列

#### Scenario: 无权限或未认证访问被拒绝

- **GIVEN** 调用者为平台审核员或普通用户（无 `RBAC_MANAGE`）
- **WHEN** 调用 `GET /api/admin/users`
- **THEN** 返回 403「无权查询后台用户列表。」
- **AND** 写入一条失败审计记录
- **GIVEN** 调用者未携带有效令牌
- **WHEN** 调用 `GET /api/admin/users`
- **THEN** 返回 401

#### Scenario: 非法排序或分页参数

- **GIVEN** 管理员已登录
- **WHEN** 传入不在白名单的 `sortBy`（白名单：`id`、`userNo`、`nickname`、`userStatus`、`createdAt`、`lastLoginAt`、`updatedAt`）
- **THEN** 返回 400 与明确错误信息
- **WHEN** 传入超出范围的 `pageSize`（允许 1–100）或小于 1 的 `pageNumber`
- **THEN** 返回 400 与明确错误信息

## ADDED Requirements

### Requirement: REQ-AUTH-017 后台管理专用登录

系统 MUST 提供后台管理专用登录接口 `POST /api/auth/admin/login`，请求体与响应结构分别沿用 `LoginRequest` 与 `AuthTokenResponse`，身份定位口径（`ProviderCode + ProviderAppScope + IdentityValueHash`）与普通登录一致。

除账户存在且状态正常外，该接口 MUST 要求账号至少通过一个启用状态的后台角色获得一个启用状态的权限（`UserRoles → Roles(IsEnabled=Enabled) → RolePermissions → Permissions(IsEnabled=true)`）。不满足时 MUST 返回 403 且 MUST NOT 创建登录会话或更新用户登录时间。普通登录接口 `POST /api/auth/login` 的行为 MUST 保持不变。

#### Scenario: 管理员通过后台登录接口登录

- **GIVEN** 账号状态正常且持有启用角色 `PLATFORM_ADMIN`（或 `PLATFORM_AUDITOR`）及对应启用权限
- **WHEN** 调用 `POST /api/auth/admin/login` 提交该账号的登录身份
- **THEN** 返回 200 与访问令牌、刷新令牌、用户信息
- **AND** 创建登录会话记录

#### Scenario: 无后台权限的普通账号被拒绝

- **GIVEN** 账号状态正常但未持有任何后台角色或有效权限
- **WHEN** 调用 `POST /api/auth/admin/login` 提交该账号的登录身份
- **THEN** 返回 403，提示当前账号不具备后台管理权限
- **AND** 不创建登录会话记录，不更新用户最后登录时间
- **AND** 该账号仍可通过 `POST /api/auth/login` 正常登录

#### Scenario: 账户不可用或身份不存在

- **GIVEN** 身份不存在，或账号处于禁用/注销状态
- **WHEN** 调用 `POST /api/auth/admin/login`
- **THEN** 返回 400 与明确错误信息
- **AND** 不创建登录会话记录

#### Scenario: 角色或权限失效后拒绝后台登录

- **GIVEN** 账号原本持有后台角色，但其全部启用角色被禁用，或其全部权限被禁用
- **WHEN** 调用 `POST /api/auth/admin/login`
- **THEN** 返回 403 且不签发令牌

#### Scenario: 普通登录入口不受影响

- **GIVEN** 管理员账号或普通账号
- **WHEN** 调用 `POST /api/auth/login`
- **THEN** 原有登录校验与令牌签发行为保持不变

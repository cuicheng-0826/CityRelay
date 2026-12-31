## ADDED Requirements

### Requirement: REQ-AUTH-015 后台用户账户状态变更

系统 MUST 提供 `PUT /api/admin/users/{userId}/status` 后台用户账户状态变更接口，仅允许账户状态正常且持有 `RBAC_MANAGE` 权限的调用者访问；拒绝时 MUST 返回 403 并写入失败审计（`ModuleCode = RBAC`、`ActionCode = ACCESS_DENIED`、`ResourceType = USER`、`ActionResult = Failure`）。接口 MUST 支持禁用（2）、恢复正常（1）与代用户注销（3），MUST 校验 `rowVersion` 并发令牌；成功变更 MUST 刷新 `Users.UpdatedAt` 并写入 `USER_STATUS_CHANGE` 成功审计；禁用与注销 MUST 撤销目标用户全部未撤销会话。

#### Scenario: 禁用并恢复正常用户账户

- **GIVEN** 管理员持有 `RBAC_MANAGE` 权限，目标用户状态为正常且存在有效登录会话
- **WHEN** 调用 `PUT /api/admin/users/{userId}/status?targetStatus=2&rowVersion=...`
- **THEN** 返回 204，目标用户状态变为禁用、`UpdatedAt` 刷新
- **AND** 该用户全部未撤销会话被置为已撤销
- **AND** 写入一条 `RBAC` / `USER_STATUS_CHANGE` / `USER` 成功审计（`ActorType = PlatformAdmin`）
- **WHEN** 以新 `rowVersion` 调用 `targetStatus=1`
- **THEN** 返回 204，目标用户恢复为正常状态

#### Scenario: 代用户注销账户

- **GIVEN** 管理员持有 `RBAC_MANAGE` 权限，目标用户状态为正常或禁用且存在有效登录会话与登录身份绑定
- **WHEN** 调用 `PUT /api/admin/users/{userId}/status?targetStatus=3&rowVersion=...`
- **THEN** 返回 204，目标用户状态变为已注销、`UpdatedAt` 刷新
- **AND** 该用户全部未撤销会话被置为已撤销，登录身份绑定保留
- **AND** 写入一条 `RBAC` / `USER_STATUS_CHANGE` / `USER` 成功审计，摘要包含「后台注销用户账户」
- **GIVEN** 目标用户状态为已注销
- **WHEN** 再次调用 `targetStatus=3` 或 `targetStatus=1`
- **THEN** 返回 400「已注销用户不能变更状态。」
- **WHEN** 该用户持既有访问令牌请求受保护接口
- **THEN** 返回 401「账户已被禁用或注销。」
- **WHEN** 该用户提交登录或以原登录身份重新注册
- **THEN** 登录返回 400「当前账户已被禁用或注销，无法登录。」，注册返回 400「该登录身份已存在，不能重复注册。」

#### Scenario: 目标状态与当前一致时幂等返回

- **GIVEN** 目标用户当前状态为禁用
- **WHEN** 管理员再次调用 `targetStatus=2`
- **THEN** 返回 204，不刷新 `UpdatedAt`、不重复写入审计

#### Scenario: 禁止禁用或注销当前登录账户与已注销用户

- **GIVEN** 管理员尝试对自身账户调用 `targetStatus=2`
- **THEN** 返回 400「不能禁用当前登录的账户。」
- **GIVEN** 管理员尝试对自身账户调用 `targetStatus=3`
- **THEN** 返回 400「不能注销当前登录的账户。」
- **GIVEN** 目标用户状态为已注销
- **THEN** 返回 400「已注销用户不能变更状态。」
- **GIVEN** 目标用户不存在
- **THEN** 返回 404「用户不存在。」

#### Scenario: 无权限或操作人不可用

- **GIVEN** 调用者为平台审核员或普通用户（无 `RBAC_MANAGE`）
- **WHEN** 调用该接口
- **THEN** 返回 403「无权变更用户账户状态。」
- **AND** 写入一条 `ACCESS_DENIED` 失败审计（`ResourceId` 为目标用户 ID）
- **GIVEN** 调用者账户已禁用
- **THEN** 返回 400「操作人账户不可用。」

#### Scenario: 非法参数与并发冲突

- **GIVEN** 管理员已登录
- **WHEN** `targetStatus` 为非法枚举值
- **THEN** 返回 400
- **WHEN** `rowVersion` 为空
- **THEN** 返回 400
- **WHEN** `rowVersion` 已过期
- **THEN** 返回 409

#### Scenario: 禁用后令牌与登录立即失效

- **GIVEN** 某用户已被后台禁用
- **WHEN** 该用户携带既有访问令牌请求受保护接口
- **THEN** 返回 401「账户已被禁用或注销。」
- **WHEN** 该用户提交登录
- **THEN** 返回 400「当前账户已被禁用或注销，无法登录。」
- **WHEN** 管理员恢复其账户后重新登录
- **THEN** 登录成功

## ADDED Requirements

### Requirement: REQ-ADMIN-FE-001 后台管理入口按权限码可见

前端 MUST 在登录后加载当前用户的有效后台权限码集合（`GET /api/rbac/me/permissions`），并据此控制后台管理菜单与子菜单的可见性：审核管理需任一 `VEHICLE_AUDIT`、`DRIVER_AUDIT`（2027-01-01 起移除货源审核入口，见 `changes/freight-publishing-adjust/`）；角色权限需 `RBAC_MANAGE`；系统配置需 `SYSTEM_CONFIG_MANAGE`；审计日志需 `AUDIT_LOG_VIEW`。无任何后台权限时 MUST NOT 展示后台管理菜单。前端隐藏入口 MUST NOT 替代后端授权判定。

#### Scenario: 普通用户不展示后台菜单

- **GIVEN** 当前用户没有任何后台权限码
- **WHEN** 登录后打开侧边菜单
- **THEN** 不展示「后台管理」子菜单

#### Scenario: 审核员仅展示授权子菜单

- **GIVEN** 当前用户持有平台审核员角色（含车辆审核、司机审核、成交、审计日志、文件权限，不含角色权限与系统配置）
- **WHEN** 登录后打开后台管理子菜单
- **THEN** 展示「审核管理」与「审计日志」，不展示「角色权限」与「系统配置」

#### Scenario: 无权限直接访问后台页面

- **GIVEN** 当前用户无对应权限码
- **WHEN** 直接访问 `/admin/rbac`
- **THEN** 页面展示无权限提示且不发起角色列表请求

### Requirement: REQ-ADMIN-FE-002 审核管理页面

前端 MUST 提供审核管理页面，按权限码展示车辆审核、司机审核标签页（2027-01-01 起不再包含货源审核标签页），并展示需 `VEHICLE_AUDIT` 的车辆证件审核标签页（见 `changes/vehicle-certificate-audit/`）。每个标签页 MUST 分页展示待审核列表，并支持审核通过与审核拒绝；拒绝 MUST 要求填写审核意见；审核处理 MUST 原样回传列表项的 `rowVersion`。司机审核面板 MUST 支持对司机执行平台侧禁用与恢复正常。

#### Scenario: 车辆证件审核标签页

- **GIVEN** 当前用户持有 `VEHICLE_AUDIT`
- **WHEN** 打开 `/admin/audits`
- **THEN** 展示「车辆审核」与「车辆证件审核」标签页
- **WHEN** 在「车辆证件审核」标签页点击通过或拒绝并确认
- **THEN** 前端调用 `/api/vehicle-certificates/{certificateId}/approve` 或 `/reject` 并携带该证件 `rowVersion`

#### Scenario: 审核通过车辆

- **GIVEN** 当前用户持有 `VEHICLE_AUDIT` 且存在待审核车辆
- **WHEN** 用户点击通过并确认
- **THEN** 前端调用 `POST /api/vehicle-audits/{vehicleId}/approve` 并携带该车辆 `rowVersion`
- **AND** 成功后刷新待审核列表

#### Scenario: 拒绝未填写意见被拦截

- **GIVEN** 当前用户打开审核拒绝弹窗
- **WHEN** 未填写审核意见即确认
- **THEN** 前端提示必须填写审核意见且不发起请求

#### Scenario: 平台侧禁用司机

- **GIVEN** 当前用户持有 `DRIVER_AUDIT` 且司机状态为正常
- **WHEN** 用户在司机审核面板确认禁用该司机
- **THEN** 前端调用 `PUT /api/drivers/{driverId}/platform-status` 携带 `targetStatus=2` 与该司机 `rowVersion`

### Requirement: REQ-ADMIN-FE-003 角色权限管理页面

前端 MUST 提供角色权限管理页面（需 `RBAC_MANAGE`），包含角色管理、权限管理、用户角色三个标签页。角色 MUST 支持新建、编辑名称与说明、启用/禁用与分配/撤销权限；权限 MUST 支持新建、编辑与启用/禁用；用户角色 MUST 支持按用户 ID 查询、分配与撤销。写操作 MUST 使用后端要求的并发令牌（`rowVersion` 或角色状态请求体）。

#### Scenario: 创建角色

- **GIVEN** 当前用户持有 `RBAC_MANAGE`
- **WHEN** 用户在角色管理页填写角色编码、名称并保存
- **THEN** 前端调用 `POST /api/rbac/roles` 并刷新角色列表

#### Scenario: 撤销角色权限

- **GIVEN** 角色已分配某权限
- **WHEN** 用户在分配权限弹窗中确认撤销该权限
- **THEN** 前端调用 `DELETE /api/rbac/roles/{roleId}/permissions/{permissionId}` 并刷新已分配状态

#### Scenario: 为用户分配角色

- **GIVEN** 用户查询到目标用户的后台角色列表
- **WHEN** 用户选择角色并点击分配
- **THEN** 前端调用 `POST /api/rbac/users/{userId}/roles` 并刷新该用户角色列表

### Requirement: REQ-ADMIN-FE-004 系统配置管理页面

前端 MUST 提供系统配置管理页面（需 `SYSTEM_CONFIG_MANAGE`），支持按配置分组、关键字与启用状态筛选分页，支持新建配置与编辑配置（含启用状态）；编辑 MUST 回传 `rowVersion`。

#### Scenario: 编辑系统配置

- **GIVEN** 当前用户持有 `SYSTEM_CONFIG_MANAGE` 且存在系统配置
- **WHEN** 用户修改配置值、分组或启用状态并保存
- **THEN** 前端调用 `PUT /api/system-configs/{configurationId}` 并携带该配置 `rowVersion`
- **AND** 成功后刷新列表

### Requirement: REQ-ADMIN-FE-005 审计日志查询页面

前端 MUST 提供审计日志查询页面（需 `AUDIT_LOG_VIEW`），支持按链路标识、操作人 ID、操作人类型、模块编码、操作编码、资源类型、资源标识、操作结果与发生时间范围筛选并分页展示；点击详情 MUST 展示单条日志完整字段。时间范围筛选 MUST 以 UTC ISO 时间提交后端。

#### Scenario: 按结果与时间筛选

- **GIVEN** 当前用户持有 `AUDIT_LOG_VIEW`
- **WHEN** 用户选择「失败」并设置发生时间范围后查询
- **THEN** 前端调用 `GET /api/audit-logs` 携带 `actionResult=2` 与 `createdFrom`、`createdTo`（UTC ISO）

#### Scenario: 查看日志详情

- **GIVEN** 审计日志列表已加载
- **WHEN** 用户点击某行「详情」
- **THEN** 弹窗展示日志 ID、链路标识、操作人、模块/操作、资源、结果、客户端 IP、User-Agent 与操作摘要

### Requirement: REQ-ADMIN-FE-006 当前用户有效权限码查询接口

后端 MUST 提供 `GET /api/rbac/me/permissions`，返回当前用户经启用状态后台角色获得的启用状态权限码集合。该接口 MUST 要求已认证且账户状态正常，MUST NOT 要求 `RBAC_MANAGE`，且 MUST NOT 写入审计日志。

#### Scenario: 管理员获得全部权限码

- **GIVEN** 用户持有启用的平台管理员角色
- **WHEN** 调用 `GET /api/rbac/me/permissions`
- **THEN** 返回 200，`permissionCodes` 包含全部 8 个默认权限码

#### Scenario: 禁用角色或权限后不再返回

- **GIVEN** 用户的角色被禁用，或角色关联的某权限被禁用
- **WHEN** 调用 `GET /api/rbac/me/permissions`
- **THEN** 被禁用角色不再贡献权限；被禁用权限不在返回集合中

#### Scenario: 账户状态异常被拒绝

- **GIVEN** 用户已被禁用或不存在
- **WHEN** 调用 `GET /api/rbac/me/permissions`
- **THEN** 不返回权限码集合（账户状态中间件返回 401，服务层抛出异常）

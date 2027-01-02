# 角色与权限规格

## Purpose

本模块负责平台后台角色与权限管理。角色权限模块只用于后台管理权限；货主和司机是业务身份，不属于后台角色体系；资源归属权限由业务服务层校验，不通过 RBAC 关联表替代。

涉及数据库表：DB03.Roles、DB03.Permissions、DB03.UserRoles、DB03.RolePermissions。

## Requirements

### Requirement: REQ-RBAC-001 角色管理

系统MUST支持后台角色。

角色具有角色编号、角色名称、角色状态、创建时间、更新时间。角色编号MUST唯一。

#### Scenario: 创建后台角色

- **WHEN** 管理员创建后台角色并填写角色编号、名称与状态
- **THEN** 系统保存角色记录并写入创建时间与更新时间
- **AND** 角色可用于后续的用户角色分配

#### Scenario: 角色编号重复

- **GIVEN** 已存在角色编号为 ADMIN 的角色
- **WHEN** 使用相同角色编号再次创建角色
- **THEN** 系统拒绝创建
- **AND** 既有角色不受影响

### Requirement: REQ-RBAC-002 权限管理

系统MUST支持权限定义。权限应能够标识具体后台操作或资源管理能力，权限编码MUST唯一。

#### Scenario: 定义权限

- **WHEN** 管理员定义标识某一后台操作能力的权限
- **THEN** 系统保存权限记录及其唯一权限编码
- **AND** 该权限可用于角色权限分配

#### Scenario: 权限编码重复

- **GIVEN** 已存在权限编码为 DRIVER_AUDIT 的权限
- **WHEN** 使用相同权限编码再次定义权限
- **THEN** 系统拒绝创建
- **AND** 既有权限不受影响

### Requirement: REQ-RBAC-003 用户角色关联

系统MUST支持将后台角色分配给用户。UserRoles MUST限制同一用户与同一角色重复关联，唯一维度为 UserId + RoleId。

#### Scenario: 分配后台角色

- **WHEN** 管理员将某个后台角色分配给用户
- **THEN** 系统创建用户角色关联记录
- **AND** 该用户此后可参与后台权限判断

#### Scenario: 重复分配同一角色

- **GIVEN** 用户与某角色已存在关联记录
- **WHEN** 再次为同一用户分配同一角色
- **THEN** 系统拒绝重复关联
- **AND** 保持 UserId + RoleId 唯一

### Requirement: REQ-RBAC-004 角色权限关联

系统MUST支持为角色分配权限。RolePermissions MUST限制同一角色与同一权限重复关联，唯一维度为 RoleId + PermissionId。

#### Scenario: 为角色分配权限

- **WHEN** 管理员为某角色分配一项权限
- **THEN** 系统创建角色权限关联记录
- **AND** 持有该角色的用户获得对应权限

#### Scenario: 重复分配同一权限

- **GIVEN** 角色与某权限已存在关联记录
- **WHEN** 再次为同一角色分配同一权限
- **THEN** 系统拒绝重复关联
- **AND** 保持 RoleId + PermissionId 唯一

### Requirement: REQ-RBAC-005 权限判断

后台操作MUST同时满足：用户账户状态允许、用户具有有效后台角色、角色状态有效、角色具有对应权限、目标资源符合业务访问条件。

#### Scenario: 权限齐备时放行

- **GIVEN** 用户账户状态有效、持有启用状态的角色，且该角色拥有目标操作权限
- **WHEN** 用户执行该后台操作
- **THEN** 系统允许操作并继续执行业务访问条件校验

#### Scenario: 权限缺失时拒绝

- **GIVEN** 用户未持有目标操作对应的角色或权限
- **WHEN** 用户执行该后台操作
- **THEN** 系统拒绝操作
- **AND** 不返回该操作的业务数据

### Requirement: REQ-RBAC-006 关联撤销

UserRoles MUST 只保留当前关系，撤销用户角色时删除当前关联。RolePermissions MUST 只保留当前关系，撤销角色权限时删除当前关联。相关重要操作通过 AuditLogs 记录。

#### Scenario: 撤销用户角色

- **WHEN** 管理员撤销某用户的角色分配
- **THEN** 系统删除当前用户角色关联
- **AND** 记录审计日志
- **AND** 该用户不再具备该角色对应的权限

#### Scenario: 撤销角色权限

- **WHEN** 管理员撤销某角色的权限分配
- **THEN** 系统删除当前角色权限关联
- **AND** 记录审计日志

### Requirement: REQ-RBAC-007 禁用处理

用户、角色或权限被禁用时，系统 MUST 保留已有关系记录，MUST NOT 让其参与有效权限判断，也 MUST NOT 因为禁用操作级联删除关联。

#### Scenario: 禁用角色后权限失效

- **GIVEN** 用户通过某启用角色获得后台权限
- **WHEN** 该角色被禁用
- **THEN** 用户不再通过该角色获得任何权限
- **AND** 用户角色关联记录仍然保留

#### Scenario: 禁用用户后权限失效

- **GIVEN** 用户已持有后台角色
- **WHEN** 该用户账户被禁用
- **THEN** 该用户不再通过任何角色获得权限
- **AND** 角色权限关联记录仍然保留

### Requirement: REQ-RBAC-008 资源归属

货主只能访问自己的货源，司机只能操作自己的报价。上述规则MUST由业务服务层执行，不能仅依赖后台角色权限。

#### Scenario: 货主访问他人货源

- **GIVEN** 货主 A 发布货源
- **WHEN** 货主 B 尝试操作该货源
- **THEN** 业务服务层拒绝操作
- **AND** 即使 B 具备后台权限也MUST NOT绕过归属校验

#### Scenario: 司机操作他人报价

- **GIVEN** 司机 A 提交报价
- **WHEN** 司机 B 尝试修改或撤回该报价
- **THEN** 业务服务层拒绝操作
- **AND** 报价归属保持不变

### Requirement: REQ-RBAC-009 权限码清单

后台操作授权 MUST 以 `Permissions.PermissionCode` 为判定依据，一期固定使用 8 个模块级权限码：`VEHICLE_AUDIT`、`DRIVER_AUDIT`、`FREIGHT_AUDIT`、`DEAL_MANAGE`、`FILE_MANAGE`、`SYSTEM_CONFIG_MANAGE`、`AUDIT_LOG_VIEW`、`RBAC_MANAGE`。权限码格式 MUST 为大写字母、数字与下划线且以大写字母开头，权限编码全局唯一。

#### Scenario: 权限码作为唯一授权标识

- **GIVEN** 系统已初始化全部 8 个权限码
- **WHEN** 后台服务判定操作人是否可执行某后台操作
- **THEN** 判定 MUST 匹配目标操作的权限码
- **AND** MUST NOT 仅凭角色编码放行

#### Scenario: 非法权限编码被拒绝

- **WHEN** 通过管理接口创建编码不符合格式（含小写字母、空格或非字母开头）的权限
- **THEN** 系统拒绝创建并返回参数错误

### Requirement: REQ-RBAC-010 内置角色与默认权限映射

系统 MUST 内置两个系统角色：`PLATFORM_ADMIN`（平台管理员）与 `PLATFORM_AUDITOR`（平台审核员），二者 `IsSystem = true` 且默认启用。`PLATFORM_ADMIN` 默认拥有全部 8 个权限码；`PLATFORM_AUDITOR` 默认拥有 `VEHICLE_AUDIT`、`DRIVER_AUDIT`、`FREIGHT_AUDIT`、`DEAL_MANAGE`、`FILE_MANAGE`、`AUDIT_LOG_VIEW`，MUST NOT 拥有 `SYSTEM_CONFIG_MANAGE` 与 `RBAC_MANAGE`。

#### Scenario: 默认权限映射写入

- **GIVEN** 空库首次启动
- **WHEN** 执行角色与权限初始化种子
- **THEN** `PLATFORM_ADMIN` 关联 8 个权限码
- **AND** `PLATFORM_AUDITOR` 关联 6 个权限码（不含系统配置管理与角色权限管理）

#### Scenario: 自定义角色不自动获得权限

- **WHEN** 管理员创建新的自定义角色
- **THEN** 角色初始状态为启用且 `IsSystem = false`
- **AND** 该角色默认不关联任何权限，须由管理员显式分配

### Requirement: REQ-RBAC-011 启动幂等种子与首个管理员授予

应用启动时 MUST 幂等补齐缺失的默认角色、默认权限与默认映射，重复执行 MUST NOT 产生重复记录或重复审计。默认映射仅在角色首次创建时写入；管理员后续撤销的默认权限 MUST NOT 在重启时被自动回填。系统 MUST 支持配置项 `Rbac:BootstrapAdminUserIds`（环境变量 `Rbac__BootstrapAdminUserIds`）指定首个管理员用户，种子为其中存在且未持有 `PLATFORM_ADMIN` 的用户授予该角色，并以 `ActorType = 3`（系统）写入审计日志。

#### Scenario: 重复启动幂等

- **GIVEN** 数据库已完成一次种子初始化
- **WHEN** 应用再次启动执行种子
- **THEN** 角色、权限与映射记录数量不增加
- **AND** 不新增审计日志

#### Scenario: 已撤销的默认权限不被回填

- **GIVEN** 管理员撤销了 `PLATFORM_AUDITOR` 的 `FILE_MANAGE` 权限
- **WHEN** 应用重启执行种子
- **THEN** 该映射保持撤销状态

#### Scenario: 配置指定首个管理员

- **GIVEN** 配置项包含一个已存在且未持有管理员角色的用户 ID
- **WHEN** 应用启动执行种子
- **THEN** 该用户被授予 `PLATFORM_ADMIN` 角色
- **AND** 写入一条 `ActorType = 3`、`ModuleCode = RBAC`、`ActionCode = USER_ROLE_ASSIGN` 的审计日志
- **AND** 重复启动不重复授予、不重复写审计

### Requirement: REQ-RBAC-012 角色与权限管理接口

系统 MUST 提供后台角色与权限管理接口。所有管理操作 MUST 要求操作人账户状态正常且持有 `RBAC_MANAGE` 权限；拒绝时 MUST 写入 `ModuleCode = RBAC` 的失败审计并返回 403。管理接口 MUST 覆盖：角色查询/创建/修改（名称与说明）/启停、权限清单查询（按模块筛选）/创建/修改/启停、角色权限查询/分配/撤销、用户后台角色查询/分配/撤销。重复创建或重复分配 MUST 被拒绝；角色修改与启停 MUST 校验 `RowVersion` 乐观并发；全部成功写操作 MUST 写入审计日志。

#### Scenario: 缺失 RBAC_MANAGE 被拒绝

- **GIVEN** 调用者持有默认 `PLATFORM_AUDITOR` 角色（不含 `RBAC_MANAGE`）
- **WHEN** 调用者调用角色查询或创建接口
- **THEN** 接口返回 403 且不返回管理数据
- **AND** 写入一条 `ActionResult = Failure` 的审计日志
- **AND** 角色/权限数据不发生变更

#### Scenario: 重复分配被拒绝

- **GIVEN** 用户已持有某角色，或角色已关联某权限
- **WHEN** 管理员再次分配同一角色或权限
- **THEN** 系统拒绝并保持原关联记录不变

#### Scenario: 并发修改被拒绝

- **GIVEN** 管理员读取角色后，该角色已被其他操作修改导致 `RowVersion` 变化
- **WHEN** 管理员使用旧 `RowVersion` 提交修改或启停
- **THEN** 系统拒绝本次提交并提示刷新后重试
- **AND** 不写入成功审计

### Requirement: REQ-RBAC-013 审核与成交处置的权限码判定

车辆审核、司机审核、司机证件审核、货源审核与成交处置（确认解除、拒绝解除、管理员取消）接口 MUST 按对应权限码判定：车辆审核 `VEHICLE_AUDIT`、司机与司机证件审核 `DRIVER_AUDIT`、货源审核 `FREIGHT_AUDIT`、成交处置 `DEAL_MANAGE`。待审核列表查询 MUST 与对应审核操作使用同一权限码。权限不足 MUST 拒绝并写入 `ActionCode = ACCESS_DENIED` 的失败审计；资源归属 MUST 仍由业务服务独立校验。

#### Scenario: 审核员按默认映射放行

- **GIVEN** 调用者持有默认 `PLATFORM_AUDITOR` 角色
- **WHEN** 调用者查询待审核列表或执行审核、成交处置操作
- **THEN** 系统放行并继续执行原有业务校验

#### Scenario: 撤销权限码后拒绝

- **GIVEN** 角色被撤销 `DEAL_MANAGE` 权限（或该权限被禁用）
- **WHEN** 持有该角色的用户调用成交处置接口
- **THEN** 系统拒绝并返回 403
- **AND** 业务状态保持不变
- **AND** 写入一条 `ActionCode = ACCESS_DENIED` 的失败审计

### Requirement: REQ-RBAC-014 平台侧司机状态处置

系统 MUST 提供平台侧司机档案状态变更入口，仅支持禁用（`Disabled`）与恢复正常（`Normal`），MUST 要求操作人持有 `DRIVER_AUDIT` 权限并校验 `RowVersion`。用户侧原有自助状态变更 MUST 继续拒绝禁用与恢复正常。成功处置 MUST 写入 `ActionCode = DRIVER_STATUS_CHANGE`、`ResourceType = DRIVER` 的审计日志。

#### Scenario: 审核员禁用司机档案

- **GIVEN** 操作人持有 `DRIVER_AUDIT` 权限且司机档案当前状态为正常
- **WHEN** 操作人提交禁用请求并携带有效 `RowVersion`
- **THEN** 司机档案状态变为禁用
- **AND** 写入成功审计日志，操作人类型为平台后台管理员

#### Scenario: 无权限或非法目标状态被拒绝

- **GIVEN** 操作人未持有 `DRIVER_AUDIT` 权限
- **WHEN** 操作人提交禁用请求
- **THEN** 系统拒绝并写入 `DRIVER` 模块失败审计
- **AND** 任何操作人提交除禁用/恢复正常以外的目标状态 MUST 被拒绝

### Requirement: REQ-RBAC-015 后台接口权限收紧与拒绝审计

系统 MUST 按权限码收紧既有后台接口：系统配置查询与写入 MUST 仅 `SYSTEM_CONFIG_MANAGE` 放行（`PLATFORM_AUDITOR` 不再可查询配置）；文件元数据、列表与内容访问 MUST 要求上传者本人或 `FILE_MANAGE`；删除他人文件 MUST 同时满足持有启用 `PLATFORM_ADMIN` 角色与 `FILE_MANAGE` 权限；审计日志查询 MUST 要求 `AUDIT_LOG_VIEW`。任一权限码判定失败 MUST 写入失败审计后拒绝。

#### Scenario: 审核员不再可查询系统配置

- **GIVEN** 调用者仅持有默认 `PLATFORM_AUDITOR` 角色
- **WHEN** 调用者调用系统配置详情或列表接口
- **THEN** 系统拒绝并返回 403

#### Scenario: 文件删除双重条件

- **GIVEN** 调用者持有 `FILE_MANAGE` 但未持有启用 `PLATFORM_ADMIN` 角色（或反之）
- **WHEN** 调用者删除他人上传的文件
- **THEN** 系统拒绝并写入文件删除失败审计
- **AND** 仅当两个条件同时满足时删除成功

## 数据约束

- UserRoles 唯一索引：UserId、RoleId。
- RolePermissions 唯一索引：RoleId、PermissionId。
- 外键删除默认 NO ACTION。
- 禁用不等于删除关联。

## 安全要求

- 后台接口MUST执行权限检查。
- MUST NOT客户端自行声明管理员权限。
- 角色权限变更MUST记录审计日志。
- 权限缓存MUST考虑角色和权限状态变化。

## 验收标准

- 能够创建后台角色。
- 能够创建权限。
- 能够分配角色。
- 能够分配权限。
- 重复关联被唯一约束拦截。
- 禁用角色后权限不再生效。
- 撤销关联后权限不再生效。
- 普通货主和司机不能仅凭业务身份访问后台接口。
- 业务资源归属校验独立有效。

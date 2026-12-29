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

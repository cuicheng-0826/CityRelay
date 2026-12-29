# 账户与身份认证规格

## Purpose

本模块负责个人用户账户、登录身份和登录会话管理，建立统一个人账户体系，为货主、司机和后台管理人员提供身份认证基础。同一个个人用户可以同时具备货主和司机业务身份。

涉及数据库表：DB01.Users、DB01.UserIdentities、DB01.UserSessions。

## Requirements

### Requirement: REQ-AUTH-001 用户账户

系统 MUST 支持个人用户账户。

用户账户至少具有用户主键、用户业务编号、昵称、头像、账户状态、创建时间、更新时间。

用户账户 MUST NOT 重复存储司机业务资料；司机姓名、证件等信息由司机业务模块维护。

#### Scenario: 创建个人用户

- **WHEN** 用户注册并提交昵称等账户信息
- **THEN** 系统创建用户账户记录并写入用户业务编号与账户状态
- **AND** 记录创建时间与更新时间

#### Scenario: 用户账户不承载司机资料

- **GIVEN** 已存在个人用户账户
- **WHEN** 该用户建立司机档案
- **THEN** 司机姓名与证件信息保存在司机业务模块
- **AND** 用户账户表不出现司机业务资料副本

### Requirement: REQ-AUTH-002 登录身份

系统 MUST 支持独立的登录身份凭证记录。登录身份 MUST 能够区分身份提供方 ProviderCode、身份应用范围 ProviderAppScope、身份值 IdentityValueHash，唯一维度为 ProviderCode + ProviderAppScope + IdentityValueHash。

ProviderAppScope MUST 非空。敏感身份值 MUST NOT 以明文作为普通查询字段。

#### Scenario: 登记登录身份

- **WHEN** 用户绑定手机号等登录身份
- **THEN** 系统按 ProviderCode、ProviderAppScope 与 IdentityValueHash 保存身份记录
- **AND** ProviderAppScope 取值非空

#### Scenario: 重复身份被拦截

- **GIVEN** 同一用户已登记相同 ProviderCode、ProviderAppScope 与身份值
- **WHEN** 再次登记完全相同的身份
- **THEN** 系统拒绝创建
- **AND** 既有身份记录保持唯一

### Requirement: REQ-AUTH-003 敏感信息保护

手机号等敏感值 MUST 加密保存。需要进行唯一查询或查重时，MUST 使用带密钥的 HMAC 摘要，MUST NOT 使用普通无密钥哈希替代 HMAC。

#### Scenario: 保存敏感值

- **WHEN** 用户保存手机号等敏感信息
- **THEN** 系统以密文形式存储该值
- **AND** 检索使用带密钥的 HMAC 摘要而非明文比较

### Requirement: REQ-AUTH-004 用户登录

系统 MUST 验证用户身份凭证，登录成功后建立用户会话。用户账户被禁用、注销或不满足登录条件时，MUST NOT 创建有效会话。

#### Scenario: 登录成功

- **GIVEN** 用户凭证有效且账户状态允许登录
- **WHEN** 用户提交凭证登录
- **THEN** 系统校验凭证通过
- **AND** 系统建立用户会话

#### Scenario: 账户被禁用时登录

- **GIVEN** 用户账户已被禁用
- **WHEN** 用户提交有效凭证登录
- **THEN** 系统拒绝登录
- **AND** 不创建有效会话

### Requirement: REQ-AUTH-005 Refresh Token

系统 MUST 支持 Refresh Token，数据库 MUST 只保存 Token Hash，MUST NOT 保存明文 Token。

Refresh Token MUST 支持过期、主动退出、管理员撤销、Token 轮换、防重放和会话状态检查。

#### Scenario: 签发刷新令牌

- **WHEN** 用户完成登录
- **THEN** 系统签发 Refresh Token 并只保存其 Hash
- **AND** 数据库中不出现明文 Token

#### Scenario: 管理员撤销会话

- **WHEN** 管理员撤销某个用户的会话
- **THEN** 该会话立即失效
- **AND** 使用该会话令牌的后续刷新请求被拒绝

### Requirement: REQ-AUTH-006 会话轮换

Refresh Token 成功轮换后，原会话 MUST 进入失效或撤销状态，系统 MUST 创建新的会话记录，MUST 记录新旧会话之间的替换关系，旧 Token MUST NOT 再次使用，轮换操作 MUST 具备并发保护。

UserSessions.ReplacedBySessionId 自关联关系按 R3.1 数据库设计处理。

#### Scenario: 刷新并轮换

- **GIVEN** 用户持有有效的 Refresh Token
- **WHEN** 用户使用该令牌刷新
- **THEN** 系统将原会话置为失效或撤销状态
- **AND** 系统创建新会话并记录新旧替换关系

#### Scenario: 旧令牌重放

- **GIVEN** 某 Refresh Token 已成功轮换
- **WHEN** 再次使用该旧令牌刷新
- **THEN** 系统拒绝该请求
- **AND** 不创建额外会话

### Requirement: REQ-AUTH-007 用户退出

用户主动退出后，对应会话 MUST 被撤销。退出 MUST NOT 影响其他独立会话，除非明确执行全部会话退出操作。

#### Scenario: 单会话退出

- **GIVEN** 用户持有多个会话
- **WHEN** 用户主动退出当前会话
- **THEN** 当前会话被撤销
- **AND** 其他会话保持有效

#### Scenario: 全部会话退出

- **WHEN** 用户选择退出全部会话
- **THEN** 该用户全部会话被撤销
- **AND** 后续刷新请求全部被拒绝

### Requirement: REQ-AUTH-008 头像文件

Users.AvatarFileId 可以关联 DB13.FileRecords。文件访问 MUST 经过文件权限检查。由于 Users 和 FileRecords 存在关联顺序问题，建库时按既定方式处理外键创建。

#### Scenario: 访问头像文件

- **GIVEN** 用户头像指向 DB13.FileRecords 中的文件
- **WHEN** 用户请求访问该头像
- **THEN** 系统先执行文件权限检查
- **AND** 权限通过后才返回文件内容

## 业务约束

- 用户账户与登录身份分离。
- 一个用户可以拥有多个登录身份，但身份唯一性必须受到约束。
- 不能通过更换登录身份创建重复账户。
- 用户业务身份不等于后台 RBAC 角色。
- 禁用账户不得继续执行受保护业务操作。

## 安全要求

- 不存储明文 Refresh Token。
- 不记录密码明文。
- 不记录身份凭证明文。
- 不向客户端暴露身份 Hash。
- 令牌校验必须考虑过期和撤销。
- 敏感信息必须有访问控制。

## 验收标准

- 能够创建个人用户。
- 能够创建登录身份。
- 重复身份能够被唯一约束拦截。
- 能够完成登录。
- 能够创建 Refresh Token 会话。
- 能够刷新并轮换 Token。
- 旧 Token 无法重复使用。
- 能够主动退出。
- 被撤销的会话无法继续刷新。
- 头像文件只能通过授权方式访问。

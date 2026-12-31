# 文件、系统配置与审计规格

## Purpose

本模块负责平台文件元数据、非秘密系统配置和操作审计。文件本体存储在文件系统或对象存储中，数据库只保存元数据和内部定位。

涉及数据库表：DB13.FileRecords、DB13.SystemConfigurations、DB13.AuditLogs。

## Requirements

### Requirement: REQ-INFRA-001 文件元数据

FileRecords MUST 保存文件元数据和内部存储定位，包括 FileNo、OriginalFileName、StoredFileName、StorageProvider、StoragePath、FileExtension、ContentType、FileSize、FileHash、FileCategory、FileStatus、UploadedByUserId、UploadedAt、DeletedAt、CreatedAt、RowVersion。

#### Scenario: 上传后保存元数据

- **WHEN** 用户上传文件并通过校验
- **THEN** 系统在 FileRecords 保存对应元数据与存储定位
- **AND** 记录上传用户与上传时间

### Requirement: REQ-INFRA-002 存储定位

StoragePath MUST 具备唯一性约束。存储路径 MUST 包含必要的容器或存储空间信息，避免不同容器下相同路径发生冲突。

#### Scenario: 路径唯一性拦截

- **GIVEN** 已存在指向同一存储空间的 StoragePath
- **WHEN** 再次写入相同 StoragePath
- **THEN** 系统拒绝写入
- **AND** 保证存储定位唯一

#### Scenario: 不同容器同路径

- **GIVEN** 两个容器下存在相同相对路径
- **WHEN** 系统保存两条存储定位
- **THEN** 两条记录因容器信息不同而不冲突
- **AND** 文件可以被正确定位

### Requirement: REQ-INFRA-003 文件上传

上传 MUST 检查实际文件类型、文件大小、文件内容、文件扩展名、文件访问权限和上传用户身份。系统 MUST NOT 完全信任客户端传入的 MIME 类型。

#### Scenario: 伪造 MIME 被拒绝

- **GIVEN** 客户端声明的 MIME 类型与实际文件内容不符
- **WHEN** 用户上传该文件
- **THEN** 系统按实际文件类型校验并拒绝上传
- **AND** 不写入文件元数据

#### Scenario: 超出大小限制

- **WHEN** 上传文件超过允许的大小上限
- **THEN** 系统拒绝上传
- **AND** 不留下不完整的文件记录

### Requirement: REQ-INFRA-004 文件访问

文件默认私有。访问文件 MUST 经过业务权限检查，系统 MUST NOT 仅凭 FileId 或存储路径直接开放文件。可以通过短期访问地址提供授权访问。

#### Scenario: 无权限访问被拒绝

- **GIVEN** 用户无权访问目标文件
- **WHEN** 用户直接请求该文件
- **THEN** 系统拒绝访问
- **AND** 不返回文件内容

#### Scenario: 授权访问

- **GIVEN** 用户对文件具备业务访问权限
- **WHEN** 用户请求访问该文件
- **THEN** 系统通过授权通道返回文件
- **AND** 可签发短期有效的访问地址

### Requirement: REQ-INFRA-005 文件删除

删除前 MUST 检查业务引用。已经被货源、用户头像、证件或成交快照引用的文件，MUST NOT 在没有处理关联业务的情况下直接删除。FileHash 默认不设置全局唯一约束。

#### Scenario: 已引用文件拒绝删除

- **GIVEN** 文件已被货源附件引用
- **WHEN** 请求删除该文件
- **THEN** 系统拒绝删除
- **AND** 保持货源附件关联有效

#### Scenario: 无引用文件可删除

- **GIVEN** 文件不存在业务引用
- **WHEN** 请求删除该文件
- **THEN** 系统执行删除并记录删除时间

### Requirement: REQ-INFRA-006 配置管理

SystemConfigurations MUST 保存非秘密系统配置，包括 ConfigKey、ConfigValue、ConfigGroup、ConfigDescription、IsEnabled、CreatedAt、UpdatedAt、UpdatedByUserId、RowVersion。ConfigKey MUST 唯一。

#### Scenario: 创建配置

- **WHEN** 管理员创建一条系统配置
- **THEN** 系统保存配置分组、取值与启用状态
- **AND** ConfigKey 保持唯一

#### Scenario: 配置键重复

- **GIVEN** 已存在 ConfigKey 为 FREIGHT_PAGE_SIZE 的配置
- **WHEN** 再次使用相同键创建配置
- **THEN** 系统拒绝创建
- **AND** 既有配置不受影响

### Requirement: REQ-INFRA-007 秘密配置

JWT 签名密钥、数据库连接字符串、第三方平台密码、私钥、文件存储访问密钥及其他秘密凭据 MUST NOT 存入普通 SystemConfigurations。秘密 MUST 由安全配置系统或环境变量管理。

#### Scenario: 秘密不入库

- **WHEN** 管理员尝试把数据库连接字符串写入 SystemConfigurations
- **THEN** 系统拒绝该配置值
- **AND** 秘密仍由环境变量或安全配置系统提供

### Requirement: REQ-INFRA-008 配置修改

配置修改 MUST 进行后台权限校验。重要配置修改 MUST 写入 AuditLogs。

#### Scenario: 无权限修改被拒绝

- **GIVEN** 操作人不具备配置管理权限
- **WHEN** 尝试修改系统配置
- **THEN** 系统拒绝修改
- **AND** 配置值保持不变

#### Scenario: 重要配置修改留痕

- **WHEN** 有权限的管理员修改重要配置
- **THEN** 系统写入 AuditLogs
- **AND** 审计记录包含操作人、配置标识与操作结果

### Requirement: REQ-INFRA-009 审计内容

AuditLogs MUST 保存 TraceId、ActorUserId、ActorType、ModuleCode、ActionCode、ResourceType、ResourceId、ActionResult、ClientIp、UserAgent、ActionSummary、CreatedAt。

#### Scenario: 关键操作生成审计

- **WHEN** 用户执行受审计的关键业务操作
- **THEN** 系统写入审计日志
- **AND** 记录包含模块、动作、资源与结果

### Requirement: REQ-INFRA-010 操作类型

系统 MUST 支持普通用户操作、平台后台管理员操作和系统自动操作三类操作类型。系统操作允许 ActorUserId 为空，ActorType MUST 明确标识操作者类型。

#### Scenario: 系统自动操作审计

- **WHEN** 系统自动任务执行写操作
- **THEN** 系统写入审计日志
- **AND** ActorType 标识为系统操作
- **AND** ActorUserId 为空

#### Scenario: 管理员操作审计

- **WHEN** 平台后台管理员执行操作
- **THEN** 系统写入审计日志
- **AND** ActorType 标识为平台后台管理员

### Requirement: REQ-INFRA-011 审计不可篡改

审计日志 MUST 只新增。普通业务接口 MUST NOT 修改或删除审计日志。

#### Scenario: 业务接口无法篡改审计

- **WHEN** 通过普通业务接口尝试修改或删除审计日志
- **THEN** 系统拒绝该操作
- **AND** 审计记录保持原样

### Requirement: REQ-INFRA-012 敏感信息过滤

审计日志 MUST NOT 记录密码、Token 明文、身份证号码明文、手机号明文、文件访问令牌、数据库密码及其他秘密凭据。

#### Scenario: 日志脱敏

- **WHEN** 记录包含敏感输入的操作审计
- **THEN** 系统对敏感值做脱敏或整体省略
- **AND** 审计日志中不出现秘密明文

### Requirement: REQ-INFRA-013 追踪

关键业务操作 MUST 使用 TraceId 关联请求与业务日志，以便排查跨服务层和数据库事务问题。

#### Scenario: 通过 TraceId 排查问题

- **WHEN** 一次关键操作跨越应用层与数据库事务
- **THEN** 请求日志与业务日志使用同一 TraceId
- **AND** 可据此串联排查该次操作

## 验收标准

- 文件能够上传并保存元数据。
- 不允许仅依赖客户端 MIME。
- 私有文件必须通过授权访问。
- 已引用文件不能被无条件删除。
- 文件存储路径具备唯一约束。
- 系统配置能够创建和修改。
- 秘密配置不能进入普通配置表。
- 关键操作产生审计日志。
- 审计日志不会被普通业务修改或删除。
- 日志不包含敏感明文。

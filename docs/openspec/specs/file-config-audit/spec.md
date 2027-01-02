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

### Requirement: REQ-INFRA-014 文件分类与状态取值

`FileRecords.FileCategory` MUST 仅接受已开放的 1—5 分类（1 用户头像、2 司机证件、3 车辆证件、4 货源图片、5 货源资料）；保留取值 6—9 MUST NOT 被业务写入，上传接口必须拒绝。`FileRecords.FileStatus` 取值语义 MUST 为：1 正常、2 已删除、3 存储异常；状态 3 表示元数据保留但物理文件不可用，不可再对外提供访问。

#### Scenario: 保留分类被拒绝

- **GIVEN** 上传请求指定 `FileCategory` 为 6—9
- **WHEN** 调用上传接口
- **THEN** 系统拒绝上传
- **AND** 不写入 `FileRecords` 记录，也不保存文件本体

#### Scenario: 物理文件缺失标记为存储异常

- **GIVEN** 一条状态为正常的文件记录
- **WHEN** 访问该文件时物理文件不存在或读取失败
- **THEN** 系统将 `FileStatus` 更新为 3（存储异常）
- **AND** 拒绝返回文件内容
- **AND** `DeletedAt` 保持为空

#### Scenario: 存储异常文件不可访问

- **GIVEN** 文件状态为 3（存储异常）
- **WHEN** 用户再次请求访问该文件
- **THEN** 系统拒绝访问

### Requirement: REQ-INFRA-015 文件上传校验与存储隔离

文件上传 MUST 以文件内容实际特征识别类型，不允许仅凭客户端声明的 MIME 或扩展名判定。系统 MUST 校验：文件分类已开放、文件内容非空且不超过配置的大小上限、实际内容类型位于该分类允许的白名单内、客户端声明的 MIME 与实际内容一致、文件扩展名与实际内容类型匹配。系统 MUST 由服务端生成 `FileNo`、`StoredFileName`、`StorageContainer`、`StoragePath`，不得信任客户端路径；`StoragePath` MUST 为容器内相对路径并位于存储根目录之内。上传成功 MUST 记录 SHA-256 摘要、上传用户与上传时间；任一校验失败 MUST NOT 写入文件元数据。数据库写入失败时，已写入的物理文件 MUST 尽力清理。

#### Scenario: 伪造 MIME 被拒绝

- **GIVEN** 客户端声明 `image/jpeg` 但实际内容为 PNG
- **WHEN** 用户上传该文件
- **THEN** 系统按实际内容类型校验并拒绝上传
- **AND** 不写入文件元数据与审计成功记录

#### Scenario: 超出大小限制

- **WHEN** 上传文件内容超过配置的大小上限
- **THEN** 系统拒绝上传
- **AND** 不留下文件元数据或不完整文件记录

#### Scenario: 上传成功写入元数据与物理文件

- **GIVEN** 用户账户状态正常且上传合法文件
- **WHEN** 上传通过全部校验
- **THEN** 系统在 `FileRecords` 保存元数据与存储定位
- **AND** 文件本体写入服务端生成的路径
- **AND** 记录上传用户、上传时间与 SHA-256 摘要
- **AND** 写入一条成功的文件上传审计日志

### Requirement: REQ-INFRA-016 文件访问授权口径

文件默认私有。文件元数据查询、内容访问 MUST 先校验调用者账户存在且状态正常，再按以下口径授权：上传者本人可访问；持有已启用平台管理员（`PLATFORM_ADMIN`）或平台审核员（`PLATFORM_AUDITOR`）后台角色的账户可访问全部文件；其他用户一律拒绝。角色禁用后不得再据此放行。文件内容 MUST 仅在状态为正常（1）时返回；已删除或存储异常一律拒绝。

#### Scenario: 无权限访问被拒绝

- **GIVEN** 调用者既不是上传者本人，也不持有已启用的后台角色
- **WHEN** 调用者请求文件元数据或文件内容
- **THEN** 系统拒绝访问
- **AND** 不返回文件元数据或内容
- **AND** 写入一条结果为失败的访问审计日志

#### Scenario: 后台角色审核访问

- **GIVEN** 调用者持有已启用的平台管理员或平台审核员角色
- **WHEN** 调用者请求访问他人上传的文件
- **THEN** 系统经授权通道返回文件内容
- **AND** 审计日志记录为平台后台管理员操作

#### Scenario: 已禁用角色不放行

- **GIVEN** 调用者所持有的后台角色已被禁用
- **WHEN** 调用者请求访问他人上传的文件
- **THEN** 系统拒绝访问

### Requirement: REQ-INFRA-017 文件删除与引用检查

删除文件 MUST 为逻辑删除：将 `FileStatus` 置为 2（已删除）并写入 `DeletedAt`。删除前 MUST 检查以下业务引用：用户头像、司机证件的正面/背面文件、车辆证件文件、货源附件文件；存在任一引用时 MUST 拒绝删除且保持文件状态与原关联不变。删除权限 MUST 仅限上传者本人或已启用的平台管理员（`PLATFORM_ADMIN`）；平台审核员与其他用户不得删除。已删除文件 MUST NOT 重复删除。逻辑删除成功后可清理物理文件，物理清理失败 MUST NOT 回滚逻辑删除结果。

#### Scenario: 已引用文件拒绝删除

- **GIVEN** 文件已被用户头像、证件或货源附件引用
- **WHEN** 请求删除该文件
- **THEN** 系统拒绝删除
- **AND** 文件状态保持正常且业务关联保持有效
- **AND** 写入一条结果为失败的删除审计日志

#### Scenario: 无引用文件可删除

- **GIVEN** 文件不存在任何业务引用且调用者为上传者本人或平台管理员
- **WHEN** 请求删除该文件
- **THEN** 系统将文件状态更新为已删除并记录删除时间
- **AND** 写入一条结果为成功的删除审计日志
- **AND** 清理对应物理文件

#### Scenario: 重复删除被拒绝

- **GIVEN** 文件已处于已删除状态
- **WHEN** 再次请求删除该文件
- **THEN** 系统拒绝操作

### Requirement: REQ-INFRA-018 审计日志写入与主体约束

业务操作产生的审计日志 MUST 记录 `TraceId`、`ActorUserId`、`ActorType`、`ModuleCode`、`ActionCode`、`ResourceType`、`ResourceId`、`ActionResult`、`ClientIp`、`UserAgent`、`ActionSummary`、`CreatedAt`。`TraceId` MUST 在 HTTP 请求内保持一致，缺失时由写入端生成；`CreatedAt` MUST 使用 UTC 时间。普通用户或平台后台管理员操作 MUST 提供非空 `ActorUserId`；系统操作 MUST 为 `ActorType = 3` 且 `ActorUserId` 为空。随业务变更产生的成功审计 MUST 与业务数据在同一次保存或同一事务内提交。

#### Scenario: 关键操作生成审计

- **WHEN** 用户或管理员执行受审计的文件、配置或成交操作
- **THEN** 系统写入审计日志
- **AND** 记录包含模块、动作、资源、操作主体类型与操作结果
- **AND** 记录包含请求链路标识与发生时间

#### Scenario: 系统操作审计

- **WHEN** 系统自动任务写入审计日志
- **THEN** `ActorType` 为 3（系统）且 `ActorUserId` 为空

#### Scenario: 成交操作写入审计

- **WHEN** 接受报价创建成交、申请解除、确认解除、拒绝解除或平台后台取消成交成功
- **THEN** 系统在同一事务内写入对应成交动作的审计日志
- **AND** 成交创建与解除申请记录为普通用户操作，管理类动作记录为平台后台管理员操作

### Requirement: REQ-INFRA-019 审计摘要脱敏

审计摘要 MUST 在写入前执行敏感信息脱敏与长度截断，审计日志 MUST NOT 出现密码、令牌、JWT、连接串或私钥等敏感明文。

#### Scenario: 审计摘要脱敏

- **WHEN** 审计摘要输入包含密码、令牌、JWT、连接串或私钥标记
- **THEN** 写入前对敏感值脱敏
- **AND** 审计日志中不出现敏感明文

### Requirement: REQ-INFRA-020 审计日志不可篡改

审计日志 MUST 只新增。任何通过业务上下文修改或删除既有审计日志的保存操作 MUST 被拒绝。

#### Scenario: 审计日志不可篡改

- **WHEN** 任何代码尝试修改或删除既有审计日志并保存
- **THEN** 系统拒绝保存
- **AND** 既有审计记录保持原样

### Requirement: REQ-INFRA-021 审计日志查询权限与筛选

审计日志查询 MUST 仅允许已启用的平台管理员（`PLATFORM_ADMIN`）或平台审核员（`PLATFORM_AUDITOR`）执行；其他调用者 MUST 被拒绝并写入一条失败的查询审计。查询 MUST 支持按 `TraceId`、`ActorUserId`、`ActorType`、`ModuleCode`、`ActionCode`、`ResourceType`、`ResourceId`、`ActionResult`、发生时间范围筛选，并 MUST 支持分页，单页数量上限为 100，结果按发生时间倒序、主键倒序排列。

#### Scenario: 普通用户查询被拒绝

- **GIVEN** 调用者不持有已启用的后台角色
- **WHEN** 调用者请求查询审计日志
- **THEN** 系统拒绝查询
- **AND** 写入一条结果为失败的审计查询记录

#### Scenario: 管理员按条件筛选

- **GIVEN** 调用者持有已启用的平台管理员或平台审核员角色
- **WHEN** 调用者按链路标识、模块、动作、资源或时间范围查询
- **THEN** 系统返回符合条件的审计日志分页结果
- **AND** 按发生时间倒序排列

### Requirement: REQ-INFRA-022 系统配置校验、权限与并发控制

系统配置的创建与修改 MUST 仅允许已启用的平台管理员（`PLATFORM_ADMIN`）执行；查询 MUST 仅允许已启用的平台管理员或平台审核员执行。`ConfigKey` MUST 为唯一且符合大写字母、数字、下划线格式；重复键 MUST 被拒绝。配置键或配置值疑似密码、令牌、连接串、私钥等秘密凭据时 MUST 拒绝写入，且不得回显或记录秘密值。配置修改 MUST 以 `RowVersion` 做并发控制，版本过期 MUST 拒绝保存。配置创建与修改的结果 MUST 写入审计日志（成功或失败），包含操作人、配置标识与操作结果。

#### Scenario: 无权限创建或修改被拒绝

- **GIVEN** 调用者不持有已启用的平台管理员角色
- **WHEN** 调用者尝试创建或修改系统配置
- **THEN** 系统拒绝操作
- **AND** 配置数据保持不变
- **AND** 写入一条结果为失败的配置审计日志

#### Scenario: 秘密配置被拒绝

- **GIVEN** 配置键或配置值疑似密码、令牌、连接串或私钥
- **WHEN** 管理员尝试创建或修改配置
- **THEN** 系统拒绝该配置
- **AND** 不写入配置值，也不在审计摘要中记录秘密内容

#### Scenario: 配置键重复被拒绝

- **GIVEN** 已存在相同 `ConfigKey` 的配置
- **WHEN** 再次使用相同键创建配置
- **THEN** 系统拒绝创建
- **AND** 既有配置不受影响

#### Scenario: 过期 RowVersion 修改被拒绝

- **GIVEN** 客户端持有配置的旧 `RowVersion`
- **WHEN** 另一修改已更新该配置后，客户端提交旧版本修改
- **THEN** 系统拒绝保存
- **AND** 已提交的新值保持有效

#### Scenario: 配置修改成功留痕

- **WHEN** 有权限的平台管理员修改配置且校验通过
- **THEN** 系统更新配置与 `UpdatedByUserId`、`UpdatedAt`
- **AND** 在同一保存中写入成功审计日志
- **AND** 审计记录包含操作人、配置标识与操作结果

### Requirement: REQ-INFRA-026 司机档案人工审核开关配置

系统配置 MUST 支持键 DRIVER_PROFILE_MANUAL_AUDIT_ENABLED 控制司机档案人工审核开关：ConfigValue 仅允许 true 或 false（大小写不敏感），配置分组 MUST 为 AUDIT。**默认状态为关闭（自动审核通过）**：配置行不存在、IsEnabled 为 false 或取值无法解析时，系统 MUST 按自动审核通过处理；仅取值为 true 时按人工审核处理。管理员 MUST 通过后台系统配置页面创建与修改该配置，修改留痕沿用配置管理既有要求。

#### Scenario: 创建开关配置

- **WHEN** 管理员在系统配置页创建键 DRIVER_PROFILE_MANUAL_AUDIT_ENABLED、值为 false 的配置
- **THEN** 系统保存配置且新提交的司机档案不再进入待审核

#### Scenario: 配置缺失默认自动审核通过

- **GIVEN** 该配置行不存在
- **WHEN** 司机提交资料申请审核
- **THEN** 系统按默认关闭处理，档案自动审核通过

#### Scenario: 开关取值 true 时人工审核

- **GIVEN** 配置值为 true 且 IsEnabled 为 true
- **WHEN** 司机提交资料申请审核
- **THEN** 系统按人工审核处理，档案进入待审核

#### Scenario: 取值非法按默认自动通过处理

- **GIVEN** 配置值为 true/false/1/0 以外的内容
- **WHEN** 司机提交资料申请审核
- **THEN** 系统按默认关闭处理，档案自动审核通过

#### Scenario: 配置禁用按默认自动通过处理

- **GIVEN** 配置行存在但 IsEnabled 为 false
- **WHEN** 司机提交资料申请审核
- **THEN** 系统按默认关闭处理，档案自动审核通过

#### Scenario: 无权限管理开关

- **WHEN** 不具备 SYSTEM_CONFIG_MANAGE 权限的操作人尝试创建或修改该配置
- **THEN** 系统拒绝操作且开关状态不变

### Requirement: REQ-INFRA-027 司机证件人工审核开关配置

系统配置 MUST 支持键 DRIVER_CERTIFICATE_MANUAL_AUDIT_ENABLED 控制司机证件人工审核开关：ConfigValue 仅允许 true 或 false（大小写不敏感），配置分组 MUST 为 AUDIT。**默认状态为关闭（自动审核通过）**：配置行不存在、IsEnabled 为 false 或取值无法解析时，系统 MUST 按自动审核通过处理；仅取值为 true（或 1）且启用时按人工审核处理。管理员 MUST 通过后台系统配置页面创建与修改该配置，修改留痕沿用配置管理既有要求。

#### Scenario: 创建开关配置

- **WHEN** 管理员在系统配置页创建键 DRIVER_CERTIFICATE_MANUAL_AUDIT_ENABLED、值为 true 的配置
- **THEN** 系统保存配置且司机新提交的证件进入待审核

#### Scenario: 配置缺失默认自动审核通过

- **GIVEN** 该配置行不存在
- **WHEN** 司机提交证件审核
- **THEN** 系统按默认关闭处理，证件自动审核通过

#### Scenario: 开关取值 true 时人工审核

- **GIVEN** 配置值为 true 且 IsEnabled 为 true
- **WHEN** 司机提交证件审核
- **THEN** 系统按人工审核处理，证件进入待审核

#### Scenario: 取值非法按默认自动通过处理

- **GIVEN** 配置值为 true/false/1/0 以外的内容
- **WHEN** 司机提交证件审核
- **THEN** 系统按默认关闭处理，证件自动审核通过

#### Scenario: 配置禁用按默认自动通过处理

- **GIVEN** 配置行存在但 IsEnabled 为 false
- **WHEN** 司机提交证件审核
- **THEN** 系统按默认关闭处理，证件自动审核通过

#### Scenario: 无权限管理开关

- **WHEN** 不具备 SYSTEM_CONFIG_MANAGE 权限的操作人尝试创建或修改该配置
- **THEN** 系统拒绝操作且开关状态不变

### Requirement: REQ-INFRA-023 车辆资料人工审核开关配置

系统配置 MUST 支持键 VEHICLE_PROFILE_MANUAL_AUDIT_ENABLED 控制车辆资料人工审核开关：ConfigValue 仅允许 true 或 false（大小写不敏感），配置分组 MUST 为 AUDIT。**默认状态为关闭（自动审核通过）**：配置行不存在、IsEnabled 为 false 或取值无法解析时，系统 MUST 按自动审核通过处理；仅取值为 true（或 1）且启用时按人工审核处理。管理员 MUST 通过后台审核管理页「审核开关」控制区或系统配置页创建与修改该配置，修改留痕沿用配置管理既有要求。

#### Scenario: 创建开关配置

- **WHEN** 管理员在后台审核开关控制区或系统配置页创建键 VEHICLE_PROFILE_MANUAL_AUDIT_ENABLED、值为 true 的配置
- **THEN** 系统保存配置且车辆新提交的资料进入待审核

#### Scenario: 配置缺失默认自动审核通过

- **GIVEN** 该配置行不存在
- **WHEN** 车主提交车辆资料审核
- **THEN** 系统按默认关闭处理，车辆资料自动审核通过

#### Scenario: 开关取值 true 时人工审核

- **GIVEN** 配置值为 true 且 IsEnabled 为 true
- **WHEN** 车主提交车辆资料审核
- **THEN** 系统按人工审核处理，车辆进入待审核

#### Scenario: 取值非法按默认自动通过处理

- **GIVEN** 配置值为 true/false/1/0 以外的内容
- **WHEN** 车主提交车辆资料审核
- **THEN** 系统按默认关闭处理，车辆资料自动审核通过

#### Scenario: 配置禁用按默认自动通过处理

- **GIVEN** 配置行存在但 IsEnabled 为 false
- **WHEN** 车主提交车辆资料审核
- **THEN** 系统按默认关闭处理，车辆资料自动审核通过

#### Scenario: 无权限管理开关

- **WHEN** 不具备 SYSTEM_CONFIG_MANAGE 权限的操作人尝试创建或修改该配置
- **THEN** 系统拒绝操作且开关状态不变

### Requirement: REQ-INFRA-024 车辆证件人工审核开关配置

系统配置 MUST 支持键 VEHICLE_CERTIFICATE_MANUAL_AUDIT_ENABLED 控制车辆证件人工审核开关：ConfigValue 仅允许 true 或 false（大小写不敏感），配置分组 MUST 为 AUDIT。**默认状态为关闭（自动审核通过）**：配置行不存在、IsEnabled 为 false 或取值无法解析时，系统 MUST 按自动审核通过处理；仅取值为 true（或 1）且启用时按人工审核处理。管理员 MUST 通过后台审核管理页「审核开关」控制区或系统配置页创建与修改该配置，修改留痕沿用配置管理既有要求。

#### Scenario: 创建开关配置

- **WHEN** 管理员在后台审核开关控制区或系统配置页创建键 VEHICLE_CERTIFICATE_MANUAL_AUDIT_ENABLED、值为 true 的配置
- **THEN** 系统保存配置且车辆新提交的证件进入待审核

#### Scenario: 配置缺失默认自动审核通过

- **GIVEN** 该配置行不存在
- **WHEN** 车主提交车辆证件审核
- **THEN** 系统按默认关闭处理，车辆证件自动审核通过

#### Scenario: 开关取值 true 时人工审核

- **GIVEN** 配置值为 true 且 IsEnabled 为 true
- **WHEN** 车主提交车辆证件审核
- **THEN** 系统按人工审核处理，车辆证件进入待审核

#### Scenario: 取值非法按默认自动通过处理

- **GIVEN** 配置值为 true/false/1/0 以外的内容
- **WHEN** 车主提交车辆证件审核
- **THEN** 系统按默认关闭处理，车辆证件自动审核通过

#### Scenario: 配置禁用按默认自动通过处理

- **GIVEN** 配置行存在但 IsEnabled 为 false
- **WHEN** 车主提交车辆证件审核
- **THEN** 系统按默认关闭处理，车辆证件自动审核通过

#### Scenario: 无权限管理开关

- **WHEN** 不具备 SYSTEM_CONFIG_MANAGE 权限的操作人尝试创建或修改该配置
- **THEN** 系统拒绝操作且开关状态不变

### Requirement: REQ-INFRA-025 成交解除人工审核开关配置

系统配置 MUST 支持键 `DEAL_CLOSE_MANUAL_AUDIT_ENABLED` 控制成交解除人工审核开关：配置分组 MUST 为 `AUDIT`。**默认状态为关闭（自动确认解除）**：配置行不存在、`IsEnabled` 为 false、取值为 false/0 或无法解析时，系统 MUST 自动确认解除；仅取值为 true（或 1）且启用时按人工审核处理。管理员 MUST 通过后台审核管理页「审核开关」控制区或系统配置页创建与修改该配置，修改留痕沿用配置管理既有要求；读取 MUST 实时生效（无缓存）。

#### Scenario: 配置缺失默认自动确认解除

- **GIVEN** `DEAL_CLOSE_MANUAL_AUDIT_ENABLED` 配置行不存在
- **WHEN** 用户申请解除成交
- **THEN** 系统按默认关闭处理，自动确认解除

#### Scenario: 创建或修改开关配置

- **WHEN** 管理员在审核开关控制区或系统配置页创建键 `DEAL_CLOSE_MANUAL_AUDIT_ENABLED`、分组 `AUDIT`、值为 true 且启用的配置
- **THEN** 系统保存配置且后续解除申请进入待审核
- **WHEN** 管理员将该配置禁用或改为 false
- **THEN** 后续解除申请恢复自动确认解除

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

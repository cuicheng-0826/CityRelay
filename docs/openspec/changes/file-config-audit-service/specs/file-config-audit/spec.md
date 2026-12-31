## ADDED Requirements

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

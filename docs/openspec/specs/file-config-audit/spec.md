- # 文件、系统配置与审计规格

  ## 1. 概述

  本模块负责平台文件元数据、非秘密系统配置和操作审计。

  涉及数据库表：

  - FileRecords
  - SystemConfigurations
  - AuditLogs

  ## 2. 文件管理

  ### REQ-INFRA-001 文件元数据

  FileRecords 保存文件元数据和内部存储定位。

  包括：

  - FileNo。
  - OriginalFileName。
  - StoredFileName。
  - StorageProvider。
  - StoragePath。
  - FileExtension。
  - ContentType。
  - FileSize。
  - FileHash。
  - FileCategory。
  - FileStatus。
  - UploadedByUserId。
  - UploadedAt。
  - DeletedAt。
  - CreatedAt。
  - RowVersion。

  文件本体存储在文件系统或对象存储中。

  ### REQ-INFRA-002 存储定位

  StoragePath 必须具备唯一性约束。

  存储路径必须包含必要的容器或存储空间信息，避免不同容器下相同路径发生冲突。

  ### REQ-INFRA-003 文件上传

  上传必须检查：

  - 实际文件类型。
  - 文件大小。
  - 文件内容。
  - 文件扩展名。
  - 文件访问权限。
  - 上传用户身份。

  不能完全信任客户端传入的 MIME 类型。

  ### REQ-INFRA-004 文件访问

  文件默认私有。

  访问文件必须经过业务权限检查。

  不能仅凭 FileId 或存储路径直接开放文件。

  可以通过短期访问地址提供授权访问。

  ### REQ-INFRA-005 文件删除

  删除前必须检查业务引用。

  已经被货源、用户头像、证件或成交快照引用的文件，不得在没有处理关联业务的情况下直接删除。

  FileHash 默认不设置全局唯一约束。

  ## 3. 系统配置

  ### REQ-INFRA-006 配置管理

  SystemConfigurations 保存非秘密系统配置。

  配置包括：

  - ConfigKey。
  - ConfigValue。
  - ConfigGroup。
  - ConfigDescription。
  - IsEnabled。
  - CreatedAt。
  - UpdatedAt。
  - UpdatedByUserId。
  - RowVersion。

  ConfigKey 必须唯一。

  ### REQ-INFRA-007 秘密配置

  以下信息不得存入普通 SystemConfigurations：

  - JWT 签名密钥。
  - 数据库连接字符串。
  - 第三方平台密码。
  - 私钥。
  - 文件存储访问密钥。
  - 其他秘密凭据。

  秘密应由安全配置系统或环境变量管理。

  ### REQ-INFRA-008 配置修改

  配置修改必须进行后台权限校验。

  重要配置修改必须写入 AuditLogs。

  ## 4. 审计日志

  ### REQ-INFRA-009 审计内容

  AuditLogs 保存：

  - TraceId。
  - ActorUserId。
  - ActorType。
  - ModuleCode。
  - ActionCode。
  - ResourceType。
  - ResourceId。
  - ActionResult。
  - ClientIp。
  - UserAgent。
  - ActionSummary。
  - CreatedAt。

  ### REQ-INFRA-010 操作类型

  支持：

  - 普通用户操作。
  - 后台管理员操作。
  - 系统自动操作。

  系统操作允许 ActorUserId 为空。

  ActorType 必须明确标识操作者类型。

  ### REQ-INFRA-011 审计不可篡改

  审计日志只新增。

  普通业务接口不得修改或删除审计日志。

  ### REQ-INFRA-012 敏感信息过滤

  不得在审计日志中记录：

  - 密码。
  - Token 明文。
  - 身份证号码明文。
  - 手机号明文。
  - 文件访问令牌。
  - 数据库密码。
  - 其他秘密凭据。

  ### REQ-INFRA-013 追踪

  关键业务操作应使用 TraceId 关联请求和业务日志。

  便于排查跨服务层和数据库事务问题。

  ## 5. 验收标准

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

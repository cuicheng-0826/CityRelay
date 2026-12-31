# DB13-25 AuditLogs（系统审计日志表）

- 项目：城际物流平台 V1.0
- 设计基线：DB01–DB13 第三轮统一复核 R3.0
- 文档性质：单表详细设计
- 数据库：Microsoft SQL Server
- ORM：EF Core

## 1. 表用途与边界

记录用户、管理员和系统任务的重要操作结果，用于安全审计、问题追踪和责任追溯。只新增，不承载业务状态本身。

## 2. 字段设计

| 字段 | SQL Server 类型 | NULL | 默认值/生成方式 | 说明 |
|---|---|---:|---|---|
Id | BIGINT IDENTITY(1,1) | NO | 自动生成 | 主键
TraceId | VARCHAR(64) | NO | 服务端生成 | 请求/任务链路标识
ActorUserId | BIGINT | YES | NULL | 操作主体用户；系统任务可空
ActorType | TINYINT | NO | 无 | 1普通用户、2平台后台管理员、3系统
ModuleCode | VARCHAR(50) | NO | 无 | 模块编码
ActionCode | VARCHAR(100) | NO | 无 | 操作编码
ResourceType | VARCHAR(50) | YES | NULL | 资源类型
ResourceId | VARCHAR(64) | YES | NULL | 资源 ID 或业务编号
ActionResult | TINYINT | NO | 无 | 1成功、2失败
ClientIp | VARCHAR(45) | YES | NULL | 客户端 IP
UserAgent | NVARCHAR(512) | YES | NULL | 客户端标识
ActionSummary | NVARCHAR(1000) | YES | NULL | 脱敏操作摘要
CreatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 发生时间

## 3. 主键、外键与约束

- PK：Id。
- FK：ActorUserId → Users(Id)，NO ACTION。
- CHECK：ActorType IN (1,2,3)；ActionResult IN (1,2)。
- TraceId NOT NULL。
- ResourceId 使用 VARCHAR(64)，不建立多态外键。

## 4. 索引设计

- IX：TraceId。
- IX：`(ActorUserId,CreatedAt)`。
- IX：`(ModuleCode,ActionCode,CreatedAt)`。
- IX：`(ResourceType,ResourceId,CreatedAt)`。
- 按日志量制定归档/分区策略，初期不提前引入复杂分区。

## 5. 业务规则与状态说明

- 系统操作 ActorUserId 可空，ActorType=3；用户/管理员操作必须有 ActorUserId，由服务层校验。
- 不记录密码、Token、证件号明文、手机号明文、详细地址明文、文件访问令牌、签名 URL、密钥。
- 审计日志只新增；普通业务账号无修改/删除权限。
- TraceId 在 HTTP 请求和后台任务中都必须生成。

## 6. SQL Server DDL 参考

以下 DDL 为本表核心结构参考。跨表复合外键、循环依赖外键及需要多表原子操作的规则，应在全库 DDL 阶段统一创建/验证。

```sql
CREATE TABLE dbo.AuditLogs (
    Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AuditLogs PRIMARY KEY,
    TraceId VARCHAR(64) NOT NULL,
    ActorUserId BIGINT NULL,
    ActorType TINYINT NOT NULL,
    ModuleCode VARCHAR(50) NOT NULL,
    ActionCode VARCHAR(100) NOT NULL,
    ResourceType VARCHAR(50) NULL,
    ResourceId VARCHAR(64) NULL,
    ActionResult TINYINT NOT NULL,
    ClientIp VARCHAR(45) NULL,
    UserAgent NVARCHAR(512) NULL,
    ActionSummary NVARCHAR(1000) NULL,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_AuditLogs_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_AuditLogs_Actor FOREIGN KEY (ActorUserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
    CONSTRAINT CK_AuditLogs_ActorType CHECK (ActorType IN (1,2,3)),
    CONSTRAINT CK_AuditLogs_Result CHECK (ActionResult IN (1,2))
);
CREATE INDEX IX_AuditLogs_TraceId ON dbo.AuditLogs(TraceId);
CREATE INDEX IX_AuditLogs_Actor_Time ON dbo.AuditLogs(ActorUserId,CreatedAt);
CREATE INDEX IX_AuditLogs_Module_Action_Time ON dbo.AuditLogs(ModuleCode,ActionCode,CreatedAt);
CREATE INDEX IX_AuditLogs_Resource_Time ON dbo.AuditLogs(ResourceType,ResourceId,CreatedAt);
```

## 7. 实施注意事项

- 时间统一使用 UTC，时间类型统一 DATETIME2(3)。
- EF Core 负责统一维护 UpdatedAt；数据库 DEFAULT 仅用于 INSERT 默认值。
- ROWVERSION 仅用于乐观并发控制，不代替业务版本号。
- 外键默认 NO ACTION；不得通过级联删除破坏业务历史。
- 敏感字段按 R3.0 采用加密存储及 HMAC 摘要；日志不得记录敏感明文。
- 本文档中的跨表规则必须在服务层事务中落实，并在集成测试中验证。


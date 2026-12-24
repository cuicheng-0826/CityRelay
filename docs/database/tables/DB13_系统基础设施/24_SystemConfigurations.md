# DB13-24 SystemConfigurations（系统配置表）

- 项目：城际物流平台 V1.0
- 设计基线：DB01–DB13 第三轮统一复核 R3.0
- 文档性质：单表详细设计
- 数据库：Microsoft SQL Server
- ORM：EF Core

## 1. 表用途与边界

保存可通过管理后台维护的非秘密系统配置。秘密凭据必须放在安全密钥管理设施，不进入本表。

## 2. 字段设计

| 字段 | SQL Server 类型 | NULL | 默认值/生成方式 | 说明 |
|---|---|---:|---|---|
Id | BIGINT IDENTITY(1,1) | NO | 自动生成 | 主键
ConfigKey | VARCHAR(100) | NO | 无 | 配置唯一键
ConfigValue | NVARCHAR(2000) | YES | NULL | 配置值
ConfigGroup | VARCHAR(50) | NO | 无 | 配置分组
ConfigDescription | NVARCHAR(500) | YES | NULL | 配置说明
IsEnabled | BIT | NO | 1 | 是否启用
CreatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 创建时间
UpdatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 更新时间
UpdatedByUserId | BIGINT | YES | NULL | 最近修改人
RowVersion | ROWVERSION | NO | 自动生成 | 并发令牌

## 3. 主键、外键与约束

- PK：Id；UNIQUE：ConfigKey。
- FK：UpdatedByUserId → Users(Id)，NO ACTION。

## 4. 索引设计

- UX：ConfigKey。
- IX：`(ConfigGroup,IsEnabled)`。

## 5. 业务规则与状态说明

- 仅存非秘密配置，例如业务开关、展示阈值、允许的文件大小。
- 禁止存 JWT 密钥、数据库连接字符串、对象存储 Secret、第三方密码。
- 修改需要专门后台权限、RowVersion 并发控制，并写 AuditLogs。

## 6. SQL Server DDL 参考

以下 DDL 为本表核心结构参考。跨表复合外键、循环依赖外键及需要多表原子操作的规则，应在全库 DDL 阶段统一创建/验证。

```sql
CREATE TABLE dbo.SystemConfigurations (
    Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_SystemConfigurations PRIMARY KEY,
    ConfigKey VARCHAR(100) NOT NULL,
    ConfigValue NVARCHAR(2000) NULL,
    ConfigGroup VARCHAR(50) NOT NULL,
    ConfigDescription NVARCHAR(500) NULL,
    IsEnabled BIT NOT NULL CONSTRAINT DF_SystemConfigurations_IsEnabled DEFAULT (1),
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_SystemConfigurations_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_SystemConfigurations_UpdatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedByUserId BIGINT NULL,
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT UQ_SystemConfigurations_Key UNIQUE (ConfigKey),
    CONSTRAINT FK_SystemConfigurations_Updater FOREIGN KEY (UpdatedByUserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION
);
CREATE INDEX IX_SystemConfigurations_Group_Enabled ON dbo.SystemConfigurations(ConfigGroup,IsEnabled);
```

## 7. 实施注意事项

- 时间统一使用 UTC，时间类型统一 DATETIME2(3)。
- EF Core 负责统一维护 UpdatedAt；数据库 DEFAULT 仅用于 INSERT 默认值。
- ROWVERSION 仅用于乐观并发控制，不代替业务版本号。
- 外键默认 NO ACTION；不得通过级联删除破坏业务历史。
- 敏感字段按 R3.0 采用加密存储及 HMAC 摘要；日志不得记录敏感明文。
- 本文档中的跨表规则必须在服务层事务中落实，并在集成测试中验证。


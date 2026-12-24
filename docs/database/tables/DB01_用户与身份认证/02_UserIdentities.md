# DB01-02 UserIdentities（用户登录身份表）

- 项目：城际物流平台 V1.0
- 设计基线：DB01–DB13 第三轮统一复核 R3.0
- 文档性质：单表详细设计
- 数据库：Microsoft SQL Server
- ORM：EF Core

## 1. 表用途与边界

保存用户可用于登录的身份标识，例如手机号或第三方身份。身份凭证与用户主表分离，支持一个用户拥有多个登录身份。

## 2. 字段设计

| 字段 | SQL Server 类型 | NULL | 默认值/生成方式 | 说明 |
|---|---|---:|---|---|
Id | BIGINT IDENTITY(1,1) | NO | 自动生成 | 主键
UserId | BIGINT | NO | 无 | 所属用户
ProviderCode | VARCHAR(32) | NO | 无 | 身份提供方编码，如 PHONE、WECHAT
ProviderAppScope | VARCHAR(64) | NO | 无 | 应用/租户/小程序作用域，不允许空
IdentityValueCiphertext | VARBINARY(512) | YES | NULL | 身份原值加密结果
IdentityValueHash | BINARY(32) | NO | 无 | 带密钥 HMAC 摘要，用于唯一检索
IsVerified | BIT | NO | 0 | 是否验证
VerifiedAt | DATETIME2(3) | YES | NULL | 验证时间
CreatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 创建时间
UpdatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 更新时间

## 3. 主键、外键与约束

- PK：`Id`。
- FK：`UserId` → Users(Id)，NO ACTION。
- UNIQUE：`(ProviderCode, ProviderAppScope, IdentityValueHash)`。
- CHECK：`IsVerified=0` 时 VerifiedAt 应为空；已验证时 VerifiedAt 非空。
- ProviderCode 与 ProviderAppScope 均 NOT NULL。

## 4. 索引设计

- UX：`(ProviderCode,ProviderAppScope,IdentityValueHash)`。
- IX：`(UserId,ProviderCode)`。
- 不对加密密文建立检索索引。

## 5. 业务规则与状态说明

- 手机号等身份原值不得明文保存。
- IdentityValueHash 必须使用密钥 HMAC，密钥放在安全配置/密钥管理设施，不进入 SystemConfigurations。
- 身份验证成功与 IsVerified/VerifiedAt 更新同事务。
- 一个身份标识在同一 Provider/AppScope 下只能绑定一个用户。

## 6. SQL Server DDL 参考

以下 DDL 为本表核心结构参考。跨表复合外键、循环依赖外键及需要多表原子操作的规则，应在全库 DDL 阶段统一创建/验证。

```sql
CREATE TABLE dbo.UserIdentities (
    Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_UserIdentities PRIMARY KEY,
    UserId BIGINT NOT NULL,
    ProviderCode VARCHAR(32) NOT NULL,
    ProviderAppScope VARCHAR(64) NOT NULL,
    IdentityValueCiphertext VARBINARY(512) NULL,
    IdentityValueHash BINARY(32) NOT NULL,
    IsVerified BIT NOT NULL CONSTRAINT DF_UserIdentities_IsVerified DEFAULT (0),
    VerifiedAt DATETIME2(3) NULL,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_UserIdentities_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_UserIdentities_UpdatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_UserIdentities_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
    CONSTRAINT UQ_UserIdentities_ProviderScopeHash UNIQUE (ProviderCode,ProviderAppScope,IdentityValueHash),
    CONSTRAINT CK_UserIdentities_Verified CHECK ((IsVerified=0 AND VerifiedAt IS NULL) OR (IsVerified=1 AND VerifiedAt IS NOT NULL))
);
CREATE INDEX IX_UserIdentities_UserId_ProviderCode ON dbo.UserIdentities(UserId,ProviderCode);
```

## 7. 实施注意事项

- 时间统一使用 UTC，时间类型统一 DATETIME2(3)。
- EF Core 负责统一维护 UpdatedAt；数据库 DEFAULT 仅用于 INSERT 默认值。
- ROWVERSION 仅用于乐观并发控制，不代替业务版本号。
- 外键默认 NO ACTION；不得通过级联删除破坏业务历史。
- 敏感字段按 R3.0 采用加密存储及 HMAC 摘要；日志不得记录敏感明文。
- 本文档中的跨表规则必须在服务层事务中落实，并在集成测试中验证。


# DB01-03 UserSessions（用户会话表）

- 项目：城际物流平台 V1.0
- 设计基线：DB01–DB13 第三轮统一复核 R3.0
- 文档性质：单表详细设计
- 数据库：Microsoft SQL Server
- ORM：EF Core

## 1. 表用途与边界

保存 Refresh Token 会话元数据，支持刷新、退出、撤销、轮换与重放检测。不得保存 Refresh Token 明文。

## 2. 字段设计

| 字段 | SQL Server 类型 | NULL | 默认值/生成方式 | 说明 |
|---|---|---:|---|---|
Id | BIGINT IDENTITY(1,1) | NO | 自动生成 | 主键
SessionNo | VARCHAR(32) | NO | 服务端生成 | 会话业务编号
UserId | BIGINT | NO | 无 | 用户
RefreshTokenHash | BINARY(32) | NO | 无 | Refresh Token 的安全 Hash
ExpiresAt | DATETIME2(3) | NO | 无 | 过期时间
RevokedAt | DATETIME2(3) | YES | NULL | 撤销时间
ReplacedBySessionId | BIGINT | YES | NULL | 被哪个新会话替代，自关联
CreatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 创建时间
LastUsedAt | DATETIME2(3) | YES | NULL | 最近使用时间
ClientIp | VARCHAR(45) | YES | NULL | IPv4/IPv6 地址
UserAgent | NVARCHAR(512) | YES | NULL | 客户端标识

## 3. 主键、外键与约束

- PK：`Id`；FK：`UserId` → Users(Id)，NO ACTION。
- 自关联 FK：`ReplacedBySessionId` → UserSessions(Id)，NO ACTION。
- UNIQUE：`SessionNo`、`RefreshTokenHash`。
- 过滤唯一索引：`ReplacedBySessionId IS NOT NULL`，防止一个新会话被多条旧会话指向。
- CHECK：`ExpiresAt > CreatedAt`；ReplacedBySessionId 不得等于 Id。

## 4. 索引设计

- UX：SessionNo、RefreshTokenHash。
- IX：`(UserId,ExpiresAt)`；`(UserId,RevokedAt)`。
- 过滤 UX：`ReplacedBySessionId WHERE ReplacedBySessionId IS NOT NULL`。

## 5. 业务规则与状态说明

- 刷新时锁定旧会话，验证 Hash、有效期和撤销状态。
- 创建新会话、撤销旧会话、填写 ReplacedBySessionId 同一事务。
- 检测旧 Token 重放时按安全策略撤销会话族。
- IP/UA 仅用于安全审计，不作为身份认证的唯一依据。

## 6. SQL Server DDL 参考

以下 DDL 为本表核心结构参考。跨表复合外键、循环依赖外键及需要多表原子操作的规则，应在全库 DDL 阶段统一创建/验证。

```sql
CREATE TABLE dbo.UserSessions (
    Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_UserSessions PRIMARY KEY,
    SessionNo VARCHAR(32) NOT NULL,
    UserId BIGINT NOT NULL,
    RefreshTokenHash BINARY(32) NOT NULL,
    ExpiresAt DATETIME2(3) NOT NULL,
    RevokedAt DATETIME2(3) NULL,
    ReplacedBySessionId BIGINT NULL,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_UserSessions_CreatedAt DEFAULT (SYSUTCDATETIME()),
    LastUsedAt DATETIME2(3) NULL,
    ClientIp VARCHAR(45) NULL,
    UserAgent NVARCHAR(512) NULL,
    CONSTRAINT FK_UserSessions_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_UserSessions_Replaced FOREIGN KEY (ReplacedBySessionId) REFERENCES dbo.UserSessions(Id) ON DELETE NO ACTION,
    CONSTRAINT UQ_UserSessions_SessionNo UNIQUE (SessionNo),
    CONSTRAINT UQ_UserSessions_TokenHash UNIQUE (RefreshTokenHash),
    CONSTRAINT CK_UserSessions_Expiry CHECK (ExpiresAt > CreatedAt),
    CONSTRAINT CK_UserSessions_NotSelf CHECK (ReplacedBySessionId IS NULL OR ReplacedBySessionId <> Id)
);
CREATE UNIQUE INDEX UX_UserSessions_ReplacedBy ON dbo.UserSessions(ReplacedBySessionId) WHERE ReplacedBySessionId IS NOT NULL;
```

## 7. 实施注意事项

- 时间统一使用 UTC，时间类型统一 DATETIME2(3)。
- EF Core 负责统一维护 UpdatedAt；数据库 DEFAULT 仅用于 INSERT 默认值。
- ROWVERSION 仅用于乐观并发控制，不代替业务版本号。
- 外键默认 NO ACTION；不得通过级联删除破坏业务历史。
- 敏感字段按 R3.0 采用加密存储及 HMAC 摘要；日志不得记录敏感明文。
- 本文档中的跨表规则必须在服务层事务中落实，并在集成测试中验证。


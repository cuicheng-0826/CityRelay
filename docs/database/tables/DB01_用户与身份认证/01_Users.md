# DB01-01 Users（用户主表）

- 项目：城际物流平台 V1.0
- 设计基线：DB01–DB13 第三轮统一复核 R3.0
- 文档性质：单表详细设计
- 数据库：Microsoft SQL Server
- ORM：EF Core
- 现行结构变更（2026-12-31 经项目负责人批准，`password-login`）：新增可空列 `PasswordHash VARBINARY(512) NULL`，保存登录密码的单向摘要（PBKDF2-HMAC-SHA256，带随机盐，不保存明文或可逆密文）；其余列与约束不变，`R3.1` 建库脚本未修改，EF 迁移见 `20261231131429_AddUserPasswordHash`。

## 1. 表用途与边界

保存平台个人账户基础资料。一个账户可同时作为货主和司机；货主/司机身份分别由 Freights、Drivers 等业务数据体现，不在 Users 中创建角色字段。

## 2. 字段设计

| 字段 | SQL Server 类型 | NULL | 默认值/生成方式 | 说明 |
|---|---|---:|---|---|
Id | BIGINT IDENTITY(1,1) | NO | 自动生成 | 主键
UserNo | VARCHAR(32) | NO | 服务端生成 | 用户业务编号，唯一
Nickname | NVARCHAR(50) | NO | 无 | 用户昵称
AvatarFileId | BIGINT | YES | NULL | 头像文件，FK FileRecords.Id
PasswordHash | VARBINARY(512) | YES | NULL | 登录密码摘要（PBKDF2-HMAC-SHA256，版本+迭代次数+随机盐+派生密钥共 53 字节）；为空表示未设置密码（2026-12-31 批准新增）
UserStatus | TINYINT | NO | 1 | 1正常、2禁用、3注销
LastLoginAt | DATETIME2(3) | YES | NULL | 最近成功登录时间（UTC）
CreatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 创建时间
UpdatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 更新时间，由 EF Core 更新
RowVersion | ROWVERSION | NO | 自动生成 | 乐观并发令牌

## 3. 主键、外键与约束

- PK：`Id`。
- UNIQUE：`UserNo`。
- FK：`AvatarFileId` → `FileRecords(Id)`，NO ACTION；因与 FileRecords.UploadedByUserId 形成依赖环，延后添加。
- CHECK：`UserStatus IN (1,2,3)`。

## 4. 索引设计

- UX：`UserNo`。
- IX：`(UserStatus, CreatedAt)`（如后台用户筛选需要）。
- 不为 Nickname 建唯一索引。

## 5. 业务规则与状态说明

- 禁用账户不得登录或执行业务操作；注销账户按注销策略限制访问。
- 不因司机资料删除而删除 Users。
- 头像文件必须为允许作为头像的文件类别且处于可用状态。
- 用户账户状态检查必须发生在认证与业务授权链路中。
- 登录密码仅以单向摘要保存于 `PasswordHash`：PBKDF2-HMAC-SHA256、每个账号随机盐、固定时间比较；不得保存明文或可逆加密结果，日志与审计不得记录密码或摘要。
- 注册必须设置密码（6–64 个字符）；登录（含后台登录）必须校验密码。历史未设置密码的账号由应用启动幂等种子写入初始密码 `123456`（可由配置项 `Security:DefaultUserPassword` 覆盖，已有密码不覆盖）。

## 6. SQL Server DDL 参考

以下 DDL 为本表核心结构参考。跨表复合外键、循环依赖外键及需要多表原子操作的规则，应在全库 DDL 阶段统一创建/验证。

```sql
CREATE TABLE dbo.Users (
    Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    UserNo VARCHAR(32) NOT NULL,
    Nickname NVARCHAR(50) NOT NULL,
    AvatarFileId BIGINT NULL,
    PasswordHash VARBINARY(512) NULL,
    UserStatus TINYINT NOT NULL CONSTRAINT DF_Users_UserStatus DEFAULT (1),
    LastLoginAt DATETIME2(3) NULL,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Users_UpdatedAt DEFAULT (SYSUTCDATETIME()),
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT UQ_Users_UserNo UNIQUE (UserNo),
    CONSTRAINT CK_Users_UserStatus CHECK (UserStatus IN (1,2,3))
);
```

## 7. 实施注意事项

- 时间统一使用 UTC，时间类型统一 DATETIME2(3)。
- EF Core 负责统一维护 UpdatedAt；数据库 DEFAULT 仅用于 INSERT 默认值。
- ROWVERSION 仅用于乐观并发控制，不代替业务版本号。
- 外键默认 NO ACTION；不得通过级联删除破坏业务历史。
- 敏感字段按 R3.0 采用加密存储及 HMAC 摘要；日志不得记录敏感明文。
- 本文档中的跨表规则必须在服务层事务中落实，并在集成测试中验证。


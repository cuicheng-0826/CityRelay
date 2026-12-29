# DB03-06 UserRoles（用户角色关系表）

- 项目：城际物流平台 V1.0
- 设计基线：DB01–DB13 第三轮统一复核 R3.0
- 文档性质：单表详细设计
- 数据库：Microsoft SQL Server
- ORM：EF Core

## 1. 表用途与边界

保存用户当前拥有的后台角色关系。关系撤销时删除关系行，变更过程写入 AuditLogs。

## 2. 字段设计

| 字段 | SQL Server 类型 | NULL | 默认值/生成方式 | 说明 |
|---|---|---:|---|---|
UserId | BIGINT | NO | 无 | 用户 ID，复合主键
RoleId | BIGINT | NO | 无 | 角色 ID，复合主键
AssignedByUserId | BIGINT | YES | NULL | 分配人
AssignedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 分配时间

## 3. 主键、外键与约束

- 复合 PK：`(UserId,RoleId)`。
- FK：UserId → Users；RoleId → Roles；AssignedByUserId → Users，均 NO ACTION。

## 4. 索引设计

- PK `(UserId,RoleId)`。
- IX：`(RoleId,UserId)`。

## 5. 业务规则与状态说明

- 只保存当前有效关系，不保存撤销历史。
- 用户/角色禁用时不删除关系，但授权计算必须检查用户和角色状态。
- 分配/撤销角色必须进行后台权限校验并写 AuditLogs。

## 6. SQL Server DDL 参考

以下 DDL 为本表核心结构参考。跨表复合外键、循环依赖外键及需要多表原子操作的规则，应在全库 DDL 阶段统一创建/验证。

```sql
CREATE TABLE dbo.UserRoles (
    UserId BIGINT NOT NULL,
    RoleId BIGINT NOT NULL,
    AssignedByUserId BIGINT NULL,
    AssignedAt DATETIME2(3) NOT NULL CONSTRAINT DF_UserRoles_AssignedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_UserRoles PRIMARY KEY (UserId,RoleId),
    CONSTRAINT FK_UserRoles_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_UserRoles_Roles FOREIGN KEY (RoleId) REFERENCES dbo.Roles(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_UserRoles_AssignedBy FOREIGN KEY (AssignedByUserId) REFERENCES dbo.Users(Id) ON DELETE NO ACTION
);
CREATE INDEX IX_UserRoles_RoleId_UserId ON dbo.UserRoles(RoleId,UserId);
```

## 7. 实施注意事项

- 时间统一使用 UTC，时间类型统一 DATETIME2(3)。
- EF Core 负责统一维护 UpdatedAt；数据库 DEFAULT 仅用于 INSERT 默认值。
- ROWVERSION 仅用于乐观并发控制，不代替业务版本号。
- 外键默认 NO ACTION；不得通过级联删除破坏业务历史。
- 敏感字段按 R3.0 采用加密存储及 HMAC 摘要；日志不得记录敏感明文。
- 本文档中的跨表规则必须在服务层事务中落实，并在集成测试中验证。


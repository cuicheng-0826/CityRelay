# DB03-07 RolePermissions（角色权限关系表）

- 项目：城际物流平台 V1.0
- 设计基线：DB01–DB13 第三轮统一复核 R3.0
- 文档性质：单表详细设计
- 数据库：Microsoft SQL Server
- ORM：EF Core

## 1. 表用途与边界

保存角色当前拥有的权限关系。关系变更后通过 AuditLogs 留痕。

## 2. 字段设计

| 字段 | SQL Server 类型 | NULL | 默认值/生成方式 | 说明 |
|---|---|---:|---|---|
RoleId | BIGINT | NO | 无 | 角色 ID，复合主键
PermissionId | BIGINT | NO | 无 | 权限 ID，复合主键
CreatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 建立关系时间

## 3. 主键、外键与约束

- 复合 PK：`(RoleId,PermissionId)`。
- FK：RoleId → Roles；PermissionId → Permissions，NO ACTION。

## 4. 索引设计

- PK `(RoleId,PermissionId)`。
- IX：`(PermissionId,RoleId)`。

## 5. 业务规则与状态说明

- 只保存当前关系。
- 禁用角色或权限时不删除关系；授权计算时忽略禁用项。
- 变更必须经过权限检查并写 AuditLogs。

## 6. SQL Server DDL 参考

以下 DDL 为本表核心结构参考。跨表复合外键、循环依赖外键及需要多表原子操作的规则，应在全库 DDL 阶段统一创建/验证。

```sql
CREATE TABLE dbo.RolePermissions (
    RoleId BIGINT NOT NULL,
    PermissionId BIGINT NOT NULL,
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_RolePermissions_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT PK_RolePermissions PRIMARY KEY (RoleId,PermissionId),
    CONSTRAINT FK_RolePermissions_Roles FOREIGN KEY (RoleId) REFERENCES dbo.Roles(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_RolePermissions_Permissions FOREIGN KEY (PermissionId) REFERENCES dbo.Permissions(Id) ON DELETE NO ACTION
);
CREATE INDEX IX_RolePermissions_PermissionId_RoleId ON dbo.RolePermissions(PermissionId,RoleId);
```

## 7. 实施注意事项

- 时间统一使用 UTC，时间类型统一 DATETIME2(3)。
- EF Core 负责统一维护 UpdatedAt；数据库 DEFAULT 仅用于 INSERT 默认值。
- ROWVERSION 仅用于乐观并发控制，不代替业务版本号。
- 外键默认 NO ACTION；不得通过级联删除破坏业务历史。
- 敏感字段按 R3.0 采用加密存储及 HMAC 摘要；日志不得记录敏感明文。
- 本文档中的跨表规则必须在服务层事务中落实，并在集成测试中验证。


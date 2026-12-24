# DB03-05 Permissions（后台权限表）

- 项目：城际物流平台 V1.0
- 设计基线：DB01–DB13 第三轮统一复核 R3.0
- 文档性质：单表详细设计
- 数据库：Microsoft SQL Server
- ORM：EF Core

## 1. 表用途与边界

定义后台接口或管理功能所需权限编码，由后端统一维护。

## 2. 字段设计

| 字段 | SQL Server 类型 | NULL | 默认值/生成方式 | 说明 |
|---|---|---:|---|---|
Id | BIGINT IDENTITY(1,1) | NO | 自动生成 | 主键
PermissionCode | VARCHAR(100) | NO | 无 | 权限唯一编码
PermissionName | NVARCHAR(100) | NO | 无 | 权限名称
ModuleCode | VARCHAR(50) | NO | 无 | 所属模块
Description | NVARCHAR(500) | YES | NULL | 描述
IsEnabled | BIT | NO | 1 | 是否启用
CreatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 创建时间

## 3. 主键、外键与约束

- PK：Id；UNIQUE：PermissionCode。

## 4. 索引设计

- UX：PermissionCode。
- IX：`(ModuleCode,IsEnabled)`。

## 5. 业务规则与状态说明

- 权限编码由后端代码/初始化脚本维护。
- 禁用权限后保留 RolePermissions 关联，但权限判定忽略禁用权限。
- 不把货源归属、司机本人数据访问等动态资源权限全部建模为静态 Permission。

## 6. SQL Server DDL 参考

以下 DDL 为本表核心结构参考。跨表复合外键、循环依赖外键及需要多表原子操作的规则，应在全库 DDL 阶段统一创建/验证。

```sql
CREATE TABLE dbo.Permissions (
    Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Permissions PRIMARY KEY,
    PermissionCode VARCHAR(100) NOT NULL,
    PermissionName NVARCHAR(100) NOT NULL,
    ModuleCode VARCHAR(50) NOT NULL,
    Description NVARCHAR(500) NULL,
    IsEnabled BIT NOT NULL CONSTRAINT DF_Permissions_IsEnabled DEFAULT (1),
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Permissions_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT UQ_Permissions_Code UNIQUE (PermissionCode)
);
CREATE INDEX IX_Permissions_Module_Enabled ON dbo.Permissions(ModuleCode,IsEnabled);
```

## 7. 实施注意事项

- 时间统一使用 UTC，时间类型统一 DATETIME2(3)。
- EF Core 负责统一维护 UpdatedAt；数据库 DEFAULT 仅用于 INSERT 默认值。
- ROWVERSION 仅用于乐观并发控制，不代替业务版本号。
- 外键默认 NO ACTION；不得通过级联删除破坏业务历史。
- 敏感字段按 R3.0 采用加密存储及 HMAC 摘要；日志不得记录敏感明文。
- 本文档中的跨表规则必须在服务层事务中落实，并在集成测试中验证。


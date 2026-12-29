# DB03-04 Roles（后台角色表）

- 项目：城际物流平台 V1.0
- 设计基线：DB01–DB13 第三轮统一复核 R3.0
- 文档性质：单表详细设计
- 数据库：Microsoft SQL Server
- ORM：EF Core

## 1. 表用途与边界

定义平台后台管理角色。仅用于后台管理权限，不表达货主或司机业务身份。

## 2. 字段设计

| 字段 | SQL Server 类型 | NULL | 默认值/生成方式 | 说明 |
|---|---|---:|---|---|
Id | BIGINT IDENTITY(1,1) | NO | 自动生成 | 主键
RoleCode | VARCHAR(50) | NO | 无 | 角色编码
RoleName | NVARCHAR(100) | NO | 无 | 角色名称
Description | NVARCHAR(500) | YES | NULL | 描述
IsSystem | BIT | NO | 0 | 是否系统内置
IsEnabled | BIT | NO | 1 | 是否启用
CreatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 创建时间
UpdatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 更新时间
RowVersion | ROWVERSION | NO | 自动生成 | 并发令牌

## 3. 主键、外键与约束

- PK：Id；UNIQUE：RoleCode。
- CHECK：RoleCode 长度和编码格式由应用层校验；IsSystem/IsEnabled 为 BIT。

## 4. 索引设计

- UX：RoleCode。
- IX：`(IsEnabled,RoleName)`。

## 5. 业务规则与状态说明

- 初始化至少包含 PLATFORM_ADMIN、PLATFORM_AUDITOR。
- 系统内置角色不得通过普通管理接口删除。
- 禁用角色后，其 UserRoles/RolePermissions 关系可保留，但权限判断必须忽略禁用角色。

## 6. SQL Server DDL 参考

以下 DDL 为本表核心结构参考。跨表复合外键、循环依赖外键及需要多表原子操作的规则，应在全库 DDL 阶段统一创建/验证。

```sql
CREATE TABLE dbo.Roles (
    Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Roles PRIMARY KEY,
    RoleCode VARCHAR(50) NOT NULL,
    RoleName NVARCHAR(100) NOT NULL,
    Description NVARCHAR(500) NULL,
    IsSystem BIT NOT NULL CONSTRAINT DF_Roles_IsSystem DEFAULT (0),
    IsEnabled BIT NOT NULL CONSTRAINT DF_Roles_IsEnabled DEFAULT (1),
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Roles_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_Roles_UpdatedAt DEFAULT (SYSUTCDATETIME()),
    RowVersion ROWVERSION NOT NULL,
    CONSTRAINT UQ_Roles_RoleCode UNIQUE (RoleCode)
);
```

## 7. 实施注意事项

- 时间统一使用 UTC，时间类型统一 DATETIME2(3)。
- EF Core 负责统一维护 UpdatedAt；数据库 DEFAULT 仅用于 INSERT 默认值。
- ROWVERSION 仅用于乐观并发控制，不代替业务版本号。
- 外键默认 NO ACTION；不得通过级联删除破坏业务历史。
- 敏感字段按 R3.0 采用加密存储及 HMAC 摘要；日志不得记录敏感明文。
- 本文档中的跨表规则必须在服务层事务中落实，并在集成测试中验证。


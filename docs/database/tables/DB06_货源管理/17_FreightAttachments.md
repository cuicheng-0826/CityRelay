# DB06-17 FreightAttachments（货源附件表）

- 项目：城际物流平台 V1.0
- 设计基线：DB01–DB13 第三轮统一复核 R3.0
- 文档性质：单表详细设计
- 数据库：Microsoft SQL Server
- ORM：EF Core

## 1. 表用途与边界

维护货源与文件记录之间的关联，包括货物图片和其他必要资料；文件本体由 DB13 FileRecords 管理。

## 2. 字段设计

| 字段 | SQL Server 类型 | NULL | 默认值/生成方式 | 说明 |
|---|---|---:|---|---|
Id | BIGINT IDENTITY(1,1) | NO | 自动生成 | 主键
FreightId | BIGINT | NO | 无 | 货源
FileId | BIGINT | NO | 无 | 文件记录
AttachmentType | TINYINT | NO | 无 | 1货物图片、2其他资料
SortOrder | INT | NO | 0 | 展示顺序
CreatedAt | DATETIME2(3) | NO | SYSUTCDATETIME() | 创建时间

## 3. 主键、外键与约束

- PK：Id。
- FK：FreightId → Freights；FileId → FileRecords，NO ACTION。
- UNIQUE：`(FreightId,FileId)`。
- CHECK：AttachmentType IN (1,2)；SortOrder>=0。

## 4. 索引设计

- UX：`(FreightId,FileId)`。
- IX：`(FreightId,AttachmentType,SortOrder)`。
- IX：FileId（反查引用/删除保护）。

## 5. 业务规则与状态说明

- 货源附件默认私有。
- 获取文件访问地址前必须验证当前用户可查看对应货源。
- 文件删除前检查 FreightAttachments 引用；不允许直接级联删除。

## 6. SQL Server DDL 参考

以下 DDL 为本表核心结构参考。跨表复合外键、循环依赖外键及需要多表原子操作的规则，应在全库 DDL 阶段统一创建/验证。

```sql
CREATE TABLE dbo.FreightAttachments (
    Id BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_FreightAttachments PRIMARY KEY,
    FreightId BIGINT NOT NULL,
    FileId BIGINT NOT NULL,
    AttachmentType TINYINT NOT NULL,
    SortOrder INT NOT NULL CONSTRAINT DF_FreightAttachments_SortOrder DEFAULT (0),
    CreatedAt DATETIME2(3) NOT NULL CONSTRAINT DF_FreightAttachments_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_FreightAttachments_Freight FOREIGN KEY (FreightId) REFERENCES dbo.Freights(Id) ON DELETE NO ACTION,
    CONSTRAINT FK_FreightAttachments_File FOREIGN KEY (FileId) REFERENCES dbo.FileRecords(Id) ON DELETE NO ACTION,
    CONSTRAINT UQ_FreightAttachments_Freight_File UNIQUE (FreightId,FileId),
    CONSTRAINT CK_FreightAttachments_Type CHECK (AttachmentType IN (1,2)),
    CONSTRAINT CK_FreightAttachments_Sort CHECK (SortOrder>=0)
);
CREATE INDEX IX_FreightAttachments_Freight_Type_Sort ON dbo.FreightAttachments(FreightId,AttachmentType,SortOrder);
CREATE INDEX IX_FreightAttachments_FileId ON dbo.FreightAttachments(FileId);
```

## 7. 实施注意事项

- 时间统一使用 UTC，时间类型统一 DATETIME2(3)。
- EF Core 负责统一维护 UpdatedAt；数据库 DEFAULT 仅用于 INSERT 默认值。
- ROWVERSION 仅用于乐观并发控制，不代替业务版本号。
- 外键默认 NO ACTION；不得通过级联删除破坏业务历史。
- 敏感字段按 R3.0 采用加密存储及 HMAC 摘要；日志不得记录敏感明文。
- 本文档中的跨表规则必须在服务层事务中落实，并在集成测试中验证。


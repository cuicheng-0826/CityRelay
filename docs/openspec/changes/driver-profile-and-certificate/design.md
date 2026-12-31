# 司机档案、审核与证件管理设计

## 1. 技术约束

- C# / .NET 10 / ASP.NET Core Web API
- EF Core 10 + SQL Server
- MSTest（单元测试 + 集成测试）
- Clean Architecture 分层：Domain / Application / Infrastructure / WebApi
- 单一主 DbContext：`CityRelayDbContext`
- 时间统一 UTC，数据库列使用 `DATETIME2(3)`
- 外键一律 `NO ACTION`
- 敏感数据：证件号码使用 AES-256-GCM 加密保存，检索与查重使用带密钥 HMAC-SHA256

## 2. 分层职责

### Domain 层

- `DriverStatus`（1 正常、2 禁用、3 注销）改为 `: byte` 底层枚举。
- `DriverAuditStatus`（1 未提交、2 待审核、3 通过、4 拒绝）改为 `: byte` 底层枚举。
- `Driver` 实体的 `DriverStatus`、`AuditStatus` 改为强类型枚举属性。
- `DriverAuditRecord` 实体的 `PreviousAuditStatus`、`CurrentAuditStatus` 改为强类型枚举属性。
- 新增 `DriverQualificationRules`：司机资格判定的纯规则集合，不依赖数据库。

### Application 层

新增 `CityRelay.Application/Drivers` 命名空间，定义四个业务契约与对应 DTO：

| 契约 | 职责 |
| --- | --- |
| `IDriverManagementService` | 建立档案、查询本人档案、修改资料、变更业务状态 |
| `IDriverAuditService` | 提交审核、通过、拒绝、待审核分页、审核历史 |
| `IDriverCertificateService` | 新增证件、修改证件、换发新版本、证件审核、查询详情与版本列表 |
| `IDriverQualificationService` | 输出司机报价资格结论与逐项判定依据 |

DTO 遵循既有约定：请求使用 `init` 只读属性，不直接暴露 EF 实体，
证件详情只返回 `HasCertificateNumber` 布尔标记，不返回密文与 HMAC 原始数据。

### Infrastructure 层

新增 `CityRelay.Infrastructure/Services/Drivers` 命名空间，实现上述四个契约。
服务实现模式与车辆侧（`VehicleManagementService` / `VehicleAuditService` /
`VehicleCertificateService`）保持一致：

- 归属校验在服务层强制执行，控制器只传递令牌中的当前用户主键。
- 审核状态更新与审核历史新增在同一事务内提交。
- 并发敏感写操作使用 `RowVersion` 乐观并发令牌。
- 证件号码长度受 `varbinary(512)` 约束，明文 UTF-8 字节数上限 484
  （12 字节 nonce + 16 字节 tag + 正文）。

### WebApi 层

新增三个控制器，继承 `CityRelayControllerBase` 以复用统一异常到状态码映射：

| 控制器 | 路由 | 职责 |
| --- | --- | --- |
| `DriverController` | `api/drivers` | 档案建立、修改、查询、状态变更 |
| `DriverAuditController` | `api/driver-audits` | 待审核分页、通过、拒绝 |
| `DriverCertificateController` | `api/driver-certificates` | 证件新增、修改、换发、审核、查询 |

## 3. 枚举化改造与模型快照

`Drivers.DriverStatus`、`Drivers.AuditStatus` 原为实体层裸 `byte`，
映射为 `TINYINT` 且默认值为 1；`DriverAuditRecords.PreviousAuditStatus`（可空）、
`CurrentAuditStatus` 映射为 `TINYINT`。

改造后：

- 枚举底层类型为 `byte`，EF Core 默认将 `byte` 枚举映射为 `TINYINT`，
  与改造前的 `byte` 属性列类型完全一致。
- 默认值由 `.HasDefaultValue((byte)1)` 改为 `.HasDefaultValue(DriverStatus.Normal)`
  与 `.HasDefaultValue(DriverAuditStatus.NotSubmitted)`，
  两者取值同为 1，数据库默认值语义不变。
- 可空性不变：`PreviousAuditStatus` 仍为可空 `TINYINT`，
  `CurrentAuditStatus` 仍为非空 `TINYINT`。

因此改造后 EF 模型快照与数据库结构均不发生变化，
`dotnet ef migrations has-pending-model-changes` 应报告无待变更。

## 4. 司机档案管理

### 4.1 建立档案

约束：

- `Drivers.UserId` 必须关联存在的 `Users.Id`。
- 同一用户只能有一份司机主资料，由 `UQ_Drivers_UserId` 唯一约束兜底，
  服务层在创建前显式检查并给出可读错误。
- `DriverNo` 必须唯一，采用 `D` 前缀 + 时间戳 + 随机后缀生成，
  长度不超过基线的 32 字符上限。
- 新建档案的 `DriverStatus` 为正常，`AuditStatus` 为未提交。

### 4.2 修改资料

- 仅司机本人可修改本人档案。
- 已注销档案不允许修改。
- 修改后 `AuditStatus` 强制重置为未提交，并清除最近审核意见、审核人与审核时间，
  与车辆侧 `VehicleManagementService.UpdateAsync` 的处理完全一致，
  保证资料变更后必须重新经过审核。
  此项已由项目负责人确认为一期固定规则，不再作为待确认项。
- 使用 `RowVersion` 做并发检查。

### 4.3 变更业务状态

- 支持正常、禁用、注销三态。
- 已注销档案不允许再次变更状态。
- 目标状态与当前状态相同时直接返回，不产生写操作。
- **权限归属（已确认）**：用户侧自助入口只允许本人注销。
  禁用与恢复正常属于平台侧动作，RBAC 权限服务落地后再单独开放；
  当前自助接口对这两个目标状态直接抛出业务异常，不做静默忽略。
- 注销司机档案前必须确认不存在该司机名下尚未结束的车辆有效授权，
  与车辆侧禁用/注销前的检查对称。
- 使用 `RowVersion` 做并发检查。

## 5. 司机资料审核

### 5.1 状态流转

```
未提交 ──提交──> 待审核 ──通过──> 通过
   ^                 │
   │                 └──拒绝──> 拒绝 ──重新提交──> 待审核
   └──────────────────────────────┘
```

- 仅未提交或已拒绝状态允许提交审核。
- 仅待审核状态允许执行审核动作。
- 拒绝必须填写审核意见，通过时意见可选。

### 5.2 事务与并发

- `Drivers` 主表状态更新与 `DriverAuditRecords` 新增必须在同一事务内提交。
- 提交与审核都使用 `RowVersion` 乐观并发：把客户端读取到的版本写入
  `OriginalValue`，由 EF 在保存时比对，不一致时抛出 `DbUpdateConcurrencyException`，
  由控制器基类映射为 HTTP 409。

### 5.3 审核留痕

每次审核动作新增一条 `DriverAuditRecords`：

- `AuditAction`：首次提交记 `Submitted`，被拒后重新提交记 `Resubmitted`，
  通过记 `Approved`，拒绝记 `Rejected`。
- `PreviousAuditStatus` / `CurrentAuditStatus` 记录前后状态。
- `OperatorType`：司机本人提交记普通用户，平台审核记平台后台管理员。
- `AuditRecordNo` 唯一，采用 `DAR` 前缀 + 时间戳 + 随机后缀。

### 5.4 审核人校验

审核人必须是存在的用户且 `Users.UserStatus` 为正常。
后台 RBAC 权限判定属于后续工作项，本期不实现。

## 6. 司机证件管理

### 6.1 证件类型与状态

- 证件类型：1 身份证、2 驾驶证、3 从业资格证，复用 `DriverCertificateType`。
- 证件状态：1 未提交、2 待审核、3 通过、4 拒绝、5 已过期，复用 `DriverCertificateStatus`。

### 6.2 号码保护

- 证件号码明文只在请求中出现，服务层负责 AES-256-GCM 加密后写入
  `CertificateNumberCiphertext`。
- 同时计算带密钥 HMAC-SHA256 摘要写入 `CertificateNumberHash`（32 字节），
  查重与检索只使用摘要，数据库不保存明文。
- 明文为 `null` 表示不提供证件号码；密文与摘要必须同时存在或同时为空，
  由 `CK_DriverCertificates_NumberPair` 兜底。

### 6.3 当前版本唯一

- 同一司机、同一证件类型只能存在一个当前版本，
  由过滤唯一索引 `UX_DriverCertificates_Current`（`IsCurrent = 1`）保证。
- 新增证件时若已存在当前版本，服务层拒绝并提示走换发流程。
- 换发新版本时先把原版本 `IsCurrent` 置为 `false` 并保存，
  再插入新版本，避免唯一索引在同事务内冲突。

### 6.4 状态与可编辑性

- 新建证件的 `CertificateStatus` 为未提交。
- 仅未提交或已拒绝的当前版本允许直接修改；修改被拒证件后状态回到未提交。
- 已通过、待审核或已过期的当前版本必须通过换发生成新版本。
- 历史版本不允许修改。
- 证件审核：通过与拒绝把状态置为通过或拒绝，记录审核人、审核时间与审核意见。
- 证件到期：`ExpiryDate` 早于当前日期的当前版本，视为已过期，
  不参与资格判断。

### 6.5 附件归属校验

证件正反面照片引用 `FileRecords.Id`。**正反面附件为选填**（已确认），
未提交附件时不阻断证件的新增、修改与换发。

提交了附件时按车辆证件同一规则逐项校验：

- 文件记录存在。
- `FileRecords.UploadedByUserId` 等于当前操作者。
- `FileRecords.FileCategory` 为司机证件。
- `FileRecords.FileStatus` 为有效且未删除。

## 7. 司机资格判定

`IDriverQualificationService` 输出司机是否满足报价资格以及逐项依据。

判定项：

1. 用户账户正常。
2. 存在司机主资料。
3. 司机业务状态为正常。
4. 司机审核状态为通过。
5. 必要证件齐全：**身份证与驾驶证**各有且仅有一个当前版本，
   且当前版本状态为通过，并且在有效期内（`ExpiryDate` 为空或未早于当前日期）。

**必备证件集合（已确认）**：一期资格硬性条件为身份证 + 驾驶证。
从业资格证不属于一期必备项，系统仍支持其新增、换发与审核，
但司机缺少从业资格证时不影响资格判定结论。
必备集合由 `DriverQualificationRules.RequiredCertificateTypes` 集中定义，
判定逻辑与集合定义分离，后续调整集合不影响规则实现。

未审核证件不参与判定：待审核、未提交、被拒绝的当前版本一律视为证件缺失，
不能因为"证件已提交"就把司机判定为具备完整证件资格。

任一项不满足即整体判定为不满足，并返回失败原因。

## 8. 时间与并发约定

- 应用层一律使用 `DateTime.UtcNow`。
- 证件有效期比较使用 `DateOnly`，按 UTC 日期判断。
- 所有审核、证件版本切换、档案状态变更均使用 `RowVersion` 乐观并发。
- 事务隔离级别：审核类操作使用 `ReadCommitted`，
  证件唯一版本切换使用 `Serializable`。

## 9. 测试架构

### 单元测试

- 司机资格纯规则判定：证件缺失、未审核、已过期、齐全等组合。

### 集成测试

使用独立 SQL Server 测试库，验证：

- 档案唯一性、重复建立被拒。
- 资料修改重置审核状态。
- 状态变更与并发冲突。
- 提交、通过、拒绝、重新提交的历史留痕与动作区分。
- 审核人账户无效时被拒绝。
- 证件号码密文与摘要写入、明文不落库。
- 当前版本唯一索引拦截重复。
- 换发后旧版本保留、新版本成为当前版本。
- 证件审核状态流转。
- 资格判定对未审核证件的排除。

不得使用 EF Core InMemory 替代 SQL Server 特性测试。

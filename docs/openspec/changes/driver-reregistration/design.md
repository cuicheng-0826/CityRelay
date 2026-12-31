# 设计说明：司机注销后重新建立司机档案

## 1. 数据模型与约束

### 1.1 唯一性从「一人一档」调整为「一人一份未注销档案」

- 删除 `UQ_Drivers_UserId`（`UNIQUE (UserId)`）。
- 新增过滤唯一索引：

```sql
CREATE UNIQUE INDEX UX_Drivers_UserId_Active
    ON dbo.Drivers(UserId)
    WHERE DriverStatus <> 3;
```

语义：

- 同一用户最多保留一条 `DriverStatus <> 3`（正常 1 / 禁用 2）的档案；
- `DriverStatus = 3`（注销）的档案可保留多条，作为历史；
- `DriverNo` 仍由 `UQ_Drivers_DriverNo` 保持全局唯一，重建生成新的 `DriverNo`。

### 1.2 迁移

- 迁移文件：`src/CityRelay.Infrastructure/Persistence/Migrations/20261231113100_DriverReregistration.cs`。
- `Up`：`DropUniqueConstraint("UQ_Drivers_UserId", "Drivers")` → `CreateIndex("UX_Drivers_UserId_Active", "Drivers", "UserId", unique: true, filter: "[DriverStatus] <> 3")`。
- `Down`：逆序恢复原唯一约束。
- EF 模型快照同步更新；`dotnet ef migrations has-pending-model-changes` 无待变更。
- 集成测试测试库通过 `EnsureCreatedAsync` 按当前模型建库，自动具备新索引。
- R3.1 建库脚本不修改；该约束差异在 `docs/database/` 相关文档与差异记录中登记。

### 1.3 EF 关系映射

- `User.Driver` 一对一导航属性删除，`DriverConfiguration` 中 `HasOne(x => x.User).WithOne(x => x.Driver)` 改为 `HasOne(x => x.User).WithMany()`。
- 外键 `FK_Drivers_Users`（`UserId → Users.Id`，`ON DELETE NO ACTION`）保持不变。
- 其余关系（证件、审核记录、车辆授权、指定司机、报价、成交）仍按 `DriverId` 引用具体司机档案，无需改动。

## 2. 服务层查询口径

| 位置 | 口径 |
| --- | --- |
| `DriverManagementService.CreateAsync` | 仅当用户存在 `DriverStatus <> Cancelled` 的档案时拒绝（「该用户已存在司机主资料，不能重复建立。」）；否则创建新档案（新 `DriverNo`、`Normal`、`NotSubmitted`）。唯一索引冲突（2601/2627）仍转换为同一可读业务错误。 |
| `DriverManagementService.GetByUserIdAsync` | 取该用户最新一份档案（`OrderByDescending(Id).FirstOrDefault`）：注销未重建时返回已注销档案，重建后返回新档案。 |
| `DriverQualificationService.EvaluateAsync` | 取该用户最新一份档案判定：注销未重建时按已注销档案给出未通过原因；重建后按新档案判定（未提交审核、无证件）。 |
| `DriverAuditService.GetPendingPageAsync` | 待审核列表增加 `DriverStatus <> Cancelled` 过滤。 |
| `DriverAuditService.ReviewAsync` | 审核前校验 `DriverStatus <> Cancelled`，已注销档案拒绝审核。 |
| `FreightBrowseService.BrowseAsync` / `CanAccessFreightAsync` | 「指定司机可见」判定使用当前未注销档案（`DriverStatus <> Cancelled` 的最新档案）；已注销档案或重建的新档案不继承原档案的定向名单。 |
| `QuotationManagementService.GetByFreightAsync` | 非发布人按该用户全部司机档案的 `Id` 集合过滤本人报价，保留历史已注销档案下的报价可见性。 |
| `FreightDealService.GetByFreightAsync` | 非发布人按该用户全部司机档案的 `Id` 集合过滤本人成交记录，保留历史成交可见性。 |
| 其余按 `driverId` 操作的服务（修改、注销、平台状态、证件、审核、车辆授权、指定司机、报价/成交按主键校验） | 不变，仍以 `Id + UserId` / `Id` 定位并校验档案状态。 |

## 3. 前端交互

### 3.1 司机档案页（`DriverProfileView.vue`）

- 当前档案为注销态（`driverStatus === 3`）时：
  - 头部按钮保留「重新建立司机档案」（新增），隐藏「修改姓名」「提交审核」「注销档案」；
  - 档案卡片上方展示警告提示：已注销不可用于司机业务，可重新建立新档案，新档案需重新提交证件并重新审核；
  - 点击「重新建立司机档案」弹出输入司机姓名对话框，确认后调用既有 `POST /api/drivers`，成功后重新加载当前档案与审核历史，弹窗关闭并提示「新的司机档案已建立」。
- 未建立档案时的提示文案更新为「同一用户同时只能保留一份未注销的司机档案；注销后可重新建立新档案」。
- 注销确认文案更新为「注销后司机档案将不能继续使用；如需再次成为司机，可重新建立新的司机档案」。

### 3.2 司机证件页（`DriverCertificatesView.vue`）

- 当前档案为注销态时：展示警告提示与「前往司机档案」按钮；隐藏「新增证件」、行内「修改 / 提交审核 / 换发」操作。
- 重建新档案后，前端持有新 `driverId`，证件列表为空，可重新新增证件并提交审核；旧档案证件仍保留在数据库但不展示。

## 4. 测试

- `DriverManagementServiceTests`：
  - 注销后重新建立成功（新 Id、新 DriverNo、新档案正常/未提交、旧档案保留且仍为注销、当前档案返回新档案）；
  - 禁用档案仍属未注销，重新建立被拒绝；
  - 多次注销并重建后保留全部历史档案，仅最新一份为正常；
  - 绕过服务层直接插入两条未注销档案被过滤唯一索引拦截（`DbUpdateException`）。
- `DriverQualificationServiceTests`：
  - 最新档案已注销且未重建时资格不通过；
  - 注销后重建时资格判定使用新档案（不使用旧档案已通过的审核与证件）。
- `DriverAuditServiceTests`：
  - 已注销且曾处于待审核的档案不出现在待审核列表，且审核被拒绝。
- `FreightBrowseServiceTests`：
  - 旧档案注销并重建新档案后，新档案看不到仅指定给旧档案的货源。
- `QuotationManagementServiceTests` / `FreightDealServiceTests`：
  - 注销并重建后，本人仍可按货源查询到旧档案下的报价 / 成交记录（不因多档案抛出异常）。

## 5. 已知边界

- 注销后未重建时，`GET /api/drivers/current` 返回最新已注销档案；资格判定基于该已注销档案提示未通过。
- 重新建立后旧注销档案不可在前端查看；其证件、审核记录、车辆授权、定向名单、报价与成交引用均保留在数据库。
- 重建后的新档案需重新添加司机证件、提交审核；旧档案的车辆授权不自动迁移，需在新档案下重新授权。
- 权限、接口路径与请求/响应契约不变（`POST /api/drivers`、`GET /api/drivers/current` 复用）。

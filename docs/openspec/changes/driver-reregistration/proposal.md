# 变更提案：司机注销后重新建立司机档案

## 1. 变更背景

现行实现按「同一用户只能有一份司机主资料」约束司机档案：

1. `Drivers.UserId` 上存在唯一约束 `UQ_Drivers_UserId`，服务层 `CreateAsync` 在用户存在任何司机档案时直接拒绝创建。
2. 司机档案注销后仍保留同一条记录（`DriverStatus = 3`），用户再次建立司机档案会被拒绝。
3. 前端司机档案页在注销后只展示已注销档案，没有重新建立的入口；司机证件页在注销态仍展示维护按钮（后端拒绝）。

项目负责人已确认业务规则调整：**司机注销后允许重新新增司机档案**，并确认采用「新建独立档案」方案（旧注销档案保留为历史，新档案与旧档案隔离，不继承证件与审核历史）。

## 2. 变更目标

1. 同一用户同一时间最多保留 **一份未注销**（`DriverStatus ≠ 3`，即正常或禁用）的司机档案；已注销档案可保留多条作为历史。
2. 当前档案为已注销（即不存在未注销档案）时，用户可重新建立新司机档案：新 `Driver` 记录、新 `DriverNo`、业务状态正常、审核状态未提交，需重新提交证件与审核；原已注销档案及其证件、审核记录、历史引用保持不变。
3. 以过滤唯一索引 `UX_Drivers_UserId_Active`（`(UserId) WHERE DriverStatus <> 3`）替换原唯一约束 `UQ_Drivers_UserId`，作为「最多一份未注销档案」的数据库兜底。
4. 统一多档案后的查询口径：按用户查询当前档案取最新一份；资格判定基于最新档案；货源浏览「指定司机名单」仅以当前未注销档案判定；本人报价与成交历史按该用户全部司机档案查询。
5. 前端司机档案页在注销态提供「重新建立司机档案」入口；司机证件页在注销态提示并禁用维护操作。

## 3. 范围

### 3.1 包含

- 后端：
  - `DriverConfiguration`：`UQ_Drivers_UserId` 唯一约束改为过滤唯一索引 `UX_Drivers_UserId_Active`；`User.Driver` 一对一导航移除，用户与司机档案改为一对多映射（外键 `FK_Drivers_Users` 不变）。
  - EF 迁移 `20261231113100_DriverReregistration`：删除 `UQ_Drivers_UserId`，创建 `UX_Drivers_UserId_Active`（唯一、过滤 `[DriverStatus] <> 3`）。
  - `DriverManagementService.CreateAsync`：仅在存在未注销档案时拒绝；已注销后允许创建新档案。
  - `DriverManagementService.GetByUserIdAsync` 与 `DriverQualificationService.EvaluateAsync`：按用户取最新一份档案。
  - `QuotationManagementService.GetByFreightAsync` 与 `FreightDealService.GetByFreightAsync`：非发布人按该用户全部司机档案过滤本人报价/成交记录。
  - `FreightBrowseService.BrowseAsync` / `CanAccessFreightAsync`：指定司机可见判定仅使用当前未注销档案。
  - `DriverAuditService`：待审核列表排除已注销档案；已注销档案不允许审核。
  - 集成测试：司机管理、资格判定、审核、货源浏览、报价、成交相关新增用例。
- 前端：
  - `views/driver/DriverProfileView.vue`：注销态提示与「重新建立司机档案」弹窗（输入姓名调用创建接口，成功后刷新档案与审核历史）；注销态隐藏「修改姓名」；更新建立档案提示与注销确认文案。
  - `views/driver/DriverCertificatesView.vue`：注销态提示并隐藏「新增证件」「换发」及编辑/提交操作，提供前往司机档案入口。

### 3.2 不包含

- 不恢复已注销档案（已注销档案保持不可修改、不可再次变更状态）。
- 不新增/删除数据表，不修改现有列类型、业务状态编码与其余约束/索引。
- 不修改 R3.1 建库脚本（结构差异由迁移表达并按项目流程登记）。
- 不改变注销前置条件（仍要求该司机名下不存在尚未结束的有效车辆授权）。
- 不提供旧注销档案的独立前端查看页面（旧档案历史仍保存在数据库并可按司机 ID 查询本人历史接口）。
- 不调整后台司机审核页面的表单与流程，仅增加已注销档案的排除与拒绝。

## 4. 数据库结构变更说明

- 本变更经项目负责人确认调整 `Drivers` 表的唯一性约束，属于 **约束/索引调整**，表数量（25 张）、表名、列结构不变。
- 原约束 `UQ_Drivers_UserId UNIQUE (UserId)` 删除；新增过滤唯一索引 `UX_Drivers_UserId_Active`：
  `CREATE UNIQUE INDEX UX_Drivers_UserId_Active ON dbo.Drivers(UserId) WHERE DriverStatus <> 3`。
- EF 迁移：`src/CityRelay.Infrastructure/Persistence/Migrations/20261231113100_DriverReregistration.cs`，已在 SQL Server 测试库与本地 `CityRelay` 库实际执行验证。
- R3.1 建库脚本保持原样，不修改历史基线脚本；现行结构与基线差异在数据库文档与差异记录中登记。

## 5. 影响

- 用户注销司机档案后，可在司机档案页重新建立新档案；新档案需要重新提交证件与审核，满足资格后才可报价。
- 货源浏览中，旧注销档案的定向司机名单不再对重新建立的新档案生效；未注销档案的浏览行为不变。
- 报价与成交的本人历史记录在注销并重建后仍可查询（按该用户全部司机档案匹配）。
- 已注销档案不会出现在后台待审核列表，也不能被审核。
- OpenSpec 变更涉及 `driver-and-vehicle` 能力（MODIFIED `REQ-DV-001`，ADDED `REQ-DV-027`）。

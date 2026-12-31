# 货源货物类型、地区选择与自行上架设计

## 1. 技术约束

- C# / .NET 10 / ASP.NET Core Web API；EF Core 10 + SQL Server
- Vue 3 + TypeScript + Element Plus + Pinia + Vite（`src/cityrelay-web`）
- MSTest 单元测试与集成测试；集成测试须带 `src/CityRelay.IntegrationTests/.runsettings`
- 时间统一 UTC；并发令牌 `RowVersion` 使用乐观并发
- 不修改 R3.1 建库脚本，结构差异登记到 `docs/database/06-R3.1建库核验与差异报告.md`

## 2. 后端设计

### 2.1 实体与模型

- `CityRelay.Domain/Entities/Freights/Freight.cs`：`CargoType` 由 `byte?` 改为 `string?`。
- `CityRelay.Infrastructure/Persistence/Configurations/Freights/FreightConfiguration.cs`：
  `CargoType` 配置 `HasMaxLength(50)`，映射为 `NVARCHAR(50) NULL`。
- `CityRelay.Application/Freights/Models/FreightModels.cs`：
  `CreateFreightRequest`、`UpdateFreightRequest`、`FreightDto` 的 `CargoType` 改为 `string?`。
- 迁移 `20261231170712_ChangeFreightCargoTypeToText`：
  `Up` 执行 `AlterColumn<string>(CargoType, nvarchar(50), nullable: true, oldClrType: typeof(byte))`，
  `Down` 反向；模型快照同步更新，`has-pending-model-changes` 无待变更。

### 2.2 货物类型校验

`FreightManagementService`：

- 新增常量 `MaxCargoTypeLength = 50`。
- `ValidateCore` 新增 `string? cargoType` 参数，经 `NormalizeOptional` 去除首尾空白，
  空结果为 `null`；超过 50 字符抛 `ArgumentException("货物类型长度不能超过 50 个字符。")`，
  由控制器基类映射为 HTTP 400。
- `ValidatedFreightRequest` 增加 `string? CargoType`；创建与更新赋值 `freight.CargoType = validated.CargoType`。
- 变更检测使用 `string.Equals(freight.CargoType, validated.CargoType, StringComparison.Ordinal)`；
  货物类型位于影响报价条件字段集合内，变更时按既有机制递增 `FreightVersion` 并失效旧报价。

### 2.3 修改货源不再重置审核状态

`UpdateAsync` 移除「审核状态重置为未提交、清空最近审核意见/审核人/审核时间」逻辑；
已上架货源修改后保持 `FreightStatus = Recruiting`、`AuditStatus = Approved`。
版本递增与旧报价失效逻辑不变。

### 2.4 状态变更与自行上架

`ChangeStatusAsync(publisherUserId, freightId, request)` 重写如下：

1. `RowVersion` 为空抛 `ArgumentException`；按 `Id == freightId && PublisherUserId == publisherUserId`
   查询，找不到抛 `KeyNotFoundException("货源不存在或无权操作。")`（HTTP 404）。
2. `TargetStatus` 非枚举定义值抛 `ArgumentOutOfRangeException`；与当前状态相同直接返回（幂等）。
3. 分支规则：
   - `Paused`（4）：要求当前为 `Recruiting`。
   - `Recruiting`（3）：
     - 当前为 `Paused`：恢复，不修改审核状态与发布时间、不写历史；
     - 当前为 `Draft`、`Offline`、`PendingAudit`：进入上架分支；
       校验 `ExpiresAt` 未过期（否则「货源已过期，不能上架。」）、
       `VisibilityType == AssignedDriversOnly` 时至少存在一条 `FreightTargets`
       （否则「指定司机可见的货源必须至少指定一位司机。」）；
     - 其他状态（`Recruiting` 已提前返回、`Expired`、`Closed`）：抛
       `InvalidOperationException("当前货源状态不允许上架或恢复。")`。
   - `Offline`（5）：当前为 `Draft`、`PendingAudit`、`Recruiting`、`Paused`。
   - `Expired`（6）：当前为 `Recruiting`、`Paused`，且 `ExpiresAt` 已到期。
   - 其他目标状态：抛 `InvalidOperationException("仅支持上架、暂停、恢复、下架与置过期状态变更。")`。
4. 设置 `RowVersion` 的 `OriginalValue`，更新 `FreightStatus`、`UpdatedAt`。
5. 上架分支在同一 `SaveChangesAsync` 内：
   - `AuditStatus = FreightAuditStatus.Approved`；
   - `PublishedAt ??= now`（首次上架写入，重新上架保持不变）；
   - 新增 `FreightAuditRecord`：`AuditRecordNo = FAR + yyyyMMddHHmmss + Guid 前 10 位`、
     `FreightVersion = 当前版本`、`AuditAction = Approved`、
     `PreviousAuditStatus = 上架前审核状态`、`CurrentAuditStatus = Approved`、
     `AuditRemark = "发布人自行上架。"`、`OperatorUserId = 发布人`、`OperatorType = NormalUser`。

控制器 `PUT /api/freights/{freightId}/status` 路由与请求体（`targetStatus`、`rowVersion`）不变。

### 2.5 移除管理员审核

- `IFreightAuditService` 仅保留 `GetAuditHistoryAsync(long publisherUserId, long freightId, CancellationToken)`。
- `FreightAuditService` 仅依赖 `CityRelayDbContext`：
  非本人货源返回空列表；本人货源按 `CreatedAt`、`Id` 升序返回全部记录。
- `FreightAuditModels` 仅保留 `FreightAuditRecordDto`。
- `FreightAuditController`（路由 `api/freight-audits`）仅保留
  `GET {freightId:long}/history`；`submit`、`approve`、`reject`、`pending` 端点删除。
- `FreightBrowseService` 未修改：仍按 `FreightStatus == Recruiting && AuditStatus == Approved &&
  (!ExpiresAt || ExpiresAt > now)` 过滤，上架写入 `AuditStatus = Approved` 后即可被司机浏览。

## 3. 前端设计

### 3.1 行政区划选项数据

- 新增 `src/cityrelay-web/src/data/regions.ts`：
  - `export interface RegionOption { code: string; name: string }`
  - `export const ProvinceOptions: RegionOption[]`：34 个省级行政区，6 位代码；
  - `export const CityOptionsByProvince: Record<string, RegionOption[]>`：按省代码索引的地级行政区。
- 数据由 `china-area-data@5.0.1` 的 `data.json` 生成；直辖市保留数据包中的「市辖区」「县」名称。

### 3.2 货源发布/编辑页（`FreightEditView.vue`）

- 货物类型：`<el-input v-model="form.cargoType" maxlength="50" clearable placeholder="选填，如 普货 / 冷链 / 大件设备" />`；
  空字符串提交时经 `optionalText` 归一为 `null`。
- 起点省编码 / 终点省编码：`<el-select filterable>`，选项为
  `ProvinceOptions`，标签 `${name}（${code}）`，值 `code`；`@change` 触发
  `onOriginProvinceChange` / `onDestinationProvinceChange`，原城市不在新省城市集合时清空城市。
- 起点市编码 / 终点市编码：`<el-select filterable>`，选项来自
  `originCityOptions` / `destinationCityOptions` 计算属性（`CityOptionsByProvince[form.originProvinceCode] ?? []`）；
  未选择省份时禁用并提示「请先选择起点省份 / 终点省份」。
- 起点区编码 / 终点区编码保持 `<el-input>` 选填文本。
- 表单校验：起点与终点省份、城市均必选（提示「请选择起点省份与城市」「请选择终点省份与城市」）。
- 顶部提示条更新为：「新建货源为草稿状态；保存后由发布人本人在货源列表或详情中自行上架，
  上架后进入招募中。修改影响报价条件的字段会递增货源版本并使旧报价失效。」

### 3.3 货源详情页（`FreightDetailView.vue`）

- 移除「提交审核」按钮与 `submitFreightAuditApi` 调用。
- 新增「上架」按钮：`canPublish = freightStatus ∈ {Draft, Offline, PendingAudit}`，
  点击调用 `changeStatus(FreightStatus.Recruiting, '上架')`，成功后并行刷新详情与上架历史。
- 货物类型为空时展示「-」。

### 3.4 我的货源（`FreightMineView.vue`）

- 操作列新增「上架」按钮，条件同上，调用同一状态变更接口；操作列宽调整为 340。
- 暂停/恢复/下架/置过期入口与文案保持原样。

### 3.5 后台管理

- 删除 `src/cityrelay-web/src/views/admin/FreightAuditPanel.vue`。
- `AdminAuditView.vue`：仅保留车辆审核与司机审核两个标签页，移除货源审核标签与 `FREIGHT_AUDIT` 判定。
- `AdminLayout.vue` 与 `AdminIndexView.vue`：审核管理入口的权限数组仅保留
  `VEHICLE_AUDIT`、`DRIVER_AUDIT`。
- `src/cityrelay-web/src/api/index.ts` 与 `types/models.ts`：移除货源审核待办、
  提交、通过、拒绝相关类型与 API 封装，保留 `getFreightAuditHistoryApi`。

## 4. 数据库与基线差异

| 项目 | R3.1 基线 | 现行 | 说明 |
| --- | --- | --- | --- |
| `Freights.CargoType` | `TINYINT NULL` | `NVARCHAR(50) NULL` | 迁移 `20261231170712_ChangeFreightCargoTypeToText`，经项目负责人批准 |

其余 25 张表、列、约束、索引均未改变；R3.1 建库脚本未修改；差异登记于
`docs/database/06-R3.1建库核验与差异报告.md` 第 15 节与 `docs/database/tables/DB06_货源管理/15_Freights.md`。

## 5. 测试设计

- 集成测试（`src/CityRelay.IntegrationTests/Freights`）：
  - 货物类型文本去空格、空值允许、纯空白归一、超过 50 字符被拒；
  - 修改货物类型递增版本并保持招募中与审核通过；
  - 草稿/下架自行上架、重新上架保留 `PublishedAt`、指定司机名单为空拒绝上架、
    已过期拒绝上架、已过期货源不可上架、非发布人上架被拒；
  - 上架历史记录动作、操作人、版本与备注；非本人查询返回空。
- RBAC 集成测试：移除已不存在的货源审核操作权限用例。
- 端到端验证：真实容器（`cityrelay-api`、`cityrelay-web`）上完成注册、创建、上架、
  司机端浏览、下架/重新上架、修改货物类型、旧端点 404 与越权拒绝的完整链路。

## 6. 风险与限制

- 移除审核端点为破坏性接口变更：旧前端或调用方依赖 `submit/approve/reject/pending`
  将得到 404，需同步升级前端（本次已同步）。
- `PendingAudit` 状态与 `FREIGHT_AUDIT` 权限码保留但不再产生业务写入/展示条件，
  后续清理需单独评审并迁移存量数据。
- 省、市下拉选项为静态打包数据，行政区划变更时需重新生成 `regions.ts`。

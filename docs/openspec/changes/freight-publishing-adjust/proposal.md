# 货源货物类型、地区选择与自行上架调整

## 1. 变更背景

货源模块首版（[freight-publishing-and-audit](../freight-publishing-and-audit/proposal.md)）按 R3.1 基线实现后，
实际使用中存在三处与业务预期不一致的地方：

1. `Freights.CargoType` 在 R3.1 基线中为可空 `TINYINT`，首版沿用为可空字节值，
   没有可读的字典含义；业务上货物类型是自由描述的文本（如「普货」「冷链」「大件设备」），
   且允许留空，不应作为必填枚举。
2. 起点省编码、起点市编码、终点省编码、终点市编码在前端为自由文本输入，
   填写 6 位行政区划代码对用户不友好，容易录入非法编码。
3. 货源发布后需要管理员在后台逐一审核通过才能进入招募中，
   与「个人货主自行发布、自行上架」的撮合定位不符，增加了不必要的等待与后台操作。

## 2. 变更目标

1. 货物类型 `CargoType` 由必填枚举改为选填文本：字段名不变，最长 50 个字符，允许为空，
   规范化时去除首尾空白，纯空白按空（`NULL`）保存。
2. 起点省编码、起点市编码、终点省编码、终点市编码改为下拉选择题（可搜索），
   明确可选项为 34 个省级行政区及其下属地级行政区的 6 位行政区划代码，
   字段名 `originProvinceCode`、`originCityCode`、`destinationProvinceCode`、`destinationCityCode` 保持不变。
3. 取消管理员货源审核：由货源发布人本人在货源详情页或「我的货源」列表中自行上架
   （`PUT /api/freights/{freightId}/status`，`targetStatus = 3`）；
   移除提交审核、审核通过、审核拒绝、待审核分页接口与后台货源审核页面；
   上架后货源状态为招募中、审核状态为通过，司机端浏览与报价链路保持不变。

## 3. 范围

### 包含

- 后端：`Freight.CargoType` 改为 `string?`，EF 配置 `HasMaxLength(50)`，新增迁移
  `20261231170712_ChangeFreightCargoTypeToText`。
- 后端：`FreightManagementService` 货物类型文本归一与长度校验；
  修改货源不再重置审核状态；`ChangeStatusAsync` 支持发布人自行上架。
- 后端：`FreightAuditService`、`IFreightAuditService`、`FreightAuditModels`、`FreightAuditController`
  收缩为仅保留本人货源上架与审核历史查询。
- 前端：新增 `src/cityrelay-web/src/data/regions.ts`（省级与地级行政区划选项数据）。
- 前端：货源发布/编辑页货物类型改为选填输入框，省/市编码改为联动下拉选择。
- 前端：货源详情页与我的货源列表新增「上架」入口，移除「提交审核」入口。
- 前端：后台审核管理页移除货源审核标签页；侧边菜单与后台首页的审核管理可见权限
  仅要求 `VEHICLE_AUDIT` 或 `DRIVER_AUDIT`。
- 测试：新增/调整货源管理、货源审核历史与 RBAC 集成测试；端到端验证。
- 文档：R3.1 差异报告第 15 节、`docs/database/tables/DB06_货源管理/15_Freights.md`、README 等。

### 不包含

- 不修改 R3.1 建库脚本 `docs/database/sql/` 下的任何文件；
- 不删除 `FreightStatus.PendingAudit`（2）、`FreightAuditStatus` 枚举取值与 `FREIGHT_AUDIT` 权限码；
- 不修改司机端货源浏览与报价资格链路（`FreightBrowseService` 仍按招募中、审核通过、未过期过滤）；
- 不将区县编码（`originDistrictCode`、`destinationDistrictCode`）纳入下拉选择题，仍为选填文本；
- 不恢复管理员审核能力，也不提供审核脚本或开关。

## 4. 兼容性要求

1. 数据库：`Freights.CargoType` 列类型由 `TINYINT NULL` 调整为 `NVARCHAR(50) NULL`，
   属于对 R3.1 基线的结构差异，已按项目负责人批准登记至
   `docs/database/06-R3.1建库核验与差异报告.md` 第 15 节与
   `docs/database/tables/DB06_货源管理/15_Freights.md`；表数量与其余列结构不变。
   存量整数取值由 SQL Server `ALTER COLUMN` 隐式转换为文本，不新增或删除列。
2. 状态取值：`FreightStatus`（1 草稿、2 待审核、3 招募中、4 暂停、5 下架、6 过期、7 成交）与
   `FreightAuditStatus`（1 未提交、2 待审核、3 通过、4 拒绝）保持不变，与基线 `CHECK` 约束一致。
   上架时写入 `AuditStatus = 3`（通过），新建草稿仍为 `1`（未提交）。
3. 接口：移除 `POST /api/freight-audits/{freightId}/submit`、`approve`、`reject` 与
   `GET /api/freight-audits/pending`；保留 `GET /api/freight-audits/{freightId}/history`。
   旧端点访问返回 404。
4. 权限码 `FREIGHT_AUDIT` 保留在 RBAC 种子与角色权限映射中，不删除权限数据；
   后台前端不再以该权限码展示货源审核入口。
5. `FreightAuditRecords` 继续作为上架历史表使用，不新增表、不改变列结构。

## 5. 关键设计决策

### 5.1 货物类型

- `Freights.CargoType` 为 `NVARCHAR(50) NULL`，字段名不变。
- 请求传入 `null`、未传或纯空白时保存为 `NULL`；非空文本去除首尾空白后保存。
- 去除首尾空白后超过 50 个字符时拒绝保存，提示「货物类型长度不能超过 50 个字符。」。
- 货物类型属于影响报价条件的字段：修改货物类型会递增 `FreightVersion` 并失效旧版本未完成报价。

### 5.2 省市编码选项

- 选项数据来自行政区划数据包 `china-area-data@5.0.1`，生成静态模块
  `src/cityrelay-web/src/data/regions.ts`：34 个省级行政区（`ProvinceOptions`，
  含 6 位代码与名称）与按省索引的地级行政区列表（`CityOptionsByProvince`）。
- 前端省、市下拉均支持输入过滤，选中项显示「名称（代码）」，提交值仍为 6 位代码字符串。
- 未选择省份时市级下拉禁用并提示「请先选择起点省份 / 终点省份」；
  切换省份时若已选城市不在新省城市列表中则清空城市。
- 直辖市沿用数据包中的「市辖区」「县」等名称，不做额外改写。
- 后端仍按非空校验省、市编码，不新增编码白名单校验（保持既有校验口径）。

### 5.3 自行上架与状态流转

| 动作 | 目标状态 | 允许的当前状态 | 说明 |
| --- | --- | --- | --- |
| 上架 | 招募中（3） | 草稿（1）、下架（5）、待审核（2） | 发布人本人；审核状态置为通过；首次写 `PublishedAt`；写一条上架历史 |
| 恢复 | 招募中（3） | 暂停（4） | 不改变审核状态与 `PublishedAt`，不写历史 |
| 暂停 | 暂停（4） | 招募中（3） | 不改变审核状态 |
| 下架 | 下架（5） | 草稿、待审核、招募中、暂停 | 不改变审核状态 |
| 置过期 | 过期（6） | 招募中、暂停，且 `ExpiresAt` 已到期 | 不改变审核状态 |

- 仅货源发布人本人可变更状态，非发布人（含平台后台账号）调用返回 404「货源不存在或无权操作。」。
- 上架前校验：`ExpiresAt` 已过期则拒绝「货源已过期，不能上架。」；
  可见性为指定司机（2）时必须至少存在一条 `FreightTargets` 记录，否则拒绝
  「指定司机可见的货源必须至少指定一位司机。」。
- 已过期、已成交货源不允许上架；目标状态与当前状态一致时幂等返回成功。
- 上架在同一事务内更新 `Freights`（状态、审核状态、发布时间、更新时间）并新增一条
  `FreightAuditRecords`（`AuditAction = Approved`、`OperatorType = NormalUser`、
  `AuditRemark = "发布人自行上架。"`）；并发冲突按 `RowVersion` 返回 409。
- 修改货源不再把审核状态重置为未提交，已上架货源保持招募中与审核通过；
  影响报价条件的字段变更仍按既有版本机制递增版本并失效旧报价。

### 5.4 后台与权限

- 后台审核管理页仅保留车辆审核、司机审核两个标签页；删除 `FreightAuditPanel.vue`。
- 后台侧边菜单与后台首页的审核管理入口仅要求 `VEHICLE_AUDIT` 或 `DRIVER_AUDIT`。
- `FREIGHT_AUDIT` 权限码保留定义与种子，不参与后台审核入口展示。

## 6. 待确认与后续

1. 区县编码仍为选填文本，是否需要同样改为三级联动下拉待确认。
2. 若后续恢复管理员审核，可重新引入审核端点、后台页面与状态流转；当前
   `FreightStatus.PendingAudit`（2）保留以兼容基线，业务接口不再写入该状态。
3. `FREIGHT_AUDIT` 权限码是否在后续 RBAC 清理中废弃待确认；当前保留以兼容既有角色权限数据。

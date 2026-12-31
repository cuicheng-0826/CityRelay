# 任务清单

> 勾选状态以真实代码与实际执行的构建/测试结果为准。最近更新：2027-01-01。

## 1. 数据库与领域模型

- [x] `Freight.CargoType` 由 `byte?` 改为 `string?`。
- [x] `FreightConfiguration` 为 `CargoType` 配置 `HasMaxLength(50)`（`NVARCHAR(50) NULL`）。
- [x] 生成 EF 迁移 `20261231170712_ChangeFreightCargoTypeToText`（`Up`：`tinyint` → `nvarchar(50)`；`Down` 反向）并更新模型快照。
- [x] `dotnet ef migrations has-pending-model-changes`：`No changes have been made to the model since the last migration.`
- [x] R3.1 差异登记：`docs/database/06-R3.1建库核验与差异报告.md` 第 15 节、`docs/database/tables/DB06_货源管理/15_Freights.md`；R3.1 建库脚本未修改。

## 2. 后端货源管理

- [x] `CreateFreightRequest`、`UpdateFreightRequest`、`FreightDto` 的 `CargoType` 改为 `string?`。
- [x] `FreightManagementService`：货物类型文本去除首尾空白、纯空白归一为 `null`、超过 50 字符返回 400「货物类型长度不能超过 50 个字符。」。
- [x] 修改货物类型视为影响报价条件字段，递增 `FreightVersion` 并失效旧版本未完成报价。
- [x] 修改货源不再重置审核状态、不清空审核字段；已上架货源修改后保持招募中与审核通过。
- [x] `ChangeStatusAsync` 支持发布人本人上架（`targetStatus = 3`）：草稿/下架/待审核 → 招募中；暂停 → 恢复不改变审核状态与发布时间。
- [x] 上架前置校验：已过期拒绝「货源已过期，不能上架。」；指定司机可见且名单为空拒绝「指定司机可见的货源必须至少指定一位司机。」。
- [x] 上架事务：状态置为招募中、审核状态置为通过、首次写 `PublishedAt`、新增 `FreightAuditRecords`（`AuditAction = Approved`、`OperatorType = NormalUser`、`AuditRemark = "发布人自行上架。"`、记录当前版本与操作人）。
- [x] 非发布人（含平台后台账号）上架返回 404「货源不存在或无权操作。」；目标状态与当前状态一致幂等返回；已过期、已成交不可上架。
- [x] 移除 `IFreightAuditService` / `FreightAuditService` 的提交审核、审核通过、审核拒绝、待审核分页；仅保留 `GetAuditHistoryAsync`（非本人返回空列表）。
- [x] `FreightAuditController` 仅保留 `GET api/freight-audits/{freightId}/history`；删除 `submit`、`approve`、`reject`、`pending` 端点。
- [x] `FreightBrowseService` 未修改：仍按招募中、审核通过、未过期过滤，上架后司机端可见。

## 3. 后端测试

- [x] `FreightTestHelper.CreateFreightAsync` 与 `CreateRequest` 新增 `cargoType` 参数。
- [x] `FreightManagementServiceTests` 新增 9 项：货物类型去空格与空值允许、超长拒绝、修改货物类型递增版本并保持审核状态、草稿上架写历史、下架重新上架保留 `PublishedAt`、指定司机无名单拒绝上架、已过期拒绝上架、已过期货源不可上架、非发布人上架被拒。
- [x] `FreightAuditServiceTests` 调整为 2 项：非本人查询返回空、自行上架后历史包含版本与操作人。
- [x] `RbacPermissionEnforcementTests` 移除货源审核操作权限用例（端点已删除）。
- [x] 定向集成测试 `--filter "FullyQualifiedName~CityRelay.IntegrationTests.Freights"`：**54 通过 / 0 失败 / 0 跳过**（4m3s）。
- [x] 全量集成测试 `CityRelay.IntegrationTests`：**329 通过 / 0 失败 / 0 跳过**（20m44s，使用 `.runsettings`）。
- [x] 单元测试 `CityRelay.UnitTests`：**134 通过 / 0 失败 / 0 跳过**。

## 4. 前端

- [x] 新增 `src/cityrelay-web/src/data/regions.ts`：`ProvinceOptions`（34 个省级行政区 6 位代码）与 `CityOptionsByProvince`（按省索引的地级行政区）。
- [x] `FreightEditView.vue`：货物类型改为选填文本输入框（`maxlength=50`、可清空），空值提交为 `null`。
- [x] `FreightEditView.vue`：起点/终点省编码与市编码改为可搜索下拉选择，字段名不变；市级下拉按省联动、未选省禁用、切换省清空不属于新省的已选城市；区县编码保持选填文本。
- [x] `FreightEditView.vue`：表单校验改为「请选择起点省份与城市」「请选择终点省份与城市」；顶部提示条同步为自行上架说明。
- [x] `FreightDetailView.vue`：移除「提交审核」按钮与 `submitFreightAuditApi`；新增「上架」按钮（草稿/下架/待审核可见），成功后刷新详情与上架历史；货物类型为空展示「-」。
- [x] `FreightMineView.vue`：操作列新增「上架」按钮（同上条件），调用 `PUT /api/freights/{freightId}/status` 并携带 `rowVersion`。
- [x] 删除 `views/admin/FreightAuditPanel.vue`；`AdminAuditView.vue` 仅保留车辆审核与司机审核标签页。
- [x] `AdminLayout.vue` 与 `AdminIndexView.vue`：审核管理入口仅要求 `VEHICLE_AUDIT` 或 `DRIVER_AUDIT`。
- [x] `api/index.ts` 与 `types/models.ts`：移除货源审核待办/提交/通过/拒绝封装与类型，保留 `getFreightAuditHistoryApi`。
- [x] `npx vue-tsc --noEmit -p tsconfig.json`：0 错误；`npm run build`：成功（11.23s）。

## 5. 容器与端到端验证

- [x] `dotnet publish src/CityRelay.WebApi/CityRelay.WebApi.csproj -c Release -o publish` 成功；`docker-compose build` 重建 `cityrelay-api` 与 `cityrelay-web` 镜像。
- [x] `docker-compose up -d`：`cityrelay-api`、`cityrelay-web` 启动并健康检查通过；API 启动日志显示 `Applying migration '20261231170712_ChangeFreightCargoTypeToText'`。
- [x] 端到端验证（真实容器，30/30 项通过）：注册货主、创建货源（文本货物类型去空格、空值允许、纯空白归一、51 字符 400）、草稿/未提交状态、非发布人与管理员上架 404、发布人上架 204、上架后招募中/审核通过/发布时间已写入、上架历史 1 条、司机端浏览与详情可见、下架后重新上架且发布时间不变且历史 2 条、修改货物类型版本递增并保持上架、旧审核端点 `submit`/`approve`/`reject`/`pending` 返回 404、指定司机无名单上架 400、非发布人查询历史为空。

## 6. OpenSpec 与文档

- [x] 新建变更 `docs/openspec/changes/freight-publishing-adjust/`（`proposal.md`、`design.md`、`tasks.md`、`specs/freight-publishing/spec.md`、`specs/frontend-admin/spec.md`）。
- [x] spec delta：MODIFIED `REQ-FREIGHT-002/004/011/012/013`；ADDED `REQ-FREIGHT-034/035/036`、`REQ-ADMIN-FE-012`。
- [x] 同步活跃变更 `freight-publishing-and-audit`（delta `REQ-FREIGHT-025/026/027/028/029`、`design.md`、`proposal.md`、`tasks.md`）、`admin-management-frontend`（`REQ-ADMIN-FE-001/002`）、`frontend-web-application`（`REQ-FE-004/007`）中与取消管理员审核相关的表述。
- [x] `openspec validate --all --strict`（`docs/openspec` 下执行）：**28/28 通过**，0 失败（9 个基线 spec + 19 个活跃变更）。
- [x] 同步 `README.md`、`docs/AI_HANDOFF_PROMPT.md`、`docs/openspec/docs/08-已知限制与待验证事项.md` 与项目日志。

## 7. 遗留与待确认

- [ ] 区县编码（`originDistrictCode`、`destinationDistrictCode`）仍为选填文本，是否需要改为三级联动下拉待确认。
- [ ] `FreightStatus.PendingAudit`（2）与 `FreightAuditStatus` 的 2/4 取值仅保留兼容基线，业务接口不再写入。
- [ ] `FREIGHT_AUDIT` 权限码保留在 RBAC 中但不再作为后台审核入口条件，是否废弃待确认。

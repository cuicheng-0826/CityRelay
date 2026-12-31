# 任务清单

> 勾选状态以真实代码与实际执行的构建/测试结果为准。最近更新：2026-12-30（第三项工作第 2 项：货源管理，代码与验证已完成）。

## 1. 领域模型枚举化

- [x] `FreightStatus` 改为 `: byte` 底层枚举。
- [x] `FreightAuditStatus` 改为 `: byte` 底层枚举。
- [x] `FreightLoadingTimeType` 改为 `: byte` 底层枚举。
- [x] `FreightPricingType` 改为 `: byte` 底层枚举。
- [x] `FreightVisibilityType` 改为 `: byte` 底层枚举。
- [x] 新增 `FreightAttachmentType`（`: byte`）。
- [x] `Freight.LoadingTimeType`、`PricingType`、`VisibilityType`、`FreightStatus`、`AuditStatus` 改为强类型枚举属性。
- [x] `FreightAuditRecord.PreviousAuditStatus`、`CurrentAuditStatus` 改为强类型枚举属性。
- [x] `FreightAttachment.AttachmentType` 改为强类型枚举属性。
- [x] 移除 `FreightConfiguration` 中的 `HasConversion<byte>()` / `HasConversion<byte?>()`。
- [x] `dotnet ef migrations has-pending-model-changes` 无待变更（实测输出 `No changes have been made to the model since the last migration.`）。

## 2. 领域规则

- [x] 新增 `FreightValidationRules`：数值与单位成对校验、非空数值大于零。
- [x] 新增 `FreightValidationRules`：装货时间类型联动校验。
- [x] 新增 `FreightValidationRules`：定价模式联动校验。
- [x] 新增 `FreightValidationRules`：起终点地区编码必填校验。
- [x] 新增 `FreightValidationRules`：影响报价条件字段判定（`QuoteConditionFields` 共 24 个字段）。
- [x] 新增 `FreightValidationRules`：币种规范化（默认 `CNY`，3 位字母数字，统一大写）。

## 3. 货源档案管理

- [x] 定义 `IFreightManagementService` 与对应请求/响应 DTO。
- [x] 实现发布货源：校验账户状态、生成唯一 `FreightNo`、初始版本 1、状态草稿。
- [x] 实现敏感字段加密：起点地址、终点地址、装货电话、卸货电话（AES-256-GCM）。
- [x] 实现查询本人货源与本人货源分页。
- [x] 实现修改货源：归属校验、审核状态重置、版本递增判定。
- [x] 实现货源状态变更：暂停、恢复、下架、置过期。
- [x] 服务层校验 `LoadingTimeType` / `PricingType` / `VisibilityType` 取值合法性，拒绝基线 `CHECK` 约束之外的非法值。

## 4. 版本控制与旧报价失效

- [x] 定义影响报价条件的字段集合。
- [x] 版本递增与旧报价失效在同一事务内提交（`Serializable` 隔离级别）。
- [x] 旧版本未完成报价置为失效并更新 `IsActive`。
- [x] 为被失效报价新增 `QuotationRecords` 历史记录。
- [x] `FreightVersion` 属唯一键 `UQ_Freights_DealMatch` 且被成交复合外键引用，
      EF Core 变更跟踪禁止修改键属性；改用带 `RowVersion` 谓词的 `ExecuteUpdate` 递增版本，
      陈旧版本影响 0 行时抛 `DbUpdateConcurrencyException`。

## 5. 货源资料审核

> 2027-01-01 调整：取消管理员审核，由发布人自行上架（见 `changes/freight-publishing-adjust/`）。
> 以下勾选项为初版实现记录，其中提交审核、审核通过、审核拒绝、待审核分页端点已移除。

- [x] 定义 `IFreightAuditService` 与对应请求/响应 DTO。
- [x] 实现提交审核：仅未提交或已拒绝可提交，重新提交使用 `Resubmitted` 动作。
- [x] 实现审核通过与审核拒绝，拒绝强制校验审核意见非空。
- [x] 审核通过时货源进入招募中并写入 `PublishedAt`。
- [x] 审核人账户有效性校验。
- [x] 状态更新与审核历史新增在同一事务内提交。
- [x] 实现待审核分页与审核历史查询（含越权返回空）。
- [x] 审核记录包含动作发生时的货源版本。

## 6. 指定司机名单

- [x] 定义 `IFreightTargetService` 与对应 DTO。
- [x] 实现添加指定司机：校验司机存在、可见性允许、名单唯一。
- [x] 实现移除指定司机。
- [x] 实现查询指定司机名单。
- [x] 指定司机模式名单为空时拒绝提交审核。

## 7. 货源附件

- [x] 定义 `IFreightAttachmentService` 与对应 DTO。
- [x] 实现添加附件：校验文件存在、分类、状态、归属与货源归属。
- [x] 实现移除附件。
- [x] 实现查询附件列表。

## 8. 货源浏览

- [x] 定义 `IFreightBrowseService` 与对应 DTO。
- [x] 实现货源分页浏览：仅招募中、审核通过、未过期。
- [x] 实现可见性判定：公开、指定司机、公开并指定司机优先。
- [x] 实现敏感信息按权限展示：司机不可见字段返回 `null`。
- [x] 抽取 `FreightDtoMapper` 共享映射逻辑，消除服务之间的具体类依赖
      （原 `FreightBrowseService` 直接依赖 `FreightManagementService` 具体类，会导致容器启动失败）。

## 9. WebApi 接口

- [x] 新增 `FreightController`（发布、修改、详情、状态变更、本人分页）。
- [x] 新增 `FreightAuditController`（待审核分页、通过、拒绝）。
- [x] 新增 `FreightTargetController`（添加与移除指定司机）。
- [x] 新增 `FreightAttachmentController`（添加与移除附件）。
- [x] 新增 `FreightBrowseController`（浏览与详情）。
- [x] `Program.cs` 注册货源服务（5 个）。

## 10. 测试与验证

- [x] 单元测试：数值与单位配对、零值拒绝、装货时间联动、定价联动、地区必填、版本递增字段判定（`FreightValidationRulesTests` 27 项）。
- [x] 集成测试：发布货源唯一编号与初始版本、敏感字段密文入库。
- [x] 集成测试：数值缺单位与零值被拒绝、装货时间与定价联动被拒绝。
- [x] 集成测试：修改本人货源成功、修改他人货源被拒绝、版本递增与不变。
- [x] 集成测试：版本递增时旧报价失效与报价历史写入。
- [x] 集成测试：提交、通过、拒绝、重新提交的历史留痕与动作区分。
- [x] 集成测试：可见性与指定名单联动、重复添加被拦截。
- [x] 集成测试：附件归属校验失败被拒绝。
- [x] 集成测试：浏览过滤条件、可见性判定、敏感字段按权限展示。
- [x] `dotnet build CityRelay.sln --no-incremental`：0 错误 0 警告。
- [x] 单元测试全部通过：`CityRelay.UnitTests` 72/72（配置测试库后 0 跳过）。
- [x] 集成测试全部通过：`CityRelay.IntegrationTests` 185/185（0 失败 0 跳过）。
- [x] `openspec validate --all --strict` 通过（13/13）。
- [x] `03_EF模型与基线结构比对.sql`：模型库与迁移库对 R3.1 基线差异为 0。

## 11. 遗留与待确认

- [ ] 后台 RBAC 权限判定：审核接口当前只校验审核人账户有效性。
- [ ] 确认指定司机模式下司机查看敏感地址是否需额外资格校验。
- [ ] 确认 `Freights.CargoType`、`WeightUnit`、`VolumeUnit`、`QuantityUnit` 的字典取值。
- [ ] 确认货源浏览分页上限与默认排序规则。
- [ ] 确认货源附件的数量与大小上限。
- [ ] 确认已下架或已过期货源是否允许重新上架。
- [ ] 确认货源修改的全量替换语义是否符合客户端交互预期（当前非敏感字段整体覆盖，
      敏感字段未携带时保留原值；客户端需先读取详情再整体提交）。

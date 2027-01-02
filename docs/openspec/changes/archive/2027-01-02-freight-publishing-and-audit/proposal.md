# 货源发布、审核与管理

## 1. 变更背景

截至 2026-12-30，DB04 司机模块与 DB05 车辆模块已完成落地，但 DB06 货源模块
仍然只有实体与 Fluent 映射，没有任何应用层契约、基础设施服务与接口：

1. `Freights`、`FreightTargets`、`FreightAttachments`、`FreightAuditRecords`
   四张表已按 R3.1 基线建成，但缺少发布货源、维护货源、变更货源状态的基本能力。
2. 货源资料审核流程缺失。规范 REQ-FREIGHT-012、REQ-FREIGHT-013 要求货源提交后进入待审核、
   审核通过后才进入招募中、审核拒绝必须记录意见、每次提交与审核必须新增审核历史，
   当前 `FreightAuditRecords` 表没有任何写入方。
3. 货源的跨表业务规则缺失。REQ-FREIGHT-003/004/005/006/009/010 要求数值与单位成对、
   地区编码必填、装货时间类型联动、定价模式联动、指定司机名单唯一性与可见性联动，
   这些规则目前只落在数据库 CHECK 与唯一约束上，缺少服务层的完整校验与可读错误。
4. REQ-FREIGHT-004 要求详细地址与联系电话加密保存，当前
   `OriginAddressCiphertext`、`DestinationAddressCiphertext`、
   `LoadingContactPhoneCiphertext`、`UnloadingContactPhoneCiphertext`
   四个字段没有任何写入方。
5. REQ-FREIGHT-014、REQ-FREIGHT-015 要求影响报价条件的修改递增 `FreightVersion`，
   并在同一事务内失效旧版本未完成报价并写入报价历史，当前没有任何版本管理能力。
6. 货源侧的枚举仍未统一：`FreightStatus`、`FreightAuditStatus`、
   `FreightLoadingTimeType`、`FreightPricingType`、`FreightVisibilityType`
   都是 `int` 底层枚举，与车辆侧、司机侧已完成的 `: byte` 底层枚举改造不一致；
   `FreightAuditRecords.PreviousAuditStatus`/`CurrentAuditStatus` 与
   `FreightAttachments.AttachmentType` 仍是实体层裸 `byte`。

## 2. 变更目标

1. 将货源相关枚举统一为 `: byte` 底层强类型枚举，并把裸 `byte` 状态字段
   改为强类型枚举属性。
2. 实现 `IFreightManagementService`：发布货源、查询本人货源、修改货源、
   变更货源状态（暂停/恢复/下架）、货源列表分页。
3. 实现 `IFreightAuditService`：提交审核、审核通过、审核拒绝、待审核分页、
   审核历史查询。
4. 实现 `IFreightTargetService`：指定司机名单的添加、移除与查询。
5. 实现 `IFreightAttachmentService`：货源附件的添加、移除与查询。
6. 实现 `IFreightBrowseService`：司机侧货源浏览与货源详情可见性判定。
7. 实现版本控制：影响报价条件的字段修改时递增 `FreightVersion`，
   并在同一事务内失效旧版本未完成报价、更新 `IsActive`、新增报价历史记录。
8. 新增货源相关控制器并注册服务。

## 3. 范围

### 包含

- 货源发布（草稿）与本人货源查询、修改
- 货源业务状态流转：草稿、待审核、招募中、暂停、下架
- 货源资料审核流程与审核历史留痕（含货源版本）
- 数值与单位成对校验、零值拒绝
- 起终点省市区编码校验（省、市必填，区县可选）
- 详细地址与装卸联系电话 AES-256-GCM 加密保存与按权限解密展示
- 装货时间类型联动校验（指定时间段 / 可协商 / 尽快）
- 定价模式联动校验（固定价格 / 自由报价 / 固定价格可议价）
- 币种默认 CNY
- 可见性类型与指定司机名单的联动校验
- 货源附件管理（货物图片 / 其他资料）
- 货源版本递增与旧报价失效事务
- 司机侧货源浏览与详情可见性判定
- 货源侧枚举统一

### 不包含

- 后台 RBAC 权限判定（角色/权限服务尚未落地，审核接口当前只校验审核人账户有效性）
- 司机报价提交、议价、报价接受（属于 DB07 报价模块）
- 成交记录生成与解除（属于 DB08 成交模块）
- 货源文件的实际上传（文件管理模块属于后续工作项，本期只校验附件归属与分类）
- 货源过期任务调度（后台任务能力属于后续工作项，本期提供状态判定与手动置过期接口）
- 企业货主、车队与企业车辆归属

## 4. 兼容性要求

本变更不得破坏 R3.1 数据库基线。

- 枚举统一以 `byte` 为底层类型，存储类型仍为 `TINYINT`；
  `Freights.LoadingTimeType`、`Freights.PricingType`、`Freights.VisibilityType`、
  `Freights.FreightStatus`、`Freights.AuditStatus`、
  `FreightAuditRecords.PreviousAuditStatus`、`FreightAuditRecords.CurrentAuditStatus`、
  `FreightAttachments.AttachmentType` 的列类型、可空性与默认值均不得改变。
- `FreightAuditRecords.AuditAction` 与 `OperatorType` 已使用 `AuditActionType`、
  `AuditOperatorType`（均为 `: byte` 底层），本次不得改变其列类型。
- 变更完成后必须重新执行 `docs/database/sql/03_EF模型与基线结构比对.sql`，
  模型库与迁移库对 R3.1 基线的结构差异必须保持为 0。
- `dotnet ef migrations has-pending-model-changes` 必须无待变更，
  即实体层枚举化改造不得产生数据库结构差异。

## 5. 关键设计决策

### 5.1 影响报价条件的字段集合

下列字段的变更视为影响报价条件，修改时递增 `FreightVersion` 并失效旧报价：

- 货物名称、货物描述、货物分类
- 重量、体积、数量及其单位
- 起终点省市区编码
- 装货时间类型、装货开始与结束时间
- 车型要求、要求车长、要求载重
- 定价模式、预期价格、币种

下列字段的变更**不**影响报价条件，不递增版本：

- 货源标题
- 详细地址、装卸联系人与联系电话
- 可见性类型
- 指定司机名单
- 货源附件
- 有效期 `ExpiresAt`

### 5.2 状态流转

> 2027-01-01 调整：取消管理员审核，由发布人自行上架，见 `changes/freight-publishing-adjust/`。

```
草稿 ──自行上架──> 招募中 ──暂停──> 暂停 ──恢复──> 招募中
  │                  │  │
  │                  │  ├──下架──> 下架 ──重新上架──> 招募中
  │                  │  └──过期──> 过期（仅到期后）
  └──下架──> 下架
```

- 上架与恢复由货源发布人本人直接设置，上架时审核状态置为通过。
- 暂停、下架、过期由发布人本人操作（过期同时受 `ExpiresAt` 约束）。
- 已下架、已过期货源可重新上架；已成交货源（`FreightStatus = 7`）不允许再变更状态或修改影响成交条件的字段。
- 每次自行上架在审核历史中写入一条 `Approved` 动作记录，操作人为发布人。

### 5.3 可见性与指定司机名单

- 公开（1）：不允许维护指定司机名单。
- 指定司机（2）：发布或提交审核前必须至少有一条指定司机记录。
- 公开并指定司机优先（3）：允许维护名单，所有符合条件的司机均可查看，
  名单内司机在列表中优先展示。
- 报价资格由服务层独立校验，可见性不影响资格判定。

### 5.4 敏感字段展示策略

- 货源列表接口不返回任何敏感明文。
- 货源详情接口：货源发布人可见全部敏感字段；
  司机仅在货源处于招募中且对该司机可见时可见起始地详细地址与装货联系电话，
  卸货地详细地址与卸货联系电话始终不向司机展示。
- 加密使用 AES-256-GCM，密文存储于基线指定的 `VARBINARY` 字段。

### 5.5 版本与旧报价失效

货源版本变化时，在同一事务内完成：

1. 递增 `Freights.FreightVersion`。
2. 查出该货源旧版本下未完成的报价（`IsActive = 1` 且状态不是已接受/已成交/已拒绝/已撤回）。
3. 将其状态置为已失效、`InvalidatedAt` 置为当前时间、`IsActive` 置为 `false`。
4. 为每条被失效的报价新增一条 `QuotationRecords` 历史，
   动作类型为系统使报价失效，操作人类型为系统。

`RowVersion` 只用于乐观并发控制，不替代 `FreightVersion`。

## 6. 待确认事项

1. 货源可见性为"指定司机"时，名单内的司机是否需要额外满足"司机审核通过且证件有效"
   才能看到货源详情中的敏感地址。当前实现按"可见即可见地址"处理，
   但司机资格校验由报价模块在提交报价时执行。
2. `Freights.CargoType`、`WeightUnit`、`VolumeUnit`、`QuantityUnit`
   四个字段在基线中为 `TINYINT` 且无 CHECK 约束，
   基线字典未定义具体取值（`CargoType` 标注"分类字典另行确定"）。
   当前按可空 `byte` 原样保留，不引入未经确认的枚举。
   2027-01-01 已确认：`CargoType` 改为选填文本 `NVARCHAR(50)`（见 `changes/freight-publishing-adjust/`）。
3. 货源浏览的分页上限与默认排序规则。当前默认按发布时间倒序、单页上限 100。
4. 货源附件的最大数量与单文件大小上限。当前不设上限，
   仅校验文件存在、归属、分类与状态。
5. 已下架或已过期的货源是否允许重新上架。当前实现为不允许，
   货主需要新建货源。（2027-01-01 已确认：已下架货源允许发布人重新上架；已过期货源不允许上架。）
6. 货源修改的全量替换语义是否符合客户端交互预期。当前实现为：
   请求中携带的非敏感字段整体覆盖原值，未携带的可空字段按清空处理并计为字段变化；
   起点地址、终点地址、装货电话、卸货电话等敏感字段在请求未携带时保留原值。
   客户端需先读取货源详情再整体提交，否则可能误清空未修改的字段。

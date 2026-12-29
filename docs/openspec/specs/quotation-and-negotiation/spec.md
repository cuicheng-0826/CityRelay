# 报价与议价规格

## Purpose

本模块负责司机报价、货主议价、司机响应、报价状态管理和报价历史。

涉及数据库表：DB07.Quotations、DB07.QuotationRecords。

## Requirements

### Requirement: REQ-QUOTATION-001 报价主体

每份报价 MUST 关联 FreightId、DriverId、VehicleId、FreightVersion，QuotationNo MUST 唯一。

#### Scenario: 提交报价

- **WHEN** 司机对货源提交报价
- **THEN** 系统创建 Quotation 记录并关联货源、司机、车辆与提交时的货源版本
- **AND** 生成唯一 QuotationNo

### Requirement: REQ-QUOTATION-002 报价资格

司机提交报价时 MUST 检查用户账户状态、司机状态、司机审核状态、必要司机证件、车辆状态、车辆审核状态、必要车辆证件、司机车辆授权、货源状态、货源可见性和货源版本。任何必要条件不满足时，MUST 拒绝提交报价。

#### Scenario: 资格齐备允许报价

- **GIVEN** 司机、车辆、证件、授权与货源状态全部满足要求
- **WHEN** 司机提交报价
- **THEN** 系统接受该报价
- **AND** 报价状态为待货主确认

#### Scenario: 车辆授权无效被拒绝

- **GIVEN** 司机使用他人车辆但没有有效授权
- **WHEN** 该司机提交报价
- **THEN** 系统拒绝提交
- **AND** 不产生报价记录

### Requirement: REQ-QUOTATION-003 报价金额

QuotationAmount MUST 大于零，报价币种 MUST 与货源 CurrencyCode 一致。

定价规则 MUST 为：固定价格下司机报价必须等于 ExpectedPrice；自由报价下司机可以自行填写金额；固定价格可议价下允许司机提出不同金额并进行协商。金额规则 MUST 由服务层校验。

#### Scenario: 固定价格报价必须等于预期价格

- **GIVEN** 货源定价模式为固定价格且 ExpectedPrice 为 1000.00
- **WHEN** 司机提交金额为 1200.00 的报价
- **THEN** 系统拒绝提交
- **AND** 仅接受与 ExpectedPrice 相等的金额

#### Scenario: 自由报价允许自定金额

- **GIVEN** 货源定价模式为自由报价
- **WHEN** 司机提交 1200.00 的报价
- **THEN** 系统接受该报价
- **AND** 报价金额大于零

### Requirement: REQ-QUOTATION-004 车辆快照

报价提交时 MUST 保存 VehiclePlateNumberSnapshot、VehicleTypeSnapshot、VehicleLengthSnapshot、VehicleLoadWeightSnapshot。后续车辆信息修改 MUST NOT 改变已有报价快照。

#### Scenario: 报价快照固化

- **WHEN** 报价被创建
- **THEN** 系统写入当时的车辆车牌、车型、车长与载重快照
- **AND** 快照不随后续车辆资料修改而变化

### Requirement: REQ-QUOTATION-005 有效报价限制

同一司机对同一货源 MUST 只能有一份占用待处理名额的报价，通过过滤唯一索引实现：

```sql
CREATE UNIQUE INDEX UX_Quotations_Active_Freight_Driver
ON dbo.Quotations(FreightId, DriverId)
WHERE IsActive = 1;
```

#### Scenario: 重复有效报价被拦截

- **GIVEN** 某司机对某货源已有一份有效报价
- **WHEN** 该司机再次提交报价
- **THEN** 过滤唯一索引拦截重复
- **AND** 既有有效报价保持不变

### Requirement: REQ-QUOTATION-006 IsActive 含义

IsActive MUST 仅表示报价是否占用待处理报价名额，MUST NOT 表示报价历史是否存在，也 MUST NOT 表示报价记录是否曾经有效。

状态与 IsActive MUST 一致：

| QuotationStatus | 含义       | IsActive |
| --------------- | ---------- | -------- |
| 1               | 待货主确认 | 1        |
| 2               | 议价中     | 1        |
| 3               | 已接受     | 0        |
| 4               | 已拒绝     | 0        |
| 5               | 已撤回     | 0        |
| 6               | 已失效     | 0        |
| 7               | 已成交     | 0        |

数据库 CHECK 约束 MUST 保证该关系。

#### Scenario: 状态与 IsActive 保持一致

- **WHEN** 报价状态变更为已接受、已拒绝、已撤回、已失效或已成交
- **THEN** 系统同步更新 IsActive 为 0
- **AND** CHECK 约束拦截不一致的数据写入

### Requirement: REQ-QUOTATION-007 状态定义

QuotationStatus MUST 取 1 待货主确认、2 议价中、3 已接受、4 已拒绝、5 已撤回、6 已失效、7 已成交。

#### Scenario: 状态取值受控

- **WHEN** 系统写入报价状态
- **THEN** 只使用 1 至 7 的既定取值
- **AND** 与数据库 CHECK 约束一致

### Requirement: REQ-QUOTATION-008 报价状态转换

司机提交报价后 MUST 进入待货主确认；货主发起议价后 MUST 进入议价中；司机提出新金额后 MUST 保持议价中；司机接受货主提出的议价金额后 MUST 回到待货主确认状态等待货主最终确认；货主接受报价后 MUST 进入接受状态并在同一事务中完成成交；货主拒绝报价后 MUST 进入已拒绝；司机撤回报价后 MUST 进入已撤回；因货源版本变化或其他业务条件导致报价不再有效时 MUST 进入已失效；成交完成后 MUST 进入已成交。

#### Scenario: 议价往返

- **GIVEN** 报价处于待货主确认
- **WHEN** 货主发起议价后司机提出新金额
- **THEN** 报价状态为议价中
- **AND** NegotiationRound 按规则递增

#### Scenario: 司机接受货主议价金额

- **GIVEN** 货主已提出议价金额且报价处于议价中
- **WHEN** 司机接受该议价金额
- **THEN** 报价状态回到待货主确认
- **AND** 等待货主最终确认

### Requirement: REQ-QUOTATION-009 议价金额

每次一方成功提出新的金额时，NegotiationRound MUST 增加 1，LastNegotiatedAt MUST 更新为当前 UTC 时间。

#### Scenario: 议价轮次递增

- **WHEN** 任一方成功提出新的报价金额
- **THEN** NegotiationRound 增加 1
- **AND** LastNegotiatedAt 更新为当前 UTC 时间

### Requirement: REQ-QUOTATION-010 议价历史

每次成功的报价金额变化 MUST 新增 QuotationRecords。历史记录 MUST 至少保存 SequenceNumber、ActionType、PreviousAmount、CurrentAmount、PreviousStatus、CurrentStatus、OperatorUserId、OperatorType、CreatedAt。

#### Scenario: 金额变化留痕

- **WHEN** 报价金额发生变化
- **THEN** 系统新增一条 QuotationRecords 记录
- **AND** 记录前后金额、前后状态与操作人

### Requirement: REQ-QUOTATION-011 议价操作类型

ActionType MUST 取 1 司机提交报价、2 司机修改报价、3 货主发起议价、4 司机提出新金额、5 货主接受报价、6 货主拒绝报价、7 司机撤回报价、8 系统失效报价、9 系统完成成交、10 司机接受货主提出的议价金额。

ActionType=4 表示司机提出新的金额，ActionType=10 表示司机接受当前货主提出的议价金额，两者 MUST NOT 混用。

#### Scenario: 区分提出新金额与接受议价

- **WHEN** 司机提交新的金额
- **THEN** 历史记录使用 ActionType=4
- **AND** 不使用 ActionType=10

#### Scenario: 司机接受货主议价金额

- **WHEN** 司机接受货主当前提出的议价金额
- **THEN** 历史记录使用 ActionType=10
- **AND** 不使用 ActionType=4

### Requirement: REQ-QUOTATION-012 历史金额

首次报价时 PreviousAmount MUST 为空、CurrentAmount MUST 为首次报价金额；金额修改时 PreviousAmount MUST 为修改前金额、CurrentAmount MUST 为修改后金额。不改变金额的状态操作可以记录相同的前后金额。

#### Scenario: 首次报价历史

- **WHEN** 记录司机首次报价的历史
- **THEN** PreviousAmount 为空
- **AND** CurrentAmount 等于首次报价金额

#### Scenario: 修改金额历史

- **WHEN** 记录报价金额修改
- **THEN** PreviousAmount 等于修改前金额
- **AND** CurrentAmount 等于修改后金额

### Requirement: REQ-QUOTATION-013 货源版本绑定

报价 MUST 保存提交时的 FreightVersion。货主接受报价时 MUST 重新校验报价版本与货源当前版本一致，版本不一致的报价 MUST NOT 被接受。

#### Scenario: 版本一致可接受

- **GIVEN** 报价的 FreightVersion 与货源当前版本一致
- **WHEN** 货主接受该报价
- **THEN** 版本校验通过
- **AND** 进入接受流程

#### Scenario: 版本不一致被拒绝

- **GIVEN** 货源版本已递增，报价仍绑定旧版本
- **WHEN** 货主尝试接受该报价
- **THEN** 系统拒绝接受
- **AND** 不产生成交记录

### Requirement: REQ-QUOTATION-014 SequenceNumber

同一报价的历史序号 MUST 从 1 开始递增，唯一维度为 QuotationId + SequenceNumber。系统 MUST NOT 使用无锁 MAX(SequenceNumber)+1，必须通过锁定报价主记录或其他并发安全方式生成序号。报价主表状态更新和历史记录新增 MUST 在同一事务中完成。

#### Scenario: 序号连续且唯一

- **WHEN** 报价依次产生多条历史
- **THEN** SequenceNumber 从 1 开始连续递增
- **AND** 同一 QuotationId 下不出现重复序号

#### Scenario: 并发写入历史

- **GIVEN** 同一报价存在并发历史写入
- **WHEN** 多个事务同时追加历史
- **THEN** 系统生成的序号互不重复
- **AND** 唯一约束拦截冲突写入

### Requirement: REQ-QUOTATION-015 接受资格

货主接受报价前 MUST 校验：当前操作人是货源发布人、货源处于允许成交的状态、报价属于该货源、报价状态允许接受、报价 FreightVersion 与货源当前版本一致、司机和车辆仍满足业务资格、车辆授权仍有效、报价金额和币种有效。

#### Scenario: 资格齐备允许接受

- **GIVEN** 货主是货源发布人且货源状态允许成交
- **AND** 报价状态、版本、司机车辆资格、授权、金额与币种均有效
- **WHEN** 货主接受该报价
- **THEN** 系统通过全部校验
- **AND** 在同一事务中完成接受与成交

#### Scenario: 授权已失效被拒绝

- **GIVEN** 报价对应的车辆授权在报价后已失效
- **WHEN** 货主接受该报价
- **THEN** 系统拒绝接受
- **AND** 不创建成交记录

## 验收标准

- 司机可以提交有效报价。
- 不符合资格的司机无法报价。
- 重复有效报价被阻止。
- 固定价格报价金额校验正确。
- 自由报价允许司机自定金额。
- 固定价格可议价允许协商。
- 报价状态转换正确。
- 每次金额变化都有历史。
- 历史序号不会发生并发重复。
- 货源版本变化后旧报价不能被接受。
- 报价与车辆快照保持稳定。

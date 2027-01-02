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

### Requirement: REQ-QUOTATION-101 报价提交主体

司机提交报价时 MUST 以当前登录用户对应的司机身份操作，MUST 使用本人名下处于正常且审核通过状态的车辆。报价 MUST 关联提交时的货源业务版本，报价编号 MUST 唯一。提交成功后报价状态 MUST 为待货主确认，MUST 占用待处理报价名额。

#### Scenario: 司机提交报价

- **GIVEN** 司机资格、车辆资格、授权与货源条件全部满足
- **WHEN** 司机对货源提交报价
- **THEN** 系统创建 Quotation 记录
- **AND** 报价状态为待货主确认
- **AND** 报价占用待处理名额
- **AND** 生成唯一 QuotationNo

#### Scenario: 提交时货源版本被记录

- **GIVEN** 货源当前业务版本为 3
- **WHEN** 司机提交报价
- **THEN** 报价保存的 FreightVersion 为 3

### Requirement: REQ-QUOTATION-102 报价金额与币种

报价金额 MUST 大于零。报价币种 MUST 与货源币种一致，MUST NOT 由报价请求自定义。定价模式为固定价格时，司机报价金额 MUST 等于货源预期价格；定价模式为司机自由报价或固定价格可议价时，司机报价金额 MUST 大于零。议价阶段提出的新金额 MUST 遵守同样的金额规则。

#### Scenario: 固定价格报价金额必须相等

- **GIVEN** 货源定价模式为固定价格且预期价格为 1000.00
- **WHEN** 司机提交金额 1200.00 的报价
- **THEN** 系统拒绝提交
- **AND** 不产生报价记录

#### Scenario: 自由报价允许自定金额

- **GIVEN** 货源定价模式为司机自由报价
- **WHEN** 司机提交金额 1200.00 的报价
- **THEN** 系统接受该报价

#### Scenario: 币种不一致被拒绝

- **GIVEN** 货源币种为 CNY
- **WHEN** 司机提交币种为 USD 的报价
- **THEN** 系统拒绝提交

#### Scenario: 零与负数金额被拒绝

- **WHEN** 司机提交金额为零或负数的报价
- **THEN** 系统拒绝提交

### Requirement: REQ-QUOTATION-103 报价资格校验

司机提交报价时 MUST 校验司机账户状态、司机档案存在性、司机状态、司机审核状态、必要司机证件有效性、车辆状态、车辆审核状态、司机车辆授权有效性、货源状态、货源审核状态、货源有效期、货源可见性与司机资格。任一必要条件不满足时 MUST 拒绝提交报价且 MUST NOT 产生报价记录。

#### Scenario: 证件无效被拒绝

- **GIVEN** 司机缺少审核通过且在有效期内的必要证件
- **WHEN** 该司机提交报价
- **THEN** 系统拒绝提交
- **AND** 不产生报价记录

#### Scenario: 车辆授权无效被拒绝

- **GIVEN** 司机使用他人车辆但不存在有效授权
- **WHEN** 该司机提交报价
- **THEN** 系统拒绝提交

#### Scenario: 货源不可见被拒绝

- **GIVEN** 货源可见范围为仅指定司机可见且该司机不在指定名单中
- **WHEN** 该司机提交报价
- **THEN** 系统拒绝提交

#### Scenario: 货源已过期被拒绝

- **GIVEN** 货源已超过有效期
- **WHEN** 司机提交报价
- **THEN** 系统拒绝提交

### Requirement: REQ-QUOTATION-104 重复有效报价拦截

同一司机对同一货源 MUST 只能存在一份占用待处理名额的报价，由过滤唯一索引保证。系统 MUST 将唯一约束冲突转换为可读的业务错误，MUST NOT 产生未处理的技术异常。

#### Scenario: 重复有效报价被拦截

- **GIVEN** 某司机对某货源已有一份占用名额的报价
- **WHEN** 该司机再次提交报价
- **THEN** 系统拒绝提交
- **AND** 既有有效报价保持不变

### Requirement: REQ-QUOTATION-105 司机修改报价金额

司机 MUST 能在报价处于待货主确认状态时修改报价金额。修改 MUST 由报价对应的司机本人操作。修改后状态 MUST 保持待货主确认，MUST 继续占用待处理名额，MUST NOT 递增议价轮次。

#### Scenario: 司机修改金额

- **GIVEN** 报价处于待货主确认且操作人是报价对应的司机
- **WHEN** 司机修改报价金额
- **THEN** 报价金额更新
- **AND** 报价状态保持待货主确认
- **AND** 新增一条历史记录

#### Scenario: 非报价司机修改被拒绝

- **GIVEN** 用户不是报价对应的司机
- **WHEN** 该用户修改报价金额
- **THEN** 系统拒绝操作

#### Scenario: 议价中不可直接修改金额

- **GIVEN** 报价处于议价中
- **WHEN** 司机修改报价金额
- **THEN** 系统拒绝操作
- **AND** 提示应使用还价操作

### Requirement: REQ-QUOTATION-106 货主发起议价

货主 MUST 能在报价处于待货主确认状态时发起议价并提出议价金额。发起议价 MUST 由货源发布人操作，状态 MUST 推进到议价中，MUST 递增议价轮次，MUST 更新最近议价时间，MUST 新增一条历史记录记录货主提出的议价金额。

#### Scenario: 货主发起议价

- **GIVEN** 报价处于待货主确认且操作人是货源发布人
- **WHEN** 货主发起议价并提出金额
- **THEN** 报价状态为议价中
- **AND** 议价轮次增加 1
- **AND** 最近议价时间更新
- **AND** 新增一条历史记录

#### Scenario: 非发布人发起议价被拒绝

- **GIVEN** 用户不是该货源的发布人
- **WHEN** 该用户发起议价
- **THEN** 系统拒绝操作

### Requirement: REQ-QUOTATION-107 司机还价与接受货主议价金额

司机 MUST 能在报价处于议价中状态时提出新的报价金额，此时状态 MUST 保持议价中，MUST 递增议价轮次。司机 MUST 能在报价处于议价中状态时接受货主当前提出的议价金额，此时报价金额 MUST 更新为该议价金额，状态 MUST 回到待货主确认等待货主最终确认。司机 MUST NOT 在不存在货主议价金额时执行接受操作。

#### Scenario: 司机提出新金额

- **GIVEN** 报价处于议价中
- **WHEN** 司机提出新的报价金额
- **THEN** 报价金额更新
- **AND** 报价状态保持议价中
- **AND** 议价轮次增加 1
- **AND** 历史记录动作类型为司机提出新金额

#### Scenario: 司机接受货主议价金额

- **GIVEN** 货主已提出议价金额且报价处于议价中
- **WHEN** 司机接受该议价金额
- **THEN** 报价金额更新为货主议价金额
- **AND** 报价状态回到待货主确认
- **AND** 历史记录动作类型为司机接受货主议价金额
- **AND** 议价轮次不增加

#### Scenario: 无货主议价金额时接受被拒绝

- **GIVEN** 报价处于议价中但不存在货主提出的议价金额
- **WHEN** 司机执行接受货主议价金额操作
- **THEN** 系统拒绝操作

### Requirement: REQ-QUOTATION-108 货主接受与拒绝报价

货主接受报价前 MUST 校验操作人是货源发布人、货源处于允许成交的状态、报价属于该货源、报价状态允许接受、报价版本与货源当前版本一致、司机与车辆资格仍然满足、车辆授权仍然有效、报价金额大于零且币种与货源一致。校验通过后报价状态 MUST 推进到已接受，MUST 释放待处理名额，MUST 记录接受时间，MUST 新增一条历史记录。货主拒绝报价时状态 MUST 推进到已拒绝，MUST 释放待处理名额，MUST 记录拒绝时间，MUST 新增一条历史记录。

#### Scenario: 货主接受报价

- **GIVEN** 全部接受条件均满足
- **WHEN** 货主接受该报价
- **THEN** 报价状态为已接受
- **AND** 报价不再占用待处理名额
- **AND** 接受时间被记录
- **AND** 新增一条历史记录

#### Scenario: 版本不一致被拒绝

- **GIVEN** 货源版本已递增而报价仍绑定旧版本
- **WHEN** 货主尝试接受该报价
- **THEN** 系统拒绝接受
- **AND** 不产生历史记录

#### Scenario: 授权已失效被拒绝

- **GIVEN** 报价对应的车辆授权在报价后已失效
- **WHEN** 货主接受该报价
- **THEN** 系统拒绝接受

#### Scenario: 货主拒绝报价

- **GIVEN** 报价处于待货主确认或议价中
- **WHEN** 货主拒绝该报价
- **THEN** 报价状态为已拒绝
- **AND** 报价不再占用待处理名额
- **AND** 拒绝时间被记录
- **AND** 新增一条历史记录

### Requirement: REQ-QUOTATION-109 司机撤回报价

司机 MUST 能在报价处于待货主确认或议价中状态时撤回报价。撤回 MUST 由报价对应的司机本人操作，状态 MUST 推进到已撤回，MUST 释放待处理名额，MUST 记录撤回时间，MUST 新增一条历史记录。已接受、已拒绝、已撤回、已失效、已成交的报价 MUST NOT 被撤回。

#### Scenario: 司机撤回报价

- **GIVEN** 报价处于待货主确认
- **WHEN** 报价对应的司机撤回报价
- **THEN** 报价状态为已撤回
- **AND** 报价不再占用待处理名额
- **AND** 撤回时间被记录

#### Scenario: 终态报价不可撤回

- **GIVEN** 报价处于已拒绝状态
- **WHEN** 司机撤回报价
- **THEN** 系统拒绝操作

### Requirement: REQ-QUOTATION-110 报价状态机受控

报价状态流转 MUST 受控，司机修改金额 MUST 保持待货主确认状态，货主发起议价 MUST 推进到议价中，司机提出新金额 MUST 保持议价中，司机接受货主议价金额 MUST 回到待货主确认，货主接受 MUST 推进到已接受，货主拒绝 MUST 推进到已拒绝，司机撤回 MUST 推进到已撤回，系统失效 MUST 推进到已失效，系统成交 MUST 推进到已成交。已拒绝、已撤回、已失效、已成交 MUST 为终态，MUST NOT 再流转到其他状态。

#### Scenario: 终态不可继续流转

- **GIVEN** 报价处于已拒绝状态
- **WHEN** 任意一方尝试对该报价执行状态变更
- **THEN** 系统拒绝操作

#### Scenario: 状态与名额同步

- **WHEN** 报价状态变更为已接受、已拒绝、已撤回、已失效或已成交
- **THEN** 系统同步更新待处理名额标识为不占用
- **AND** 与数据库 CHECK 约束保持一致

### Requirement: REQ-QUOTATION-111 报价历史完整性

报价的每一次状态变更或金额变更 MUST 新增一条报价历史记录。历史记录 MUST 保存报价标识、递增序号、货源版本、动作类型、前后金额、前后状态、操作人、操作人类型与操作时间。首次报价时前金额 MUST 为空；金额修改时前金额 MUST 为修改前金额、后金额 MUST 为修改后金额；不改变金额的状态操作可以记录相同的前后金额。

#### Scenario: 首次报价历史

- **WHEN** 记录司机首次报价的历史
- **THEN** 前金额为空
- **AND** 后金额等于首次报价金额

#### Scenario: 状态变更历史

- **WHEN** 报价状态发生变更但金额未变
- **THEN** 新增一条历史记录
- **AND** 记录前后状态
- **AND** 前后金额相同

### Requirement: REQ-QUOTATION-112 历史序号并发安全

同一报价的历史序号 MUST 从 1 开始连续递增，唯一维度为报价标识与序号。系统 MUST NOT 使用无锁的最大序号加一方式生成序号，MUST 通过锁定报价主记录或其他并发安全方式生成。报价主表状态更新与历史记录新增 MUST 在同一事务中完成。货源版本变更导致的旧报价失效路径 MUST 使用同一套并发安全的序号生成方式。

#### Scenario: 序号连续且唯一

- **WHEN** 报价依次产生多条历史
- **THEN** 序号从 1 开始连续递增
- **AND** 同一报价下不出现重复序号

#### Scenario: 并发写入历史

- **GIVEN** 同一报价存在并发历史写入
- **WHEN** 多个事务同时追加历史
- **THEN** 系统生成的序号互不重复
- **AND** 唯一约束拦截冲突写入

#### Scenario: 货源版本变更失效报价的序号安全

- **GIVEN** 货源版本变更需要失效多条旧报价
- **WHEN** 系统写入失效历史
- **THEN** 每条报价的序号在各自报价内连续且唯一
- **AND** 不使用无锁的最大序号加一方式

### Requirement: REQ-QUOTATION-113 报价快照固化

报价创建时 MUST 保存车牌快照、车型快照、车长快照与载重快照。后续车辆资料修改 MUST NOT 改变已有报价的快照。

#### Scenario: 报价快照固化

- **WHEN** 报价被创建
- **THEN** 系统写入当时的车辆车牌、车型、车长与载重快照
- **AND** 快照不随后续车辆资料修改而变化

### Requirement: REQ-QUOTATION-114 报价操作人类型记录

报价历史记录 MUST 记录操作人类型，操作人类型取值 MUST 与代码中已定义的枚举一致：1 司机、2 货主、3 系统、4 平台后台管理员。系统自动触发的报价失效 MUST 记录为系统操作且操作人标识为空。

> 注：2026-12-31 项目负责人裁定，操作人类型以代码定义为准（1 司机、2 货主、3 系统、4 平台后台管理员），基线表设计文档 `DB07/20_QuotationRecords.md` 已同步修订。

#### Scenario: 系统失效记录为系统操作

- **GIVEN** 货源版本变更导致报价自动失效
- **WHEN** 系统写入失效历史
- **THEN** 操作人类型为系统
- **AND** 操作人标识为空

#### Scenario: 司机操作记录为司机类型

- **WHEN** 司机提交报价或修改金额
- **THEN** 历史记录的操作人类型为司机
- **AND** 操作人标识为该司机对应的用户

#### Scenario: 货主操作记录为货主类型

- **WHEN** 货主发起议价、接受或拒绝报价
- **THEN** 历史记录的操作人类型为货主
- **AND** 操作人标识为该货主用户

### Requirement: REQ-QUOTATION-016 报价资格未满足反馈

报价资格判定未通过时，系统 MUST 拒绝提交报价，且拒绝响应的错误消息 MUST 聚合全部未满足检查项的未满足原因与对应补充指引摘要。资格判定结果 MUST 为每个检查项返回检查编码、名称、是否通过、未满足原因与补充指引，指引文案 MUST 与司机端展示一致并指向可完成补足操作的具体页面。

#### Scenario: 多项不满足时聚合失败项与指引

- **GIVEN** 司机资料未审核通过且缺少有效驾驶证
- **WHEN** 查询本人报价资格
- **THEN** 两个检查项均返回未满足原因与补充指引
- **WHEN** 该司机提交报价
- **THEN** 系统拒绝提交且不产生报价记录
- **AND** 错误消息同时包含「司机资料尚未审核通过」与「缺少有效证件：驾驶证」及对应指引摘要

#### Scenario: 条件补足后允许提交

- **GIVEN** 司机按指引补齐证件且审核通过、资料审核状态为通过
- **WHEN** 重新提交报价
- **THEN** 系统接受该报价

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

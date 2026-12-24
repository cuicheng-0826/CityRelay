- # 报价与议价规格

  ## 1. 概述

  本模块负责司机报价、货主议价、司机响应、报价状态管理和报价历史。

  涉及数据库表：

  - Quotations
  - QuotationRecords

  ## 2. 报价创建

  ### REQ-QUOTATION-001 报价主体

  每份报价必须关联：

  - FreightId。
  - DriverId。
  - VehicleId。
  - FreightVersion。

  QuotationNo 必须唯一。

  ### REQ-QUOTATION-002 报价资格

  司机提交报价时必须检查：

  1. 用户账户状态。
  2. 司机状态。
  3. 司机审核状态。
  4. 必要司机证件。
  5. 车辆状态。
  6. 车辆审核状态。
  7. 必要车辆证件。
  8. 司机车辆授权。
  9. 货源状态。
  10. 货源可见性。
  11. 货源版本。

  任何必要条件不满足时，拒绝提交报价。

  ### REQ-QUOTATION-003 报价金额

  QuotationAmount 必须大于零。

  报价币种必须与货源 CurrencyCode 一致。

  定价规则：

  - 固定价格：司机报价必须等于 ExpectedPrice。
  - 自由报价：司机可以自行填写金额。
  - 固定价格可议价：允许司机提出不同金额并进行协商。

  金额规则必须由服务层校验。

  ### REQ-QUOTATION-004 车辆快照

  报价提交时保存：

  - VehiclePlateNumberSnapshot。
  - VehicleTypeSnapshot。
  - VehicleLengthSnapshot。
  - VehicleLoadWeightSnapshot。

  后续车辆信息修改不得改变已有报价快照。

  ## 3. 有效报价唯一性

  ### REQ-QUOTATION-005 有效报价限制

  同一司机对同一货源只能有一份占用待处理名额的报价。

  通过过滤唯一索引实现：

  ```
  CREATE UNIQUE INDEX UX_Quotations_Active_Freight_Driver
  ON dbo.Quotations(FreightId, DriverId)
  WHERE IsActive = 1;
  ```

  ### REQ-QUOTATION-006 IsActive 含义

  IsActive 仅表示报价是否占用待处理报价名额。

  它不表示报价历史是否存在，也不表示报价记录是否曾经有效。

  状态与 IsActive 必须一致：

  | QuotationStatus | 含义       | IsActive |
  | --------------- | ---------- | -------- |
  | 1               | 待货主确认 | 1        |
  | 2               | 议价中     | 1        |
  | 3               | 已接受     | 0        |
  | 4               | 已拒绝     | 0        |
  | 5               | 已撤回     | 0        |
  | 6               | 已失效     | 0        |
  | 7               | 已成交     | 0        |

  数据库 CHECK 约束应保证该关系。

  ## 4. 报价状态

  ### REQ-QUOTATION-007 状态定义

  QuotationStatus：

  1. 待货主确认。
  2. 议价中。
  3. 已接受。
  4. 已拒绝。
  5. 已撤回。
  6. 已失效。
  7. 已成交。

  ### REQ-QUOTATION-008 报价状态转换

  司机提交报价后进入待货主确认。

  货主发起议价后进入议价中。

  司机提出新金额后保持议价中。

  司机接受货主提出的议价金额后，报价回到待货主确认状态，等待货主最终确认。

  货主接受报价后进入接受状态，并在同一事务中完成成交。

  货主拒绝报价后进入已拒绝。

  司机撤回报价后进入已撤回。

  货源版本变化或其他业务条件导致报价不再有效时进入已失效。

  成交完成后进入已成交。

  ## 5. 议价规则

  ### REQ-QUOTATION-009 议价金额

  每次一方成功提出新的金额时，NegotiationRound 增加 1。

  LastNegotiatedAt 更新为当前 UTC 时间。

  ### REQ-QUOTATION-010 议价历史

  每次成功的报价金额变化都必须新增 QuotationRecords。

  历史记录至少保存：

  - SequenceNumber。
  - ActionType。
  - PreviousAmount。
  - CurrentAmount。
  - PreviousStatus。
  - CurrentStatus。
  - OperatorUserId。
  - OperatorType。
  - CreatedAt。

  ### REQ-QUOTATION-011 议价操作类型

  ActionType：

  1. 司机提交报价。
  2. 司机修改报价。
  3. 货主发起议价。
  4. 司机提出新金额。
  5. 货主接受报价。
  6. 货主拒绝报价。
  7. 司机撤回报价。
  8. 系统失效报价。
  9. 系统完成成交。
  10. 司机接受货主提出的议价金额。

  ActionType=4 表示司机提出新的金额。

  ActionType=10 表示司机接受当前货主提出的议价金额。

  两者不得混用。

  ### REQ-QUOTATION-012 历史金额

  首次报价：

  PreviousAmount 为空。

  CurrentAmount 为首次报价金额。

  金额修改：

  PreviousAmount 为修改前金额。

  CurrentAmount 为修改后金额。

  不改变金额的状态操作可以记录相同的前后金额。

  ## 6. 报价版本

  ### REQ-QUOTATION-013 货源版本绑定

  报价必须保存提交时的 FreightVersion。

  货主接受报价时，必须重新校验报价版本与货源当前版本一致。

  版本不一致的报价不得接受。

  ## 7. 报价历史序号

  ### REQ-QUOTATION-014 SequenceNumber

  同一报价的历史序号从 1 开始递增。

  唯一维度：

  QuotationId + SequenceNumber。

  不能使用无锁 MAX(SequenceNumber)+1。

  必须通过锁定报价主记录或其他并发安全方式生成序号。

  报价主表状态更新和历史记录新增必须在同一事务中完成。

  ## 8. 报价接受

  ### REQ-QUOTATION-015 接受资格

  货主接受报价前必须校验：

  - 当前操作人是货源发布人。
  - 货源处于允许成交的状态。
  - 报价属于该货源。
  - 报价状态允许接受。
  - 报价 FreightVersion 与货源当前版本一致。
  - 司机和车辆仍满足业务资格。
  - 车辆授权仍有效。
  - 报价金额和币种有效。

  ## 9. 验收标准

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

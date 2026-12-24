# Deal Record

## Purpose
定义货主最终接受报价后生成撮合成交记录，以及成交记录的解除处理。

## Requirements

### Requirement: 接受报价形成成交
系统 MUST 仅在货主最终接受报价时形成撮合成交记录。

#### Scenario: 成交事务
- WHEN 货主接受报价
- THEN 系统 MUST 在一个事务中校验货主、货源、报价版本、司机、车辆、证件及授权
- AND MUST 创建成交记录
- AND MUST 将选中报价置为已成交
- AND MUST 将同货源其他待处理报价置为失效
- AND MUST 将货源置为已成交
- AND 任一步失败 MUST 回滚整个事务。

### Requirement: 成交快照
系统 MUST 在成交时保存必要的货源、货物、地点、装货时间和车辆快照，后续资料变化不得改写快照。

### Requirement: 成交不是运输订单
系统 MUST 将成交记录限定为信息撮合结果，不得将其解释为运输履约单。

### Requirement: 成交解除
系统 MUST 保留成交记录，不得通过物理删除实现解除或取消。

#### Scenario: 解除申请被拒绝
- WHEN 解除申请被拒绝
- THEN 成交状态 MUST 恢复为有效
- AND 当前解除申请字段 MUST 清空
- AND 申请与拒绝过程 MUST 保留在成交历史记录中。

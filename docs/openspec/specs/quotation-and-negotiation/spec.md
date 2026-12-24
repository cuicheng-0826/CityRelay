# Quotation and Negotiation

## Purpose
定义司机报价、货主议价、司机回应、拒绝、撤回和报价失效行为。

## Requirements

### Requirement: 司机提交报价
系统 MUST 允许符合资格的司机针对可见且正在招募的货源提交报价。

#### Scenario: 提交报价
- WHEN 司机提交报价
- THEN 系统 MUST 校验货源状态、可见范围、货源版本、司机资格、车辆状态、证件和车辆授权
- AND MUST 保存报价对应的 `FreightVersion` 与车辆快照。

### Requirement: 同一司机待处理报价唯一
系统 MUST 保证同一司机针对同一货源最多存在一份待处理报价。

#### Scenario: 旧报价终止后重新报价
- WHEN 旧报价已拒绝、撤回或失效
- THEN 司机 MAY 针对同一货源重新提交报价。

### Requirement: 双向议价
系统 MUST 保存每次议价金额变化和操作历史。

#### Scenario: 司机接受货主议价
- WHEN 司机接受货主提出的金额
- THEN 报价 MUST 继续等待货主最终确认
- AND 系统 MUST NOT 将该动作视为成交。

### Requirement: 报价状态与名额
系统 MUST 将 `IsActive` 仅用于表示是否占用待处理报价名额；状态 1/2 对应 IsActive=1，状态 3/4/5/6/7 对应 IsActive=0。

#### Scenario: 报价被撤回
- WHEN 司机撤回报价
- THEN 报价状态 MUST 更新为已撤回
- AND 对应历史 MUST 在同一事务中新增。

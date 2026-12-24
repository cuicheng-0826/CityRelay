# Freight Publishing

## Purpose
定义货主发布货源、货源审核、可见范围和版本管理。

## Requirements

### Requirement: 货主发布货源
系统 MUST 允许个人货主创建、提交和管理自己的货源。

#### Scenario: 提交货源审核
- WHEN 货主提交货源
- THEN 系统 MUST 将货源置为待审核
- AND MUST 写入对应审核历史。

### Requirement: 货源可见范围
系统 MUST 支持公开、指定司机、公开并指定司机优先三种可见范围。

#### Scenario: 指定司机货源
- WHEN 货源可见范围为指定司机
- THEN 只有指定名单内且满足司机资格的司机可以查看该货源。

### Requirement: 货源版本
系统 MUST 对影响报价条件的货源变更递增 `FreightVersion`。

#### Scenario: 已有报价时修改关键条件
- WHEN 货源关键条件变更并导致版本递增
- THEN 旧版本未完成报价 MUST 失效
- AND 对应报价历史 MUST 在同一事务中新增。

### Requirement: 成交货源不可修改关键条件
- WHEN 货源已经成交
- THEN 系统 MUST 禁止修改影响成交条件的关键字段。

# Driver and Vehicle

## Purpose
定义个人司机档案、证件、车辆及司机使用车辆的授权关系。

## Requirements

### Requirement: 司机档案
系统 MUST 将司机档案关联到一个个人账户，且同一用户最多拥有一条司机档案。

#### Scenario: 司机报价资格校验
- WHEN 司机提交报价
- THEN 系统 MUST 校验用户账户、司机状态、审核状态及适用证件有效性。

### Requirement: 证件版本管理
系统 MUST 以新增版本方式保存证件换发记录，不得覆盖历史证件版本。

#### Scenario: 新证件审核通过
- WHEN 新证件版本审核通过
- THEN 系统 MUST 在同一事务中切换当前版本
- AND 历史证件记录 MUST 保留。

### Requirement: 车辆授权
系统 MUST 区分车主本人使用与车主授权使用。

#### Scenario: 他人使用车辆
- WHEN 司机使用非本人所有车辆提交报价
- THEN 系统 MUST 校验车主授权在操作时有效
- AND 同一司机与车辆的有效授权时间段不得重叠。

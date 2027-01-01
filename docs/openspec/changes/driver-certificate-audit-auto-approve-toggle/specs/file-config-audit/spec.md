## ADDED Requirements

### Requirement: REQ-INFRA-020 司机证件人工审核开关配置

系统配置 MUST 支持键 DRIVER_CERTIFICATE_MANUAL_AUDIT_ENABLED 控制司机证件人工审核开关：ConfigValue 仅允许 true 或 false（大小写不敏感），配置分组 MUST 为 AUDIT。**默认状态为关闭（自动审核通过）**：配置行不存在、IsEnabled 为 false 或取值无法解析时，系统 MUST 按自动审核通过处理；仅取值为 true（或 1）且启用时按人工审核处理。管理员 MUST 通过后台系统配置页面创建与修改该配置，修改留痕沿用配置管理既有要求。

#### Scenario: 创建开关配置

- **WHEN** 管理员在系统配置页创建键 DRIVER_CERTIFICATE_MANUAL_AUDIT_ENABLED、值为 true 的配置
- **THEN** 系统保存配置且司机新提交的证件进入待审核

#### Scenario: 配置缺失默认自动审核通过

- **GIVEN** 该配置行不存在
- **WHEN** 司机提交证件审核
- **THEN** 系统按默认关闭处理，证件自动审核通过

#### Scenario: 开关取值 true 时人工审核

- **GIVEN** 配置值为 true 且 IsEnabled 为 true
- **WHEN** 司机提交证件审核
- **THEN** 系统按人工审核处理，证件进入待审核

#### Scenario: 取值非法按默认自动通过处理

- **GIVEN** 配置值为 true/false/1/0 以外的内容
- **WHEN** 司机提交证件审核
- **THEN** 系统按默认关闭处理，证件自动审核通过

#### Scenario: 配置禁用按默认自动通过处理

- **GIVEN** 配置行存在但 IsEnabled 为 false
- **WHEN** 司机提交证件审核
- **THEN** 系统按默认关闭处理，证件自动审核通过

#### Scenario: 无权限管理开关

- **WHEN** 不具备 SYSTEM_CONFIG_MANAGE 权限的操作人尝试创建或修改该配置
- **THEN** 系统拒绝操作且开关状态不变

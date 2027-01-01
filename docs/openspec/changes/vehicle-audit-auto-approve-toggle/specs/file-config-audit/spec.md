## ADDED Requirements

### Requirement: REQ-INFRA-023 车辆资料人工审核开关配置

系统配置 MUST 支持键 VEHICLE_PROFILE_MANUAL_AUDIT_ENABLED 控制车辆资料人工审核开关：ConfigValue 仅允许 true 或 false（大小写不敏感），配置分组 MUST 为 AUDIT。**默认状态为关闭（自动审核通过）**：配置行不存在、IsEnabled 为 false 或取值无法解析时，系统 MUST 按自动审核通过处理；仅取值为 true（或 1）且启用时按人工审核处理。管理员 MUST 通过后台审核管理页「审核开关」控制区或系统配置页创建与修改该配置，修改留痕沿用配置管理既有要求。

#### Scenario: 创建开关配置

- **WHEN** 管理员在后台审核开关控制区或系统配置页创建键 VEHICLE_PROFILE_MANUAL_AUDIT_ENABLED、值为 true 的配置
- **THEN** 系统保存配置且车辆新提交的资料进入待审核

#### Scenario: 配置缺失默认自动审核通过

- **GIVEN** 该配置行不存在
- **WHEN** 车主提交车辆资料审核
- **THEN** 系统按默认关闭处理，车辆资料自动审核通过

#### Scenario: 开关取值 true 时人工审核

- **GIVEN** 配置值为 true 且 IsEnabled 为 true
- **WHEN** 车主提交车辆资料审核
- **THEN** 系统按人工审核处理，车辆进入待审核

#### Scenario: 取值非法按默认自动通过处理

- **GIVEN** 配置值为 true/false/1/0 以外的内容
- **WHEN** 车主提交车辆资料审核
- **THEN** 系统按默认关闭处理，车辆资料自动审核通过

#### Scenario: 配置禁用按默认自动通过处理

- **GIVEN** 配置行存在但 IsEnabled 为 false
- **WHEN** 车主提交车辆资料审核
- **THEN** 系统按默认关闭处理，车辆资料自动审核通过

#### Scenario: 无权限管理开关

- **WHEN** 不具备 SYSTEM_CONFIG_MANAGE 权限的操作人尝试创建或修改该配置
- **THEN** 系统拒绝操作且开关状态不变

### Requirement: REQ-INFRA-024 车辆证件人工审核开关配置

系统配置 MUST 支持键 VEHICLE_CERTIFICATE_MANUAL_AUDIT_ENABLED 控制车辆证件人工审核开关：ConfigValue 仅允许 true 或 false（大小写不敏感），配置分组 MUST 为 AUDIT。**默认状态为关闭（自动审核通过）**：配置行不存在、IsEnabled 为 false 或取值无法解析时，系统 MUST 按自动审核通过处理；仅取值为 true（或 1）且启用时按人工审核处理。管理员 MUST 通过后台审核管理页「审核开关」控制区或系统配置页创建与修改该配置，修改留痕沿用配置管理既有要求。

#### Scenario: 创建开关配置

- **WHEN** 管理员在后台审核开关控制区或系统配置页创建键 VEHICLE_CERTIFICATE_MANUAL_AUDIT_ENABLED、值为 true 的配置
- **THEN** 系统保存配置且车辆新提交的证件进入待审核

#### Scenario: 配置缺失默认自动审核通过

- **GIVEN** 该配置行不存在
- **WHEN** 车主提交车辆证件审核
- **THEN** 系统按默认关闭处理，车辆证件自动审核通过

#### Scenario: 开关取值 true 时人工审核

- **GIVEN** 配置值为 true 且 IsEnabled 为 true
- **WHEN** 车主提交车辆证件审核
- **THEN** 系统按人工审核处理，车辆证件进入待审核

#### Scenario: 取值非法按默认自动通过处理

- **GIVEN** 配置值为 true/false/1/0 以外的内容
- **WHEN** 车主提交车辆证件审核
- **THEN** 系统按默认关闭处理，车辆证件自动审核通过

#### Scenario: 配置禁用按默认自动通过处理

- **GIVEN** 配置行存在但 IsEnabled 为 false
- **WHEN** 车主提交车辆证件审核
- **THEN** 系统按默认关闭处理，车辆证件自动审核通过

#### Scenario: 无权限管理开关

- **WHEN** 不具备 SYSTEM_CONFIG_MANAGE 权限的操作人尝试创建或修改该配置
- **THEN** 系统拒绝操作且开关状态不变

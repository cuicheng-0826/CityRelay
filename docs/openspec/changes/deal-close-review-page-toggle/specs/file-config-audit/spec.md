## ADDED Requirements

### Requirement: REQ-INFRA-025 成交解除人工审核开关配置

系统配置 MUST 支持键 `DEAL_CLOSE_MANUAL_AUDIT_ENABLED` 控制成交解除人工审核开关：配置分组 MUST 为 `AUDIT`。**默认状态为关闭（自动确认解除）**：配置行不存在、`IsEnabled` 为 false、取值为 false/0 或无法解析时，系统 MUST 自动确认解除；仅取值为 true（或 1）且启用时按人工审核处理。管理员 MUST 通过后台审核管理页「审核开关」控制区或系统配置页创建与修改该配置，修改留痕沿用配置管理既有要求；读取 MUST 实时生效（无缓存）。

#### Scenario: 配置缺失默认自动确认解除

- **GIVEN** `DEAL_CLOSE_MANUAL_AUDIT_ENABLED` 配置行不存在
- **WHEN** 用户申请解除成交
- **THEN** 系统按默认关闭处理，自动确认解除

#### Scenario: 创建或修改开关配置

- **WHEN** 管理员在审核开关控制区或系统配置页创建键 `DEAL_CLOSE_MANUAL_AUDIT_ENABLED`、分组 `AUDIT`、值为 true 且启用的配置
- **THEN** 系统保存配置且后续解除申请进入待审核
- **WHEN** 管理员将该配置禁用或改为 false
- **THEN** 后续解除申请恢复自动确认解除

## MODIFIED Requirements

### Requirement: REQ-INFRA-010 操作类型

系统 MUST 支持普通用户操作、平台后台管理员操作和系统自动操作三类操作类型。系统操作允许 ActorUserId 为空，ActorType MUST 明确标识操作者类型。

#### Scenario: 系统自动操作审计

- **WHEN** 系统自动任务执行写操作
- **THEN** 系统写入审计日志
- **AND** ActorType 标识为系统操作
- **AND** ActorUserId 为空

#### Scenario: 管理员操作审计

- **WHEN** 平台后台管理员执行操作
- **THEN** 系统写入审计日志
- **AND** ActorType 标识为平台后台管理员

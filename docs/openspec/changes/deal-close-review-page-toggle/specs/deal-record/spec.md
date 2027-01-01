## ADDED Requirements

### Requirement: REQ-DEAL-014 成交解除人工审核开关

系统 MUST 通过系统配置 `DEAL_CLOSE_MANUAL_AUDIT_ENABLED` 控制成交解除是否需人工审核。**默认关闭**（未配置、禁用或取值无法解析）：当事人申请解除时 MUST 在同一事务内直接置成交为已取消，关闭时间=当前时间、关闭人=申请人、关闭原因=申请原因，清空当前申请字段，并依次写入「申请解除」（操作人申请人）与「确认解除」（操作人类型系统、备注固定「无需人工审核，系统自动通过」）两条历史；审计 MUST 记录 `DEAL_CLOSE_REQUEST`（普通用户）与 `DEAL_CLOSE_CONFIRM`（系统）。开关显式开启时 MUST 保持既有流程：成交进入解除待确认，等待后台确认或拒绝。解除后货源状态规则不变。

#### Scenario: 默认关闭申请后自动确认解除

- **GIVEN** `DEAL_CLOSE_MANUAL_AUDIT_ENABLED` 配置不存在（默认关闭），成交处于生效中
- **WHEN** 货主或司机申请解除成交并填写原因
- **THEN** 成交直接变为已取消，关闭人、关闭时间、关闭原因按自动确认规则写入，当前申请字段为空
- **AND** 历史新增「申请解除」（申请人操作）与「确认解除」（系统操作、固定备注）两条记录
- **AND** 审计写入 `DEAL_CLOSE_REQUEST`（普通用户）与 `DEAL_CLOSE_CONFIRM`（系统）
- **AND** 货源保持已成交，不自动重新开放

#### Scenario: 开关开启保持人工审核流程

- **GIVEN** `DEAL_CLOSE_MANUAL_AUDIT_ENABLED` 值为 true 且启用
- **WHEN** 当事人申请解除成交
- **THEN** 成交进入解除待确认并记录申请人、申请时间与申请原因
- **AND** 仅新增一条「申请解除」历史与一条 `DEAL_CLOSE_REQUEST` 审计
- **AND** 后台具备 `DEAL_MANAGE` 权限的管理员可确认解除或拒绝解除

### Requirement: REQ-DEAL-015 成交解除审核开关查询与一键自动确认

后台 MUST 提供成交解除人工审核开关状态查询与一键自动确认能力，二者均要求操作人账户正常且持有 `DEAL_MANAGE` 权限，无权限 MUST 返回 403 并写入 `DEAL`/`ACCESS_DENIED`/`DEAL` 失败审计。开关关闭时 MUST 允许一键自动确认全部解除待确认成交（返回处理数量并写 `DEAL_CLOSE_AUTO_CONFIRM` 批量审计，逐条新增平台管理员「确认解除」历史并置为已取消）；开关开启时该操作 MUST 被拒绝且不改写任何成交。后台订单列表项 MUST 返回当前解除申请字段（申请人 ID、申请人昵称、申请时间、申请原因）。

#### Scenario: 查询开关状态与待审核数量

- **GIVEN** 管理员持有 `DEAL_MANAGE` 权限
- **WHEN** 调用 `GET /api/deals/close-review/toggle`
- **THEN** 返回 `manualAuditEnabled` 与当前解除待确认成交数量 `pendingCount`
- **WHEN** 普通用户调用同一接口
- **THEN** 返回 403「无权执行成交管理操作。」并写入失败审计

#### Scenario: 开关关闭一键自动确认存量待审核

- **GIVEN** 开关关闭且存在解除待确认成交
- **WHEN** 持有 `DEAL_MANAGE` 权限的管理员调用 `POST /api/deals/close-review/auto-confirm-pending`
- **THEN** 全部解除待确认成交变为已取消并新增平台管理员「确认解除」历史（备注固定文案）
- **AND** 其他状态成交保持原状态
- **AND** 返回 `{ confirmedCount }` 并写入 `DEAL_CLOSE_AUTO_CONFIRM` 审计
- **WHEN** 再次执行同一操作
- **THEN** 返回数量为 0

#### Scenario: 开关开启时一键操作被拒绝

- **GIVEN** 开关开启且存在解除待确认成交
- **WHEN** 持有 `DEAL_MANAGE` 权限的管理员调用一键自动确认接口
- **THEN** 返回 400「人工审核开关开启时不能批量自动通过。」且不改写任何成交

#### Scenario: 后台订单列表返回解除申请信息

- **GIVEN** 成交处于解除待确认且已填写申请信息
- **WHEN** 管理员查询后台订单列表
- **THEN** 列表项返回申请人 ID、申请人昵称、申请时间与申请原因
- **AND** 无解除申请的成交上述字段为空

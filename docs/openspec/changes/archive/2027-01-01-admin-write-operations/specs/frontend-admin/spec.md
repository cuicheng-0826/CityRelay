## ADDED Requirements

### Requirement: REQ-ADMIN-FE-010 后台列表写操作入口

前端 MUST 在后台列表页提供写操作入口：用户管理页 MUST 为「正常」用户提供「禁用」「注销」、为「禁用」用户提供「恢复正常」「注销」，操作前 MUST 二次确认并在提交时携带 `rowVersion`；已注销用户 MUST 仅显示不可变更，当前登录账户 MUST NOT 可被禁用或注销。订单管理页 MUST 为生效中成交提供「取消成交」，为解除待确认成交提供「确认解除」「拒绝解除」「取消成交」，操作前 MUST 填写原因（≤500 字符，备注可选），成功后 MUST 刷新列表。

#### Scenario: 用户列表禁用、注销与恢复正常

- **GIVEN** 管理员位于 `/admin/users`，列表中存在状态为正常的其他用户
- **WHEN** 点击「禁用」并确认
- **THEN** 前端调用 `PUT /api/admin/users/{userId}/status?targetStatus=2&rowVersion=...`
- **AND** 成功后刷新列表，该行状态变为禁用并出现「恢复正常」「注销」操作
- **WHEN** 点击「注销」并确认
- **THEN** 前端以 `targetStatus=3` 调用同一接口，成功后刷新列表且该行显示「不可变更」
- **WHEN** 点击「恢复正常」并确认
- **THEN** 前端以 `targetStatus=1` 调用同一接口并刷新列表

#### Scenario: 自身账户不可禁用或注销与已注销不可变更

- **GIVEN** 管理员位于 `/admin/users`
- **WHEN** 查看当前登录账户所在行
- **THEN** 「禁用」按钮不可用并提示不能禁用当前登录的账户，「注销」按钮不可用并提示不能注销当前登录的账户
- **AND** 已注销用户行仅显示「不可变更」

#### Scenario: 订单取消成交

- **GIVEN** 管理员或审核员位于 `/admin/deals`，列表中存在生效中的成交
- **WHEN** 点击「取消成交」，填写原因后提交
- **THEN** 前端调用 `POST /api/deals/{dealId}/cancel` 并携带 `reason` 与可选 `remark`
- **AND** 成功后关闭弹窗并刷新列表，该行状态变为已关闭且操作列显示「已终结」

#### Scenario: 解除待确认成交的处置

- **GIVEN** 列表中存在解除待确认的成交
- **WHEN** 查看操作列
- **THEN** 显示「确认解除」「拒绝解除」「取消成交」三个操作
- **WHEN** 未填写原因直接提交
- **THEN** 前端提示必须填写原因且不发起请求
- **WHEN** 填写原因后分别提交
- **THEN** 前端分别调用 `POST /api/deals/{dealId}/close-confirm`、`close-reject`、`cancel`

#### Scenario: 无权限用户不显示写操作

- **GIVEN** 当前账号不具备 `RBAC_MANAGE` 或 `DEAL_MANAGE`
- **WHEN** 访问对应后台页面
- **THEN** 页面展示缺少权限提示且不发起查询或写操作请求

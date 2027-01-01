## ADDED Requirements

### Requirement: REQ-ADMIN-FE-018 成交解除审核页签与开关

后台「审核管理」页 MUST 提供「成交解除审核」页签（要求 `DEAL_MANAGE`，页签仅对具备该权限的账号可见），页签内仅列出状态为解除待确认的成交：支持关键字筛选、服务端排序与分页，展示解除申请人与申请时间及原因，操作列 MUST 提供「确认解除」「拒绝解除」（原因必填且 ≤500 字符、备注可选，成功后刷新）。页签 MUST 展示解除人工审核开关状态提示：开关关闭时展示提示条，存在待审核数据时提供「一键自动确认全部待审核」按钮（二次确认、成功后提示数量并刷新）；开关开启时提示需人工审核。「审核管理」页「审核开关」控制区 MUST 同时提供「成交解除人工审核」开关（`DEAL_CLOSE_MANUAL_AUDIT_ENABLED`），仅 `SYSTEM_CONFIG_MANAGE` 可见。

#### Scenario: 解除审核列表与筛选

- **GIVEN** 管理员或审核员位于 `/admin/audits` 并切换到「成交解除审核」页签
- **WHEN** 页签加载
- **THEN** 前端调用 `GET /api/admin/deals`（固定 `dealStatus=2`）与 `GET /api/deals/close-review/toggle`
- **AND** 列表仅显示解除待确认成交并展示申请人昵称/时间/原因
- **WHEN** 输入关键字并查询或点击列头排序、切换分页
- **THEN** 前端携带关键字、排序与分页参数重新查询

#### Scenario: 确认解除与拒绝解除

- **GIVEN** 列表中存在解除待确认成交
- **WHEN** 点击「确认解除」或「拒绝解除」但未填写原因并提交
- **THEN** 前端提示必须填写原因且不发起请求
- **WHEN** 填写原因后提交
- **THEN** 分别调用 `POST /api/deals/{dealId}/close-confirm` 或 `POST /api/deals/{dealId}/close-reject`，成功后提示并刷新列表

#### Scenario: 开关关闭提示与一键自动确认

- **GIVEN** 成交解除人工审核开关关闭且存在待审核记录
- **WHEN** 页签加载
- **THEN** 展示「成交解除无需人工审核」提示条及带数量的「一键自动确认全部待审核」按钮
- **WHEN** 点击按钮并二次确认
- **THEN** 调用 `POST /api/deals/close-review/auto-confirm-pending`，成功后提示数量并刷新列表与开关状态

#### Scenario: 页签可见性与审核开关控制区

- **GIVEN** 当前账号不具备 `DEAL_MANAGE` 权限
- **WHEN** 访问 `/admin/audits`
- **THEN** 页面不展示「成交解除审核」页签且不发起相关请求
- **GIVEN** 当前账号具备 `SYSTEM_CONFIG_MANAGE` 权限并访问 `/admin/audits`
- **WHEN** 查看「审核开关」控制区
- **THEN** 控制区展示「成交解除人工审核」开关并可通过既有系统配置接口切换

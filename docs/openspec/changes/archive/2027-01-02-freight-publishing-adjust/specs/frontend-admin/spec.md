## ADDED Requirements

### Requirement: REQ-ADMIN-FE-012 后台审核页仅保留车辆与司机审核

前端后台审核管理页 MUST 仅保留车辆审核与司机审核两个标签页，MUST NOT 展示货源审核标签页，也 MUST NOT 调用货源审核待审核列表、提交、通过或拒绝接口。后台侧边菜单与后台首页的审核管理可见权限 MUST 仅要求 `VEHICLE_AUDIT` 或 `DRIVER_AUDIT`。`FREIGHT_AUDIT` 权限码仍保留在 RBAC 中，但 MUST NOT 作为后台审核管理入口或页面的展示条件。

#### Scenario: 审核管理仅展示车辆与司机标签页

- **GIVEN** 管理员持有平台管理员角色（含全部权限码）
- **WHEN** 打开 `/admin/audits`
- **THEN** 页面仅展示「车辆审核」与「司机审核」两个标签页
- **AND** 不展示「货源审核」标签页
- **AND** 不发起 `GET /api/freight-audits/pending` 请求

#### Scenario: 仅持有货源审核权限时不展示审核管理入口

- **GIVEN** 当前后台账号仅持有 `FREIGHT_AUDIT` 权限码
- **WHEN** 登录后台并查看侧边菜单与后台首页
- **THEN** 不展示审核管理入口
- **AND** 直接访问 `/admin/audits` 时展示缺少权限提示且不发起审核查询请求

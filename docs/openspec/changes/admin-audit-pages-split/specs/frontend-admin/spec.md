## MODIFIED Requirements

### Requirement: REQ-ADMIN-FE-002 审核管理页面

前端 MUST 按权限码提供审核管理独立子页面（2027-01-01 起由聚合页拆分为父级子菜单 + 独立页面，见 `changes/admin-audit-pages-split/`）：车辆审核与司机审核要求 `VEHICLE_AUDIT`/`DRIVER_AUDIT`（2027-01-01 起不再包含货源审核），车辆证件审核要求 `VEHICLE_AUDIT`，司机证件审核要求 `DRIVER_AUDIT`，成交解除审核要求 `DEAL_MANAGE`。每个子页面 MUST 分页展示待审核列表，并支持审核通过与审核拒绝；拒绝 MUST 要求填写审核意见；审核处理 MUST 原样回传列表项的 `rowVersion`。司机审核子页面 MUST 支持对司机执行平台侧禁用与恢复正常。无对应权限码时子页面 MUST 展示提示且不发起请求。

#### Scenario: 车辆证件审核子页面

- **GIVEN** 当前用户持有 `VEHICLE_AUDIT`
- **WHEN** 打开 `/admin/audits/vehicle-certificates`
- **THEN** 页面展示待审核车辆证件列表与「通过」「拒绝」操作
- **WHEN** 点击通过或拒绝并确认
- **THEN** 前端调用 `/api/vehicle-certificates/{certificateId}/approve` 或 `/reject` 并携带该证件 `rowVersion`

#### Scenario: 审核通过车辆

- **GIVEN** 当前用户持有 `VEHICLE_AUDIT` 且存在待审核车辆
- **WHEN** 用户在 `/admin/audits/vehicle` 点击通过并确认
- **THEN** 前端调用 `POST /api/vehicle-audits/{vehicleId}/approve` 并携带该车辆 `rowVersion`
- **AND** 成功后刷新待审核列表

#### Scenario: 拒绝未填写意见被拦截

- **GIVEN** 当前用户打开审核拒绝弹窗
- **WHEN** 未填写审核意见即确认
- **THEN** 前端提示必须填写审核意见且不发起请求

#### Scenario: 平台侧禁用司机

- **GIVEN** 当前用户持有 `DRIVER_AUDIT` 且司机状态为正常
- **WHEN** 用户在 `/admin/audits/driver` 确认禁用该司机
- **THEN** 前端调用 `PUT /api/drivers/{driverId}/platform-status` 携带 `targetStatus=2` 与该司机 `rowVersion`

### Requirement: REQ-ADMIN-FE-012 后台审核页仅保留车辆与司机审核

前端后台审核管理 MUST 仅提供车辆审核与司机审核两类资料审核子页面（独立页面承载），MUST NOT 提供货源审核页面，也 MUST NOT 调用货源审核待审核列表、提交、通过或拒绝接口。后台侧边菜单与后台首页的审核管理可见权限 MUST 为任一 `VEHICLE_AUDIT`、`DRIVER_AUDIT` 或 `DEAL_MANAGE`（子项按各自权限码过滤）。`FREIGHT_AUDIT` 权限码仍保留在 RBAC 中，但 MUST NOT 作为后台审核管理入口或页面的展示条件。

#### Scenario: 审核管理仅提供车辆与司机审核子页面

- **GIVEN** 管理员持有平台管理员角色（含全部权限码）
- **WHEN** 打开后台侧边菜单「审核管理」
- **THEN** 子菜单仅包含车辆审核、司机审核、司机证件审核、车辆证件审核与成交解除审核
- **AND** 不存在货源审核子页面
- **AND** 不发起 `GET /api/freight-audits/pending` 请求

#### Scenario: 仅持有货源审核权限时不展示审核管理入口

- **GIVEN** 当前后台账号仅持有 `FREIGHT_AUDIT` 权限码
- **WHEN** 登录后台并查看侧边菜单与后台首页
- **THEN** 不展示审核管理子菜单
- **AND** 直接访问 `/admin/audits/vehicle` 等子页面时展示缺少权限提示且不发起审核查询请求

### Requirement: REQ-ADMIN-FE-013 后台车辆证件审核

前端 MUST 提供后台「车辆证件审核」独立子页面 `/admin/audits/vehicle-certificates`（2027-01-01 起由审核管理页标签页拆分，见 `changes/admin-audit-pages-split/`），页面权限为 `VEHICLE_AUDIT`。该页面 MUST 分页调用 `GET /api/vehicle-certificates/pending` 展示待审核车辆证件，并提供「通过」「拒绝」操作；点击操作 MUST 打开审核弹窗，展示车牌号、证件类型、到期日期与审核意见输入框（拒绝时必填，最多 500 字符，未填写时 MUST 提示且不发起请求）；提交时 MUST 原样携带列表项的 `rowVersion`，审核通过调用 `POST /api/vehicle-certificates/{certificateId}/approve`，审核拒绝调用 `POST /api/vehicle-certificates/{certificateId}/reject`；成功后 MUST 刷新待审核列表。

#### Scenario: 审核通过车辆证件

- **GIVEN** 当前用户持有 `VEHICLE_AUDIT`，位于 `/admin/audits/vehicle-certificates` 且存在待审核车辆证件
- **WHEN** 用户点击某行「通过」，可选填写审核意见后确认
- **THEN** 前端调用 `POST /api/vehicle-certificates/{certificateId}/approve` 并携带该证件 `rowVersion`
- **AND** 成功后关闭弹窗并刷新待审核列表

#### Scenario: 审核拒绝车辆证件

- **GIVEN** 当前用户位于 `/admin/audits/vehicle-certificates`
- **WHEN** 用户点击某行「拒绝」，未填写审核意见即确认
- **THEN** 前端提示「审核拒绝时必须填写审核意见」且不发起请求
- **WHEN** 填写审核意见后确认
- **THEN** 前端调用 `POST /api/vehicle-certificates/{certificateId}/reject` 并携带审核意见与该证件 `rowVersion`
- **AND** 成功后刷新待审核列表

#### Scenario: 无车辆审核权限不展示子菜单与页面内容

- **GIVEN** 当前账号不具备 `VEHICLE_AUDIT` 权限但持有 `DRIVER_AUDIT`
- **WHEN** 打开后台侧边菜单「审核管理」或访问 `/admin/audits/vehicle-certificates`
- **THEN** 不展示「车辆证件审核」子菜单项；直接访问该页面时展示缺少权限提示
- **AND** 不发起 `GET /api/vehicle-certificates/pending` 请求

### Requirement: REQ-ADMIN-FE-014 审核开关独立页面

前端 MUST 提供独立「审核开关」页面 `/admin/audit-switches`（2027-01-01 起由审核管理页内控制区迁出，见 `changes/admin-audit-pages-split/`），仅对具备 `SYSTEM_CONFIG_MANAGE` 权限的账号展示；页面 MUST 展示司机档案人工审核、司机证件人工审核、车辆资料人工审核、车辆证件人工审核、成交解除人工审核五个开关的当前状态（需人工审核 / 自动审核通过），并支持切换。开关值 MUST 通过既有系统配置接口读写（关键字 `MANUAL_AUDIT_ENABLED` 查询配置列表；配置存在时调用修改接口并携带 `rowVersion`，不存在时以分组 `AUDIT` 调用创建接口），成功后 MUST 刷新开关状态；失败 MUST 由统一请求层提示。系统配置页 MUST 仍可作为等价维护入口。具备 `VEHICLE_AUDIT` 或 `DRIVER_AUDIT` 权限的审核面板（独立子页面内）MUST 在对应开关关闭时展示提示条与「一键自动通过全部待审核」按钮（存在待审核数据时），并对一键操作进行二次确认。

#### Scenario: 管理员查看与切换审核开关

- **GIVEN** 当前账号具备 `SYSTEM_CONFIG_MANAGE` 权限并访问 `/admin/audit-switches`
- **WHEN** 页面加载完成
- **THEN** 页面展示五个审核开关及其状态，状态依据对应配置行的启用状态与取值计算
- **WHEN** 切换车辆资料人工审核开关为开启并确认
- **THEN** 前端创建或更新 `VEHICLE_PROFILE_MANUAL_AUDIT_ENABLED` 配置为 `true` 并启用
- **AND** 成功后刷新开关状态并提示已开启

#### Scenario: 无系统配置权限不展示开关页面内容

- **GIVEN** 当前账号具备审核权限但不具备 `SYSTEM_CONFIG_MANAGE`
- **WHEN** 访问 `/admin/audit-switches`
- **THEN** 页面展示缺少权限提示且不发起配置查询请求

#### Scenario: 车辆审核面板开关关闭提示与一键自动通过

- **GIVEN** 车辆资料人工审核开关关闭且存在待审核车辆
- **WHEN** 审核员查看 `/admin/audits/vehicle`
- **THEN** 面板展示「车辆资料无需人工审核：新提交的车辆资料将自动审核通过」提示条及「一键自动通过全部待审核」按钮
- **WHEN** 审核员点击按钮并二次确认
- **THEN** 前端调用 `POST /api/vehicle-audits/auto-approve-pending`，成功后提示处理数量并刷新列表

#### Scenario: 车辆证件审核面板开关关闭提示与一键自动通过

- **GIVEN** 车辆证件人工审核开关关闭且存在当前版本待审核车辆证件
- **WHEN** 审核员查看 `/admin/audits/vehicle-certificates`
- **THEN** 面板展示「车辆证件无需人工审核：新提交的车辆证件将自动审核通过」提示条及带待审核数量的一键按钮
- **WHEN** 审核员点击按钮并二次确认
- **THEN** 前端调用 `POST /api/vehicle-certificates/auto-approve-pending`，成功后提示处理数量并刷新列表与开关状态

### Requirement: REQ-ADMIN-FE-014 后台司机证件审核

前端 MUST 提供后台「司机证件审核」独立子页面 `/admin/audits/driver-certificates`（2027-01-01 起由审核管理页标签页拆分，见 `changes/admin-audit-pages-split/`，要求 `DRIVER_AUDIT`），页面风格与交互 MUST 与既有后台列表和审核面板一致。页面 MUST 提供：司机姓名、手机号、审核状态与时间范围筛选及分页排序；证件列表展示证件编号、司机、所属用户（脱敏手机号）、证件类型、审核状态标签、当前/历史版本、有效期、材料标记与更新时间；详情弹窗展示证件完整信息与审核记录（最近审核意见、审核人、审核时间）；对当前版本且待审核的证件提供通过/拒绝操作，拒绝 MUST 填写审核意见（前端必填拦截），提交携带 `rowVersion`，成功后刷新列表。无 `DRIVER_AUDIT` 权限 MUST 不展示该子菜单项，直接访问时页面展示缺少权限提示且不发起请求。

#### Scenario: 查看与筛选司机证件

- **GIVEN** 管理员进入 `/admin/audits/driver-certificates`
- **WHEN** 按司机姓名、完整手机号、审核状态或时间范围查询
- **THEN** 列表仅显示满足条件的证件并支持分页与排序
- **WHEN** 点击证件行「详情」
- **THEN** 弹窗展示证件完整字段与审核记录（审核意见、审核人、审核时间）

#### Scenario: 审核通过或拒绝司机证件

- **GIVEN** 证件为当前版本且状态为待审核
- **WHEN** 管理员点击「通过」并确认
- **THEN** 证件状态变为已通过，列表刷新并展示审核记录
- **WHEN** 管理员点击「拒绝」但未填写审核意见
- **THEN** 前端提示必填且不提交
- **WHEN** 管理员填写审核意见后确认拒绝
- **THEN** 证件状态变为已拒绝，列表刷新并展示审核意见

#### Scenario: 无司机审核权限不展示子菜单与页面内容

- **GIVEN** 账号不持有 `DRIVER_AUDIT` 权限
- **WHEN** 打开后台侧边菜单「审核管理」或访问 `/admin/audits/driver-certificates`
- **THEN** 「司机证件审核」子菜单项不展示；直接访问该页面时展示缺少权限提示且不发起请求

### Requirement: REQ-ADMIN-FE-018 成交解除审核独立子页面与开关

前端 MUST 提供后台成交解除审核独立子页面 `/admin/audits/deal-close`（2027-01-01 起由审核管理页页签拆分，见 `changes/admin-audit-pages-split/`，要求 `DEAL_MANAGE`），仅列出状态为解除待确认的成交：支持关键字筛选、服务端排序与分页，展示解除申请人与申请时间及原因，操作列 MUST 提供「确认解除」「拒绝解除」（原因必填且 ≤500 字符、备注可选，成功后刷新）。页面 MUST 展示解除人工审核开关状态提示：开关关闭时展示提示条，存在待审核数据时提供「一键自动确认全部待审核」按钮（二次确认、成功后提示数量并刷新）；开关开启时提示需人工审核。无权限时 MUST 展示提示且不发起请求。审核开关 MUST 由独立页面 `/admin/audit-switches`（`SYSTEM_CONFIG_MANAGE`，见 `REQ-ADMIN-FE-019`）承载「成交解除人工审核」（`DEAL_CLOSE_MANUAL_AUDIT_ENABLED`）。

#### Scenario: 解除审核列表与筛选

- **GIVEN** 管理员或审核员位于 `/admin/audits/deal-close`
- **WHEN** 页面加载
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
- **WHEN** 页面加载
- **THEN** 展示「成交解除无需人工审核」提示条及带数量的「一键自动确认全部待审核」按钮
- **WHEN** 点击按钮并二次确认
- **THEN** 调用 `POST /api/deals/close-review/auto-confirm-pending`，成功后提示数量并刷新列表与开关状态

#### Scenario: 无权限与审核开关独立页面

- **GIVEN** 当前账号不具备 `DEAL_MANAGE` 权限
- **WHEN** 访问 `/admin/audits/deal-close`
- **THEN** 页面展示缺少权限提示且不发起请求
- **GIVEN** 当前账号具备 `SYSTEM_CONFIG_MANAGE` 权限并访问 `/admin/audit-switches`
- **WHEN** 查看审核开关页面
- **THEN** 页面展示「成交解除人工审核」开关并可通过既有系统配置接口切换

## ADDED Requirements

### Requirement: REQ-ADMIN-FE-019 审核开关独立页面

前端 MUST 提供独立「审核开关」页面 `/admin/audit-switches`（要求 `SYSTEM_CONFIG_MANAGE`），统一承载司机档案、司机证件、车辆资料、车辆证件、成交解除五个人工审核开关（`*_MANUAL_AUDIT_ENABLED`，分组 `AUDIT`）的查看与切换：开关状态按配置行启用状态与取值计算（`true`/`1` 视为开启，其余视为关闭），切换通过既有系统配置接口写入（存在则 `PUT` 携带 `rowVersion`，不存在则 `POST`），成功后刷新并提示。侧边菜单入口 MUST 为「系统配置」父级子菜单的子项，与系统配置页面子项同级并列（同日由顶级菜单项调整，见 `REQ-ADMIN-FE-020` 同类结构约定）；无权限账号 MUST 展示提示且不发起请求。

#### Scenario: 审核开关页面展示与切换

- **GIVEN** 当前账号具备 `SYSTEM_CONFIG_MANAGE` 并访问 `/admin/audit-switches`
- **WHEN** 页面加载
- **THEN** 展示五个审核开关及当前状态文案（需人工审核 / 自动审核通过）
- **WHEN** 切换成交解除人工审核开关为关闭并确认
- **THEN** 前端更新 `DEAL_CLOSE_MANUAL_AUDIT_ENABLED` 配置为 `false` 并启用，成功后刷新状态

#### Scenario: 无权限访问审核开关页面

- **GIVEN** 当前账号不具备 `SYSTEM_CONFIG_MANAGE`
- **WHEN** 访问 `/admin/audit-switches`
- **THEN** 展示「当前账号没有审核开关管理权限」提示且不发起配置查询请求

### Requirement: REQ-ADMIN-FE-020 审核管理子菜单与独立子页面结构

后台侧边菜单「审核管理」MUST 为父级子菜单（任一 `VEHICLE_AUDIT`、`DRIVER_AUDIT`、`DEAL_MANAGE` 可见），子项五项各自按权限码过滤：车辆审核 `/admin/audits/vehicle`（`VEHICLE_AUDIT`）、司机审核 `/admin/audits/driver`（`DRIVER_AUDIT`）、司机证件审核 `/admin/audits/driver-certificates`（`DRIVER_AUDIT`）、车辆证件审核 `/admin/audits/vehicle-certificates`（`VEHICLE_AUDIT`）、成交解除审核 `/admin/audits/deal-close`（`DEAL_MANAGE`）。各子页面 MUST 复用既有审核面板组件并保留原交互语义；无对应权限码时 MUST 展示提示且不发起请求。`/admin/audits` MUST 重定向至后台首页并由其按权限跳转首个可访问页面。后台首页入口列表 MUST 按各自权限码包含五个审核子页面与审核开关页面。

#### Scenario: 子菜单按权限过滤展示

- **GIVEN** 当前账号仅持有 `DRIVER_AUDIT` 与 `DEAL_MANAGE`
- **WHEN** 打开后台侧边菜单「审核管理」
- **THEN** 子菜单仅展示司机审核、司机证件审核与成交解除审核
- **AND** 不展示车辆审核与车辆证件审核

#### Scenario: 访问旧审核管理路径

- **GIVEN** 用户访问 `/admin/audits`
- **WHEN** 重定向至后台首页
- **THEN** 页面按权限跳转至首个可访问的后台页面（含审核子页面与审核开关页）

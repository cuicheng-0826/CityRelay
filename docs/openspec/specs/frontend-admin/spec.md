# 前端后台管理规格

## Purpose

本模块负责平台后台管理前端页面的行为约束：后台入口与菜单按权限码可见，审核管理与角色权限、系统配置、审计日志页面，后台用户、司机与订单列表页面及其写操作入口（禁用、恢复正常、代用户注销、成交取消与解除处置）。后台页面使用独立登录页与独立布局，仅对具备对应权限码的后台账号开放；货主与司机是业务身份，不属于后台角色体系。

## Requirements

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

### Requirement: REQ-ADMIN-FE-001 后台管理入口按权限码可见

前端 MUST 在登录后加载当前用户的有效后台权限码集合（`GET /api/rbac/me/permissions`），并据此控制后台管理菜单与子菜单的可见性：审核管理需任一 `VEHICLE_AUDIT`、`DRIVER_AUDIT`（2027-01-01 起移除货源审核入口，见 `changes/freight-publishing-adjust/`）；角色权限需 `RBAC_MANAGE`；系统配置需 `SYSTEM_CONFIG_MANAGE`；审计日志需 `AUDIT_LOG_VIEW`。无任何后台权限时 MUST NOT 展示后台管理菜单。前端隐藏入口 MUST NOT 替代后端授权判定。

#### Scenario: 普通用户不展示后台菜单

- **GIVEN** 当前用户没有任何后台权限码
- **WHEN** 登录后打开侧边菜单
- **THEN** 不展示「后台管理」子菜单

#### Scenario: 审核员仅展示授权子菜单

- **GIVEN** 当前用户持有平台审核员角色（含车辆审核、司机审核、成交、审计日志、文件权限，不含角色权限与系统配置）
- **WHEN** 登录后打开后台管理子菜单
- **THEN** 展示「审核管理」与「审计日志」，不展示「角色权限」与「系统配置」

#### Scenario: 无权限直接访问后台页面

- **GIVEN** 当前用户无对应权限码
- **WHEN** 直接访问 `/admin/rbac`
- **THEN** 页面展示无权限提示且不发起角色列表请求

### Requirement: REQ-ADMIN-FE-002 审核管理页面

前端 MUST 按权限码提供审核管理独立子页面（2027-01-01 起由聚合页拆分为父级子菜单 + 独立页面，见 `changes/admin-audit-pages-split/`）：车辆审核与司机审核要求 `VEHICLE_AUDIT`/`DRIVER_AUDIT`（2027-01-01 起不再包含货源审核），车辆证件审核要求 `VEHICLE_AUDIT`，司机证件审核要求 `DRIVER_AUDIT`，成交解除审核要求 `DEAL_MANAGE`。每个子页面 MUST 分页展示待审核列表，并支持审核通过与审核拒绝；拒绝 MUST 要求填写审核意见；审核处理 MUST 原样回传列表项的 `rowVersion`。司机审核子页面 MUST 支持对司机执行平台侧禁用与恢复正常。无对应权限码时子页面 MUST 展示提示且不发起请求。

#### Scenario: 车辆证件审核标签页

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

### Requirement: REQ-ADMIN-FE-003 角色权限管理页面

前端 MUST 提供角色权限管理页面（需 `RBAC_MANAGE`），包含角色管理、权限管理、用户角色三个标签页。角色 MUST 支持新建、编辑名称与说明、启用/禁用与分配/撤销权限；权限 MUST 支持新建、编辑与启用/禁用；用户角色 MUST 支持按用户 ID 查询、分配与撤销。写操作 MUST 使用后端要求的并发令牌（`rowVersion` 或角色状态请求体）。

#### Scenario: 创建角色

- **GIVEN** 当前用户持有 `RBAC_MANAGE`
- **WHEN** 用户在角色管理页填写角色编码、名称并保存
- **THEN** 前端调用 `POST /api/rbac/roles` 并刷新角色列表

#### Scenario: 撤销角色权限

- **GIVEN** 角色已分配某权限
- **WHEN** 用户在分配权限弹窗中确认撤销该权限
- **THEN** 前端调用 `DELETE /api/rbac/roles/{roleId}/permissions/{permissionId}` 并刷新已分配状态

#### Scenario: 为用户分配角色

- **GIVEN** 用户查询到目标用户的后台角色列表
- **WHEN** 用户选择角色并点击分配
- **THEN** 前端调用 `POST /api/rbac/users/{userId}/roles` 并刷新该用户角色列表

### Requirement: REQ-ADMIN-FE-004 系统配置管理页面

前端 MUST 提供系统配置管理页面（需 `SYSTEM_CONFIG_MANAGE`），支持按配置分组、关键字与启用状态筛选分页，支持新建配置与编辑配置（含启用状态）；编辑 MUST 回传 `rowVersion`。

#### Scenario: 编辑系统配置

- **GIVEN** 当前用户持有 `SYSTEM_CONFIG_MANAGE` 且存在系统配置
- **WHEN** 用户修改配置值、分组或启用状态并保存
- **THEN** 前端调用 `PUT /api/system-configs/{configurationId}` 并携带该配置 `rowVersion`
- **AND** 成功后刷新列表

### Requirement: REQ-ADMIN-FE-005 审计日志查询页面

前端 MUST 提供审计日志查询页面（需 `AUDIT_LOG_VIEW`），支持按链路标识、操作人 ID、操作人类型、模块编码、操作编码、资源类型、资源标识、操作结果与发生时间范围筛选并分页展示；点击详情 MUST 展示单条日志完整字段。时间范围筛选 MUST 以 UTC ISO 时间提交后端。

#### Scenario: 按结果与时间筛选

- **GIVEN** 当前用户持有 `AUDIT_LOG_VIEW`
- **WHEN** 用户选择「失败」并设置发生时间范围后查询
- **THEN** 前端调用 `GET /api/audit-logs` 携带 `actionResult=2` 与 `createdFrom`、`createdTo`（UTC ISO）

#### Scenario: 查看日志详情

- **GIVEN** 审计日志列表已加载
- **WHEN** 用户点击某行「详情」
- **THEN** 弹窗展示日志 ID、链路标识、操作人、模块/操作、资源、结果、客户端 IP、User-Agent 与操作摘要

### Requirement: REQ-ADMIN-FE-006 当前用户有效权限码查询接口

后端 MUST 提供 `GET /api/rbac/me/permissions`，返回当前用户经启用状态后台角色获得的启用状态权限码集合。该接口 MUST 要求已认证且账户状态正常，MUST NOT 要求 `RBAC_MANAGE`，且 MUST NOT 写入审计日志。

#### Scenario: 管理员获得全部权限码

- **GIVEN** 用户持有启用的平台管理员角色
- **WHEN** 调用 `GET /api/rbac/me/permissions`
- **THEN** 返回 200，`permissionCodes` 包含全部 8 个默认权限码

#### Scenario: 禁用角色或权限后不再返回

- **GIVEN** 用户的角色被禁用，或角色关联的某权限被禁用
- **WHEN** 调用 `GET /api/rbac/me/permissions`
- **THEN** 被禁用角色不再贡献权限；被禁用权限不在返回集合中

#### Scenario: 账户状态异常被拒绝

- **GIVEN** 用户已被禁用或不存在
- **WHEN** 调用 `GET /api/rbac/me/permissions`
- **THEN** 不返回权限码集合（账户状态中间件返回 401，服务层抛出异常）

### Requirement: REQ-ADMIN-FE-007 后台管理独立登录页与独立布局

前端 MUST 提供后台管理独立登录页 `/admin/login`，仅调用后台登录接口 `POST /api/auth/admin/login`，不展示普通端注册入口；登录成功后 MUST 加载当前用户权限码，无任何后台权限码时 MUST 清除登录态并提示，有权限时进入 `/admin`。

前端 MUST 提供后台管理独立布局 `AdminLayout`，其导航 MUST 仅包含后台管理模块（审核管理、角色权限、系统配置、审计日志）并按权限码显示，MUST NOT 包含工作台、个人资料、司机档案、车辆、货源、文件等普通端菜单。退出登录 MUST 清除登录态并返回 `/admin/login`。

#### Scenario: 管理员从独立登录页进入后台

- **GIVEN** 管理员打开 `/admin/login`
- **WHEN** 选择登录方式、输入管理员账号并提交
- **THEN** 前端调用 `POST /api/auth/admin/login`
- **AND** 成功后加载权限码并跳转至 `/admin` 或 `redirect` 指定的后台路径

#### Scenario: 普通账号在后台登录页被拒绝

- **GIVEN** 账号没有任何后台权限
- **WHEN** 在 `/admin/login` 提交登录
- **THEN** 后端返回 403，页面展示「当前账号不具备后台管理权限」提示且不进入后台

#### Scenario: 后台布局不含司机与货主菜单

- **GIVEN** 管理员已登录后台
- **WHEN** 查看后台侧边栏
- **THEN** 仅显示审核管理、角色权限、系统配置、审计日志中具备权限的入口
- **AND** 不显示工作台、司机档案、车辆、货源、文件等普通端菜单

#### Scenario: 后台退出登录

- **GIVEN** 管理员位于后台页面
- **WHEN** 点击退出登录并确认
- **THEN** 前端清除本地登录态并跳转 `/admin/login`

### Requirement: REQ-ADMIN-FE-008 前后台页面与路由隔离

普通端布局与普通登录页 MUST NOT 展示后台管理入口，普通端路由 MUST NOT 注册任何 `/admin/**` 页面。后台页面 MUST 位于独立 `AdminLayout` 路由组下，并以独立权限守卫保护：未登录访问 `/admin/**` MUST 跳转 `/admin/login` 并携带 `redirect`；已登录但无任何后台权限码 MUST 跳转 `/admin/login` 并携带 `redirect` 与 `forbidden=1`，后台登录页 MUST 展示无后台权限提示；已登录且有后台权限访问 `/admin/login` MUST 进入 `/admin`。后台路径发生登录失效时 MUST 跳转 `/admin/login` 而非普通登录页。

#### Scenario: 普通端不再出现后台入口

- **GIVEN** 任意已登录用户
- **WHEN** 查看普通端侧边栏或直接访问原后台路径
- **THEN** 侧边栏不出现后台管理菜单
- **AND** 普通端路由表中不存在 `/admin/**` 页面，访问 `/admin/**` 由后台守卫处理

#### Scenario: 未登录访问后台页面

- **GIVEN** 浏览器无登录令牌
- **WHEN** 访问 `/admin/audits`
- **THEN** 跳转 `/admin/login?redirect=/admin/audits`

#### Scenario: 普通用户访问后台页面

- **GIVEN** 普通用户已登录且无任何后台权限码
- **WHEN** 访问 `/admin/rbac`
- **THEN** 跳转 `/admin/login?redirect=/admin/rbac&forbidden=1`
- **AND** 后台登录页展示「当前账号没有后台管理权限」提示

#### Scenario: 管理员访问后台登录页

- **GIVEN** 管理员已登录且持有后台权限
- **WHEN** 访问 `/admin/login`
- **THEN** 自动进入 `/admin`

#### Scenario: 后台页面登录失效

- **GIVEN** 管理员正在 `/admin/audits` 操作且令牌失效无法刷新
- **WHEN** 接口返回 401 且刷新失败
- **THEN** 前端清除登录态并跳转 `/admin/login?redirect=...`
- **AND** 不跳转到普通登录页 `/login`

### Requirement: REQ-ADMIN-FE-009 后台用户、司机与订单列表页面

前端 MUST 在后台独立布局 `AdminLayout` 下提供三个列表页面，并按权限码展示菜单与页面：

- `/admin/users` 用户管理（`RBAC_MANAGE`）；
- `/admin/drivers` 司机管理（`DRIVER_AUDIT`）；
- `/admin/deals` 订单管理（`DEAL_MANAGE`）。

三个页面 MUST 统一提供：关键字搜索、条件筛选（用户状态 / 司机当前状态与审核状态 / 成交状态）、分页（10/20/50/100，显示总数）与服务端排序（点击列头切换升序/降序，取消排序恢复默认按 ID 倒序）。无权限时页面 MUST 展示权限提示且 MUST NOT 发起查询请求。司机管理页 MUST 展示当前状态与状态更新时间，并 MUST 为「正常」档案提供「禁用」、为「禁用」档案提供「恢复正常」操作，操作前 MUST 二次确认，提交时 MUST 携带 `rowVersion`，成功后 MUST 刷新列表；已注销档案 MUST NOT 提供状态变更操作。

#### Scenario: 管理员进入后台看到全部三个列表入口

- **GIVEN** 管理员持有 `PLATFORM_ADMIN` 角色（含全部权限码）
- **WHEN** 进入后台布局
- **THEN** 侧边栏显示「用户管理」「司机管理」「订单管理」入口

#### Scenario: 审核员仅看到具备权限的列表入口

- **GIVEN** 审核员持有 `PLATFORM_AUDITOR` 角色（含 `DRIVER_AUDIT`、`DEAL_MANAGE`，不含 `RBAC_MANAGE`）
- **WHEN** 查看后台侧边栏
- **THEN** 显示「司机管理」「订单管理」入口
- **AND** 不显示「用户管理」入口

#### Scenario: 用户列表搜索、筛选与排序

- **GIVEN** 管理员位于 `/admin/users`
- **WHEN** 输入关键字或选择账户状态并点击查询
- **THEN** 前端调用 `GET /api/admin/users` 并携带对应参数，分页重置到第 1 页
- **WHEN** 点击「注册时间」列头
- **THEN** 以 `sortBy=createdAt` 与对应 `sortOrder` 重新加载列表

#### Scenario: 司机列表展示状态并执行状态变更

- **GIVEN** 管理员位于 `/admin/drivers`，列表中存在状态为正常的司机档案
- **WHEN** 查看表格
- **THEN** 每行展示当前状态、审核状态与状态更新时间
- **WHEN** 点击「禁用」并确认
- **THEN** 前端调用 `PUT /api/drivers/{driverId}/platform-status?targetStatus=2&rowVersion=...`
- **AND** 成功后刷新列表，该行状态变为禁用并出现「恢复正常」操作
- **AND** 已注销档案仅显示「不可变更」

#### Scenario: 订单列表展示关键字段并筛选

- **GIVEN** 管理员或审核员位于 `/admin/deals`
- **WHEN** 页面加载完成
- **THEN** 表格展示成交编号、货源、货主、司机、车辆、成交金额、状态、成交时间与创建时间
- **WHEN** 选择成交状态并查询或点击金额列头排序
- **THEN** 前端以对应 `dealStatus`、`sortBy=dealAmount`、`sortOrder` 重新加载分页数据

#### Scenario: 无权限访问列表页面

- **GIVEN** 当前账号不具备某列表页面所需权限码
- **WHEN** 访问该后台页面
- **THEN** 页面展示缺少对应权限的提示
- **AND** 不发起列表查询请求

### Requirement: REQ-ADMIN-FE-011 后台司机详细操作弹窗

前端 MUST 在 `/admin/drivers` 司机列表操作列提供「详细」按钮；点击后 MUST 以所选司机 ID 请求 `GET /api/admin/drivers/{driverId}` 并以弹窗展示司机详细信息及关联证件信息（证件编号、证件类型、状态、版本、签发日期、有效期至、证件号码设置情况、证件照片上传情况、审核意见）。该司机未关联任何证件时，证件信息区域 MUST 明确展示「暂时无」。前端 MUST 校验返回详情与所选司机一致，不一致或请求失败时 MUST NOT 展示错位数据。

#### Scenario: 查看有证件司机的详细操作

- **GIVEN** 管理员或审核员位于 `/admin/drivers`，某行司机名下存在证件
- **WHEN** 点击该行「详细」按钮
- **THEN** 弹窗标题展示所选司机姓名与编号，司机信息区展示司机 ID、编号、姓名、当前状态、审核状态、状态更新时间、所属用户与账户状态、脱敏登录身份、审核意见与时间、创建时间
- **AND** 证件信息区以表格展示该司机证件，标题显示证件条数
- **AND** 列表中既有的状态操作（禁用 / 恢复正常 / 不可变更）保持不变

#### Scenario: 司机未关联证件

- **GIVEN** 所选司机名下没有任何证件
- **WHEN** 打开该司机的详细操作弹窗
- **THEN** 证件信息区不展示表格，居中明确展示「暂时无」

#### Scenario: 展示内容与当前司机准确关联

- **GIVEN** 用户先后点击不同司机的「详细」按钮
- **WHEN** 先前的请求晚于后一次请求返回
- **THEN** 前端丢弃过期响应，仅展示最后所选司机的详情
- **AND** 当接口返回的详情 ID 与所选司机 ID 不一致时，前端提示错误、清空详情并关闭弹窗
- **AND** 请求失败时清空详情并关闭弹窗

#### Scenario: 无权限用户不可见

- **GIVEN** 当前账号不具备 `DRIVER_AUDIT`
- **WHEN** 访问 `/admin/drivers`
- **THEN** 页面展示缺少权限提示，不发起司机列表或详情请求

### Requirement: REQ-ADMIN-FE-012 后台审核页仅保留车辆与司机审核

前端后台审核管理 MUST 仅提供车辆审核与司机审核两类资料审核子页面（独立页面承载），MUST NOT 提供货源审核页面，也 MUST NOT 调用货源审核待审核列表、提交、通过或拒绝接口。后台侧边菜单与后台首页的审核管理可见权限 MUST 为任一 `VEHICLE_AUDIT`、`DRIVER_AUDIT` 或 `DEAL_MANAGE`（子项按各自权限码过滤）。`FREIGHT_AUDIT` 权限码仍保留在 RBAC 中，但 MUST NOT 作为后台审核管理入口或页面的展示条件。

#### Scenario: 审核管理仅展示车辆与司机标签页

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

#### Scenario: 无车辆审核权限不展示标签页

- **GIVEN** 当前账号不具备 `VEHICLE_AUDIT` 权限但持有 `DRIVER_AUDIT`
- **WHEN** 打开后台侧边菜单「审核管理」或访问 `/admin/audits/vehicle-certificates`
- **THEN** 不展示「车辆证件审核」子菜单项；直接访问该页面时展示缺少权限提示
- **AND** 不发起 `GET /api/vehicle-certificates/pending` 请求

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

#### Scenario: 无司机审核权限不展示标签页

- **GIVEN** 账号不持有 `DRIVER_AUDIT` 权限
- **WHEN** 打开后台侧边菜单「审核管理」或访问 `/admin/audits/driver-certificates`
- **THEN** 「司机证件审核」子菜单项不展示；直接访问该页面时展示缺少权限提示且不发起请求

### Requirement: REQ-ADMIN-FE-021 审核管理页审核开关控制区

前端 MUST 提供独立「审核开关」页面 `/admin/audit-switches`（2027-01-01 起独立成页），仅对具备 `SYSTEM_CONFIG_MANAGE` 权限的账号展示；页面 MUST 展示司机档案人工审核、司机证件人工审核、车辆资料人工审核、车辆证件人工审核、成交解除人工审核五个开关的当前状态（需人工审核 / 自动审核通过），并支持切换。开关值 MUST 通过既有系统配置接口读写（关键字 `MANUAL_AUDIT_ENABLED` 查询配置列表；配置存在时调用修改接口并携带 `rowVersion`，不存在时以分组 `AUDIT` 调用创建接口），成功后 MUST 刷新开关状态；失败 MUST 由统一请求层提示。系统配置页 MUST 仍可作为等价维护入口。具备 `VEHICLE_AUDIT` 或 `DRIVER_AUDIT` 权限的审核面板（独立子页面内）MUST 在对应开关关闭时展示提示条与「一键自动通过全部待审核」按钮（存在待审核数据时），并对一键操作进行二次确认。

#### Scenario: 管理员查看与切换审核开关

- **GIVEN** 当前账号具备 `SYSTEM_CONFIG_MANAGE` 权限并访问 `/admin/audit-switches`
- **WHEN** 页面加载完成
- **THEN** 页面展示五个审核开关及其状态，状态依据对应配置行的启用状态与取值计算
- **WHEN** 切换车辆资料人工审核开关为开启并确认
- **THEN** 前端创建或更新 `VEHICLE_PROFILE_MANUAL_AUDIT_ENABLED` 配置为 `true` 并启用
- **AND** 成功后刷新开关状态并提示已开启

#### Scenario: 无系统配置权限不展示控制区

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

### Requirement: REQ-ADMIN-FE-015 后台货源列表页面

前端 MUST 在后台独立布局提供 `/admin/freights`「货源管理」页面，并按 `FREIGHT_AUDIT` 权限控制菜单展示与页面访问；无权限 MUST 展示提示且不发起查询。页面 MUST 提供关键字、货源状态、审核状态筛选、服务端排序与分页（10/20/50/100），默认按 ID 倒序；表格 MUST 展示原约定货源字段并在末尾提供固定「操作」列，操作列 MUST 提供「查看」详情弹窗及按货源状态展示的上架、恢复上架、下架入口，并按角色与状态处理禁用提示。

#### Scenario: 管理员或审核员查看货源列表

- **GIVEN** 当前账号具备 `FREIGHT_AUDIT` 权限
- **WHEN** 进入 `/admin/freights`
- **THEN** 侧边栏显示「货源管理」并高亮，页面调用 `GET /api/admin/freights` 加载第 1 页数据
- **AND** 表格展示 ID、货源编号、标题与货物名称及类型、货主昵称与用户 ID、起点与终点省市名称、期望价、可见范围、货源状态、审核状态、版本、发布时间、更新时间与末尾固定操作列
- **AND** 起点与终点以 `src/data/regions.ts` 将省市编码映射为行政区划名称，无法匹配时回退显示编码
- **AND** 期望价在司机报价且无期望价时显示「司机报价」，存在最近审核意见时审核状态列悬浮展示

#### Scenario: 操作列按货源状态展示入口

- **GIVEN** 当前账号位于 `/admin/freights`
- **WHEN** 某货源状态为草稿、待审核或已下架
- **THEN** 操作列显示「查看」与「上架」
- **WHEN** 某货源状态为招募中
- **THEN** 操作列显示「查看」与「下架」
- **WHEN** 某货源状态为已暂停
- **THEN** 操作列显示「查看」「恢复上架」与「下架」
- **WHEN** 某货源状态为已过期或已成交
- **THEN** 操作列仅显示「查看」与「不可操作」提示（悬浮说明不可上下架）
- **WHEN** 可上架货源已超过有效期
- **THEN** 「上架」按钮不可用并提示「货源已过期，不能上架」

#### Scenario: 平台管理员执行上下架

- **GIVEN** 当前账号具备 `PLATFORM_ADMIN` 角色与 `FREIGHT_AUDIT` 权限，操作列按钮可用
- **WHEN** 点击「上架」「恢复上架」或「下架」并在二次确认中确认
- **THEN** 前端调用 `PUT /api/admin/freights/{id}/status` 并携带对应 `targetStatus`（3 或 5）与 `rowVersion`
- **AND** 成功后提示已执行对应操作并刷新当前列表
- **AND** 失败时由统一请求层展示后端错误提示并刷新列表以同步最新状态与 `rowVersion`
- **WHEN** 点击「查看」
- **THEN** 打开只读详情弹窗展示货源编号、标题、货主、货物与数量、起终点省市、装货时间、计价方式、期望价、可见范围、货源与审核状态、最近审核意见与时间、发布/过期/创建/更新时间，不展示地址与联系方式

#### Scenario: 非平台管理员仅可查看

- **GIVEN** 当前账号持有 `FREIGHT_AUDIT` 但不具备 `PLATFORM_ADMIN` 角色（如平台审核员）
- **WHEN** 查看操作列
- **THEN** 「上架」「恢复上架」「下架」按钮不可用并提示需要平台管理员角色与权限
- **AND** 「查看」仍可用

#### Scenario: 筛选、排序与分页

- **GIVEN** 当前账号位于 `/admin/freights`
- **WHEN** 输入关键字（货源编号 / 标题 / 货物名称 / 货主昵称）或选择货源状态（1–7）、审核状态（1–4）后点击查询
- **THEN** 前端携带对应参数重新请求并将页码重置为第 1 页
- **WHEN** 点击 ID、货源编号、货源状态、审核状态、版本、发布时间或更新时间列头
- **THEN** 前端以对应 `sortBy` 与 `sortOrder` 重新加载；取消排序后恢复 `id desc`
- **WHEN** 点击重置
- **THEN** 清空筛选条件、恢复默认排序并回到第 1 页

#### Scenario: 无权限访问货源列表页面

- **GIVEN** 当前账号不具备 `FREIGHT_AUDIT` 权限
- **WHEN** 访问 `/admin/freights`
- **THEN** 页面展示缺少 `FREIGHT_AUDIT` 权限的提示
- **AND** 不发起货源列表查询请求

### Requirement: REQ-ADMIN-FE-017 当前用户后台角色码返回

后端 `GET /api/rbac/me/permissions` MUST 在返回启用权限码 `permissionCodes` 的同时返回当前用户经启用状态角色获得的启用角色码 `roleCodes`（去重排序），禁用角色不返回；接口仍 MUST NOT 写入审计日志。前端认证状态 MUST 保存 `roleCodes` 并提供角色判定，仅用于控制操作入口可用性，真实授权仍由后端判定。

#### Scenario: 返回当前用户的有效角色码

- **GIVEN** 用户持有启用的 `PLATFORM_ADMIN` 角色与全部权限
- **WHEN** 调用 `GET /api/rbac/me/permissions`
- **THEN** 返回 200，`roleCodes` 包含 `PLATFORM_ADMIN`
- **GIVEN** 用户仅持有 `PLATFORM_AUDITOR` 角色
- **THEN** `roleCodes` 仅包含 `PLATFORM_AUDITOR`；禁用该角色后 `roleCodes` 为空
- **GIVEN** 普通用户无任何后台角色
- **THEN** `roleCodes` 为空数组且不产生审计日志

### Requirement: REQ-ADMIN-FE-016 后台文件管理页面

前端 MUST 在后台独立布局提供 `/admin/files`「文件管理」页面，并按 `FILE_MANAGE` 权限控制菜单展示与页面访问；无权限 MUST 展示提示且不发起查询。页面 MUST 复用既有文件接口完成查询、下载与二次确认逻辑删除，并 MUST NOT 提供上传入口。

#### Scenario: 管理员或审核员查询文件并筛选

- **GIVEN** 当前账号具备 `FILE_MANAGE` 权限
- **WHEN** 进入 `/admin/files`
- **THEN** 页面调用 `GET /api/files` 加载第 1 页全部上传人的文件并展示 ID、文件编号、原始文件名、分类、内容类型、大小、状态、上传人用户 ID（为空显示 `-`）、上传时间、删除时间（为空显示 `-`）与操作
- **WHEN** 选择分类（开放分类 1–5）、状态（1 正常、2 已删除、3 存储异常）或填写上传人用户 ID 后查询
- **THEN** 前端携带对应参数重新加载并将页码重置为第 1 页
- **AND** 未填写上传人 ID 时不传 `uploadedByUserId`

#### Scenario: 下载与删除文件

- **GIVEN** 列表中存在状态为正常的文件
- **WHEN** 点击「下载」
- **THEN** 前端携带登录令牌请求 `GET /api/files/{id}/content` 并触发文件保存
- **WHEN** 点击「删除」并在二次确认中确认
- **THEN** 前端调用 `DELETE /api/files/{id}`，成功后提示「文件已删除」并刷新列表
- **AND** 当前页删空且页码大于 1 时回退到上一页
- **AND** 文件存在业务引用被拒绝或删除权限不足时由统一请求层展示后端错误提示

#### Scenario: 已删除与存储异常文件的操作限制

- **GIVEN** 列表中某文件状态为已删除或存储异常
- **WHEN** 查看该行操作列
- **THEN** 已删除文件不显示任何操作并显示「已删除」
- **AND** 存储异常文件仅显示「删除」，不显示「下载」

#### Scenario: 仅持有文件管理权限的账号默认进入文件管理页

- **GIVEN** 当前账号仅具备 `FILE_MANAGE` 权限
- **WHEN** 登录后台进入 `/admin`
- **THEN** 自动跳转到 `/admin/files`
- **AND** 侧边栏仅显示「文件管理」入口
- **AND** 页面展示删除他人文件需同时具备 `PLATFORM_ADMIN` 角色与 `FILE_MANAGE` 权限及存在业务引用不可删除的说明

#### Scenario: 无权限访问文件管理页面

- **GIVEN** 当前账号不具备 `FILE_MANAGE` 权限
- **WHEN** 访问 `/admin/files`
- **THEN** 页面展示缺少 `FILE_MANAGE` 权限的提示
- **AND** 不发起文件列表查询请求

### Requirement: REQ-ADMIN-FE-018 成交解除审核页签与开关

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

#### Scenario: 页签可见性与审核开关控制区

- **GIVEN** 当前账号不具备 `DEAL_MANAGE` 权限
- **WHEN** 访问 `/admin/audits/deal-close`
- **THEN** 页面展示缺少权限提示且不发起请求
- **GIVEN** 当前账号具备 `SYSTEM_CONFIG_MANAGE` 权限并访问 `/admin/audit-switches`
- **WHEN** 查看审核开关页面
- **THEN** 页面展示「成交解除人工审核」开关并可通过既有系统配置接口切换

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

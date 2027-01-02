## ADDED Requirements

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

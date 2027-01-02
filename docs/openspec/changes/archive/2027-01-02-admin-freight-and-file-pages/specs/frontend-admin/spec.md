## ADDED Requirements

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

## ADDED Requirements

### Requirement: REQ-ADMIN-FE-015 后台货源列表页面

前端 MUST 在后台独立布局提供 `/admin/freights`「货源管理」只读页面，并按 `FREIGHT_AUDIT` 权限控制菜单展示与页面访问；无权限 MUST 展示提示且不发起查询。页面 MUST 提供关键字、货源状态、审核状态筛选、服务端排序与分页（10/20/50/100），默认按 ID 倒序；表格 MUST 展示约定的货源字段并 MUST NOT 提供任何写操作入口。

#### Scenario: 管理员或审核员查看货源列表

- **GIVEN** 当前账号具备 `FREIGHT_AUDIT` 权限
- **WHEN** 进入 `/admin/freights`
- **THEN** 侧边栏显示「货源管理」并高亮，页面调用 `GET /api/admin/freights` 加载第 1 页数据
- **AND** 表格展示 ID、货源编号、标题与货物名称及类型、货主昵称与用户 ID、起点与终点省市名称、期望价、可见范围、货源状态、审核状态、版本、发布时间与更新时间
- **AND** 起点与终点以 `src/data/regions.ts` 将省市编码映射为行政区划名称，无法匹配时回退显示编码
- **AND** 期望价在司机报价且无期望价时显示「司机报价」，存在最近审核意见时审核状态列悬浮展示
- **AND** 页面不提供审核、修改、上架、下架或状态变更操作，并展示只读说明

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

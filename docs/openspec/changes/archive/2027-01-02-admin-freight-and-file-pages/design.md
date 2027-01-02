# 设计说明：后台货源列表与文件管理独立页面

## 1. 分层与组件

| 层 | 组件 | 职责 |
| --- | --- | --- |
| Application | `AdminQueryModels` / `IAdminQueryService` | 后台货源列表查询请求与分页响应 DTO、`GetFreightsPageAsync` 契约 |
| Application | `IAdminFreightService` | 后台货源状态变更（上架/恢复上架/下架）契约 |
| Infrastructure | `AdminQueryService` | `FREIGHT_AUDIT` 权限判定与失败审计、关键字匹配、状态筛选、排序白名单、分页、敏感字段隔离 |
| Infrastructure | `AdminFreightService` | `PLATFORM_ADMIN` 角色 + `FREIGHT_AUDIT` 权限双重判定、状态迁移校验、并发控制、上架历史与审计 |
| WebApi | `AdminController` | `GET api/admin/freights`（列表）、`PUT api/admin/freights/{freightId}/status`（上架/下架） |
| WebApi | `FileController`（既有） | 文件列表、内容下载与逻辑删除，供后台文件管理页复用 |
| Frontend | `AdminFreightsView.vue` | `/admin/freights` 后台货源列表（查询 + 操作列 + 查看详情弹窗） |
| Frontend | `AdminFilesView.vue` | `/admin/files` 后台文件管理（查询、下载、逻辑删除） |
| Frontend | `AdminLayout.vue` / `AdminIndexView.vue` / `router/index.ts` | 后台菜单、默认入口与路由 |

## 2. 后端接口：`GET /api/admin/freights`

### 2.1 权限与失败审计

- 要求操作人账户正常且持有 `FREIGHT_AUDIT` 权限（沿用既有货源权限码，不新增权限码、不修改权限种子名称与描述）。
- 无权限时写失败审计（`ModuleCode=FREIGHT`、`ActionCode=ACCESS_DENIED`、`ResourceType=FREIGHT`、`ActionResult=Failure`、摘要「无权查询后台货源列表，已拒绝。」）并抛出 `UnauthorizedAccessException`（403「无权查询后台货源列表。」）。
- 参数校验先于权限校验（与既有后台列表一致）。

### 2.2 查询参数

| 参数 | 说明 |
| --- | --- |
| `pageNumber` | 页码，默认 1，必须 ≥ 1 |
| `pageSize` | 每页数量，默认 20，1–100 |
| `keyword` | 可选；去首尾空白，超过 100 字符截断；匹配货源编号、货源标题、货物名称或货主昵称（包含匹配） |
| `freightStatus` | 可选；货源状态枚举：1 草稿、2 待审核、3 招募中、4 已暂停、5 已下架、6 已过期、7 已成交 |
| `auditStatus` | 可选；审核状态枚举：1 未提交、2 待审核、3 已通过、4 已拒绝 |
| `sortBy` | 可选；白名单：`id`、`freightNo`、`freightStatus`、`auditStatus`、`freightVersion`、`publishedAt`、`createdAt`、`updatedAt`；默认 `id` |
| `sortOrder` | 可选；`asc` 或 `desc`（大小写不敏感），默认 `desc` |

非法分页、非法枚举、白名单外排序字段或非法排序方向抛出 `ArgumentOutOfRangeException` / `ArgumentException`，统一映射为 400（「不支持的排序字段。」/「排序方向只支持 asc 或 desc。」）。

### 2.3 返回字段

- 列表项字段：`id`、`freightNo`、`publisherUserId`、`publisherNickname`、`freightTitle`、`cargoName`、`cargoType`、`weight`、`weightUnit`、`volume`、`volumeUnit`、`quantity`、`quantityUnit`、`originProvinceCode`、`originCityCode`、`originDistrictCode`、`destinationProvinceCode`、`destinationCityCode`、`destinationDistrictCode`、`loadingTimeType`、`loadingStartAt`、`loadingEndAt`、`pricingType`、`expectedPrice`、`currencyCode`、`visibilityType`、`freightStatus`、`auditStatus`、`freightVersion`、`lastAuditRemark`、`lastAuditedAt`、`publishedAt`、`expiresAt`、`createdAt`、`updatedAt`、`rowVersion`。
- 分页响应：`{ items, pageNumber, pageSize, totalCount }`。
- **不返回**：起点/终点地址（明文与密文）、装卸货联系人、装卸货联系电话（明文与密文）、审核人 ID 等；DTO 不包含相应属性，避免经由列表泄露。
- `rowVersion` 仅供后台状态变更接口并发控制使用，页面不以表格列展示。

### 2.4 查询实现

- 以 `Freights` 内连接 `Users`（发布人）取货主昵称，`AsNoTracking()`；默认按 `id` 倒序，同值排序字段以 `id` 兜底。
- 与既有后台列表共享 `ValidatePaging`、`ValidateOptionalEnum`、`ResolveSort`、`NormalizeKeyword`、`EnsureQueryPermissionAsync` 辅助方法。

## 2A. 后端接口：`PUT /api/admin/freights/{freightId}/status`

### 2A.1 权限与失败审计

- 要求操作人账户正常，且同时具备 `PLATFORM_ADMIN` 角色（启用）与 `FREIGHT_AUDIT` 权限（启用权限）——与「删除他人文件需 `PLATFORM_ADMIN` + `FILE_MANAGE`」同类的角色 + 权限双重约束。
- 不满足时写失败审计（`ModuleCode=FREIGHT`、`ActionCode=ACCESS_DENIED`、`ResourceType=FREIGHT`、`ResourceId={freightId}`、`ActionResult=Failure`、摘要「无权变更货源状态（需要平台管理员角色与 FREIGHT_AUDIT 权限），已拒绝。」）并返回 403「无权变更货源状态。」。
- 参数校验先于权限校验；操作人账户不可用返回 400 且不写失败审计。

### 2A.2 请求与迁移规则

- 请求参数（Query）：`targetStatus` 仅允许 `3`（上架，含从暂停恢复）与 `5`（下架）；`rowVersion` 为列表项返回的并发令牌（Base64）。未定义枚举或空 `rowVersion` 返回 400，其他目标状态返回 400「后台仅支持上架与下架操作。」。
- 货源不存在返回 404「货源不存在。」；目标状态与当前状态一致时幂等返回 204，不刷新更新时间、不新增审计与上架历史。
- 上架（`3`）：
  - 当前为暂停：恢复为招募中，不改变审核状态与 `PublishedAt`，不新增上架历史；
  - 当前为草稿、待审核或已下架：校验 `ExpiresAt` 未过期（否则 400「货源已过期，不能上架。」）与指定司机可见时至少存在一条指定司机（否则 400「指定司机可见的货源必须至少指定一位司机。」）；成功时同事务置审核状态为通过、首次写 `PublishedAt`、新增一条 `FreightAuditRecords`（备注「后台管理员上架。」、`OperatorType` 为平台后台管理员、操作人为当前后台账号、版本为当前货源版本）；
  - 当前为已过期或已成交：400「当前货源状态不允许上架或恢复。」。
- 下架（`5`）：仅允许草稿、待审核、招募中、暂停状态；成功置为已下架，不新增上架历史；其他状态 400「当前货源状态不允许下架。」。
- 成功同事务写入成功审计（`FREIGHT`/`FREIGHT_STATUS_CHANGE`/`FREIGHT`，`ActorType` 平台后台管理员，`ResourceId` 为货源编号，摘要分别为「后台管理员上架货源 …。」「后台管理员恢复上架货源 …。」「后台管理员下架货源 …。」）。
- 并发控制使用请求 `rowVersion` 作为 `OriginalValue`，不一致返回 409「数据已被其他操作修改，请刷新后重试。」。
- 发布人接口 `PUT /api/freights/{freightId}/status` 不变（仅发布人本人可调用，非发布人含后台账号返回 404）。

## 2B. 角色码返回：`GET /api/rbac/me/permissions`

- 响应新增 `roleCodes`：当前用户经启用状态后台角色获得的角色编码（去重排序）；禁用角色不返回。
- 不改变原 `permissionCodes` 口径，不写入审计日志；前端 `auth` store 保存 `roleCodes` 并提供 `hasRole` 判定，仅用于操作入口可用性提示，真实授权由后端判定。

## 3. 前端页面：`AdminFreightsView.vue`（`/admin/freights`）

- 权限：`FREIGHT_AUDIT`；无权限时展示「当前账号没有后台货源列表查看权限（需要 FREIGHT_AUDIT）。」且不发起查询请求。
- 页面标题「全部货源」，提供刷新按钮；说明文案：「取消管理员审核后，货源默认由发布人自行上架；平台管理员（PLATFORM_ADMIN + FREIGHT_AUDIT）可在操作列执行上架、恢复上架或下架并记录审计，平台审核员仅可查看。」
- 筛选：关键字（占位「货源编号 / 标题 / 货物名称 / 货主昵称」）、货源状态（`FreightStatusLabels`）、审核状态（`FreightAuditStatusLabels`）；查询重置到第 1 页；重置恢复默认筛选、排序（`id desc`）与第 1 页。
- 表格列（原字段保持不变）：ID（排序 `id`）、货源编号（排序 `freightNo`）、货源（标题 + 货物名称与类型副文本）、货主（昵称 + 用户 ID 副文本）、起点、终点、期望价、可见范围、货源状态（排序 `freightStatus`，标签着色）、审核状态（排序 `auditStatus`，存在最近审核意见时悬浮展示 `lastAuditRemark`）、版本（排序 `freightVersion`）、发布时间（排序 `publishedAt`）、更新时间（排序 `updatedAt`）、**操作（固定在右侧，宽 190）**。
- 起点/终点：以 `src/data/regions.ts` 的 `ProvinceOptions` 与 `CityOptionsByProvince` 将省/市编码映射为名称；无法匹配的编码回退显示原编码；城市名为「市辖区」或与省名相同时仅显示省名。
- 期望价：计价方式为司机报价且无期望价时显示「司机报价」，否则按 `formatMoney(expectedPrice, currencyCode)` 显示。
- 操作列（位于末尾并固定右侧，`width=190`，按钮均为 `link` + `size="small"`，`loading` 绑定当前操作行）：
  - 「查看」：所有行始终可用，打开只读详情弹窗（860px，两列 `el-descriptions`），展示货源 ID、编号、标题、货主、货物名称/类型、版本、重量/体积/数量及单位、可见范围、起终点省市与区编码、装货时间、计价方式、期望价、货源状态、审核状态、最近审核意见与时间、发布/过期/创建/更新时间；不展示地址与联系方式。
  - 草稿 / 待审核 / 已下架：「上架」（`targetStatus=3`）；`ExpiresAt` 已过期时禁用并提示「货源已过期，不能上架」。
  - 招募中：「下架」（`targetStatus=5`）。
  - 已暂停：「恢复上架」（`targetStatus=3`）与「下架」（`targetStatus=5`）。
  - 已过期 / 已成交：仅「查看」与灰色文字「不可操作」（悬浮提示「已过期或已成交货源不可上下架」）。
  - 权限约束：当前账号不具备 `PLATFORM_ADMIN` 角色（或缺少 `FREIGHT_AUDIT`）时，上架/恢复上架/下架按钮禁用并提示「需要平台管理员角色（PLATFORM_ADMIN）与 FREIGHT_AUDIT 权限」；「查看」不受影响。
  - 点击上架/恢复上架/下架：二次确认（说明对应影响，下架使用危险确认按钮），成功后调用 `PUT /api/admin/freights/{id}/status?targetStatus=3|5&rowVersion=...` 并提示结果、刷新当前页；失败由统一请求层提示并刷新列表以同步最新状态与 `rowVersion`。
- 排序：点击列头切换升序/降序；取消排序恢复 `id desc` 并回到第 1 页。
- 分页：10/20/50/100，显示总数；当前页为空且页码大于 1 时回退上一页重新加载。

## 4. 前端页面：`AdminFilesView.vue`（`/admin/files`）

- 权限：`FILE_MANAGE`；无权限时展示「当前账号没有后台文件管理权限（需要 FILE_MANAGE）。」且不发起查询请求。
- 页面标题「文件管理」，提供刷新按钮；说明文案：「后台文件管理仅提供查询、下载与逻辑删除；文件上传由用户在「我的文件」中完成。删除他人上传的文件需同时具备 PLATFORM_ADMIN 角色与 FILE_MANAGE 权限；存在业务引用的文件不可删除。」
- 复用接口（无后端改动）：
  - `GET /api/files?category=&status=&uploadedByUserId=&pageNumber=&pageSize=`：持有 `FILE_MANAGE` 的账号返回全部上传人的文件，并可按 `uploadedByUserId` 筛选；
  - `GET /api/files/{id}/content`：通过 `downloadBlob` 携带令牌下载并以原始文件名保存；
  - `DELETE /api/files/{id}`：逻辑删除；非上传者删除要求同时具备 `PLATFORM_ADMIN` 角色与 `FILE_MANAGE` 权限；存在业务引用时拒绝。
- 筛选：分类（`FileCategoryLabels` 1–5 开放分类）、状态（`FileStatusLabels` 1 正常、2 已删除、3 存储异常）、上传人 ID（数字输入，≥1；为空或非正数时不传该参数）；查询重置到第 1 页；重置恢复默认条件与第 1 页。
- 表格列：ID、文件编号、文件名、分类、内容类型、大小（`formatFileSize`）、状态（标签着色：正常/已删除/存储异常）、上传人 ID（为空显示 `-`）、上传时间、删除时间（为空显示 `-`）、操作。
- 操作列：
  - 正常（`FileStatus.Active`）：显示「下载」与「删除」；
  - 存储异常（`FileStatus.StorageError`）：仅显示「删除」（后端下载会被拒绝）；
  - 已删除（`FileStatus.Deleted`）：不提供操作，显示「已删除」。
- 删除：二次确认「确认删除文件「{原始文件名}」吗？存在业务引用时将被拒绝。」；成功后提示「文件已删除」并刷新当前页（页空时回退上一页）；失败（存在业务引用、超出删除权限、文件已删除）由统一请求层提示。
- 分页：10/20/50/100，显示总数。
- 不提供上传入口。

## 5. 菜单、路由与默认入口

- 路由：`/admin/freights`（name `admin-freights`，title「货源管理」）、`/admin/files`（name `admin-files`，title「文件管理」），均位于 `AdminLayout` 的子路由。
- 菜单顺序：用户管理（`RBAC_MANAGE`）→ 司机管理（`DRIVER_AUDIT`）→ 货源管理（`FREIGHT_AUDIT`）→ 订单管理（`DEAL_MANAGE`）→ 审核管理（`VEHICLE_AUDIT` 或 `DRIVER_AUDIT`）→ 文件管理（`FILE_MANAGE`）→ 角色权限（`RBAC_MANAGE`）→ 系统配置（`SYSTEM_CONFIG_MANAGE`）→ 审计日志（`AUDIT_LOG_VIEW`）。
- `AdminIndexView` 的默认入口列表与菜单顺序一致：仅持有 `FILE_MANAGE` 的账号默认进入 `/admin/files`；无入口提示文案补充「货源、文件」。
- `AdminLayout` 的 `activeMenu` 补充 `/admin/freights` 与 `/admin/files` 分支。

## 6. 边界与取舍

- `FREIGHT_AUDIT` 权限码用于后台货源列表只读查询，不重命名、不调整种子描述，避免既有库（种子不覆盖既有权限名称与描述）与新库出现不一致。
- 货源列表不返回货主登录身份、地址与联系方式；如需敏感信息，应通过业务模块既有授权通道另行处理。
- 后台上下架要求 `PLATFORM_ADMIN` 角色 + `FREIGHT_AUDIT` 权限双重条件（与删除他人文件的双重约束一致）；平台审核员可查看列表与详情但不可执行上下架。发布人自行上架接口保持不变，后台能力通过独立 `api/admin/freights/{id}/status` 提供，避免改变发布人接口的归属校验与既有 404 口径。
- 上架历史沿用 `FreightAuditRecords` 承载后台管理员上架：`OperatorType = PlatformAdmin`、备注「后台管理员上架。」；暂停恢复与下架不新增上架历史（与发布人侧一致），仅写后台成功审计。
- 文件管理页对所有持有 `FILE_MANAGE` 的账号展示删除按钮，实际删除权限由后端判定；`PLATFORM_AUDITOR` 不具备 `PLATFORM_ADMIN` 角色时删除他人文件将收到 403 提示，删除本人上传文件不受影响。
- 已删除与存储异常文件的下载限制与文件服务既有规则一致（已删除/存储异常不可下载），前端对存储异常隐藏下载按钮以减少无效请求。

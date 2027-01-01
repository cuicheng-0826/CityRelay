# 设计说明

## 1. 模型与接口

- `AdminDriverCertificateQueryRequest`：`PageNumber`（默认 1）、`PageSize`（默认 20），
  筛选字段 `DriverName`（模糊）、`Phone`（完整号码精确）、`CertificateStatus`
  （`DriverCertificateStatus?`，未指定返回全部）、`UpdatedFrom` / `UpdatedTo`
  （按证件 `UpdatedAt` 双闭区间过滤，即提交/审核动作时间），排序 `SortBy` / `SortOrder`
  （白名单：id、driverNo、driverName、certificateType、certificateStatus、updatedAt、createdAt，
  默认 id 倒序）。
- `AdminDriverCertificateListItemDto`：证件字段（编号、类型、状态、版本、有效期、
  材料标记、审核意见、审核人、审核时间、创建/更新时间、`RowVersion`）+ 司机摘要
  （`DriverId`、`DriverNo`、`DriverName`）+ 所属用户摘要（`DriverUserId`、`UserNo`、
  `UserNickname`、`MaskedPhone`）。
- `AdminDriverCertificatePageDto`：`Items` / `PageNumber` / `PageSize` / `TotalCount`。

## 2. 服务实现（AdminQueryService.GetDriverCertificatesPageAsync）

- 校验顺序：分页参数（`ArgumentOutOfRangeException`）→ 枚举合法性
  （`ValidateOptionalEnum`，非法取值 400）→ 排序字段白名单（`ArgumentException`）→
  `EnsureQueryPermissionAsync`（`DRIVER_AUDIT`，模块 `DRIVER`、资源 `DRIVER`，
  无权限写 `ACCESS_DENIED` 失败审计后抛 `UnauthorizedAccessException`）。
- 查询形状：`DriverCertificates` join `Drivers` join `Users`（均为 `AsNoTracking`），
  中间投影 `DriverCertificateProjection` 供排序方法复用。
- 司机姓名：`DriverName.Contains(keyword)`（关键字去首尾空白、截断 100 字符）。
- 手机号：登录身份密文存储，仅支持完整号码 HMAC 精确匹配
  —— 计算 `ComputeIdentityHash(phone)` 后过滤 `_dbContext.UserIdentities.Any(i =>
  i.UserId == DriverUserId && i.IdentityValueHash == hash)`；关键字不满足手机号格式
  （HMAC 计算抛 `ArgumentException`）时直接返回空集（与后台用户列表关键字检索一致）。
- 时间范围：`UpdatedAt >= UpdatedFrom` 且 `UpdatedAt <= UpdatedTo`。
- 排序：`ApplyDriverCertificateSort` switch 映射，各字段带 `Certificate.Id` 次序保证稳定分页。
- 脱敏手机号：分页结果落库后按页内 `DriverUserId` 批量查询 `PHONE` 身份，
  复用 `MaskIdentityValue`（138****8001 形态），每用户取最早一条，未登记为 null。

## 3. 控制器与权限

- `AdminController` 新增 `GET /api/admin/driver-certificates`，
  `[FromQuery] AdminDriverCertificateQueryRequest`，与既有后台列表端点绑定方式一致。
- `RbacRules` 中 `DRIVER_AUDIT` 说明扩展为「审核司机资料与司机证件（通过/拒绝），
  查询司机证件审核列表，执行司机禁用与恢复正常。」（不新增权限码、不改角色映射）。

## 4. 前端设计

- `views/admin/DriverCertificateAuditPanel.vue`：与 `AdminDriversView` 的筛选表单、
  分页与排序交互一致，与 `VehicleCertificateAuditPanel` 的审核弹窗一致：
  - 筛选：司机姓名（模糊）、手机号（完整号码）、审核状态下拉（默认全部、可清空）、
    `datetimerange` 时间范围（`YYYY-MM-DDTHH:mm:ss`）；查询/重置。
  - 列表列：ID（可排序）、证件编号（截 12 位）、司机（姓名 + 编号）、所属用户
    （昵称 + 脱敏手机号 + ID）、证件类型、审核状态标签、当前/历史版本、有效期、
    证件材料摘要、更新时间（可排序）、操作（详情 / 通过 / 拒绝）。
  - 仅 `isCurrent && status==Pending` 的行展示通过/拒绝；拒绝必填意见
    （前端拦截 + 后端兜底 400）；审核载荷 `{ rowVersion, auditRemark }`。
  - 详情弹窗：证件与司机字段 descriptions + 「审核记录」区（审核意见、审核人、审核时间、
    更新时间），并说明证件行仅保留最近一条审核记录。
- `api/index.ts`：新增 `getAdminDriverCertificatesApi`、
  `approveDriverCertificateAuditApi`、`rejectDriverCertificateAuditApi`
  （复用 `ReviewRequest`）。
- `AdminAuditView.vue`：在「司机审核」后新增「司机证件审核」标签页，可见条件
  `DRIVER_AUDIT`。

## 5. 测试设计

- 新增 `Admin/DriverCertificateAuditQueryTests.cs`（10 项）：
  列表字段与脱敏手机号、司机姓名模糊筛选、手机号完整精确匹配与部分号码空集、
  状态筛选与全量对照、时间范围过滤、无权限 403 等效异常 + `ACCESS_DENIED` 失败审计
  （摘要含 `DRIVER_AUDIT`）且管理员查询不受影响、操作人禁用、非法分页、非法状态、
  非法排序字段。
- 回归：既有 `AdminQueryServiceTests` 12 项、单元测试 134 项、全量集成测试。

## 6. 兼容性与风险

- 无数据库结构变更、无迁移、无新权限码；既有端点行为不变。
- 手机号筛选是精确匹配（受密文存储限制），前端已明确提示「完整号码精确匹配」。
- 证件行仅保留最近一条审核信息，历史审核流水不可回溯（与车辆证件一致，登记在
  已知限制文档）。

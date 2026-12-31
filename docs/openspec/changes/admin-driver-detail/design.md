# 设计：后台司机详细操作（司机详情与关联证件查看）

## 1. 后端设计

### 1.1 契约与接口

- 契约：`IAdminQueryService.GetDriverDetailAsync(operatorUserId, driverId, ct)` 返回 `AdminDriverDetailDto`。
- 接口：`GET /api/admin/drivers/{driverId}`，由 `AdminController` 暴露，`ExecuteAsync` 统一映射异常：`KeyNotFoundException` → 404、`UnauthorizedAccessException` → 403、`ArgumentOutOfRangeException` → 400。
- 权限：复用 `EnsureQueryPermissionAsync`：先 `EnsureActiveOperatorAsync` 校验操作人可用，再校验启用角色授予的 `DRIVER_AUDIT`；拒绝时写 `DRIVER` / `ACCESS_DENIED` / `DRIVER` / `Failure` 失败审计并返回 403「无权查看后台司机详情。」。
- 校验顺序：`driverId <= 0` 先抛 `ArgumentOutOfRangeException`（400「司机 ID 必须大于 0。」）；权限判定在查询之前，避免无权限者探测司机是否存在。

### 1.2 详情组成

- 司机档案：`Id`、`DriverNo`、`UserId`、`DriverName`、`DriverStatus`、`AuditStatus`、`LastAuditRemark`、`LastAuditedByUserId`、`LastAuditedAt`、`CreatedAt`、`UpdatedAt`、`RowVersion`（与列表项字段一致，并补充最近审核人 ID）。
- 所属用户摘要：`UserNo`、`UserNickname`、`UserStatus`、`UserIdentities`（`AdminUserIdentityDto`，复用 `MaskIdentityValue` 脱敏，不返回明文、密文或摘要）。
- 关联证件：按 `DriverId == driverId` 精确过滤，`OrderByDescending(IsCurrent).ThenByDescending(CreatedAt).ThenByDescending(Id)`；字段取 `Id`、`CertificateNo`、`DriverId`、`CertificateType`、`HasCertificateNumber`（`CertificateNumberCiphertext != null`，与既有 `DriverCertificateService` 口径一致）、`FrontFileId`、`BackFileId`、`IssueDate`、`ExpiryDate`、`IsCurrent`、`CertificateStatus`、`AuditedByUserId`、`AuditedAt`、`AuditRemark`、`CreatedAt`、`UpdatedAt`。
- 司机存在但无证件时返回空列表（`Certificates = []`），不以 null 表示。

## 2. 前端设计

### 2.1 司机列表 `AdminDriversView.vue`

- 操作列宽度 120 → 170，列内固定放置「详细」链接按钮，右侧保留既有的「禁用」/「恢复正常」/「不可变更」状态操作。
- 点击「详细」按钮打开 `el-dialog`（宽 1080px），标题为 `司机详细信息：{司机姓名}（{司机编号}）`；打开时置空旧详情并设置加载态，请求 `getAdminDriverDetailApi(row.id)`。

### 2.2 弹窗内容

- 司机信息：`el-descriptions`（2 列带边框）展示司机 ID、司机编号、司机姓名、当前状态、审核状态、状态更新时间、所属用户（昵称 + 用户 ID）、用户编号、账户状态、登录身份（脱敏标签，无则显示「暂时无」）、最近审核意见、最近审核时间、最近审核人 ID、创建时间。
- 证件信息：标题显示 `证件信息（共 N 条）`；有证件时以 `el-table` 展示证件编号、证件类型、状态、版本（当前/历史）、签发日期、有效期至、证件号码（已设置/未设置）、证件照片（正反面已上传/仅正面/仅背面/未上传）、审核意见；无证件时以虚线框居中明确展示「暂时无」。

### 2.3 数据归属与竞态处理

- 请求前记录自增序号 `detailRequestSeq`，响应返回后序号不一致则丢弃。
- 响应返回后校验 `result.id === row.id`，不一致时提示错误、清空详情并关闭弹窗，不展示错位数据。
- 请求失败（如 403/404/网络错误）时清空详情并关闭弹窗，错误提示由既有接口拦截器统一给出。
- 弹窗 `@closed` 时重置序号、目标行、详情与加载态。

## 3. 测试策略

- 集成测试（`AdminQueryServiceTests` 新增 3 项）：
  1. 有证件司机详情：档案字段、所属用户脱敏身份、证件当前版本在前、仅包含该司机名下证件（另一司机证件不混入）、证件号码设置口径与有效期字段。
  2. 无证件司机详情：`Certificates` 为空列表且不泄漏其他司机证件。
  3. 权限与异常：审核员可见、普通用户 403 + 失败审计、司机不存在 `KeyNotFoundException`、司机 ID 为 0 抛 `ArgumentOutOfRangeException`。
- 端到端：管理员登录后查询司机详情 200（有证件与无证件两种），未认证 401、普通用户 403、不存在司机 404、非法 ID 400。

## 4. 风险与边界

- 证件号码沿用既有保护口径，仅展示「已设置/未设置」，不返回证件号码明文、密文或摘要；如需展示脱敏号码需另行定义脱敏规则。
- 证件照片仅展示上传情况，不提供文件下载或预览入口。
- 弹窗为只读视图，不提供证件或司机信息的写操作；司机状态变更仍通过列表操作列完成。
- 无数据库结构变更、无新权限码、无新迁移。

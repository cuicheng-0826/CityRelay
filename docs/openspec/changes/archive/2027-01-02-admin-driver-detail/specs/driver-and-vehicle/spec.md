## ADDED Requirements

### Requirement: REQ-DV-030 后台司机详情与关联证件查询

系统 MUST 提供 `GET /api/admin/drivers/{driverId}` 后台司机详情接口，仅允许账户状态正常且持有 `DRIVER_AUDIT` 权限的调用者访问；拒绝时 MUST 返回 403 并写入失败审计（`ModuleCode = DRIVER`、`ActionCode = ACCESS_DENIED`、`ResourceType = DRIVER`、`ActionResult = Failure`）。接口 MUST 返回司机档案字段、所属用户摘要（含脱敏登录身份）与该司机名下全部证件（当前版本在前），证件 MUST 按 `DriverId` 精确归属；司机不存在 MUST 返回 404，司机 ID 非法 MUST 返回 400，无证件 MUST 返回空列表。

#### Scenario: 返回司机详情与名下证件

- **GIVEN** 管理员或平台审核员持有 `DRIVER_AUDIT` 权限，司机 A 名下有当前版本驾驶证与历史版本身份证，司机 B 名下另有证件
- **WHEN** 调用 `GET /api/admin/drivers/{driverAId}`
- **THEN** 返回 200，司机编号、姓名、当前状态、审核状态、最近审核意见与时间、所属用户（昵称、编号、账户状态、脱敏登录身份）与列表口径一致
- **AND** `certificates` 仅包含司机 A 名下证件，当前版本在前、历史版本在后
- **AND** 每项证件包含证件编号、证件类型、状态、版本、签发日期、到期日期、证件号码是否已设置、正反面文件 ID、审核意见，不返回证件号码明文、密文或摘要

#### Scenario: 司机未关联任何证件

- **GIVEN** 目标司机名下没有证件记录
- **WHEN** 调用该接口
- **THEN** 返回 200 且 `certificates` 为空数组，不包含其他司机证件

#### Scenario: 权限拒绝与司机不存在

- **GIVEN** 调用者为普通用户（无 `DRIVER_AUDIT`）
- **WHEN** 调用该接口
- **THEN** 返回 403「无权查看后台司机详情。」并写入 `DRIVER` / `ACCESS_DENIED` / `DRIVER` 失败审计
- **GIVEN** 司机 ID 不存在
- **WHEN** 调用该接口
- **THEN** 返回 404「司机档案不存在。」
- **GIVEN** 司机 ID 小于等于 0
- **WHEN** 调用该接口
- **THEN** 返回 400「司机 ID 必须大于 0。」

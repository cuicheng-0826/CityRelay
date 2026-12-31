## ADDED Requirements

### Requirement: REQ-DV-029 后台司机列表与状态管理

系统 MUST 提供 `GET /api/admin/drivers` 后台司机列表接口，仅允许账户状态正常且持有 `DRIVER_AUDIT` 权限的调用者访问；拒绝时 MUST 返回 403 并写入失败审计（`ModuleCode = DRIVER`、`ActionCode = ACCESS_DENIED`、`ResourceType = DRIVER`、`ActionResult = Failure`）。接口 MUST 返回全部司机档案（含已注销历史档案），并支持分页、关键字搜索、状态筛选与白名单排序；状态变更 MUST 复用平台侧接口并写入审计日志。

#### Scenario: 管理员或审核员查看全部司机

- **GIVEN** 平台存在正常、禁用与已注销的司机档案，调用者持有 `DRIVER_AUDIT`
- **WHEN** 调用 `GET /api/admin/drivers?pageNumber=1&pageSize=20`
- **THEN** 返回 200 与全部分页数据（含已注销历史档案）
- **AND** 列表项包含司机 ID、司机编号、司机姓名、所属用户 ID/编号/昵称、当前状态、审核状态、状态更新时间（`Drivers.UpdatedAt`）与并发令牌 `rowVersion`
- **AND** 未指定排序时默认按 `id desc` 排列

#### Scenario: 按状态筛选司机

- **GIVEN** 平台存在正常、禁用与已注销司机档案
- **WHEN** 调用 `GET /api/admin/drivers?driverStatus=3`
- **THEN** 仅返回已注销司机档案
- **WHEN** 以司机编号、司机姓名、所属用户编号或昵称作为 `keyword` 查询
- **THEN** 仅返回匹配的司机档案

#### Scenario: 禁用与恢复正常司机档案

- **GIVEN** 司机档案当前状态为正常，调用者持有 `DRIVER_AUDIT`
- **WHEN** 调用 `PUT /api/drivers/{driverId}/platform-status?targetStatus=2&rowVersion=...`
- **THEN** 返回 204，该档案状态变为禁用且状态更新时间刷新
- **WHEN** 以新 `rowVersion` 调用 `targetStatus=1`
- **THEN** 返回 204，该档案恢复为正常状态
- **AND** 两次变更均写入 `DRIVER_STATUS_CHANGE` 审计日志

#### Scenario: 已注销档案不可变更状态

- **GIVEN** 司机档案状态为已注销
- **WHEN** 调用 `PUT /api/drivers/{driverId}/platform-status`
- **THEN** 返回 400「已注销司机档案不能再次变更状态。」

#### Scenario: 无权限访问被拒绝

- **GIVEN** 调用者为普通用户（无 `DRIVER_AUDIT`）
- **WHEN** 调用 `GET /api/admin/drivers`
- **THEN** 返回 403「无权查询后台司机列表。」
- **AND** 写入一条失败审计记录

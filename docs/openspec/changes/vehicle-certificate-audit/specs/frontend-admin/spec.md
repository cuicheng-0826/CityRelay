## ADDED Requirements

### Requirement: REQ-ADMIN-FE-013 后台车辆证件审核

前端 MUST 在后台审核管理页新增「车辆证件审核」标签页，可见条件为 `VEHICLE_AUDIT`。该标签页 MUST 分页调用 `GET /api/vehicle-certificates/pending` 展示待审核车辆证件，并提供「通过」「拒绝」操作；点击操作 MUST 打开审核弹窗，展示车牌号、证件类型、到期日期与审核意见输入框（拒绝时必填，最多 500 字符，未填写时 MUST 提示且不发起请求）；提交时 MUST 原样携带列表项的 `rowVersion`，审核通过调用 `POST /api/vehicle-certificates/{certificateId}/approve`，审核拒绝调用 `POST /api/vehicle-certificates/{certificateId}/reject`；成功后 MUST 刷新待审核列表。

#### Scenario: 审核通过车辆证件

- **GIVEN** 当前用户持有 `VEHICLE_AUDIT`，位于 `/admin/audits` 的「车辆证件审核」标签页且存在待审核车辆证件
- **WHEN** 用户点击某行「通过」，可选填写审核意见后确认
- **THEN** 前端调用 `POST /api/vehicle-certificates/{certificateId}/approve` 并携带该证件 `rowVersion`
- **AND** 成功后关闭弹窗并刷新待审核列表

#### Scenario: 审核拒绝车辆证件

- **GIVEN** 当前用户位于「车辆证件审核」标签页
- **WHEN** 用户点击某行「拒绝」，未填写审核意见即确认
- **THEN** 前端提示「审核拒绝时必须填写审核意见」且不发起请求
- **WHEN** 填写审核意见后确认
- **THEN** 前端调用 `POST /api/vehicle-certificates/{certificateId}/reject` 并携带审核意见与该证件 `rowVersion`
- **AND** 成功后刷新待审核列表

#### Scenario: 无车辆审核权限不展示标签页

- **GIVEN** 当前账号不具备 `VEHICLE_AUDIT` 权限但持有 `DRIVER_AUDIT`
- **WHEN** 打开 `/admin/audits`
- **THEN** 仅展示「司机审核」标签页，不展示「车辆审核」与「车辆证件审核」标签页
- **AND** 不发起 `GET /api/vehicle-certificates/pending` 请求

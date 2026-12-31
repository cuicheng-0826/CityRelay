## MODIFIED Requirements

### Requirement: REQ-DV-009 车辆证件

系统 MUST 支持机动车登记证书、行驶证、按适用要求的道路运输相关证件与车辆保险凭证。证件换发 MUST 采用版本记录，证件号 MUST 加密保存并使用 HMAC 摘要查重。车辆证件 MUST 支持提交审核与平台审核，审核要求操作人持有 `VEHICLE_AUDIT` 权限（见 REQ-DV-031、REQ-DV-032）。

#### Scenario: 车辆证件版本化

- **WHEN** 车辆证件换发
- **THEN** 系统新增版本记录而不覆盖旧版本
- **AND** 证件号以密文保存

## ADDED Requirements

### Requirement: REQ-DV-031 车辆证件提交审核与审核处理

系统 MUST 提供车辆证件管理接口 `/api/vehicle-certificates`，供车辆所有人新增、修改、换发、提交审核与查询本人证件（新增状态为未提交；仅当前版本且未提交或已拒绝可修改或提交审核；禁用或已注销车辆、历史版本 MUST 拒绝操作）。提交审核 MUST 将当前版本置为待审核并清空上一次审核信息。通过（`approve`）与拒绝（`reject`）MUST 仅允许账户正常且持有 `VEHICLE_AUDIT` 的操作人执行，权限不足 MUST 返回 403 并写入 `VEHICLE` / `ACCESS_DENIED` / `VEHICLE` 失败审计；审核 MUST 仅作用于当前版本且待审核的证件，拒绝 MUST 填写审核意见，并记录审核人、审核时间与审核意见。被拒绝证件修改后 MUST 回到未提交并清空审核信息。提交、修改、审核 MUST 校验 `rowVersion`，不一致 MUST 返回 409。

#### Scenario: 提交车辆证件审核

- **GIVEN** 车辆所有人为当前用户，车辆状态正常，当前版本证件状态为未提交或已拒绝且 `rowVersion` 有效
- **WHEN** 调用 `POST /api/vehicle-certificates/{certificateId}/audit?rowVersion=...`
- **THEN** 返回 204，证件状态变为待审核（2）
- **AND** 上一次审核意见、审核人与审核时间被清空

#### Scenario: 审核通过或拒绝车辆证件

- **GIVEN** 审核人账户正常且持有 `VEHICLE_AUDIT` 权限，证件为当前版本且状态为待审核
- **WHEN** 审核人调用 `approve` 并携带当前 `rowVersion` 与可选审核意见
- **THEN** 返回 204，证件状态变为已通过（3），记录审核人、审核时间与审核意见
- **WHEN** 审核人调用 `reject` 并填写审核意见
- **THEN** 返回 204，证件状态变为已拒绝（4），记录审核人、审核时间与审核意见

#### Scenario: 拒绝缺少审核意见或非待审核状态被拒

- **GIVEN** 证件处于待审核状态
- **WHEN** 审核人调用 `reject` 但未填写审核意见
- **THEN** 返回 400「审核拒绝必须填写审核意见。」且证件保持待审核
- **GIVEN** 证件状态不是待审核
- **WHEN** 审核人调用 `approve` 或 `reject`
- **THEN** 返回 400「证件当前不在待审核状态，不能执行审核。」且状态不变

#### Scenario: 无审核权限被拒绝并留痕

- **GIVEN** 调用者为普通用户或账户被禁用，不具备 `VEHICLE_AUDIT` 权限
- **WHEN** 调用审核通过、审核拒绝或待审核分页接口
- **THEN** 无权限时返回 403「无权执行车辆证件审核操作。」
- **AND** 写入 `VEHICLE` / `ACCESS_DENIED` / `VEHICLE` 失败审计
- **AND** 证件状态保持不变

#### Scenario: 历史版本、非本人与禁用车辆被拒绝

- **GIVEN** 证件为历史版本
- **WHEN** 提交审核或审核处理
- **THEN** 返回 400「历史版本证件不允许提交审核。」或「历史版本证件不允许审核。」
- **GIVEN** 车辆已被禁用或注销
- **WHEN** 车主提交证件审核
- **THEN** 返回 400「车辆当前状态不允许提交证件审核。」
- **GIVEN** 证件属于其他用户
- **WHEN** 其他用户提交审核或查询证件
- **THEN** 返回 404「车辆证件不存在或无权操作。」

#### Scenario: 并发冲突与证件不存在

- **GIVEN** 客户端持有的 `rowVersion` 已过期
- **WHEN** 提交审核、修改或审核处理
- **THEN** 返回 409「数据已被其他操作修改，请刷新后重试。」
- **GIVEN** 证件 ID 不存在
- **WHEN** 审核通过或审核拒绝
- **THEN** 返回 404「车辆证件不存在。」

#### Scenario: 被拒绝证件修改后清空审核信息

- **GIVEN** 证件处于已拒绝状态且已记录审核意见、审核人与审核时间
- **WHEN** 车主修改该证件
- **THEN** 返回 204，证件状态回到未提交（1）
- **AND** 审核意见、审核人与审核时间被清空

### Requirement: REQ-DV-032 车辆证件待审核分页

系统 MUST 提供 `GET /api/vehicle-certificates/pending` 待审核车辆证件分页查询，仅允许账户正常且持有 `VEHICLE_AUDIT` 权限的操作人访问，无权限 MUST 返回 403。查询 MUST 仅返回当前版本且状态为待审核的证件，按更新时间与主键升序分页；每项 MUST 包含证件编号、证件类型、车牌号、车辆编号、车主用户、证件号码是否已填写、签发日期、到期日期与 `rowVersion`。`pageNumber` 小于 1 或 `pageSize` 超出 1 到 100 时 MUST 返回 400。

#### Scenario: 查询待审核车辆证件分页

- **GIVEN** 审核人持有 `VEHICLE_AUDIT`，存在当前版本待审核证件以及未提交、已通过、历史版本证件
- **WHEN** 调用 `GET /api/vehicle-certificates/pending`
- **THEN** 返回 200，仅包含当前版本且待审核的证件
- **AND** 每项包含车牌号、车辆编号、车主用户、证件类型、证件号码是否已填写、有效期与 `rowVersion`

#### Scenario: 待审核分页权限与参数校验

- **GIVEN** 调用者不具备 `VEHICLE_AUDIT` 权限
- **WHEN** 调用待审核车辆证件分页接口
- **THEN** 返回 403 并写入 `VEHICLE` / `ACCESS_DENIED` / `VEHICLE` 失败审计
- **GIVEN** 分页参数非法（`pageNumber < 1` 或 `pageSize` 不在 1 到 100）
- **WHEN** 调用该接口
- **THEN** 返回 400「每页数量必须在 1 到 100 之间。」或参数越界错误

### Requirement: REQ-DV-033 车主端车辆证件管理页面

车主端 MUST 提供「车辆证件」页面（路由 `/vehicles/certificates`，侧边栏入口），页面结构、交互方式与状态反馈 MUST 与司机证件页（司机端）保持一致。页面 MUST 支持：选择所属车辆并展示其全部证件版本（证件编号、类型、审核状态标签、当前/历史版本、有效期、证件号码是否已设置、证件照是否已上传、审核意见）；新增、修改、换发证件（复用 `FileUploadField` 上传证件照，分类 `VehicleCertificate`）；对未提交或已拒绝的当前版本提交审核（需确认）。车辆为禁用或已注销时 MUST 收敛维护入口并给出提示；所选用户无车辆时 MUST 引导先创建车辆。修改、换发与提交审核 MUST 携带 `rowVersion`，服务端校验失败时按接口错误提示。

#### Scenario: 车主登记证件并提交审核

- **GIVEN** 车主在页面选择一辆正常状态的车辆
- **WHEN** 车主新增证件（类型、证件号码选填、有效期选填、证件照选填）并对其提交审核
- **THEN** 证件列表出现该证件且状态从未提交变为待审核
- **AND** 后台「车辆证件审核」标签页可查询到该证件

#### Scenario: 车辆禁用或注销时收敛维护入口

- **GIVEN** 所选车辆状态为禁用或已注销
- **WHEN** 页面加载完成
- **THEN** 不展示「新增证件」按钮，证件行不展示修改、提交审核与换发操作
- **AND** 页面展示警示提示并引导前往车辆详情或创建车辆

#### Scenario: 已拒绝证件修改后重新提交

- **GIVEN** 当前版本证件状态为已拒绝且展示审核意见
- **WHEN** 车主修改证件信息并再次提交审核
- **THEN** 状态变为待审核且审核意见被清空

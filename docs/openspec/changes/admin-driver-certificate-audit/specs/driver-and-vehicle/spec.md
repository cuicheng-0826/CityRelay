## ADDED Requirements

### Requirement: REQ-DV-034 司机证件审核列表查询

系统 MUST 提供 `GET /api/admin/driver-certificates` 司机证件审核分页查询（含历史版本），仅允许账户正常且持有 `DRIVER_AUDIT` 权限的操作人访问，无权限 MUST 返回 403 并写入 `DRIVER` / `ACCESS_DENIED` / `DRIVER` 失败审计。查询 MUST 支持按司机姓名模糊匹配、手机号完整号码精确匹配（登录身份密文存储，按 HMAC 摘要检索）、证件审核状态与更新时间范围筛选，并支持白名单排序字段与分页。每项 MUST 包含证件编号、类型、状态、版本、有效期、材料标记、最近审核意见、审核人、审核时间、司机与所属用户摘要及脱敏手机号。`pageNumber` 小于 1、`pageSize` 超出 1 到 100、状态取值非法或排序字段不在白名单时 MUST 返回 400。

#### Scenario: 按筛选条件查询证件审核列表

- **GIVEN** 审核人持有 `DRIVER_AUDIT`，存在不同司机、状态与更新时间的证件
- **WHEN** 按司机姓名（模糊）、完整手机号、证件状态或时间范围调用查询
- **THEN** 返回 200，仅包含满足条件的证件，司机姓名、司机编号、所属用户、脱敏手机号与 `rowVersion` 齐全
- **WHEN** 以不完整的手机号查询
- **THEN** 返回空集（密文存储不支持部分匹配）

#### Scenario: 无权限与操作人禁用被拒绝并留痕

- **GIVEN** 调用者不具备 `DRIVER_AUDIT` 权限
- **WHEN** 调用司机证件审核列表查询
- **THEN** 返回 403「无权查询司机证件审核列表。」
- **AND** 写入 `DRIVER` / `ACCESS_DENIED` / `DRIVER` 失败审计，摘要含 `DRIVER_AUDIT`
- **GIVEN** 操作人账户被禁用
- **WHEN** 调用查询
- **THEN** 返回错误且不返回任何证件数据

#### Scenario: 参数校验

- **GIVEN** 分页参数非法、状态取值非法或排序字段不在白名单
- **WHEN** 调用查询
- **THEN** 返回 400 参数错误

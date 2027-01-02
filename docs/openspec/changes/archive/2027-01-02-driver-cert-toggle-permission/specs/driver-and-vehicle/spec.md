# driver-and-vehicle 变更

## MODIFIED Requirements

### Requirement: REQ-DV-037 司机证件人工审核开关

司机提交当前版本证件审核时，系统 MUST 按系统配置 DRIVER_CERTIFICATE_MANUAL_AUDIT_ENABLED 处理审核流程：配置未启用（未配置、IsEnabled 为 false、值为 false/0 或无法解析——**默认状态为关闭**）时，提交 MUST 免人工审核自动置为已通过，审核意见 MUST 为固定文案「无需人工审核，系统自动通过」，审核人 MUST 为空（系统自动），审核时间 MUST 为提交时间；配置显式开启时 MUST 按人工审核流程处理，提交后进入待审核。开关关闭时，后台 MUST 提供一键自动通过存量待审核证件的能力，仅处理当前版本且待审核的证件；开关开启时 MUST 拒绝该一键操作。人工审核入口在开关关闭时 MUST 保持可用；历史版本与换发自动作废规则 MUST NOT 因本开关改变。开关状态查询接口 `GET /api/driver-certificates/toggle` 对已认证且账户正常的调用者开放读取；待审核数量仅对持 `DRIVER_AUDIT` 权限者返回，其余 MUST 返回 0 且不返回 403。

#### Scenario: 默认关闭提交自动通过

- **GIVEN** 系统配置 DRIVER_CERTIFICATE_MANUAL_AUDIT_ENABLED 不存在（默认关闭）
- **WHEN** 司机提交当前版本未提交证件审核
- **THEN** 证件状态直接变为审核通过，不经过待审核
- **AND** 审核意见为「无需人工审核，系统自动通过」，审核人为空，审核时间非空
- **AND** 证件在有效期内时司机证件资格项即时满足

#### Scenario: 被拒绝证件重新提交自动通过

- **GIVEN** 人工审核未启用且证件状态为审核拒绝
- **WHEN** 司机重新提交该证件审核
- **THEN** 证件自动审核通过并写入固定意见与空审核人

#### Scenario: 开关开启按人工流程

- **GIVEN** 配置值为 true 且 IsEnabled 为 true
- **WHEN** 司机提交当前版本证件审核
- **THEN** 证件状态变为待审核且审核人为空、审核意见为空
- **AND** 具备 DRIVER_AUDIT 权限的管理员审核通过或拒绝后状态按审核结果更新

#### Scenario: 存量待审核一键自动通过

- **GIVEN** 人工审核未启用（含默认状态）且存在当前版本待审核证件
- **WHEN** 持有 DRIVER_AUDIT 权限的管理员执行一键自动通过
- **THEN** 全部当前版本待审核证件变为审核通过并写入固定意见与空审核人
- **AND** 历史版本证件以及未提交、已通过、已拒绝证件保持原状态
- **AND** 返回处理数量并写入审计日志
- **WHEN** 人工审核开关开启时执行同一操作
- **THEN** 系统拒绝执行且不改写任何证件

#### Scenario: 开关关闭时人工审核仍可用

- **GIVEN** 人工审核未启用且存在待审核证件
- **WHEN** 持有 DRIVER_AUDIT 权限的管理员逐条审核通过或拒绝
- **THEN** 审核按现有流程生效并记录审核人

#### Scenario: 换发后新版本提交按开关处理

- **GIVEN** 人工审核未启用
- **WHEN** 司机换发证件生成未提交的新版本并提交审核
- **THEN** 新版本自动审核通过，原版本保持换发规则下的状态与审核信息

#### Scenario: 证件页读取审核开关

- **GIVEN** 已登录的普通司机（无 DRIVER_AUDIT 权限）且存在他人提交的待审核证件
- **WHEN** 司机证件页调用 `GET /api/driver-certificates/toggle`
- **THEN** 返回 200 且 `manualAuditEnabled` 为当前开关状态
- **AND** `pendingCount` 返回 0，不返回 403，也不写入失败审计
- **WHEN** 持有 DRIVER_AUDIT 权限的调用者调用同一接口
- **THEN** `pendingCount` 返回当前版本待审核证件数量

### Requirement: REQ-DV-039 车辆证件人工审核开关

车辆所有人提交当前版本车辆证件审核时，系统 MUST 按系统配置 VEHICLE_CERTIFICATE_MANUAL_AUDIT_ENABLED 处理审核流程：配置未启用（未配置、IsEnabled 为 false、值为 false/0 或无法解析——**默认状态为关闭**）时，提交 MUST 免人工审核自动置为已通过，审核意见 MUST 为固定文案「无需人工审核，系统自动通过」，审核人 MUST 为空（系统自动），审核时间 MUST 为提交时间；配置显式开启时 MUST 按人工审核流程处理，提交后进入待审核。开关关闭时，后台 MUST 提供一键自动通过存量待审核证件的能力，仅处理当前版本且待审核的证件；开关开启时 MUST 拒绝该一键操作。人工审核入口在开关关闭时 MUST 保持可用；历史版本与换发规则 MUST NOT 因本开关改变。开关状态查询接口 `GET /api/vehicle-certificates/toggle` 对已认证且账户正常的调用者开放读取；待审核数量仅对持 `VEHICLE_AUDIT` 权限者返回，其余 MUST 返回 0 且不返回 403。

#### Scenario: 默认关闭提交自动通过

- **GIVEN** 系统配置 VEHICLE_CERTIFICATE_MANUAL_AUDIT_ENABLED 不存在（默认关闭）
- **WHEN** 车主提交当前版本未提交证件审核
- **THEN** 证件状态直接变为审核通过，不经过待审核
- **AND** 审核意见为「无需人工审核，系统自动通过」，审核人为空，审核时间非空

#### Scenario: 被拒绝证件重新提交自动通过

- **GIVEN** 人工审核未启用且证件状态为审核拒绝
- **WHEN** 车主重新提交该证件审核
- **THEN** 证件自动审核通过并写入固定意见与空审核人

#### Scenario: 开关开启按人工流程

- **GIVEN** 配置值为 true 且 IsEnabled 为 true
- **WHEN** 车主提交当前版本证件审核
- **THEN** 证件状态变为待审核且审核人为空、审核意见为空
- **AND** 具备 VEHICLE_AUDIT 权限的管理员审核通过或拒绝后状态按审核结果更新

#### Scenario: 存量待审核一键自动通过

- **GIVEN** 人工审核未启用（含默认状态）且存在当前版本待审核证件
- **WHEN** 持有 VEHICLE_AUDIT 权限的管理员执行一键自动通过
- **THEN** 全部当前版本待审核证件变为审核通过并写入固定意见与空审核人
- **AND** 历史版本证件以及未提交、已通过、已拒绝证件保持原状态
- **AND** 返回处理数量并写入审计日志
- **WHEN** 人工审核开关开启时执行同一操作
- **THEN** 系统拒绝执行且不改写任何证件

#### Scenario: 开关关闭时人工审核仍可用

- **GIVEN** 人工审核未启用且存在待审核证件
- **WHEN** 持有 VEHICLE_AUDIT 权限的管理员逐条审核通过或拒绝
- **THEN** 审核按现有流程生效并记录审核人

#### Scenario: 证件页读取审核开关

- **GIVEN** 已登录的普通车主（无 VEHICLE_AUDIT 权限）
- **WHEN** 车辆证件页调用 `GET /api/vehicle-certificates/toggle`
- **THEN** 返回 200 且 `manualAuditEnabled` 为当前开关状态
- **AND** `pendingCount` 返回 0，不返回 403，也不写入失败审计
- **WHEN** 持有 VEHICLE_AUDIT 权限的调用者调用同一接口
- **THEN** `pendingCount` 返回当前版本待审核证件数量

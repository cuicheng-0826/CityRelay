## ADDED Requirements

### Requirement: REQ-ADMIN-FE-021 审核管理页审核开关控制区

前端 MUST 在后台「审核管理」页面内提供「审核开关」控制区，仅对具备 `SYSTEM_CONFIG_MANAGE` 权限的账号展示；控制区 MUST 展示司机档案人工审核、司机证件人工审核、车辆资料人工审核、车辆证件人工审核四个开关的当前状态（需人工审核 / 自动审核通过），并支持切换。开关值 MUST 通过既有系统配置接口读写（关键字 `MANUAL_AUDIT_ENABLED` 查询配置列表；配置存在时调用修改接口并携带 `rowVersion`，不存在时以分组 `AUDIT` 调用创建接口），成功后 MUST 刷新开关状态；失败 MUST 由统一请求层提示。具备 `VEHICLE_AUDIT` 权限的审核面板 MUST 在对应开关关闭时展示提示条与「一键自动通过全部待审核」按钮（存在待审核数据时），并对一键操作进行二次确认。

#### Scenario: 管理员查看与切换审核开关

- **GIVEN** 当前账号具备 `SYSTEM_CONFIG_MANAGE` 权限并访问 `/admin/audits`
- **WHEN** 页面加载完成
- **THEN** 页面展示四个审核开关及其状态，状态依据对应配置行的启用状态与取值计算
- **WHEN** 切换车辆资料人工审核开关为开启并确认
- **THEN** 前端创建或更新 `VEHICLE_PROFILE_MANUAL_AUDIT_ENABLED` 配置为 `true` 并启用
- **AND** 成功后刷新开关状态并提示已开启

#### Scenario: 无系统配置权限不展示控制区

- **GIVEN** 当前账号具备 `VEHICLE_AUDIT` 或 `DRIVER_AUDIT` 但不具备 `SYSTEM_CONFIG_MANAGE`
- **WHEN** 访问 `/admin/audits`
- **THEN** 页面不展示「审核开关」控制区，仅展示审核标签页

#### Scenario: 车辆审核面板开关关闭提示与一键自动通过

- **GIVEN** 车辆资料人工审核开关关闭且存在待审核车辆
- **WHEN** 审核员查看「车辆审核」标签页
- **THEN** 面板展示「车辆资料无需人工审核：新提交的车辆资料将自动审核通过」提示条及「一键自动通过全部待审核」按钮
- **WHEN** 审核员点击按钮并二次确认
- **THEN** 前端调用 `POST /api/vehicle-audits/auto-approve-pending`，成功后提示处理数量并刷新列表

#### Scenario: 车辆证件审核面板开关关闭提示与一键自动通过

- **GIVEN** 车辆证件人工审核开关关闭且存在当前版本待审核车辆证件
- **WHEN** 审核员查看「车辆证件审核」标签页
- **THEN** 面板展示「车辆证件无需人工审核：新提交的车辆证件将自动审核通过」提示条及带待审核数量的一键按钮
- **WHEN** 审核员点击按钮并二次确认
- **THEN** 前端调用 `POST /api/vehicle-certificates/auto-approve-pending`，成功后提示处理数量并刷新列表与开关状态

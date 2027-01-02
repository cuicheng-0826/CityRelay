# 司机档案审核开关（driver-audit-auto-approve-toggle）

## Why

管理平台需要一个可配置开关控制司机档案是否必须人工审核。运营侧在可信场景下希望免除人工审核等待、让新司机即时具备报价资格；经确认，**默认状态为关闭（自动审核通过）**，需要人工审核的场景由管理员显式开启开关。开关配置入口复用后台既有「系统配置」模块，不新增独立页面。

## What Changes

- 新增系统配置键 `DRIVER_PROFILE_MANUAL_AUDIT_ENABLED`（分组 `AUDIT`，取值 `true`/`false`，大小写不敏感），语义为「司机档案人工审核开关」：
  - `true`：按现有审核流程处理——提交进入待审核，人工通过/拒绝，完整审核历史。
  - `false`（或配置缺失、IsEnabled=false、取值无法解析——**默认关闭即自动通过**）：新提交的司机档案免人工审核，提交事务内自动置为审核通过，写固定审核意见「无需人工审核，系统自动通过」与系统自动审核记录（审核人为空）。
- 开关关闭时，后台 MUST 提供一键自动通过存量待审核司机档案的能力（`DRIVER_AUDIT` 权限，返回处理数量）；开关关闭期间人工审核仍可逐条执行，不受影响。
- 开关状态查询端点供后台司机审核面板展示提示条与一键操作按钮。
- 不新增枚举值（自动通过复用 `AuditActionType.Approved = 2`）；不修改数据库结构与建库脚本；无新迁移；不新增权限码（复用 `DRIVER_AUDIT` 与 `SYSTEM_CONFIG_MANAGE`）。

## Impact

- Affected specs:
  - `driver-and-vehicle`（MODIFIED `REQ-DV-003 司机审核`：提交自动通过与存量一键通过场景）
  - `file-config-audit`（ADDED `REQ-INFRA-026 司机档案人工审核开关配置`）
- Affected code:
  - `CityRelay.Infrastructure/Services/Configs/SystemConfigurationReader.cs`（新增，读取开关，缺省自动通过）
  - `CityRelay.Infrastructure/Services/Drivers/DriverAuditService.cs`（提交自动通过分支、开关查询、一键自动通过）
  - `CityRelay.Application/Drivers`（接口与模型）
  - `CityRelay.WebApi/Controllers/DriverAuditController.cs`（`GET toggle`、`POST auto-approve-pending`）
  - `src/cityrelay-web/src/views/admin/DriverAuditPanel.vue`（开关提示条与一键按钮）

## 排除项

- 不为车辆资料审核、车辆证件审核、司机证件审核增加同类开关（如需另行评估）。
- 不引入配置缓存与热更新监听（每次提交实时读库，量级可接受）。
- 不做定时任务自动消化存量待审核（采用显式一键操作，行为可审计）。

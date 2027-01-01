# 司机证件审核开关（driver-certificate-audit-auto-approve-toggle）

## Why

管理平台已为司机档案审核提供「人工审核开关」，经确认**默认关闭（自动审核通过）**。司机证件审核（身份证、驾驶证等）同样存在可信场景下免除人工审核等待的诉求：证件免人工审核通过后司机可即时满足报价资格中的证件项。本变更为司机证件审核增加同类可配置开关，配置入口复用后台既有「系统配置」页，并保持与司机档案审核开关一致的语义、文案与默认状态（关闭=自动通过）。

## What Changes

- 新增系统配置键 `DRIVER_CERTIFICATE_MANUAL_AUDIT_ENABLED`（分组 `AUDIT`，取值 `true`/`false`，大小写不敏感），语义为「司机证件人工审核开关」：
  - `true`（且启用）：按现有审核流程处理——司机提交证件进入待审核，具备 `DRIVER_AUDIT` 权限的管理员通过/拒绝。
  - `false`（或配置缺失、`IsEnabled=false`、取值为 `true`/`1` 以外——**默认关闭即自动通过**）：司机提交证件审核时免人工审核，提交事务内自动置为审核通过，写入固定审核意见「无需人工审核，系统自动通过」，审核人为空（系统自动）。
- 开关关闭时，后台 MUST 提供一键自动通过存量待审核司机证件的能力（`DRIVER_AUDIT` 权限，返回处理数量），仅处理**当前版本且待审核**的证件，历史版本与其他状态证件不被改写；开关显式开启时一键操作被拒绝（400）。开关关闭期间逐条人工审核入口保持可用。
- 新增开关状态查询端点，供后台「司机证件审核」面板展示提示条与一键操作按钮（含当前待审核数量）。
- 不新增枚举值（自动通过复用 `DriverCertificateStatus.Approved`）；不修改数据库结构与建库脚本；无新迁移；不新增权限码（复用 `DRIVER_AUDIT` 与 `SYSTEM_CONFIG_MANAGE`）。

## Impact

- Affected specs:
  - `driver-and-vehicle`（ADDED `REQ-DV-037 司机证件人工审核开关`：提交自动通过、存量一键通过、开关开启人工流程）
  - `file-config-audit`（ADDED `REQ-INFRA-020 司机证件人工审核开关配置`）
- Affected code:
  - `CityRelay.Infrastructure/Services/Configs/SystemConfigurationReader.cs`（新增键读取，缺省自动通过）
  - `CityRelay.Infrastructure/Services/Drivers/DriverCertificateService.cs`（提交自动通过分支、开关查询、一键自动通过）
  - `CityRelay.Application/Drivers`（`IDriverCertificateService` 接口与模型）
  - `CityRelay.WebApi/Controllers/DriverCertificateController.cs`（`GET api/driver-certificates/toggle`、`POST api/driver-certificates/auto-approve-pending`）
  - `CityRelay.Domain/Constants/AuditLogCodes.cs`（`DRIVER_CERTIFICATE_AUDIT_AUTO_APPROVE`）
  - `src/cityrelay-web/src/views/admin/DriverCertificateAuditPanel.vue`（开关提示条与一键按钮）
  - `src/cityrelay-web/src/views/driver/DriverCertificatesView.vue`（提交后自动通过提示）

## 排除项

- 不为车辆资料审核与车辆证件审核增加同类开关（如需另行评估）。
- 不引入配置缓存与热更新监听（每次提交/查询实时读库，量级可接受）。
- 不做定时任务自动消化存量待审核证件（采用显式一键操作，行为可审计）。
- 证件审核无独立审核流水表，自动通过仍以证件行的最近审核信息（固定意见 + 审核人为空）体现，与既有数据模型一致。

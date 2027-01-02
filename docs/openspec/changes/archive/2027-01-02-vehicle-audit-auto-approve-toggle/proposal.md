# 车辆资料与车辆证件审核开关（vehicle-audit-auto-approve-toggle）

## Why

管理平台已为司机档案审核与司机证件审核提供「人工审核开关」，默认关闭（自动审核通过），并支持后台一键自动通过存量待审核数据。车辆资料审核与车辆证件审核存在同样的可信场景诉求：车辆与车辆证件免人工审核通过后，车主可即时满足报价资格中的车辆与车辆证件项。本变更按司机审核开关的同一语义，为车辆资料审核与车辆证件审核增加可配置开关，并把开关控制区放在后台「审核管理」页面内，便于管理员集中操作。

## What Changes

- 新增系统配置键 `VEHICLE_PROFILE_MANUAL_AUDIT_ENABLED`（车辆资料人工审核）与 `VEHICLE_CERTIFICATE_MANUAL_AUDIT_ENABLED`（车辆证件人工审核），分组 `AUDIT`，取值 `true`/`false`（大小写不敏感），默认关闭（配置缺失、`IsEnabled=false`、取值为 `true`/`1` 以外一律按自动审核通过处理）：
  - `true`（且启用）：沿用现有审核流程——提交后进入待审核，具备 `VEHICLE_AUDIT` 权限的管理员通过/拒绝。
  - `false` 或未配置：提交审核时免人工审核，在提交逻辑内自动置为审核通过，审核意见为固定文案「无需人工审核，系统自动通过」，审核人为空（系统自动），审核时间为提交时间。
- 开关关闭时，后台 MUST 提供一键自动通过存量待审核车辆/车辆证件的入口（`VEHICLE_AUDIT` 权限，返回处理数量）；车辆仅处理待审核且未注销的车辆，车辆证件仅处理当前版本且待审核的证件；开关显式开启时一键操作被拒绝（400）。开关关闭期间逐条人工审核入口保持可用。
- 新增开关状态查询端点（车辆资料返回人工审核开关状态；车辆证件同时返回当前版本待审核数量），供后台审核面板展示提示条与一键操作按钮。
- 后台「审核管理」页面内新增「审核开关」控制区（需 `SYSTEM_CONFIG_MANAGE` 权限），集中展示并切换司机档案、司机证件、车辆资料、车辆证件四个人工审核开关；开关值通过既有系统配置创建/修改接口写入并沿用配置审计，配置缺失时自动创建、已存在时更新，不改变既有系统配置页面入口。
- 面板与车主端提示：车辆审核/车辆证件审核面板在人工审核关闭时展示提示条与一键自动通过按钮；车主提交车辆资料或车辆证件审核后，若自动通过则提示「已提交，…已自动审核通过」。
- 不新增枚举值（自动通过复用 `Approved`）；不修改数据库结构与建库脚本；无新迁移；不新增权限码（复用 `VEHICLE_AUDIT` 与 `SYSTEM_CONFIG_MANAGE`）。

## Impact

- Affected specs:
  - `driver-and-vehicle`（ADDED `REQ-DV-038 车辆资料人工审核开关`、ADDED `REQ-DV-039 车辆证件人工审核开关`）
  - `file-config-audit`（ADDED `REQ-INFRA-023 车辆资料人工审核开关配置`、ADDED `REQ-INFRA-024 车辆证件人工审核开关配置`）
  - `frontend-admin`（ADDED `REQ-ADMIN-FE-021 审核管理页审核开关控制区`）
- Affected code:
  - `CityRelay.Infrastructure/Services/Configs/SystemConfigurationReader.cs`（新增两个配置键读取，缺省自动通过）
  - `CityRelay.Infrastructure/Services/Vehicles/VehicleAuditService.cs`（提交自动通过分支、开关查询、一键自动通过）
  - `CityRelay.Infrastructure/Services/Vehicles/VehicleCertificateService.cs`（提交自动通过分支、开关查询、一键自动通过）
  - `CityRelay.Application/Vehicles`（接口与模型）
  - `CityRelay.WebApi/Controllers/VehicleAuditController.cs`、`VehicleCertificateController.cs`（toggle 与 auto-approve-pending 端点）
  - `CityRelay.Domain/Constants/AuditLogCodes.cs`（`VEHICLE_AUDIT_AUTO_APPROVE`、`VEHICLE_CERTIFICATE_AUDIT_AUTO_APPROVE`）
  - `src/cityrelay-web/src/views/admin/AdminAuditView.vue`（审核开关控制区）
  - `src/cityrelay-web/src/views/admin/VehicleAuditPanel.vue`、`VehicleCertificateAuditPanel.vue`（开关提示条与一键按钮）
  - `src/cityrelay-web/src/views/vehicle/VehicleDetailView.vue`、`VehicleCertificatesView.vue`（自动通过提交提示）

## 排除项

- 不引入配置缓存与热更新监听（每次提交/查询实时读库）。
- 不做定时任务自动消化存量待审核数据（采用显式一键操作，行为可审计）。
- 不新增证件审核流水表；车辆证件自动通过以证件行的审核信息（固定意见 + 审核人为空 + 审核时间）体现，车辆资料自动通过写入既有 `VehicleAuditRecords`。
- 不改动司机档案/司机证件审核开关的既有后端语义与端点。

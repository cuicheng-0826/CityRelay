
# DB05 司机车辆授权服务开发任务

> 勾选状态以真实代码与实际执行的测试结果为准。最近更新：2026-12-30（DB05 实体与配置已按 R3.1 基线重写并经自动化比对验证：列级差异归零）。

## 2026-12-30 对齐复核

- CON-001 已解决：`Vehicle` 改用 `VehicleStatus`（byte，1/2/3）+ 新增 `VehicleStatus` 枚举，过滤唯一索引改为 `[VehicleStatus] <> 3`，与基线 `UX_Vehicles_Plate_Active` 语义一致。
- CON-002 已解决：`DriverVehicle` 移除 `AuthorizedAt`/`RevocationReason`/`UpdatedAt`/`RowVersion`，按基线保留 `RevokedAt`/`RevokedByUserId`/`CreatedAt`。
- `DriverVehicleConfiguration` 重写为基线命名：`CK_DriverVehicles_Type/Status/Range/Revoked`、`IX_DriverVehicles_Driver_Vehicle_Status_Range`；此前的重复约束 `CK_DriverVehicles_RevocationFields` 已消除。
- 自动化比对（`EnsureCreated` 模型库 vs `CityRelay_R31_Verify`）：DriverVehicles/Vehicles/VehicleCertificates 等 DB05 表**列级差异为 0**；剩余差异为全模型范围的外键命名（20 处）与 EF 自动生成的单列外键索引（24 处），见 06 报告 2026-12-30 附录。

## 阶段一：测试框架统一

- [x] UnitTests 测试框架调整为 MSTest。
- [x] IntegrationTests 测试框架调整为 MSTest。
- [x] 移除测试项目中的 xUnit 依赖方案。
- [x] 在实际 Git 仓库中确认两个测试项目的最终配置。
- [x] 确认所有测试项目均可通过 dotnet test 执行。

## 阶段二：授权时间区间规则

- [x] 建立 DriverVehicleAuthorizationPeriodRules。
- [x] 使用半开区间 `[StartAt, EndAt)`。
- [x] 支持 EndAt 为 NULL。
- [x] 建立时间区间重叠单元测试。
- [x] 修正反向重叠测试数据。
- [x] 修正第二个区间无结束时间的测试数据。
- [x] 在当前 Git 仓库确认最终代码。
- [x] 执行全部单元测试并确认通过（2026-12-29：11 通过 / 0 失败）。

## 阶段三：SQL Server 集成测试基础设施

- [x] 提供 SQL Server 测试数据库 Fixture 实现方案。
- [x] 提供独立测试数据库创建与清理方案。
- [x] 提供数据库表结构检查测试方案。
- [x] 验证 SQL Server 连接字符串（2026-12-29：集成测试连接成功）。
- [x] 验证测试账号数据库创建和删除权限（2026-12-29：独立测试库创建并自动清理成功）。
- [x] 确认测试数据库创建成功。
- [x] 确认测试结束后数据库正确清理。
- [x] 执行全部 SQL Server 集成测试（2026-12-29：3 通过 / 0 失败）。
- [ ] 验证 Visual Studio 正确加载 .runsettings。
- [ ] 解决 ClassInitialize 初始化问题。

## 阶段四：DB05 实体和配置复核

> 2026-12-30：实体与 Fluent API 已按 R3.1 基线重写，自动化比对列级差异归零；剩余全模型差异（外键命名 20 处、EF 自动索引 24 处）不涉及 DB05 表结构本体。

- [x] 复核 Vehicle 实体（VehicleStatus byte + 枚举、VehicleLength/LoadWeight、审核字段对齐基线）。
- [x] 复核 VehicleCertificate 实体（CertificateNo/CertificateNumberCiphertext+Hash/IssueDate/ExpiryDate/FileId/CertificateStatus/Audit 字段对齐基线）。
- [x] 复核 DriverVehicle 实体（移除 EF 侧多余列，对齐基线）。
- [x] 确认车辆注销状态字段及车牌过滤唯一索引（基线 `VehicleStatus = 3` 与 `[VehicleStatus] <> 3` 过滤索引，CON-001 已解决）。
- [ ] 确认当前车辆证件必须审核通过（证件状态流转已有枚举与字段，强制校验规则待审核服务实现后验证）。
- [ ] 确认 VehicleAuditRecord 引用的证件属于同一车辆（需随审核服务实现一并验证）。
- [x] 确认授权状态字段及 CHECK 约束（基线命名 `CK_DriverVehicles_Type/Status/Range/Revoked`）。
- [x] 确认撤销字段与授权状态一致（重复定义的 `CK_DriverVehicles_RevocationFields` 已消除，保留基线 `CK_DriverVehicles_Revoked`）。
- [x] 确认所有外键使用 NO ACTION（DriverVehicles 4 个外键全部 NoAction）。
- [ ] 对照 DB05 R3.1 基线完成复核（DB05 列级差异已归零；全量差异归零前保持未勾）。

## 阶段五：授权业务服务

- [x] 确认 DriverVehicleAuthorizationStatus 枚举。
- [x] 建立 IDriverVehicleAuthorizationService。
- [x] 实现授权创建。
- [x] 实现授权撤销。
- [x] 实现司机资格检查。
- [x] 实现车辆资格检查。
- [x] 实现车主授权权限检查。
- [x] 实现授权时间区间冲突检查。
- [x] 确保 UTC 时间处理一致。
- [ ] 确保主表与历史记录同事务（R3.1 基线无授权历史表，需确认是否补充）。
- [x] 修正 EF 模型与 R3.1 基线差异（2026-12-30：`AuthorizedAt`/`RevocationReason`/`UpdatedAt`/`RowVersion` 已按基线移除，CON-002 解决）。

## 阶段六：SQL Server 并发控制

- [x] 实现 SQL Server 事务（`Serializable` 隔离级别）。
- [x] 实现 sp_getapplock 排他锁。
- [x] 确定稳定的锁资源命名规则（`DriverVehicle:{driverId}:{vehicleId}`）。
- [x] 确定统一锁定顺序（先取应用锁再校验业务条件）。
- [x] 实现锁获取失败处理（`THROW 51000`）。
- [x] 实现事务回滚。
- [ ] 验证并发请求不会产生重叠授权。
- [ ] 验证首尾相接的授权可以成功创建。

## 阶段七：MSTest 验证

- [x] 单元测试全部通过（2026-12-29：11 通过 / 0 失败）。
- [ ] 授权创建成功测试。
- [ ] 无权限创建授权测试。
- [ ] 车辆资格不符合测试。
- [ ] 司机资格不符合测试。
- [ ] 授权时间冲突测试。
- [ ] 授权撤销测试。
- [ ] 并发授权冲突测试。
- [x] 数据库约束测试（2026-12-29：3 个 SQL Server 结构断言通过）。
- [ ] 异常回滚测试。

## 阶段八：阶段验收

- [x] 所有代码通过编译（2026-12-29：0 警告 0 错误）。
- [x] 所有 UnitTests 通过（2026-12-29：11/11）。
- [x] 所有 IntegrationTests 通过（2026-12-29：4/4，含认证链路）。
- [x] 确认无 xUnit 依赖。
- [x] 确认无企业组织相关功能。
- [x] 确认未引入运输履约功能。
- [ ] 确认 EF Core 模型与 R3.1 基线一致（2026-12-30 复测：262 → 44 处，列级与 CHECK 差异归零，剩外键命名 20 处 + EF 自动索引 24 处；差异归零前保持未勾）。
- [x] 更新最终 OpenSpec 状态（2026-12-29：`r3-1-initial-implementation` 任务清单已按真实代码与测试证据全面刷新）。

## 2026-12-29 核验补充（部分已被 12-30 更新取代）

- R3.1 建库脚本已在 SQL Server 2025 隔离库 `CityRelay_R31_Verify` 执行成功，结构核验全部通过；脚本缺少 `SET QUOTED_IDENTIFIER ON` 的缺陷已修复。
- `openspec validate --all --strict` 10/10 通过；基线 spec 已规范为 `## Purpose` + `## Requirements` + `### Requirement:` + `#### Scenario:` 结构。
- ~~当前授权服务依赖仅存在于 EF 侧的 `Vehicles.IsCancelled`、`DriverVehicles.AuthorizedAt/RevocationReason/UpdatedAt/RowVersion`~~（2026-12-30：CON-001/002 已在代码侧解决，授权服务已适配 `VehicleStatus`；基线库可运行性待 Migration 验证后最终确认）。

# 变更提案：审计操作人类型措辞对齐（平台后台管理员）

## 1. 变更背景

2026-12-31 项目负责人裁定：报价与成交模块的 `OperatorType` 统一按代码定义执行，即 **1 司机、2 货主、3 系统、4 平台后台管理员**。

按裁定结论，已同步完成以下两类位置：

1. 基线表设计文档与代码注释（`DB07/20_QuotationRecords.md`、`DB08/22_FreightDealRecords.md`、`DB04/10_DriverAuditRecords.md`、`DB05/14_VehicleAuditRecords.md`、`DB06/18_FreightAuditRecords.md`、`DB13/25_AuditLogs.md`，以及 4 处实体/DTO 注释与 3 份变更设计文档）。
2. 审核记录表保持**独立枚举** `AuditOperatorType`（1 普通用户、2 平台后台管理员、3 系统），仅对齐措辞。

但基线 spec `docs/openspec/specs/file-config-audit/spec.md` 的 **REQ-INFRA-010 操作类型** 仍保留 3 处旧简称「后台管理员」（第 147、158、160 行），与 `AuditOperatorType.PlatformAdmin` 的全称「平台后台管理员」不一致，同一枚举在同仓库内出现两种写法。

按项目纪律，基线 spec 不直接改写，需通过 change 的 spec delta 收敛，故立本次变更。

## 2. 变更目标

将 REQ-INFRA-010 中 3 处「后台管理员」改为「平台后台管理员」，使其与 `AuditOperatorType` 枚举定义及已同步的文档、注释一致。

## 3. 范围

### 3.1 包含

- `docs/openspec/changes/archive/2026-12-31-audit-actor-type-wording/specs/file-config-audit/spec.md`：以 `## MODIFIED Requirements` 形式给出 REQ-INFRA-010 对齐后的完整需求文本（含 2 个 Scenario）。
- 归档时由 `openspec archive` 将该 delta 应用到基线 spec，替换原 3 处简称。

### 3.2 不包含

- **不合并枚举**：审核记录表与审计日志继续使用 `AuditOperatorType`（值域 1—3，CHECK `IN (1,2,3)`），**不**改为报价/成交使用的 `OperatorType`（值域 1—4）。两者值域与语义均不同，合并会造成值域冲突与操作人主体错位。
- 不修改任何代码、实体、DTO、枚举定义。
- 不修改数据库结构、CHECK 约束、EF 模型快照或 Migration。
- 不修改 `DB13` 以外的表设计文档，不改动 `FileRecords.FileCategory` 6—9 等仍待确认的语义项。

## 4. 兼容性要求

- 数据库结构零变化，无需 Migration，无需重跑基线结构比对。
- 代码零变化，构建产物与测试结果不变。
- 仅影响 REQ-INFRA-010 的文字表述，其行为约束（三类操作类型、系统操作允许 `ActorUserId` 为空、`ActorType` 必须明确标识）**不变**。

## 5. 口径说明

| 枚举 | 使用位置 | 取值 | CHECK 约束 |
| --- | --- | --- | --- |
| `AuditOperatorType` | 三份审核记录表 `OperatorType`、`AuditLogs.ActorType` | 1 普通用户、2 平台后台管理员、3 系统 | `IN (1,2,3)` |
| `OperatorType` | `QuotationRecords.OperatorType`、`FreightDealRecords.OperatorType` | 1 司机、2 货主、3 系统、4 平台后台管理员 | `IN (1,2,3,4)` |

本次只对齐 `AuditOperatorType` 的**称法**，不改变其取值或语义。

## 6. 验证方式

- `openspec validate --all --strict` 通过（change 的 delta 结构合法、REQ-INFRA-010 与基线需求可匹配）。
- 全文检索确认基线 spec 与 change 内不再出现「后台管理员」简称（`平台后台管理员` 除外）。
- 代码与数据库零改动，故不重跑集成测试与基线比对。

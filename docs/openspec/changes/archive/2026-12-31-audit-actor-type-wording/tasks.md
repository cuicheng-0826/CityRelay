# 审计操作人类型措辞对齐 任务清单

> 勾选状态必须与真实执行结果一致。未实际运行并检查结果，不得勾选。

## 1. 核对

- [x] 1.1 确认基线 spec `docs/openspec/specs/file-config-audit/spec.md` REQ-INFRA-010 存在 3 处「后台管理员」简称（第 147、158、160 行）。
- [x] 1.2 确认三份审核记录表 `OperatorType` 与 `AuditLogs.ActorType` 在代码中绑定 `AuditOperatorType`（1 普通用户、2 平台后台管理员、3 系统），与报价/成交 `OperatorType`（1 司机、2 货主、3 系统、4 平台后台管理员）非同一枚举。
- [x] 1.3 确认三份表设计文档、`25_AuditLogs.md`、4 处代码注释与 3 份变更设计文档均已使用「平台后台管理员」全称（2026-12-31 完成）。

## 2. 规格产物

- [x] 2.1 新建 `proposal.md`：背景、目标、范围、兼容性、两个枚举的口径对照、验证方式。
- [x] 2.2 新建 `design.md`：只改称法不改枚举的理由、MODIFIED delta 形式的选择、逐行改动表、风险应对。
- [x] 2.3 新建 `specs/file-config-audit/spec.md`：以 `## MODIFIED Requirements` 给出 REQ-INFRA-010 对齐后的完整需求文本（含 2 个 Scenario）。
- [x] 2.4 基线 spec 未直接改写，改动由 delta 承载。

## 3. 验证

- [x] 3.1 `openspec validate --all --strict` 通过（15 项全部通过，含本次 change）。
- [x] 3.2 全仓库扫描确认：除基线 spec 待归档替换的 3 处与本次变更文档内对旧措辞的引用外，代码、接口注释、表设计文档、设计文档均无「后台管理员」简称残留（实测 0 处）。
- [x] 3.3 归档：已执行 `openspec archive audit-actor-type-wording`，delta 应用到基线 spec（3 行替换，见 `git diff`），change 移入 `changes/archive/2026-12-31-audit-actor-type-wording/`。

## 4. 不涉及

- 代码、枚举定义、实体/DTO：零改动。
- 数据库结构、CHECK 约束、EF 模型快照、Migration：零改动，无需重跑基线结构比对与集成测试。

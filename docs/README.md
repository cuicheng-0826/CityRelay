# 城际物流平台 V1.0 — OpenSpec 文档包

本仓库文档以 OpenSpec 的项目配置、能力规格（specs）和变更提案（changes）组织。

## 目录约定

```text
.
├── AGENTS.md
└── openspec/
    ├── config.yaml
    ├── specs/
    └── changes/
```

- `AGENTS.md`：项目级 AI 编程代理指令，使用中文编写；它不是 OpenSpec 核心工件。
- `openspec/config.yaml`：OpenSpec 项目配置。
- `openspec/specs/`：当前已确认的系统能力基线。
- `openspec/changes/`：待评审、实施或归档的变更提案；能力变化通过变更目录下 `specs/<capability>/spec.md` 描述 delta。

## 数据库设计变更状态

`openspec/changes/database-schema-finalization/` 当前记录 DB01–DB13 的逻辑设计定稿工作，包含：

- `database-review.md`：全库一致性审查报告，列出 P0 必须修正、P1 建议优化和 P2 暂不纳入事项。
- `design.md`：统一后的 54 张逻辑表清单、关键关系、约束、事务、安全和待确认事项。
- `tasks.md`：逻辑审查、约束定稿、SQL Server/EF Core 实施、集成测试和 OpenSpec 验证任务。
- `specs/`：本次数据库约束对相关能力规格的增量要求。

当前状态为逻辑设计审查与文档更新阶段；尚未生成 SQL Server DDL、EF Core 迁移，也未运行 OpenSpec CLI 或数据库集成测试。

## 使用原则

1. 先阅读根目录 `AGENTS.md` 和 `openspec/config.yaml`。
2. 再阅读与任务相关的 `openspec/specs/<capability>/spec.md`。
3. 新增或修改需求时，先在 `openspec/changes/<change-id>/` 建立变更工件。
4. 按项目实际采用的 OpenSpec CLI 版本执行校验；不要仅凭目录存在就宣称验证通过。
5. 变更实施并验收后，按团队使用的 OpenSpec 工作流归档变更，并同步更新能力规格。

> 本包提供项目文档基线。由于未在用户本地仓库运行 OpenSpec CLI，不能声称已通过 CLI 校验。


## 数据库设计推进状态

DB01–DB13 全库审查已形成审查报告；字段字典工作稿位于 `openspec/changes/database-schema-finalization/database-field-dictionary.md`。该工作稿用于逐列核对，不代表 SQL Server DDL 已定稿。


## DB09–DB13 推进结果

DB09–DB13 的 26 张表已补充字段级逻辑工作稿，并更新设计说明、审查报告、任务清单及相关 OpenSpec delta。DB01–DB13 合计 54 张表的逻辑设计材料已汇总到 `database-field-dictionary.md`。

**重要状态说明：** 这是字段级逻辑工作稿，不是最终 SQL Server DDL；DB01–DB08 仍需逐字段复核，DB09–DB13 也需在实际建库前完成枚举、外键删除行为、过滤索引和容量验证。本次未执行 SQL Server、EF Core 迁移、集成测试或 OpenSpec CLI validate，因此不得宣称这些验证通过。


## 全库字段审查第一轮

已新增 `openspec/changes/database-schema-finalization/field-audit-round1.md`，记录 DB09–DB13 文档级逐字段审查意见及 DB01–DB08 字段资料缺口。当前不满足正式 SQL Server DDL 生成门槛；不得将 54 张表目录覆盖误读为 54 张表完整字段已定稿。


## 全库字段审查第二轮

已新增 `openspec/changes/database-schema-finalization/field-audit-round2.md`，完成 DB01–DB13 当前 54 张表文档基线的第二轮跨模块一致性复核，并同步更新字段字典、数据库审查报告和任务清单。

第二轮发现近期对话中 DB13 九表方案与现有 OpenSpec DB13 十表/全库 54 表基线不一致。为避免未经批准改变数据库范围，当前继续保留 54 表文档基线；`FileReferences` 及 `OperationLogs`/`AuditLogs`/`Dictionaries` 命名方案作为待统一差异，不视为已批准的表增删/重命名。

本轮复核不等于完整逐字段定稿：DB01–DB03 缺完整原始字段表，DB04–DB08 字段资料不完整，DB09–DB13 尚有字段类型、唯一键、状态和租约细节待落实。正式 SQL Server DDL 门槛仍不通过。本轮未运行 OpenSpec CLI、SQL Server、EF Core 迁移或数据库集成测试。


## V1.0 当前范围（第三轮更新）

V1.0 当前按个人用户模式推进，企业组织、企业成员及企业级角色授权暂缓。原 DB01–DB13 的 54 张逻辑表基线保留，其中 DB02 的 Organizations、OrganizationMembers 两张表暂缓实施；当前实施范围为 52 张逻辑表。DB03 仅保留平台级 RBAC，DB05 车辆仅采用个人所有者，DB06 指定货源目标仅支持司机，DB13 系统配置仅保留全局和用户作用域。

第三轮范围复核记录见 `openspec/changes/database-schema-finalization/field-audit-round3.md`。字段字典仍有证据缺口，未生成 SQL Server DDL/EF Core Migration，未执行数据库集成测试或 OpenSpec CLI validate。


## 第一阶段业务定位：信息撮合平台

城际物流平台 V1.0 第一阶段定位为个人货主与司机之间的城际货运信息撮合平台。核心包括个人用户、司机资格、车辆基础资料、货源发布审核与检索、报价/议价/接单、货主确认成交及订单信息记录。

成交后的关键运输节点、签收和异常保留为轻量级信息记录与双方协同，不代表建设完整物流运营系统。平台不承运、不代收/托管运费、不负责司机结算，不提供拼货拆单、车队调度、运力排班、完整 TMS、复杂财务理赔或强制持续 GPS 追踪。

范围复核详见 `openspec/changes/database-schema-finalization/matching-platform-scope-review.md`。后续数据库字段复核必须先按该边界判断字段是否属于 V1.0，不得仅凭既有表名推定所有高级物流能力都要实施。


## 最新数据库复核

信息撮合平台 DB01–DB13 第一轮逐表范围复核见 `openspec/changes/database-schema-finalization/matching-platform-audit-round1.md`。该复核已分类 54 张历史逻辑表，并明确 DB02 暂缓、GPS 可选，以及 DB09–DB11 轻量化边界；不代表字段字典和 DDL 已定稿。


## 本阶段数据库字段复核成果

- `openspec/changes/database-schema-finalization/db01-db08-field-recovery-register.md`：DB01–DB08 字段恢复与证据登记。
- `openspec/changes/database-schema-finalization/db09-db13-field-audit.md`：DB09–DB13 字段级审查和阻断差异。
- `openspec/changes/database-schema-finalization/database-field-dictionary.md`：撮合平台 V1.0 统一字段字典工作稿。
- 当前字段字典不是最终 DDL；DB01–DB08 缺完整原稿，DB09–DB13 仍有 P0 差异。

- `openspec/changes/database-schema-finalization/db09-db13-detailed-field-dictionary-baseline.md`：保留 DB09–DB13 原详细字段底稿用于差异追踪，非权威定义。

- `openspec/changes/database-schema-finalization/db01-db08-source-recovery-round1.md`：DB01–DB08 历史资料追溯与证据分级记录；明确原稿缺失及不可推断项。

## 最近阶段更新

- DB01–DB08 历史资料追溯：`openspec/changes/database-schema-finalization/db01-db08-source-recovery-round1.md`
- DB09–DB13 P0 决策收敛：`openspec/changes/database-schema-finalization/db09-db13-p0-design-decisions.md`
- 第二阶段交付索引：`openspec/changes/database-schema-finalization/stage-2-p0-delivery-index.md`

注意：P0 设计收敛不等于 SQL Server DDL 已验证，当前仍未达到正式建库门槛。

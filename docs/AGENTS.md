# AI Agent Instructions

## 项目上下文
- 项目正式名称：城际物流平台 V1.0。
- 开始提出方案或修改代码前，先阅读 `project.md` 和相关 `specs/` 能力规范。
- 当前文档定义的是 V1.0 已确认范围及候选设计；未明确事项必须标记，不得自行补造业务规则。

## OpenSpec 工作流
- 行为或架构变更使用 OpenSpec change workflow。
- 每个变更位于 `changes/<change-name>/`。
- 变更至少包含 `proposal.md`、相关 `specs/` delta、`tasks.md`；涉及技术决策时增加 `design.md`。
- Delta 规范使用 `## ADDED Requirements`、`## MODIFIED Requirements`、`## REMOVED Requirements` 等标准标题。
- 不得把尚未实现的提案直接合并到基线 `specs/`；通过 OpenSpec archive 流程归档。
- Requirement 应可验证、聚焦行为；实现细节放在 `design.md` 或 `tasks.md`。

## 项目约束
- 后端：C# / .NET 10 / ASP.NET Core Web API。
- 前端：Vue 3 / TypeScript / Element Plus / Pinia / Vue Router。
- 数据库：SQL Server + EF Core。
- 架构：前后端分离、模块化单体；未经批准不得拆分微服务。
- V1.0 仅支持个人货主与个人司机之间的货运信息撮合。
- 不得将运输履约、GPS 跟踪、签收、异常处理、消息中心、即时聊天、平台承运、收款结算、理赔、调度、TMS、拼货、订单拆分、复杂竞价或平台抽佣纳入 V1.0。
- 货主/司机是业务身份，不是后台 RBAC 角色；同一个人账户可以同时拥有货主和司机业务能力。
- 成交记录只证明撮合达成，不代表平台负责运输履约。

## 实施纪律
- 修改代码前检查真实仓库，不得假设文档中的文件或功能已经存在。
- 只实施当前批准变更中的任务。
- 修改行为时增加或更新自动化测试。
- 未实际运行并检查结果，不得声称构建、测试、迁移或 OpenSpec 校验成功。

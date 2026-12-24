# OpenSpec 基线

本目录包含项目上下文与 V1.0 能力基线。

## 目录
- `project.md`：项目定位、范围、技术栈和通用约定。
- `AGENTS.md`：AI Agent 执行规则。
- `specs/`：按能力划分的行为规范。

## 后续变更
新增或修改行为时，在 `changes/<change-name>/` 创建 OpenSpec change，至少包含：
- `proposal.md`
- `tasks.md`
- 相关 `specs/<capability>/spec.md` delta
- 需要技术决策时增加 `design.md`

不要直接把尚未实施的变更写入基线规范。完成实现和验证后，再按 OpenSpec archive 流程归档。

## 文档状态
本包是基于当前已确认 V1.0 讨论形成的文档基线，不代表代码已经实现，也不代表 OpenSpec CLI 校验已执行。

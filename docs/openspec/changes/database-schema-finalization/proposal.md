# 数据库结构定稿与全库一致性审查

## Why

项目已形成 DB01–DB13 的逻辑数据库设计初稿。原有数据库说明仍保留早期概括表名，且字段字典、关系约束、过滤唯一索引、并发策略和基础设施表尚未在同一基线中统一。若直接生成 DDL，可能造成签收重提、取消并发、运输当前承运关系、通知重复和 Outbox Worker 崩溃恢复等问题。

## What Changes

- 统一 DB01–DB13 的表名、表分组、公共数据类型和关系命名。
- 补充 DB13 系统配置、文件元数据、操作审计、登录审计、字典、行政区划、后台任务和 Outbox 设计。
- 明确签收历史版本、取消活动申请、运输当前司机/车辆、文件生命周期和 Outbox 租约/幂等约束。
- 形成全库审查报告，区分必须修正、建议优化和 V1.0 暂不纳入事项。
- 更新相关能力规格和数据库实施任务。

## Capabilities

- Affected specs: `technical-baseline`、`authorization-audit`、`notification-file`、`transport-receipt-exception`、`quotation-order`、`driver-vehicle`。
- 本变更主要固化数据库完整性、安全和基础设施要求，不扩大 V1.0 业务范围。

## Non-goals

- 不生成或执行最终 SQL Server DDL。
- 不创建 EF Core 实体、迁移或业务代码。
- 不引入微服务、独立消息代理、独立 GPS 时序数据库或通用工作流平台。
- 不把 API 高频运行日志强制存入核心业务数据库。

## Impact

- Affected areas: SQL Server schema, EF Core entity mappings, migrations, repository/query implementation, background workers, file access, audit and integration tests.
- 数据库定稿仍需在完整字段字典逐列核验后进行；本变更中的审查报告明确记录尚未执行的验证。


## 本轮补充范围（DB09–DB13）

- 完成运输主表、司机/车辆当前关系历史、运输节点、节点附件和 GPS 定位的字段级工作稿。
- 完成签收当前版本、签收附件、运输异常、异常处理历史和异常附件的字段级工作稿。
- 完成通知主表、用户收件关联、模板、投递重试和用户通知偏好的字段级工作稿。
- 完成系统配置、文件元数据、操作/登录审计、字典、行政区划、后台任务及 Outbox 的字段级工作稿。
- 全部内容仍为逻辑设计工作稿；不生成 DDL、不创建 EF Core 迁移、不声称数据库测试已通过。


## 第二轮全库复核补充范围

- 对 DB01–DB13 当前 54 张表文档基线开展跨模块一致性复核。
- 记录 DB13 十表文档基线与近期九表对话方案之间的表增删/命名差异，未获明确批准前保持 54 表基线。
- 统一配置作用域哨兵、文件存储定位唯一范围、文件状态/哈希语义、通知投递任务粒度、Outbox 租约 fencing 等待定规则。
- 明确 DB01–DB08 原始字段证据不足，第二轮不能替代逐字段恢复；DDL 生成门槛继续不通过。
- 本补充仍不生成 DDL、不创建 EF Core 迁移、不声称执行验证通过。


## 第三轮范围决策补充

本变更按个人用户模式收敛 V1.0 范围。DB02 Organizations、OrganizationMembers 暂缓实施；保留 54 张逻辑表历史基线，当前实施范围 52 张。DB03 仅保留平台级角色授权；DB05 不包含企业车辆所有者；DB06 不包含企业指定目标；DB13 系统配置不包含企业作用域。详见 `field-audit-round3.md`。

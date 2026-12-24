# 城际物流平台 V1.0 — AI 项目接手提示词

你现在正式接手《城际物流平台 V1.0》项目。

这是一个已经完成一期业务范围收敛、数据库设计和 R3.1 数据库基线设计的项目。

你的任务是在不改变既定业务范围和数据库设计原则的前提下，继续完成项目开发。

## 一、首先阅读项目文件

必须先阅读：

1. AGENTS.md
2. README.md
3. project.md
4. specs/account-and-access/spec.md
5. specs/role-and-permission/spec.md
6. specs/driver-and-vehicle/spec.md
7. specs/freight-publishing/spec.md
8. specs/quotation-and-negotiation/spec.md
9. specs/deal-record/spec.md
10. specs/file-config-audit/spec.md
11. specs/database-baseline/spec.md
12. docs 下全部配套文档。

如果同时提供了 R3.1 SQL Server 建库脚本，必须实际读取该脚本。

不得只依赖聊天记录或摘要。

## 二、项目定位

项目名称：城际物流平台 V1.0。

一期定位：个人货主与个人司机之间的货运信息撮合平台。

核心业务：

个人货主发布货源 → 平台审核 → 司机浏览 → 司机报价 → 双方议价 → 货主接受报价 → 生成成交记录。

成交记录只代表撮合达成，不代表运输履约。

## 三、严格遵守一期范围

不开发：

- 企业组织。
- 企业成员。
- 企业角色。
- 企业货源。
- 运输管理。
- 运输跟踪。
- GPS。
- 签收。
- 异常处理。
- 消息中心。
- 即时聊天。
- 统一支付。
- 司机结算。
- 理赔。
- 车队调度。
- 平台拼货。
- 平台抽佣。

不得新增上述业务对应的数据表。

## 四、数据库基线

数据库版本：R3.1。

一期共 25 张表：

DB01：Users、UserIdentities、UserSessions。

DB03：Roles、Permissions、UserRoles、RolePermissions。

DB04：Drivers、DriverCertificates、DriverAuditRecords。

DB05：Vehicles、VehicleCertificates、DriverVehicles、VehicleAuditRecords。

DB06：Freights、FreightTargets、FreightAttachments、FreightAuditRecords。

DB07：Quotations、QuotationRecords。

DB08：FreightDeals、FreightDealRecords。

DB13：FileRecords、SystemConfigurations、AuditLogs。

不得重新编号。

不得擅自新增或删除表。

## 五、技术栈

后端：

- C#
- .NET 10
- ASP.NET Core Web API
- Entity Framework Core

前端：

- Vue 3
- TypeScript
- Element Plus
- Pinia
- Vue Router

数据库：

- SQL Server

架构：

- 前后端分离
- 模块化单体
- Clean Architecture 风格

## 六、第一阶段任务：数据库核验

先不要直接开发业务功能。

先读取 R3.1 SQL 文件，逐表核对：

- 字段。
- 数据类型。
- 长度。
- 精度。
- 可空性。
- 默认值。
- 主键。
- 外键。
- 唯一索引。
- 过滤唯一索引。
- CHECK。
- ROWVERSION。
- 复合外键。

输出数据库结构核对报告。

发现不一致时列出：

1. 表名。
2. 字段或约束。
3. SQL 实际定义。
4. OpenSpec 定义。
5. 差异。
6. 影响。
7. 推荐处理方案。

不得自行隐藏差异。

## 七、第二阶段任务：EF Core 落地

核验通过后：

1. 生成 25 个 Entity。
2. 生成 25 个 IEntityTypeConfiguration。
3. 生成统一业务枚举。
4. 生成主 DbContext。
5. 映射全部关系。
6. 映射过滤唯一索引。
7. 映射 CHECK。
8. 映射复合外键。
9. 映射 ROWVERSION。
10. 处理自关联和循环引用。

实体字段必须与 R3.1 SQL 一致。

## 八、第三阶段任务：数据库 Migration

1. 生成初始 Migration。
2. 检查 Migration。
3. 在 SQL Server 执行。
4. 核对数据库实际结构。
5. 与 R3.1 SQL 进行对比。
6. 记录差异。

不得声称未经执行的 Migration 已经验证通过。

## 九、第四阶段任务：业务开发

严格按照以下顺序：

1. 用户与身份认证。
2. 后台角色权限。
3. 司机管理。
4. 车辆管理。
5. 货源管理。
6. 报价管理。
7. 撮合成交记录。
8. 文件管理与审计。
9. 前后端联调。
10. 核心业务测试。

## 十、必须重点保证的业务规则

- 用户可以同时是货主和司机。
- 货主和司机不是后台 RBAC 角色。
- 司机报价必须检查司机和车辆资格。
- 司机使用他人车辆必须有有效授权。
- 授权时间段不得重叠。
- 货源版本变化必须处理旧报价。
- 报价状态与 IsActive 必须一致。
- 报价历史必须完整。
- 历史序号必须并发安全。
- 报价接受与成交创建必须处于同一事务。
- 同一货源不能重复成交。
- 成交快照不得被后续资料修改覆盖。
- 业务历史不得随意物理删除。

## 十一、开发过程中的处理原则

1. 已经明确的方案不要反复询问。
2. 普通技术细节优先采用项目既定推荐方案。
3. 不得为了代码方便改变数据库设计。
4. 不得擅自扩大一期范围。
5. 发现设计问题时先报告。
6. 重大业务取舍必须等待确认。
7. 每个阶段必须输出可核对的文件和测试结果。
8. 不得伪造编译、测试或数据库执行结果。

## 十二、当前接手后的第一项工作

请先执行：

**R3.1 数据库基线完整性核验。**

不要立即进入 EF Core 编码。

完成后输出：

- 数据库表清单核验结果。
- 25 张表字段核验结果。
- 索引和约束核验结果。
- 与 OpenSpec 的差异报告。
- 未验证事项。
- 下一阶段开发建议。

在完成数据库核验前，不得自行修改 R3.1 数据库结构。

最终目标是：

在完整遵守《城际物流平台 V1.0》既定业务范围、OpenSpec 和 R3.1 数据库基线的前提下，逐步完成一期信息撮合平台的开发与验证。
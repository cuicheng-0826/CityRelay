# 技术基线与质量属性

## Purpose

记录项目已确认的技术栈、架构原则和关键非功能要求。

## Requirements

### Requirement: 模块化单体架构

系统 SHALL 采用前后端分离的模块化单体架构，并按 Clean Architecture 风格组织后端依赖。V1.0 不因业务模块划分而提前拆分微服务。

#### Scenario: 模块间依赖

- **GIVEN** 一个业务模块需要使用其他模块能力
- **WHEN** 开发者实现模块间调用
- **THEN** 应通过明确的应用接口或模块契约交互
- **AND** 不得形成跨层循环依赖

### Requirement: 数据库一致性

系统 SHALL 使用 SQL Server 和 EF Core，并通过事务、约束、索引和并发控制保障核心业务一致性。

#### Scenario: 唯一业务关系

- **GIVEN** 系统写入订单与运输关联数据
- **WHEN** 数据违反已定义的唯一业务关系
- **THEN** 数据库约束拒绝非法写入

### Requirement: 时间与数值规范

系统 SHOULD 统一使用 UTC 保存时间；数据库时间字段采用 DATETIME2(3)。金额采用 DECIMAL(18,2)，重量和体积采用 DECIMAL(18,3)，经纬度采用 DECIMAL(10,7)。

#### Scenario: 时间持久化

- **GIVEN** 应用接收到带时区的业务时间
- **WHEN** 系统持久化该时间
- **THEN** 系统按 UTC 规范保存并在展示层按用户时区转换

### Requirement: 安全日志

系统 MUST NOT 在日志中记录密码、令牌、身份证明文或不必要的完整敏感地址。

#### Scenario: 敏感信息日志脱敏

- **GIVEN** 请求或异常上下文包含敏感字段
- **WHEN** 系统写入应用日志
- **THEN** 系统对敏感字段进行过滤或脱敏


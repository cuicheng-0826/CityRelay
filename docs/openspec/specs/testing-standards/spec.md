# testing-standards Specification

## Purpose

自动化测试框架与测试环境规范：统一使用 MSTest，并以真实 SQL Server 验证 SQL Server 专有行为。

## Requirements

### Requirement: REQ-TEST-001 CityRelay 测试框架统一

CityRelay 的单元测试和集成测试 MUST 使用 MSTest。

测试项目 MUST NOT 引入 xUnit 作为测试框架。

#### Scenario: 执行单元测试

- GIVEN CityRelay.UnitTests 使用 MSTest
- WHEN 执行 dotnet test
- THEN MSTest MUST 能够发现并执行测试方法

#### Scenario: 执行集成测试

- GIVEN CityRelay.IntegrationTests 使用 MSTest
- AND 已配置有效的 SQL Server 测试环境
- WHEN 执行集成测试
- THEN MSTest MUST 能够完成测试类初始化并执行测试

### Requirement: REQ-TEST-002 SQL Server 特性使用真实数据库验证

涉及 SQL Server 专有行为的集成测试 MUST 使用真实 SQL Server。

不得使用 EF Core InMemory 替代 SQL Server 验证以下能力：

- CHECK 约束
- 过滤唯一索引
- 复合外键
- ROWVERSION
- SQL Server 事务隔离
- sp_getapplock

#### Scenario: 未配置 SQL Server

- GIVEN 未配置 SQL Server 测试连接
- WHEN 执行需要 SQL Server 的集成测试
- THEN 测试 MUST 明确报告环境未配置
- AND MUST NOT 将未执行的测试报告为通过

#### Scenario: 创建独立测试数据库

- GIVEN 已明确允许创建测试数据库
- AND 测试连接指向专用测试实例
- WHEN 执行集成测试
- THEN 系统 MUST 创建独立测试数据库
- AND 测试结束后 MUST 清理该测试数据库

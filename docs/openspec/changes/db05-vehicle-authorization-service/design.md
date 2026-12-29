
# DB05 司机车辆授权服务设计

## 1. 技术约束

- C#
- .NET 10
- EF Core 10
- SQL Server
- MSTest
- CityRelay 命名空间
- UTC 时间
- 所有数据库时间使用 UTC
- 外键默认 NO ACTION

## 2. 时间区间规则

授权时间区间统一采用半开区间：

`[StartAt, EndAt)`

其中：

- StartAt 必须存在。
- EndAt 可以为空。
- EndAt 为空表示没有预设结束时间。
- EndAt 必须大于 StartAt。
- 两个区间首尾相接时不构成重叠。

重叠判断：

```csharp
(!secondEndAt.HasValue ||
    firstStartAt < secondEndAt.Value)
&&
(!firstEndAt.HasValue ||
    secondStartAt < firstEndAt.Value)
```

纯时间规则放在 Domain 层，不依赖数据库。

## 3. 授权业务服务

建议接口：

`IDriverVehicleAuthorizationService`

职责：

- 创建车辆授权。
- 撤销车辆授权。
- 检查司机资格。
- 检查车辆资格。
- 检查车主授权权限。
- 检查授权时间区间冲突。

Application 层定义业务接口和用例。

Infrastructure 层实现 EF Core 持久化及 SQL Server 并发控制。

Domain 层负责纯业务规则和领域约束。

## 4. 授权资格校验

创建授权前必须验证：

1. 司机存在且状态正常。
2. 司机审核状态符合业务要求。
3. 车辆存在且状态正常。
4. 车辆审核状态符合业务要求。
5. 相关车辆证件满足当前有效资格要求。
6. 操作人具备授权权限。
7. 授权时间区间合法。
8. 不存在冲突的有效授权。

本人车辆使用必须验证：

`Driver.UserId == Vehicle.OwnerUserId`

车主授权使用必须验证：

`OperatorUserId == Vehicle.OwnerUserId`

具体状态编码必须引用已确认的领域枚举，不得在服务中散落硬编码。

## 5. 并发控制

授权时间冲突检查与授权记录插入必须处于同一数据库事务。

使用 SQL Server `sp_getapplock` 对授权资源加排他锁。

锁资源必须根据稳定的业务维度生成，确保对同一司机和车辆的竞争请求使用相同锁资源。

推荐锁定顺序：

1. 开启事务。
2. 获取业务资源锁。
3. 重新读取司机、车辆和授权记录。
4. 执行资格检查。
5. 执行时间区间重叠检查。
6. 插入授权记录。
7. 提交事务。

任何校验失败均回滚事务。

需要验证锁超时、事务取消、异常回滚及并发请求行为。

## 6. 撤销授权

撤销操作必须：

- 验证授权记录存在。
- 验证操作人有权撤销。
- 更新授权状态。
- 记录撤销操作人。
- 记录撤销时间。
- 记录撤销原因。
- 与授权历史记录在同一事务内完成。

不得物理删除授权历史记录。

## 7. 测试架构

### UnitTests

使用 MSTest。

不依赖 SQL Server。

验证：

- 时间区间重叠。
- 时间区间边界。
- 无结束时间。
- 非法时间范围。
- 纯业务状态规则。

### IntegrationTests

使用 MSTest 和真实 SQL Server。

验证：

- EF Core 实体映射。
- CHECK 约束。
- 唯一索引。
- 复合外键。
- 事务。
- ROWVERSION。
- sp_getapplock。
- 并发授权冲突。

不得使用 EF Core InMemory 替代 SQL Server 特性测试。

## 8. SQL Server 测试环境

集成测试使用独立测试数据库。

数据库名称由程序生成唯一标识。

测试数据库不得指向生产数据库或开发数据库。

测试数据库创建必须显式授权。

测试结束后清理测试数据库。

正式执行前必须验证测试连接字符串和数据库权限。

## 9. ClassInitialize 生命周期

MSTest 集成测试初始化必须使用 MSTest 支持的生命周期方法签名。

当前测试环境曾出现 ClassInitialize 初始化问题，尚未完成根因确认。

后续必须检查：

- MSTest.TestAdapter 与 MSTest.TestFramework 版本一致性。
- ClassInitialize 方法签名。
- 测试类是否为 public。
- 初始化方法是否为 public static。
- 异步初始化是否返回 Task。
- TestContext 参数是否符合当前 MSTest 版本要求。
- .runsettings 是否被 Visual Studio 测试资源管理器加载。
- 初始化异常是否被测试平台正确报告。

不得通过静默跳过初始化来掩盖 SQL Server 配置问题。

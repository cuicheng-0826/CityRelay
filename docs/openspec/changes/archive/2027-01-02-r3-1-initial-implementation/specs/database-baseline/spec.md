## ADDED Requirements

### Requirement: 一期数据库模块范围

系统 SHALL 按照城际物流平台 V1.0 一期范围建立数据库结构。

#### Scenario: 创建一期数据库

- **WHEN** 执行一期数据库初始化
- **THEN** 系统建立 DB01、DB03、DB04、DB05、DB06、DB07、DB08 和 DB13 对应的 25 张业务表
- **AND** 不创建 DB02、DB09、DB10、DB11 和 DB12 的业务表

#### Scenario: 检查数据库表清单

- **WHEN** 执行数据库结构核验
- **THEN** 系统能够核对 25 张目标表是否存在
- **AND** 能够核对关键字段、主键、外键、索引和 CHECK 约束

### Requirement: 数据库命名和字段规范

系统 SHALL 遵循统一的数据库字段和命名规范。

#### Scenario: 创建数据库主键

- **WHEN** 创建一期业务表
- **THEN** 主键使用 BIGINT IDENTITY
- **AND** 业务编号与数据库主键分离

#### Scenario: 创建时间字段

- **WHEN** 创建业务时间字段
- **THEN** 统一使用 DATETIME2(3)
- **AND** 业务时间统一以 UTC 存储

#### Scenario: 创建金额字段

- **WHEN** 创建金额字段
- **THEN** 使用 DECIMAL(18,2)
- **AND** 根据业务规则设置必要的正数约束

#### Scenario: 创建并发控制字段

- **WHEN** 业务实体需要乐观并发控制
- **THEN** 使用 SQL Server ROWVERSION
- **AND** 不将 ROWVERSION 作为业务版本号

### Requirement: 外键和历史数据保护

系统 SHALL 通过明确的外键和删除规则保护业务数据。

#### Scenario: 创建业务外键

- **WHEN** 建立业务表之间的外键关系
- **THEN** 默认采用 NO ACTION 删除行为
- **AND** 不因删除上游业务记录而级联删除历史数据

#### Scenario: 保护业务历史

- **WHEN** 普通业务操作涉及历史记录
- **THEN** 不允许直接修改或物理删除报价历史、审核历史、成交历史和审计历史

### Requirement: 用户身份数据约束

系统 SHALL 保证用户及登录身份数据的唯一性和安全性。

#### Scenario: 登录身份唯一

- **WHEN** 创建用户登录身份
- **THEN** 系统依据 ProviderCode、ProviderAppScope 和 IdentityValueHash 保证身份唯一

#### Scenario: 会话 Token 存储

- **WHEN** 保存 Refresh Token 会话
- **THEN** 数据库只保存 Token Hash
- **AND** 支持会话过期、撤销和替换关系

### Requirement: 司机和车辆数据约束

系统 SHALL 保证司机、车辆、证件和授权关系的数据完整性。

#### Scenario: 司机与用户关系

- **WHEN** 创建司机资料
- **THEN** Driver.UserId 必须关联有效用户
- **AND** 同一用户最多对应一条司机资料

#### Scenario: 当前有效证件唯一

- **WHEN** 保存司机或车辆的当前有效证件
- **THEN** 同一主体、同一证件类型最多存在一个当前有效版本

#### Scenario: 当前有效车辆车牌唯一

- **WHEN** 创建或修改未注销车辆的车牌
- **THEN** 系统保证当前有效车牌不重复

#### Scenario: 车辆使用授权时间区间

- **WHEN** 创建司机与车辆的有效授权关系
- **THEN** 使用半开区间 `[StartAt, EndAt)`
- **AND** 同一司机和同一车辆的有效授权时间区间不得重叠

### Requirement: 货源数据约束

系统 SHALL 保证货源字段、版本和可见性数据的一致性。

#### Scenario: 货源数量字段

- **WHEN** 保存重量、体积或数量信息
- **THEN** 对应数值和单位必须同时填写或同时为空
- **AND** 已填写的数值必须大于零

#### Scenario: 货源业务版本

- **WHEN** 修改影响报价判断的货源条件
- **THEN** FreightVersion 必须递增
- **AND** 旧版本未完成报价按业务规则失效

#### Scenario: 指定司机关系唯一

- **WHEN** 为货源添加指定司机
- **THEN** 同一 FreightId 和 TargetDriverId 组合不得重复

#### Scenario: 货源附件关系唯一

- **WHEN** 为货源关联附件
- **THEN** 同一 FreightId 和 FileId 组合不得重复

### Requirement: 报价数据约束

系统 SHALL 保证报价金额、状态、货源版本和报价历史的一致性。

#### Scenario: 有效报价唯一

- **WHEN** 司机对货源提交报价
- **THEN** 同一 FreightId 和 DriverId 只能存在一份 IsActive 为 true 的报价

#### Scenario: 报价状态与 IsActive 一致

- **WHEN** 保存报价状态
- **THEN** 待货主确认和议价中的报价 IsActive 为 true
- **AND** 已接受、已拒绝、已撤回、已失效和已成交的报价 IsActive 为 false

#### Scenario: 报价版本一致

- **WHEN** 保存报价
- **THEN** 报价必须记录提交时的 FreightVersion
- **AND** 接受报价时必须重新校验其与当前货源版本一致

#### Scenario: 报价历史序号唯一

- **WHEN** 为报价新增历史记录
- **THEN** 同一 QuotationId 下的 SequenceNumber 不得重复
- **AND** 并发生成序号时必须采用安全的事务或锁定方案

### Requirement: 成交数据约束

系统 SHALL 保证成交记录与货源、报价及参与方之间的数据一致性。

#### Scenario: 成交记录唯一

- **WHEN** 创建成交记录
- **THEN** 同一 FreightId 最多存在一条成交记录
- **AND** 同一 QuotationId 最多关联一条成交记录

#### Scenario: 成交关联一致

- **WHEN** 创建 FreightDeals
- **THEN** 成交记录中的 FreightId、QuotationId、DriverId、VehicleId 和 FreightVersion 必须与对应报价和货源一致

#### Scenario: 成交金额一致

- **WHEN** 创建成交记录
- **THEN** DealAmount 必须等于最终报价金额
- **AND** CurrencyCode 必须与货源及报价币种一致

#### Scenario: 成交历史序号唯一

- **WHEN** 为成交记录新增操作历史
- **THEN** 同一 DealId 下的 SequenceNumber 不得重复

### Requirement: 文件和系统配置数据约束

系统 SHALL 保证文件元数据和系统配置的完整性。

#### Scenario: 文件存储定位唯一

- **WHEN** 保存文件元数据
- **THEN** 系统保证存储定位在其所属存储容器范围内唯一

#### Scenario: 配置键唯一

- **WHEN** 创建系统配置
- **THEN** ConfigKey 必须唯一

#### Scenario: 文件元数据与文件本体分离

- **WHEN** 保存文件
- **THEN** 数据库保存文件元数据和内部存储定位
- **AND** 文件本体由文件存储服务管理

### Requirement: 数据库 Migration 管理

系统 SHALL 使用 EF Core Migrations 管理数据库结构变化。

#### Scenario: 初始化数据库

- **WHEN** 在目标 SQL Server 环境执行初始 Migration
- **THEN** 数据库结构符合已确认的数据库基线
- **AND** Migration 能够正常执行完成

#### Scenario: 修改数据库结构

- **WHEN** 开发人员需要修改已确认的数据库结构
- **THEN** 必须通过新的 Migration 实施
- **AND** 同步更新数据库设计文档及必要的 OpenSpec 规格

#### Scenario: 数据库结构核验

- **WHEN** 数据库初始化完成
- **THEN** 必须执行结构核验
- **AND** 核对表、字段、约束、索引和外键

### Requirement: 数据库真实环境验证

系统 SHALL 在目标 SQL Server 环境验证数据库脚本和核心数据库行为。

#### Scenario: 验证建库脚本

- **WHEN** 准备将数据库脚本用于正式开发环境
- **THEN** 必须在真实 SQL Server 实例执行
- **AND** 验证脚本语法、表创建顺序、外键、索引和 CHECK 约束

#### Scenario: 验证数据库并发行为

- **WHEN** 测试报价接受、成交创建、授权区间和历史序号等并发场景
- **THEN** 必须验证 SQL Server 实际事务和并发行为
- **AND** 不得仅凭静态 SQL 检查认定验证通过
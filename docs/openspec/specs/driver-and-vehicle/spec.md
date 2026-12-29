# 司机与车辆规格

## Purpose

本模块负责司机资料、司机证件、车辆资料、车辆证件、司机车辆授权和相关审核。

涉及数据库表：DB04.Drivers、DB04.DriverCertificates、DB04.DriverAuditRecords、DB05.Vehicles、DB05.VehicleCertificates、DB05.DriverVehicles、DB05.VehicleAuditRecords。

## Requirements

### Requirement: REQ-DV-001 司机资料

个人用户 MUST 可以建立司机资料。Drivers.UserId MUST 关联 Users.Id，同一用户 MUST 只能有一份司机主资料，DriverNo MUST 唯一。

#### Scenario: 建立司机资料

- **WHEN** 个人用户提交司机资料
- **THEN** 系统创建 Driver 记录并关联对应 Users.Id
- **AND** 生成唯一 DriverNo

#### Scenario: 重复建立被拒绝

- **GIVEN** 用户已存在司机主资料
- **WHEN** 该用户再次建立司机资料
- **THEN** 系统拒绝创建
- **AND** 同一用户保持唯一司机主资料

### Requirement: REQ-DV-002 司机状态

司机业务状态 MUST 取 1 正常、2 禁用、3 注销；司机审核状态 MUST 取 1 未提交、2 待审核、3 通过、4 拒绝。状态数值 MUST 在模块内保持一致。

#### Scenario: 状态取值一致

- **WHEN** 司机资料进入不同业务或审核阶段
- **THEN** 系统只使用 1、2、3、4 的既定取值
- **AND** 与数据库 CHECK 约束保持一致

### Requirement: REQ-DV-003 司机审核

司机提交资料后 MUST 进入待审核状态，审核通过后才可以满足相应司机业务资格。审核拒绝时 MUST 记录审核意见：当前审核意见保存在 Drivers，完整历史保存在 DriverAuditRecords。

#### Scenario: 提交资料待审核

- **WHEN** 司机提交资料申请审核
- **THEN** 司机审核状态变为待审核
- **AND** 在此之前不满足司机业务资格

#### Scenario: 审核拒绝

- **WHEN** 审核人员拒绝司机资料
- **THEN** 系统记录审核意见与拒绝状态
- **AND** 保留完整审核历史

### Requirement: REQ-DV-004 司机证件

系统 MUST 支持身份证、驾驶证以及按适用要求的从业资格证。证件换发 MUST 新增版本，MUST NOT 覆盖旧版本。证件号码 MUST 加密保存，查重 MUST 使用带密钥 HMAC 摘要。

#### Scenario: 证件换发

- **WHEN** 司机提交换发后的证件
- **THEN** 系统新增证件版本记录
- **AND** 旧版本记录保持不变

#### Scenario: 证件号查重

- **WHEN** 系统判断某证件号是否已存在
- **THEN** 使用带密钥 HMAC 摘要进行匹配
- **AND** 数据库中不保存证件号明文

### Requirement: REQ-DV-005 当前证件

同一司机、同一证件类型 MUST 只能存在一个当前版本，使用过滤唯一索引 (DriverId, CertificateType) WHERE IsCurrent = 1。只有审核通过且满足有效期要求的证件，才能用于业务资格判断。新版本提交或审核期间，MUST NOT 把未审核证件当成有效证件。

#### Scenario: 唯一当前版本

- **GIVEN** 某司机某证件类型已有当前版本
- **WHEN** 再次提交同类型当前版本证件
- **THEN** 过滤唯一索引拦截重复
- **AND** 同一证件类型保持唯一当前版本

#### Scenario: 未审核证件不参与资格判断

- **GIVEN** 司机提交了新版证件但尚未审核通过
- **WHEN** 系统执行司机资格判断
- **THEN** 该未审核证件不作为有效证件
- **AND** 不因此把司机判定为具备完整证件资格

### Requirement: REQ-DV-006 车辆资料

车辆 MUST 归属于个人用户，Vehicles.OwnerUserId 关联 Users.Id，VehicleNo MUST 唯一。

#### Scenario: 建立车辆资料

- **WHEN** 用户提交车辆资料
- **THEN** 系统创建 Vehicle 记录并关联所有人
- **AND** 生成唯一 VehicleNo

### Requirement: REQ-DV-007 车辆类型

全库统一车型枚举 MUST 为：1 平板车、2 高栏车、3 厢式车、4 仓栅车、5 自卸车、6 冷藏车、7 牵引车、8 其他。DB05 和 DB06 MUST 使用相同的枚举含义。

#### Scenario: 车型取值统一

- **WHEN** 在车辆资料与货源车型要求中使用车型
- **THEN** 两侧使用同一套枚举含义
- **AND** 不出现模块内含义不一致的取值

### Requirement: REQ-DV-008 车辆状态

车辆状态 MUST 取 1 正常、2 禁用、3 注销；审核状态 MUST 取 1 未提交、2 待审核、3 通过、4 拒绝。

#### Scenario: 车辆状态流转

- **WHEN** 车辆被禁用或注销
- **THEN** 系统按既定取值更新车辆状态
- **AND** 该车辆不再可用于新的报价资格判断

### Requirement: REQ-DV-009 车辆证件

系统 MUST 支持机动车登记证书、行驶证、按适用要求的道路运输相关证件与车辆保险凭证。证件换发 MUST 采用版本记录，证件号 MUST 加密保存并使用 HMAC 摘要查重。

#### Scenario: 车辆证件版本化

- **WHEN** 车辆证件换发
- **THEN** 系统新增版本记录而不覆盖旧版本
- **AND** 证件号以密文保存

### Requirement: REQ-DV-010 车辆证件当前版本

同一车辆、同一证件类型 MUST 只有一个当前版本，使用过滤唯一索引 (VehicleId, CertificateType) WHERE IsCurrent = 1。只有审核通过并满足有效性要求的证件才能参与报价资格判断。

#### Scenario: 车辆当前证件唯一

- **GIVEN** 某车辆某证件类型已有当前版本
- **WHEN** 再次提交同类型当前版本证件
- **THEN** 过滤唯一索引拦截重复
- **AND** 同一车辆同一证件类型保持唯一当前版本

#### Scenario: 车辆证件参与报价资格

- **WHEN** 系统判断车辆证件是否满足报价资格
- **THEN** 仅使用审核通过且在有效期内的当前证件
- **AND** 未审核或过期的证件不参与判断

### Requirement: REQ-DV-011 本人车辆

司机本人使用车辆时 MUST 满足 Drivers.UserId = Vehicles.OwnerUserId。

#### Scenario: 本人车辆使用

- **GIVEN** 司机本人是车辆所有人
- **WHEN** 该司机使用该车辆提交报价
- **THEN** 车辆使用资格校验通过
- **AND** 不要求额外车主授权

### Requirement: REQ-DV-012 他人车辆

司机使用他人车辆时 MUST 由车辆所有者授权。授权状态 MUST 取 1 有效、2 撤销、3 过期；授权类型 MUST 取 1 本人使用、2 车主授权。

#### Scenario: 车主授权他人车辆

- **GIVEN** 司机与车辆所有人不是同一用户
- **WHEN** 车辆所有人确认授权
- **THEN** 系统创建授权类型为车主授权的授权记录
- **AND** 授权状态为有效

#### Scenario: 撤销后不可用于报价

- **WHEN** 车主撤销授权
- **THEN** 授权状态更新为撤销
- **AND** 该授权不再满足报价资格

### Requirement: REQ-DV-013 授权时间

授权 MUST 包含 StartAt 与 EndAt，时间区间使用半开区间 [StartAt, EndAt)。EndAt 为空表示没有预设结束时间。

#### Scenario: 无结束时间的授权

- **WHEN** 创建授权时未指定 EndAt
- **THEN** 系统保存空的 EndAt
- **AND** 该授权视为没有预设结束时间

### Requirement: REQ-DV-014 授权历史

系统 MUST 允许同一司机和车辆存在多段历史授权，MUST NOT 设置永久唯一约束 DriverId + VehicleId。

#### Scenario: 多段授权共存

- **GIVEN** 同一司机与车辆已有一段已结束授权
- **WHEN** 车主为该组合创建另一段授权
- **THEN** 系统允许创建并保留两段授权记录
- **AND** 不因 DriverId + VehicleId 唯一约束被拒绝

### Requirement: REQ-DV-015 授权区间重叠

同一司机、同一车辆的有效授权区间 MUST NOT 重叠。SQL Server 常规唯一索引不能表达任意时间区间不重叠，必须通过应用事务、适当锁定和并发控制实现。

#### Scenario: 区间重叠被拒绝

- **GIVEN** 已存在一段有效授权
- **WHEN** 新授权区间与既有有效授权存在交集
- **THEN** 系统拒绝创建
- **AND** 不产生重复或冲突的有效授权

#### Scenario: 首尾相接允许创建

- **GIVEN** 现有授权在 12:00 结束
- **WHEN** 新授权在 12:00 开始
- **THEN** 系统允许创建
- **AND** 不误判为时间冲突

### Requirement: REQ-DV-016 授权撤销

车主撤销授权后，当前授权状态 MUST 更新为撤销，MUST 记录撤销操作人与撤销时间，MUST NOT 允许后续使用该车辆提交新报价，MUST NOT 修改已经形成的历史报价快照和成交快照。

#### Scenario: 撤销授权

- **WHEN** 车主撤销一条有效授权
- **THEN** 系统更新授权状态并写入撤销操作人与撤销时间
- **AND** 允许记录撤销原因

#### Scenario: 撤销不影响历史快照

- **GIVEN** 授权生效期间已形成报价快照与成交快照
- **WHEN** 该授权被撤销
- **THEN** 历史报价快照与成交快照保持不变
- **AND** 仅阻止新的报价提交

### Requirement: REQ-DV-017 司机审核记录

每次司机审核 MUST 新增 DriverAuditRecords 记录。

#### Scenario: 审核留痕

- **WHEN** 发生一次司机审核动作
- **THEN** 系统新增对应审核历史记录
- **AND** 记录审核动作、前后状态与操作人

### Requirement: REQ-DV-018 车辆审核记录

每次车辆审核 MUST 新增 VehicleAuditRecords 记录。审核主表状态更新和审核记录新增 MUST 在同一事务内完成，审核记录 MUST NOT 被普通业务覆盖。

#### Scenario: 审核与留痕原子完成

- **WHEN** 车辆审核通过并更新车辆状态
- **THEN** 状态更新与审核记录新增在同一事务内提交
- **AND** 任一环节失败时整体回滚

## 报价资格

司机提交报价时 MUST 同时满足：用户正常、司机正常、司机审核通过、必要证件有效、车辆正常、车辆审核通过、车辆证件有效、车辆授权有效、货源允许报价。

车辆或司机状态变化 MUST NOT 改写历史报价和成交快照。

## 验收标准

- 用户能够建立司机资料。
- 司机能够提交证件。
- 司机审核历史能够追溯。
- 司机能够建立本人车辆资料。
- 司机能够使用本人车辆。
- 司机能够申请使用他人授权车辆。
- 车主能够确认或撤销授权。
- 授权区间重叠会被拒绝。
- 未审核通过的证件不能用于报价资格。
- 禁用车辆不能用于新报价。
- 历史资料不会因状态变化被覆盖。

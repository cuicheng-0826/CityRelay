# 货源发布规格

## Purpose

本模块负责个人货主发布、维护、审核和管理货源。

涉及数据库表：DB06.Freights、DB06.FreightTargets、DB06.FreightAttachments、DB06.FreightAuditRecords。

## Requirements

### Requirement: REQ-FREIGHT-001 货源归属

每条货源 MUST 属于一个个人用户，Freights.PublisherUserId 关联 Users.Id。货主 MUST 只能管理自己发布的货源。

#### Scenario: 发布货源

- **WHEN** 个人用户提交货源
- **THEN** 系统创建 Freights 记录并关联发布人
- **AND** 记录货源初始版本

#### Scenario: 越权维护被拒绝

- **GIVEN** 用户不是该货源的发布人
- **WHEN** 该用户尝试编辑、暂停或下架该货源
- **THEN** 系统拒绝操作
- **AND** 货源归属保持不变

### Requirement: REQ-FREIGHT-002 货源信息

货源 MUST 支持货源标题、货物名称、货物描述、货物类型、重量及单位、体积及单位、数量及单位、起点省市区、终点省市区、详细地址、装卸联系人、装卸联系电话、装货时间要求、车型要求、车长要求、载重要求、定价模式、币种。

#### Scenario: 完整填写货源

- **WHEN** 货主按要求填写货源信息
- **THEN** 系统保存全部支持字段
- **AND** 缺失必填项时拒绝提交

### Requirement: REQ-FREIGHT-003 数值与单位

重量、体积和数量 MUST 满足：数值和单位同时为空，或数值和单位同时非空，且非空数值 MUST 大于零。系统 MUST NOT 只填写数值而不填写单位。

#### Scenario: 数值缺单位被拒绝

- **WHEN** 货主填写重量数值但未填写重量单位
- **THEN** 系统拒绝保存
- **AND** 不产生半填状态的数据

#### Scenario: 零值被拒绝

- **WHEN** 货主填写体积为 0
- **THEN** 系统拒绝保存
- **AND** 非空数值必须大于零

### Requirement: REQ-FREIGHT-004 地区信息

起点和终点 MUST 保存省市区编码，省份和城市 MUST 必填，区县允许为空。详细地址属于敏感信息，MUST 加密存储并按权限展示。

#### Scenario: 缺少省份或城市

- **WHEN** 货主提交起点信息但未填写省份或城市
- **THEN** 系统拒绝保存
- **AND** 区县为空不影响提交

#### Scenario: 地址按权限展示

- **GIVEN** 货源的详细地址已加密保存
- **WHEN** 无权限用户获取货源详情
- **THEN** 系统不返回地址明文
- **AND** 有权用户方可获取解密后的地址

### Requirement: REQ-FREIGHT-005 时间类型

LoadingTimeType MUST 取 1 指定时间段、2 可协商、3 尽快。指定时间段 MUST 填写开始时间和结束时间，结束时间 MUST 大于或等于开始时间。可协商和尽快模式 MUST NOT 填写指定时间段字段。

#### Scenario: 指定时间段合法

- **WHEN** 货主填写开始时间与不早于开始时间的结束时间
- **THEN** 系统接受该装货时间设置
- **AND** 货源时间类型为指定时间段

#### Scenario: 结束时间早于开始时间

- **WHEN** 填写的结束时间早于开始时间
- **THEN** 系统拒绝保存
- **AND** 不产生非法时间段

#### Scenario: 非指定时间段模式禁止填写

- **WHEN** 装货时间类型为可协商或尽快
- **THEN** 系统不接受指定时间段字段
- **AND** 保存后相关时间字段为空

### Requirement: REQ-FREIGHT-006 定价模式

PricingType MUST 取 1 固定价格、2 自由报价、3 固定价格可议价。固定价格与固定价格可议价模式下 ExpectedPrice MUST 大于零，自由报价模式下 ExpectedPrice MUST 为空。

#### Scenario: 固定价格校验

- **WHEN** 定价模式为固定价格
- **THEN** ExpectedPrice 必须大于零
- **AND** 不满足时拒绝保存

#### Scenario: 自由报价不含预期价格

- **WHEN** 定价模式为自由报价
- **THEN** ExpectedPrice 必须为空
- **AND** 系统拒绝同时填写预期价格

### Requirement: REQ-FREIGHT-007 货币

CurrencyCode MUST 默认 CNY。报价币种 MUST 与货源币种一致。

#### Scenario: 默认币种

- **WHEN** 新建货源未指定币种
- **THEN** 系统保存 CNY
- **AND** 报价时币种不一致将被拒绝

### Requirement: REQ-FREIGHT-008 可见性类型

VisibilityType MUST 取 1 公开、2 指定司机、3 公开并指定司机优先。

#### Scenario: 可见性取值受控

- **WHEN** 货主设置货源可见性
- **THEN** 系统只接受 1、2、3 三种取值
- **AND** 与数据库 CHECK 约束一致

### Requirement: REQ-FREIGHT-009 指定司机名单

FreightTargets MUST 保存指定司机名单。同一货源和司机 MUST 只能存在一条指定关系，唯一维度为 FreightId + TargetDriverId。

#### Scenario: 添加指定司机

- **WHEN** 货主将某司机加入指定名单
- **THEN** 系统创建 FreightTargets 记录
- **AND** 同一货源同一司机保持唯一

#### Scenario: 重复添加被拦截

- **GIVEN** 某司机已在该货源的指定名单中
- **WHEN** 再次添加该司机
- **THEN** 系统拒绝重复关联
- **AND** 唯一约束生效

### Requirement: REQ-FREIGHT-010 可见性约束

公开模式下 MUST NOT 维护指定司机名单；指定司机模式下 MUST 至少有一条指定司机记录；公开并指定司机优先模式下所有符合条件的司机均可查看，名单内司机可以获得优先展示或其他明确的优先业务处理。司机是否可以报价 MUST 由服务层校验。

#### Scenario: 公开货源无指定名单

- **WHEN** 货主将可见性设置为公开
- **THEN** 系统不接受指定司机名单维护
- **AND** 所有符合条件的司机可查看该货源

#### Scenario: 指定司机模式缺少名单

- **WHEN** 可见性为指定司机且指定名单为空
- **THEN** 系统拒绝保存或发布
- **AND** 保证至少存在一条指定司机记录

#### Scenario: 报价资格由服务层校验

- **GIVEN** 货源可见性为公开
- **WHEN** 某司机尝试报价
- **THEN** 服务层独立校验其报价资格
- **AND** 不因可见性为公开而跳过资格校验

### Requirement: REQ-FREIGHT-011 货源状态

FreightStatus MUST 取 1 草稿、2 待审核、3 招募中、4 暂停、5 下架、6 过期、7 成交。

#### Scenario: 货源状态流转

- **WHEN** 货主或平台改变货源状态
- **THEN** 系统只使用既定状态取值
- **AND** 状态变化按业务规则执行

### Requirement: REQ-FREIGHT-012 审核状态

AuditStatus MUST 取 1 未提交、2 待审核、3 通过、4 拒绝。货源状态与审核状态分别表达不同业务含义；审核状态数值可以统一，但各模块审核转换规则 MUST 独立定义。

#### Scenario: 提交审核

- **WHEN** 货主提交货源审核
- **THEN** 审核状态变为待审核
- **AND** 货源状态按规则变更

#### Scenario: 审核状态独立于货源状态

- **WHEN** 货源状态与审核状态取值不同
- **THEN** 系统分别按各自规则解释
- **AND** 不混用两个状态的语义

### Requirement: REQ-FREIGHT-013 审核记录

每次提交、通过、拒绝、重新提交 MUST 新增 FreightAuditRecords。审核记录 MUST 包含货源版本，审核 MUST 针对具体版本进行，旧版本审核结果 MUST NOT 自动适用于新版本。

#### Scenario: 审核留痕

- **WHEN** 发生一次货源提交或审核动作
- **THEN** 系统新增审核记录
- **AND** 记录包含当时的货源版本

#### Scenario: 旧版本审核结果不适用

- **GIVEN** 某版本审核已通过
- **WHEN** 货源版本增加并重新提交
- **THEN** 新版本按未审核处理
- **AND** 必须重新完成审核

### Requirement: REQ-FREIGHT-014 版本控制

FreightVersion MUST 是货源业务版本号，货源初始版本 MUST 为 1。每次影响报价条件的修改 MUST 增加版本。

#### Scenario: 初始版本

- **WHEN** 货源首次创建
- **THEN** FreightVersion 为 1
- **AND** 记录初始版本

#### Scenario: 影响报价条件的修改递增版本

- **WHEN** 货主修改了影响报价条件的字段
- **THEN** 系统递增 FreightVersion
- **AND** 旧报价按规则处理

### Requirement: REQ-FREIGHT-015 旧报价处理

货源版本变化时 MUST 在同一事务内完成：更新 FreightVersion、找出旧版本未完成报价、将其设置为失效、更新 IsActive、新增 QuotationRecords。已成交货源 MUST 禁止修改影响成交条件的字段。ROWVERSION MUST NOT 替代 FreightVersion。

#### Scenario: 版本变化失效旧报价

- **GIVEN** 货源存在旧版本的有效报价
- **WHEN** 货主修改影响报价条件的字段
- **THEN** 系统在同一事务内递增版本、失效旧报价并更新 IsActive
- **AND** 新增对应的 QuotationRecords 历史

#### Scenario: 已成交货源不可改成交条件

- **WHEN** 货源已成交
- **THEN** 系统拒绝修改影响成交条件的字段
- **AND** 成交快照不受影响

### Requirement: REQ-FREIGHT-016 货源附件

FreightAttachments MUST 关联 FreightId、FileId、AttachmentType、SortOrder、CreatedAt。AttachmentType MUST 取 1 货物图片、2 其他资料。同一货源 MUST NOT 重复关联同一个文件。文件本体由 FileRecords 管理，附件默认私有，查看附件 MUST 经过货源权限检查。

#### Scenario: 添加货源附件

- **WHEN** 货主为货源添加文件附件
- **THEN** 系统创建 FreightAttachments 记录
- **AND** 同一货源不重复关联同一文件

#### Scenario: 附件按权限访问

- **GIVEN** 货源附件为私有
- **WHEN** 无权用户尝试读取附件
- **THEN** 系统拒绝访问
- **AND** 不返回文件内容或存储路径

## 验收标准

- 货主能够创建货源。
- 货源只能由发布人维护。
- 数值与单位约束有效。
- 装货时间类型校验正确。
- 三种定价模式校验正确。
- 三种可见性规则正确。
- 指定司机名单约束有效。
- 审核历史完整。
- 货源版本正确递增。
- 旧报价按规则失效。
- 已成交货源不能修改成交条件。
- 无权访问的司机无法获取敏感地址和附件。

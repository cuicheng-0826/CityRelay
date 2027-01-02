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

货源 MUST 支持货源标题、货物名称、货物描述、货物类型、重量及单位、体积及单位、数量及单位、起点省市区、终点省市区、详细地址、装卸联系人、装卸联系电话、装货时间要求、车型要求、车长要求、载重要求、定价模式、币种。货物类型 MUST 为选填文本（`CargoType`），允许为空，规范化去除首尾空白后最长 50 个字符；除货物类型外，其余必填项缺失时 MUST 拒绝保存。

#### Scenario: 完整填写货源

- **WHEN** 货主按要求填写货源信息
- **THEN** 系统保存全部支持字段
- **AND** 货物类型按选填文本保存，未填写时保存为空值
- **AND** 缺失其余必填项时拒绝提交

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

起点和终点 MUST 保存省市区编码，省份和城市 MUST 必填，区县允许为空。省编码 MUST 从 34 个省级行政区的 6 位行政区划代码中选择，市编码 MUST 从所选省份下属地级行政区的 6 位行政区划代码中选择；字段名 `originProvinceCode`、`originCityCode`、`destinationProvinceCode`、`destinationCityCode` MUST 保持不变，接口请求与响应仍为编码字符串。详细地址属于敏感信息，MUST 加密存储并按权限展示。

#### Scenario: 缺少省份或城市

- **WHEN** 货主提交起点或终点信息但未选择省份或城市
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

FreightStatus MUST 取 1 草稿、2 待审核、3 招募中、4 暂停、5 下架、6 过期、7 成交，与 R3.1 基线 `CHECK` 约束一致。招募中（3）MUST 由货源发布人本人通过状态变更接口直接设置（上架）；待审核（2）仅保留取值以兼容基线，业务接口 MUST NOT 再写入该状态。

#### Scenario: 货源状态流转

- **WHEN** 货源发布人变更本人货源状态
- **THEN** 系统只使用既定状态取值
- **AND** 草稿、下架或待审核的货源经发布人上架后变为招募中
- **AND** 状态变化按业务规则执行

### Requirement: REQ-FREIGHT-012 审核状态

AuditStatus MUST 取 1 未提交、2 待审核、3 通过、4 拒绝。平台 MUST NOT 对货源执行管理员审核，也 MUST NOT 提供提交审核、审核通过、审核拒绝与待审核分页接口；新建草稿的审核状态 MUST 为未提交（1），发布人自行上架时审核状态 MUST 置为通过（3）。货源状态与审核状态分别表达不同业务含义，各模块审核转换规则独立定义，不混用语义。

#### Scenario: 提交审核

- **GIVEN** 货主已保存货源草稿
- **WHEN** 调用原提交审核端点
- **THEN** 系统不再提供该端点并返回 404
- **AND** 货源审核状态保持未提交，直到发布人自行上架后才置为通过

#### Scenario: 审核状态独立于货源状态

- **WHEN** 货源状态与审核状态取值不同
- **THEN** 系统分别按各自规则解释
- **AND** 不混用两个状态的语义

### Requirement: REQ-FREIGHT-013 审核记录

每次发布人自行上架 MUST 新增一条 FreightAuditRecords，记录 MUST 包含上架时的货源版本（`FreightVersion`）、动作（`AuditAction = Approved`）、上架前后审核状态、操作人（`OperatorUserId` 为发布人、`OperatorType = NormalUser`）与备注「发布人自行上架。」。系统 MUST NOT 再写入提交、拒绝、重新提交动作；暂停、恢复、下架与修改资料 MUST NOT 新增记录。本人货源历史查询 MUST 按记录时间升序返回该货源全部记录；非发布人查询 MUST 返回空列表；已有历史 MUST NOT 被覆盖或删除。

#### Scenario: 审核留痕

- **GIVEN** 货源当前版本为 1 且未上架
- **WHEN** 发布人本人上架该货源
- **THEN** 系统新增一条上架记录
- **AND** 记录包含货源版本 1、动作通过、操作人为发布人
- **AND** 备注为「发布人自行上架。」

#### Scenario: 旧版本审核结果不适用

- **GIVEN** 某货源版本 1 已由发布人自行上架
- **WHEN** 发布人修改影响报价条件的字段使货源版本递增为 2
- **THEN** 系统不再按版本重新审核，货源保持招募中与审核通过
- **AND** 已有上架记录保留其记录的版本号，不被覆盖或删除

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

### Requirement: REQ-FREIGHT-020 货源发布

个人用户 MUST 可以发布货源，货源 MUST 关联当前登录用户作为发布人。
货源 MUST 生成唯一的 `FreightNo`，初始业务版本 MUST 为 1，
货源状态 MUST 为草稿，审核状态 MUST 为未提交。

货源的详细地址与装卸联系电话 MUST 加密保存，数据库 MUST NOT 保存敏感明文。

#### Scenario: 发布货源

- GIVEN 用户账户正常
- WHEN 用户提交货源信息
- THEN 系统创建货源记录并关联该用户为发布人
- AND 生成唯一货源业务编号
- AND 货源初始版本为 1
- AND 货源状态为草稿、审核状态为未提交

#### Scenario: 重复货源编号被拒绝

- GIVEN 系统已存在某货源编号
- WHEN 系统生成新的货源编号
- THEN 生成过程保证编号唯一
- AND 唯一约束作为最终兜底

#### Scenario: 账户不可用时不能发布

- GIVEN 用户账户已被禁用或注销
- WHEN 该用户尝试发布货源
- THEN 系统拒绝发布
- AND 不产生货源记录

### Requirement: REQ-FREIGHT-021 货源数值与单位校验

重量、体积和数量 MUST 满足：数值与单位同时为空，或数值与单位同时非空，
且非空数值 MUST 大于零。系统 MUST NOT 保存数值与单位不成对的数据。

#### Scenario: 数值缺单位被拒绝

- GIVEN 货主填写重量数值但未填写重量单位
- WHEN 货主保存货源
- THEN 系统拒绝保存
- AND 不产生半填状态的数据

#### Scenario: 只填单位缺数值被拒绝

- GIVEN 货主只填写了体积单位而未填写体积数值
- WHEN 货主保存货源
- THEN 系统拒绝保存

#### Scenario: 零值被拒绝

- GIVEN 货主填写体积为 0
- WHEN 货主保存货源
- THEN 系统拒绝保存
- AND 非空数值必须大于零

### Requirement: REQ-FREIGHT-022 货源地区与联系方式

起点与终点的省份编码、城市编码 MUST 必填且非空，区县编码允许为空。
详细地址与装卸联系电话 MUST 加密保存，列表接口 MUST NOT 返回敏感明文。

#### Scenario: 缺少省份或城市被拒绝

- GIVEN 货主提交起点信息但未填写省份或城市
- WHEN 货主保存货源
- THEN 系统拒绝保存
- AND 区县为空不影响保存

#### Scenario: 敏感字段加密保存

- GIVEN 货主填写了起点详细地址与装货联系电话
- WHEN 系统保存货源
- THEN 详细地址与联系电话以密文保存
- AND 数据库中不保存敏感明文

### Requirement: REQ-FREIGHT-023 货源装货时间类型

`LoadingTimeType` MUST 取 1 指定时间段、2 可协商、3 尽快。
指定时间段 MUST 填写开始时间与结束时间，且结束时间 MUST 不早于开始时间。
可协商与尽快 MUST NOT 填写开始时间与结束时间。

#### Scenario: 指定时间段合法

- GIVEN 货主填写开始时间与不早于开始时间的结束时间
- WHEN 货主保存货源
- THEN 系统接受该装货时间设置
- AND 货源时间类型为指定时间段

#### Scenario: 结束时间早于开始时间被拒绝

- GIVEN 填写的结束时间早于开始时间
- WHEN 货主保存货源
- THEN 系统拒绝保存
- AND 不产生非法时间段

#### Scenario: 非指定时间段模式禁止填写时间

- GIVEN 装货时间类型为可协商或尽快
- WHEN 货主同时填写了开始时间与结束时间
- THEN 系统拒绝保存

### Requirement: REQ-FREIGHT-024 货源定价模式与币种

`PricingType` MUST 取 1 固定价格、2 自由报价、3 固定价格可议价。
固定价格与固定价格可议价模式下预期价格 MUST 大于零，
自由报价模式下预期价格 MUST 为空。币种 MUST 默认为 CNY。

#### Scenario: 固定价格校验

- GIVEN 定价模式为固定价格
- WHEN 货主未填写预期价格或填写了不大于零的预期价格
- THEN 系统拒绝保存

#### Scenario: 自由报价不含预期价格

- GIVEN 定价模式为自由报价
- WHEN 货主同时填写了预期价格
- THEN 系统拒绝保存

#### Scenario: 默认币种

- GIVEN 新建货源未指定币种
- WHEN 系统保存货源
- THEN 系统保存 CNY

### Requirement: REQ-FREIGHT-025 货源可见性与指定司机名单

货源可见性 MUST 取 1 公开、2 指定司机、3 公开并指定司机优先。
公开模式下 MUST NOT 维护指定司机名单；
指定司机模式下 MUST 至少存在一条指定司机记录；
公开并指定司机优先模式下所有符合条件的司机均可查看，名单内司机优先展示。
同一货源与同一司机 MUST 只能存在一条指定关系。

#### Scenario: 添加指定司机

- GIVEN 货主将某司机加入指定名单
- WHEN 系统保存指定关系
- THEN 系统创建指定关系记录
- AND 同一货源同一司机保持唯一

#### Scenario: 重复添加被拦截

- GIVEN 某司机已在该货源的指定名单中
- WHEN 再次添加该司机
- THEN 系统拒绝重复关联

#### Scenario: 公开货源不允许维护名单

- GIVEN 货源可见性为公开
- WHEN 货主尝试添加或移除指定司机
- THEN 系统拒绝该操作

#### Scenario: 指定司机模式名单为空拒绝上架

- GIVEN 货源可见性为指定司机且指定名单为空
- WHEN 货主尝试上架货源
- THEN 系统拒绝上架并提示「指定司机可见的货源必须至少指定一位司机。」
- AND 保证至少存在一条指定司机记录

### Requirement: REQ-FREIGHT-026 货源资料修改与归属

货主 MUST 只能修改本人发布的货源。修改货源 MUST NOT 重置货源审核状态，
已上架货源修改后 MUST 保持货源状态与审核状态不变；
已成交的货源 MUST NOT 修改影响成交条件的字段。
货源修改 MUST 采用全量替换语义：请求中携带的非敏感字段整体覆盖原值，
未携带的可空字段按清空处理并计为字段变化；
起点地址、终点地址、装货联系电话、卸货联系电话等敏感字段
在请求未携带时 MUST 保留原值。

#### Scenario: 修改本人货源

- GIVEN 货主发布了某条货源
- WHEN 货主修改该货源
- THEN 系统更新货源内容
- AND 货源审核状态保持不变

#### Scenario: 修改他人货源被拒绝

- GIVEN 用户 A 发布了某条货源
- WHEN 用户 B 修改该货源
- THEN 系统拒绝该操作
- AND 货源内容保持不变

#### Scenario: 已成交货源不可修改成交条件

- GIVEN 货源状态为已成交
- WHEN 货主修改影响成交条件的字段
- THEN 系统拒绝该操作
- AND 成交快照不受影响

#### Scenario: 未携带敏感字段时保留原值

- GIVEN 货源已保存起点详细地址与装货联系电话
- WHEN 货主提交的修改请求未携带这两项
- THEN 系统保留原有密文
- AND 不因该次修改递增货源版本

#### Scenario: 枚举字段取值非法

- GIVEN 装货时间类型、定价模式或货源可见范围的取值不在基线允许范围内
- WHEN 货主提交发布或修改请求
- THEN 系统拒绝该请求
- AND 不写入任何货源数据

### Requirement: REQ-FREIGHT-027 货源业务状态流转

货源状态 MUST 取 1 草稿、2 待审核、3 招募中、4 暂停、5 下架、6 过期、7 成交。
取消管理员审核后，货源发布人 MUST 可直接将草稿、下架或待审核的货源上架为招募中；
暂停的货源 MUST 可恢复为招募中；
已过期、已成交的货源 MUST NOT 再变更状态。

#### Scenario: 暂停与恢复

- GIVEN 货源状态为招募中
- WHEN 货主暂停该货源
- THEN 货源状态变为暂停
- WHEN 货主恢复该货源
- THEN 货源状态变为招募中

#### Scenario: 下架货源

- GIVEN 货源状态为草稿、待审核、招募中或暂停
- WHEN 货主下架该货源
- THEN 货源状态变为下架

#### Scenario: 下架后可重新上架

- GIVEN 货源状态为下架
- WHEN 发布人本人将该货源上架
- THEN 货源状态变为招募中
- AND 原发布时间保持不变

#### Scenario: 未到期不能置过期

- GIVEN 货源有效期尚未到期
- WHEN 货主尝试把货源置为过期
- THEN 系统拒绝该操作

#### Scenario: 已过期货源不能上架

- GIVEN 货源状态为过期
- WHEN 发布人尝试上架该货源
- THEN 系统拒绝该操作
- AND 状态保持不变

### Requirement: REQ-FREIGHT-028 货源自行上架

货源发布后 MUST 由发布人本人在货源详情页或我的货源列表中自行上架，
平台 MUST NOT 对货源执行管理员审核，也 MUST NOT 提供提交审核与审核处理接口。
上架 MUST 校验有效期未过，可见性为指定司机时 MUST 校验指定司机名单非空。
上架成功后货源状态 MUST 变为招募中、审核状态 MUST 变为通过，
货源状态更新与上架历史新增 MUST 在同一事务内完成。
非发布人（含平台后台账号）MUST NOT 上架他人货源。

#### Scenario: 发布人自行上架

- GIVEN 货源属于当前发布人，状态为草稿且未过期
- WHEN 发布人调用状态变更接口以上架为目标状态
- THEN 货源状态变为招募中、审核状态变为通过
- AND 新增一条上架记录
- AND 司机端货源浏览可查到该货源

#### Scenario: 越权上架被拒绝

- GIVEN 货源属于用户 A
- WHEN 用户 B 或平台后台账号尝试上架该货源
- THEN 系统拒绝该操作并返回 404
- AND 货源状态保持不变

#### Scenario: 过期或指定司机名单为空拒绝上架

- GIVEN 货源已过期，或货源可见性为指定司机且指定名单为空
- WHEN 发布人尝试上架
- THEN 系统拒绝该操作
- AND 货源状态保持原状态

### Requirement: REQ-FREIGHT-029 货源上架记录与版本关联

每次发布人自行上架 MUST 新增一条 FreightAuditRecords，
记录 MUST 包含上架时的货源版本（FreightVersion）、动作（Approved）、
上架前后审核状态、操作人（发布人为普通用户）与备注「发布人自行上架。」。
暂停、恢复、下架与修改资料 MUST NOT 新增记录。
货源版本增加后 MUST NOT 重新触发审核，已通过状态保持不变；
历史记录 MUST NOT 被覆盖或删除。
本人货源历史查询 MUST 返回该货源全部记录，非本人查询 MUST 返回空列表。

#### Scenario: 上架留痕包含版本

- GIVEN 货源当前版本为 2
- WHEN 发布人本人上架该货源
- THEN 系统新增上架记录
- AND 上架记录包含版本 2

#### Scenario: 版本增加不重新审核

- GIVEN 某版本已由发布人自行上架并审核通过
- WHEN 货源版本增加
- THEN 货源保持审核通过
- AND 系统不要求重新提交或重新审核
- AND 已有上架记录保持不变

#### Scenario: 非发布人查询历史返回空

- GIVEN 某货源属于用户 A 且已有上架记录
- WHEN 用户 B 查询该货源的上架与审核历史
- THEN 系统返回空列表

### Requirement: REQ-FREIGHT-030 货源版本控制与旧报价失效

货源初始版本 MUST 为 1。每次影响报价条件的修改 MUST 增加版本。
货源版本变化时 MUST 在同一事务内完成：更新货源版本、
将旧版本未完成报价置为失效、更新报价有效标记、新增报价历史记录。
`RowVersion` MUST NOT 替代货源版本号。

#### Scenario: 初始版本

- GIVEN 货主首次创建货源
- THEN 货源版本为 1

#### Scenario: 影响报价条件的修改递增版本

- GIVEN 货主修改了货物名称、重量、起终点、装货时间或车型要求等影响报价条件的字段
- WHEN 系统保存货源
- THEN 系统递增货源版本
- AND 旧版本未完成报价在同一事务内被置为失效
- AND 被失效报价新增对应的报价历史记录

#### Scenario: 不影响报价条件的修改不递增版本

- GIVEN 货主只修改了货源标题、详细地址或可见性
- WHEN 系统保存货源
- THEN 货源版本保持不变
- AND 旧版本报价保持有效

#### Scenario: 版本变化与报价失效同事务

- GIVEN 货源存在旧版本的有效未完成报价
- WHEN 货主修改影响报价条件的字段
- THEN 系统在同一事务内递增版本、失效旧报价并写入报价历史
- AND 事务失败时全部回滚

### Requirement: REQ-FREIGHT-031 货源附件

货源附件 MUST 关联货源、文件、附件类型与排序值。
附件类型 MUST 取 1 货物图片、2 其他资料。
同一货源 MUST NOT 重复关联同一个文件。
文件本体由文件记录管理，附件默认私有，
查看附件 MUST 经过货源归属或可见性检查。

#### Scenario: 添加货源附件

- GIVEN 货主为货源添加文件附件
- WHEN 系统保存附件关系
- THEN 系统创建附件记录
- AND 同一货源不重复关联同一文件

#### Scenario: 附件文件归属校验失败被拒绝

- GIVEN 货主提交的附件文件由其他用户上传或分类不匹配
- WHEN 系统保存附件关系
- THEN 系统拒绝该操作
- AND 不产生附件记录

#### Scenario: 附件按权限访问

- GIVEN 货源附件为私有
- WHEN 无权用户尝试读取附件
- THEN 系统拒绝访问
- AND 不返回文件内容或存储路径

### Requirement: REQ-FREIGHT-032 货源浏览与可见性

货源浏览 MUST 只返回招募中且审核通过且未过期的货源。
可见性为公开时所有符合条件的司机可见；
可见性为指定司机时只有名单内司机可见；
可见性为公开并指定司机优先时所有符合条件的司机可见且名单内司机优先展示。
司机是否可报价 MUST 由服务层独立校验，MUST NOT 因可见性而跳过资格校验。

#### Scenario: 浏览只返回可报价货源

- GIVEN 平台存在招募中、审核通过、已过期的多条货源
- WHEN 司机浏览货源
- THEN 系统只返回招募中、审核通过且未过期的货源

#### Scenario: 指定司机可见性限制

- GIVEN 货源可见性为指定司机
- WHEN 不在名单内的司机浏览货源
- THEN 系统不返回该货源

#### Scenario: 指定司机优先展示

- GIVEN 货源可见性为公开并指定司机优先
- WHEN 司机浏览货源
- THEN 系统返回该货源
- AND 该货源在结果中优先于非指定货源展示

#### Scenario: 报价资格由服务层校验

- GIVEN 货源可见性为公开
- WHEN 某司机尝试报价
- THEN 服务层独立校验其报价资格
- AND 不因可见性为公开而跳过资格校验

### Requirement: REQ-FREIGHT-033 货源敏感信息按权限展示

货源的详细地址与装卸联系电话 MUST 按权限展示。
货主 MUST 可查看本人货源的全部敏感信息。
司机 MUST 只可查看对可见货源的起点详细地址与装货联系电话，
终点详细地址与卸货联系电话 MUST NOT 向司机展示。

#### Scenario: 货主查看本人货源敏感信息

- GIVEN 货主发布了某条货源
- WHEN 货主查看该货源详情
- THEN 系统返回解密的起点与终点详细地址、装货与卸货联系电话

#### Scenario: 司机不可见的敏感字段返回空

- GIVEN 司机可查看某条货源
- WHEN 司机查看该货源详情
- THEN 系统返回起点详细地址与装货联系电话
- AND 终点详细地址与卸货联系电话返回空
- AND 不返回密文

### Requirement: REQ-FREIGHT-034 货源自行上架

系统 MUST 通过 `PUT /api/freights/{freightId}/status`（`targetStatus = 3`）支持货源发布人本人上架货源。仅货源发布人可调用，非发布人（含平台后台账号）MUST 被拒绝并返回 404，且不改变货源状态。上架允许的当前状态为草稿、下架、待审核；当前为暂停时该调用表示恢复，不改变审核状态与发布时间。上架 MUST 校验：`ExpiresAt` 已过期则拒绝并提示「货源已过期，不能上架。」；可见性为指定司机时必须至少存在一条指定司机记录，否则拒绝并提示「指定司机可见的货源必须至少指定一位司机。」。上架成功 MUST 在同一事务内将货源状态置为招募中、审核状态置为通过、首次上架写入 `PublishedAt`（重新上架不改变 `PublishedAt`）并新增一条上架历史记录；并发控制 MUST 使用请求中的 `rowVersion`，不一致时返回 409。已过期、已成交货源 MUST NOT 上架；目标状态与当前状态一致时 MUST 幂等返回成功。

#### Scenario: 发布人自行上架

- **GIVEN** 货源属于当前登录用户，状态为草稿，未超过有效期且可见性为公开
- **WHEN** 发布人以 `targetStatus = 3` 与当前 `rowVersion` 调用状态变更接口
- **THEN** 返回 204
- **AND** 货源状态为招募中、审核状态为通过、`PublishedAt` 已写入
- **AND** 司机端货源浏览可查到该货源

#### Scenario: 下架后重新上架

- **GIVEN** 货源已上架并已下架
- **WHEN** 发布人本人以 `targetStatus = 3` 重新上架
- **THEN** 货源状态恢复为招募中
- **AND** 原 `PublishedAt` 保持不变
- **AND** 新增一条上架历史记录

#### Scenario: 越权上架被拒绝

- **GIVEN** 货源属于用户 A
- **WHEN** 用户 B 或平台后台账号调用该货源的状态变更接口
- **THEN** 返回 404「货源不存在或无权操作。」
- **AND** 货源状态保持不变

#### Scenario: 上架前置校验失败

- **GIVEN** 货源已超过有效期
- **WHEN** 发布人尝试上架
- **THEN** 返回 400「货源已过期，不能上架。」
- **GIVEN** 货源可见性为指定司机且指定名单为空
- **WHEN** 发布人尝试上架
- **THEN** 返回 400「指定司机可见的货源必须至少指定一位司机。」

#### Scenario: 非发布人查询上架历史返回空

- **GIVEN** 某货源属于用户 A 且已有上架记录
- **WHEN** 用户 B 查询该货源的上架与审核历史
- **THEN** 系统返回空列表
- **AND** 不泄露该货源的历史记录

### Requirement: REQ-FREIGHT-035 货源表单货物类型与地区选择

前端货源发布与编辑页 MUST 将货物类型改为选填文本输入框（最多 50 个字符、可清空，提交时去除首尾空白，空值提交为 `null`）；MUST 将起点省编码、起点市编码、终点省编码、终点市编码改为可搜索下拉选择题，字段名 `originProvinceCode`、`originCityCode`、`destinationProvinceCode`、`destinationCityCode` 保持不变；省级选项 MUST 为 34 个省级行政区的名称与 6 位行政区划代码，市级选项 MUST 按所选省份联动过滤；起点区编码与终点区编码保持选填文本输入；提交前 MUST 校验起点与终点的省份与城市均已选择。货源详情页与我的货源列表页 MUST 在货源状态为草稿、下架或待审核时提供「上架」入口，调用状态变更接口并上传当前 `rowVersion`，成功后刷新详情、列表与上架历史；MUST NOT 再提供「提交审核」入口。

#### Scenario: 货物类型选填

- **GIVEN** 货主位于货源发布或编辑页
- **WHEN** 不填写货物类型直接提交
- **THEN** 前端以 `cargoType = null` 提交且保存成功
- **WHEN** 输入「冷链货物」
- **THEN** 输入框最多允许 50 个字符并以该文本提交

#### Scenario: 省市下拉选择与联动

- **GIVEN** 货主位于货源发布页
- **WHEN** 未选择起点省份
- **THEN** 起点市编码下拉禁用并提示「请先选择起点省份」
- **WHEN** 选择省份「上海市（310000）」
- **THEN** 起点城市下拉展示该省下属城市（如「市辖区（310100）」）
- **AND** 提交请求的 `originProvinceCode` 为 `310000`、`originCityCode` 为 `310100`

#### Scenario: 详情与列表提供上架入口

- **GIVEN** 当前登录用户为货源发布人，货源状态为草稿
- **WHEN** 在货源详情页或我的货源列表点击「上架」
- **THEN** 前端携带当前 `rowVersion` 调用 `PUT /api/freights/{freightId}/status` 且 `targetStatus = 3`
- **AND** 成功后刷新详情、列表与上架历史，货源状态显示为招募中
- **AND** 页面不展示「提交审核」按钮

### Requirement: REQ-FREIGHT-036 货源货物类型文本

货源货物类型 `CargoType` MUST 以文本（`NVARCHAR(50)`，可空）保存。请求传入 `null`、未传或纯空白时 MUST 保存为 `NULL`；非空文本 MUST 去除首尾空白后保存；去除首尾空白后超过 50 个字符 MUST 拒绝保存并返回 400「货物类型长度不能超过 50 个字符。」。修改货物类型 MUST 视为影响报价条件的字段变更，递增 `FreightVersion` 并失效旧版本未完成报价。

#### Scenario: 货物类型去空格与空值归一

- **WHEN** 货主提交货物类型「  冷链货物  」
- **THEN** 系统保存为「冷链货物」并在详情中返回
- **WHEN** 货主提交货物类型为纯空白或不传该字段
- **THEN** 系统保存为 `NULL` 且不拒绝保存

#### Scenario: 货物类型超长被拒绝

- **WHEN** 货主提交去除首尾空白后为 51 个字符的货物类型
- **THEN** 系统返回 400「货物类型长度不能超过 50 个字符。」
- **AND** 不写入货源数据

#### Scenario: 修改货物类型递增版本

- **GIVEN** 货源版本为 1 且已上架
- **WHEN** 发布人修改货物类型
- **THEN** 货源版本递增为 2、仍为招募中且审核通过
- **AND** 旧版本未完成报价被失效

### Requirement: REQ-FREIGHT-037 后台货源列表查询

系统 MUST 提供后台货源列表接口 `GET /api/admin/freights`，仅账户正常且持有 `FREIGHT_AUDIT` 权限（沿用既有货源权限码）的操作人可访问。接口 MUST 支持分页、关键字、货源状态与审核状态筛选及白名单排序，非法参数 MUST 返回 400；列表项 MUST 仅返回非敏感货源字段、货主昵称与并发令牌 `rowVersion`，MUST NOT 返回地址、装卸货联系人及联系电话；无权限 MUST 返回 403 并写失败审计。

#### Scenario: 管理员或审核员分页查询全部货源

- **GIVEN** 操作人账户正常且持有 `FREIGHT_AUDIT` 权限
- **WHEN** 请求 `GET /api/admin/freights` 且未指定排序
- **THEN** 返回全部货源的分页结果，默认按 ID 倒序
- **AND** 每项包含货源编号、货主用户 ID 与昵称、标题、货物名称与类型、重量/体积/数量及单位、起终点省市区编码、装货时间类型与起止时间、计价方式/期望价/币种、可见范围、货源状态、审核状态、版本、最近审核意见与审核时间、发布时间、过期时间、创建时间、更新时间与 `rowVersion`
- **AND** 不返回地址（明文或密文）、装卸货联系人、联系电话等敏感信息

#### Scenario: 按关键字与状态筛选

- **GIVEN** 存在多个不同标题、货物、货主与状态的货源
- **WHEN** 以货源编号、标题、货物名称或货主昵称作为 `keyword` 查询（去首尾空白，超过 100 字符截断）
- **THEN** 仅返回包含该关键字的匹配货源
- **WHEN** 指定 `freightStatus`（1–7）与 `auditStatus`（1–4）或二者组合
- **THEN** 仅返回同时满足状态条件的货源

#### Scenario: 排序与分页

- **GIVEN** 列表排序字段限于 `id`、`freightNo`、`freightStatus`、`auditStatus`、`freightVersion`、`publishedAt`、`createdAt`、`updatedAt`，默认 `id` 倒序
- **WHEN** 指定白名单排序字段与 `asc` 或 `desc`，以及 `pageNumber`（默认 1，≥1）与 `pageSize`（默认 20，1–100）
- **THEN** 按对应字段排序并返回指定页数据与总数

#### Scenario: 无权限拒绝并写失败审计

- **GIVEN** 操作人不具备 `FREIGHT_AUDIT` 权限
- **WHEN** 请求 `GET /api/admin/freights`
- **THEN** 系统返回 403「无权查询后台货源列表。」
- **AND** 写入 `ModuleCode=FREIGHT`、`ActionCode=ACCESS_DENIED`、`ResourceType=FREIGHT`、`ActionResult=Failure`、摘要含「无权查询后台货源列表」的审计日志

#### Scenario: 非法查询参数返回 400

- **WHEN** `pageNumber < 1`、`pageSize` 超出 1–100、`freightStatus` 或 `auditStatus` 为未定义枚举值、`sortBy` 不在白名单或 `sortOrder` 非 `asc`/`desc`
- **THEN** 系统返回 400

### Requirement: REQ-FREIGHT-038 后台货源上下架

系统 MUST 提供后台货源状态变更接口 `PUT /api/admin/freights/{freightId}/status`，仅账户正常且同时具备 `PLATFORM_ADMIN` 角色与 `FREIGHT_AUDIT` 权限的操作人可调用，仅支持上架（含从暂停恢复，`targetStatus=3`）与下架（`targetStatus=5`），请求 MUST 携带并发令牌 `rowVersion`。成功 MUST 同事务写入成功审计并更新货源；上架（非恢复）MUST 同步写入上架历史。发布人自行上下架接口 `PUT /api/freights/{freightId}/status` 归属规则不变，后台账号调用仍返回 404。

#### Scenario: 平台管理员上架货源

- **GIVEN** 操作人持有启用的 `PLATFORM_ADMIN` 角色与 `FREIGHT_AUDIT` 权限，货源为草稿、待审核或已下架且未过期
- **WHEN** 请求 `PUT /api/admin/freights/{freightId}/status?targetStatus=3&rowVersion=...`
- **THEN** 返回 204，货源状态变为招募中，审核状态置为通过，首次上架写入 `PublishedAt`（重新上架保留原值）
- **AND** 新增一条 `FreightAuditRecords`：备注「后台管理员上架。」、操作人为当前操作人、`OperatorType` 为平台后台管理员、版本为当前货源版本
- **AND** 写入 `ModuleCode=FREIGHT`、`ActionCode=FREIGHT_STATUS_CHANGE`、`ResourceType=FREIGHT`、`ActionResult=Success`、摘要含「后台管理员上架货源」的审计日志

#### Scenario: 恢复上架与下架

- **GIVEN** 货源为暂停状态，操作人已授权
- **WHEN** 请求 `targetStatus=3`
- **THEN** 货源恢复为招募中，审核状态与发布时间不变，不新增上架历史，审计摘要含「恢复上架货源」
- **GIVEN** 货源为草稿、待审核、招募中或暂停状态
- **WHEN** 请求 `targetStatus=5`
- **THEN** 货源状态变为已下架，不新增上架历史，审计摘要含「后台管理员下架货源」
- **WHEN** 目标状态与当前状态一致
- **THEN** 幂等返回 204，不刷新更新时间、不新增审计与上架历史

#### Scenario: 权限不足或账户不可用被拒绝

- **GIVEN** 操作人仅持有 `FREIGHT_AUDIT`（平台审核员）或不具备任何权限
- **WHEN** 调用后台货源状态变更接口
- **THEN** 返回 403「无权变更货源状态。」
- **AND** 写入 `FREIGHT`/`ACCESS_DENIED`/`FREIGHT` 失败审计（摘要含「无权变更货源状态」），货源状态不变
- **GIVEN** 操作人账户被禁用或不存在
- **WHEN** 调用该接口
- **THEN** 返回 400 且不写失败审计

#### Scenario: 状态与业务校验

- **WHEN** 货源为已过期或已成交时尝试上架或下架
- **THEN** 返回 400「当前货源状态不允许上架或恢复。」或「当前货源状态不允许下架。」
- **WHEN** 货源已超过有效期仍尝试上架，或指定司机可见的货源未指定任何司机
- **THEN** 分别返回 400「货源已过期，不能上架。」与「指定司机可见的货源必须至少指定一位司机。」
- **WHEN** `targetStatus` 为暂停、置过期等其他值或未定义枚举、`rowVersion` 为空、货源不存在
- **THEN** 分别返回 400、404「货源不存在。」

#### Scenario: 并发冲突

- **GIVEN** 货源状态已被其他操作变更且并发令牌已变化
- **WHEN** 使用旧的 `rowVersion` 请求后台状态变更
- **THEN** 返回 409「数据已被其他操作修改，请刷新后重试。」，货源状态保持变更后结果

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

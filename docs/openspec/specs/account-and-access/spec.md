# 账户与身份认证规格

## Purpose

本模块负责个人用户账户、登录身份和登录会话管理，建立统一个人账户体系，为货主、司机和后台管理人员提供身份认证基础。同一个个人用户可以同时具备货主和司机业务身份。

涉及数据库表：DB01.Users、DB01.UserIdentities、DB01.UserSessions。

## Requirements

### Requirement: REQ-AUTH-001 用户账户

系统 MUST 支持个人用户账户。

用户账户至少具有用户主键、用户业务编号、昵称、头像、账户状态、创建时间、更新时间。

用户账户 MUST NOT 重复存储司机业务资料；司机姓名、证件等信息由司机业务模块维护。

#### Scenario: 创建个人用户

- **WHEN** 用户注册并提交昵称等账户信息
- **THEN** 系统创建用户账户记录并写入用户业务编号与账户状态
- **AND** 记录创建时间与更新时间

#### Scenario: 用户账户不承载司机资料

- **GIVEN** 已存在个人用户账户
- **WHEN** 该用户建立司机档案
- **THEN** 司机姓名与证件信息保存在司机业务模块
- **AND** 用户账户表不出现司机业务资料副本

### Requirement: REQ-AUTH-002 登录身份

系统 MUST 支持独立的登录身份凭证记录。登录身份 MUST 能够区分身份提供方 ProviderCode、身份应用范围 ProviderAppScope、身份值 IdentityValueHash，唯一维度为 ProviderCode + ProviderAppScope + IdentityValueHash。

ProviderAppScope MUST 非空。敏感身份值 MUST NOT 以明文作为普通查询字段。

#### Scenario: 登记登录身份

- **WHEN** 用户绑定手机号等登录身份
- **THEN** 系统按 ProviderCode、ProviderAppScope 与 IdentityValueHash 保存身份记录
- **AND** ProviderAppScope 取值非空

#### Scenario: 重复身份被拦截

- **GIVEN** 同一用户已登记相同 ProviderCode、ProviderAppScope 与身份值
- **WHEN** 再次登记完全相同的身份
- **THEN** 系统拒绝创建
- **AND** 既有身份记录保持唯一

### Requirement: REQ-AUTH-003 敏感信息保护

手机号等敏感值 MUST 加密保存。需要进行唯一查询或查重时，MUST 使用带密钥的 HMAC 摘要，MUST NOT 使用普通无密钥哈希替代 HMAC。

#### Scenario: 保存敏感值

- **WHEN** 用户保存手机号等敏感信息
- **THEN** 系统以密文形式存储该值
- **AND** 检索使用带密钥的 HMAC 摘要而非明文比较

### Requirement: REQ-AUTH-004 用户登录

系统 MUST 校验登录身份与登录密码（密码摘要通过 PBKDF2-HMAC-SHA256 带随机盐生成），两者均通过且账户状态允许后方可建立用户会话。密码缺失、密码错误或账号未设置密码时 MUST 拒绝登录且 MUST NOT 创建有效会话；密码错误与身份不存在 MUST 返回可读错误。后台登录 MUST 同样校验密码，密码校验通过后再校验后台权限。用户账户被禁用、注销或不满足登录条件时，MUST NOT 创建有效会话。

#### Scenario: 登录成功

- **GIVEN** 用户凭证（登录身份与密码）有效且账户状态允许登录
- **WHEN** 用户提交登录身份与密码
- **THEN** 系统校验密码摘要通过
- **AND** 系统建立用户会话

#### Scenario: 密码错误被拒绝

- **GIVEN** 用户已设置登录密码
- **WHEN** 用户以错误密码登录
- **THEN** 系统拒绝登录并返回「登录账号或密码错误。」
- **AND** 不创建有效会话

#### Scenario: 密码缺失被拒绝

- **WHEN** 登录请求未提供密码或密码为空
- **THEN** 系统拒绝登录并返回可读错误
- **AND** 不创建有效会话

#### Scenario: 账户被禁用时登录

- **GIVEN** 用户账户已被禁用
- **WHEN** 用户提交有效凭证登录
- **THEN** 系统拒绝登录
- **AND** 不创建有效会话

#### Scenario: 后台登录密码校验

- **GIVEN** 用户具备后台管理权限
- **WHEN** 该用户以正确密码调用后台登录
- **THEN** 系统校验密码通过后校验后台权限并建立会话
- **WHEN** 该用户以错误密码调用后台登录
- **THEN** 系统拒绝登录
- **AND** 不校验后台权限、不创建会话

### Requirement: REQ-AUTH-005 Refresh Token

系统 MUST 支持 Refresh Token，数据库 MUST 只保存 Token Hash，MUST NOT 保存明文 Token。

Refresh Token MUST 支持过期、主动退出、管理员撤销、Token 轮换、防重放和会话状态检查。

#### Scenario: 签发刷新令牌

- **WHEN** 用户完成登录
- **THEN** 系统签发 Refresh Token 并只保存其 Hash
- **AND** 数据库中不出现明文 Token

#### Scenario: 管理员撤销会话

- **WHEN** 管理员撤销某个用户的会话
- **THEN** 该会话立即失效
- **AND** 使用该会话令牌的后续刷新请求被拒绝

### Requirement: REQ-AUTH-006 会话轮换

Refresh Token 成功轮换后，原会话 MUST 进入失效或撤销状态，系统 MUST 创建新的会话记录，MUST 记录新旧会话之间的替换关系，旧 Token MUST NOT 再次使用，轮换操作 MUST 具备并发保护。

UserSessions.ReplacedBySessionId 自关联关系按 R3.1 数据库设计处理。

#### Scenario: 刷新并轮换

- **GIVEN** 用户持有有效的 Refresh Token
- **WHEN** 用户使用该令牌刷新
- **THEN** 系统将原会话置为失效或撤销状态
- **AND** 系统创建新会话并记录新旧替换关系

#### Scenario: 旧令牌重放

- **GIVEN** 某 Refresh Token 已成功轮换
- **WHEN** 再次使用该旧令牌刷新
- **THEN** 系统拒绝该请求
- **AND** 不创建额外会话

### Requirement: REQ-AUTH-007 用户退出

用户主动退出后，对应会话 MUST 被撤销。退出 MUST NOT 影响其他独立会话，除非明确执行全部会话退出操作。

#### Scenario: 单会话退出

- **GIVEN** 用户持有多个会话
- **WHEN** 用户主动退出当前会话
- **THEN** 当前会话被撤销
- **AND** 其他会话保持有效

#### Scenario: 全部会话退出

- **WHEN** 用户选择退出全部会话
- **THEN** 该用户全部会话被撤销
- **AND** 后续刷新请求全部被拒绝

### Requirement: REQ-AUTH-008 头像文件

Users.AvatarFileId 可以关联 DB13.FileRecords。文件访问 MUST 经过文件权限检查。由于 Users 和 FileRecords 存在关联顺序问题，建库时按既定方式处理外键创建。

#### Scenario: 访问头像文件

- **GIVEN** 用户头像指向 DB13.FileRecords 中的文件
- **WHEN** 用户请求访问该头像
- **THEN** 系统先执行文件权限检查
- **AND** 权限通过后才返回文件内容

### Requirement: REQ-AUTH-015 后台用户账户状态变更

系统 MUST 提供 `PUT /api/admin/users/{userId}/status` 后台用户账户状态变更接口，仅允许账户状态正常且持有 `RBAC_MANAGE` 权限的调用者访问；拒绝时 MUST 返回 403 并写入失败审计（`ModuleCode = RBAC`、`ActionCode = ACCESS_DENIED`、`ResourceType = USER`、`ActionResult = Failure`）。接口 MUST 支持禁用（2）、恢复正常（1）与代用户注销（3），MUST 校验 `rowVersion` 并发令牌；成功变更 MUST 刷新 `Users.UpdatedAt` 并写入 `USER_STATUS_CHANGE` 成功审计；禁用与注销 MUST 撤销目标用户全部未撤销会话。

#### Scenario: 禁用并恢复正常用户账户

- **GIVEN** 管理员持有 `RBAC_MANAGE` 权限，目标用户状态为正常且存在有效登录会话
- **WHEN** 调用 `PUT /api/admin/users/{userId}/status?targetStatus=2&rowVersion=...`
- **THEN** 返回 204，目标用户状态变为禁用、`UpdatedAt` 刷新
- **AND** 该用户全部未撤销会话被置为已撤销
- **AND** 写入一条 `RBAC` / `USER_STATUS_CHANGE` / `USER` 成功审计（`ActorType = PlatformAdmin`）
- **WHEN** 以新 `rowVersion` 调用 `targetStatus=1`
- **THEN** 返回 204，目标用户恢复为正常状态

#### Scenario: 代用户注销账户

- **GIVEN** 管理员持有 `RBAC_MANAGE` 权限，目标用户状态为正常或禁用且存在有效登录会话与登录身份绑定
- **WHEN** 调用 `PUT /api/admin/users/{userId}/status?targetStatus=3&rowVersion=...`
- **THEN** 返回 204，目标用户状态变为已注销、`UpdatedAt` 刷新
- **AND** 该用户全部未撤销会话被置为已撤销，登录身份绑定保留
- **AND** 写入一条 `RBAC` / `USER_STATUS_CHANGE` / `USER` 成功审计，摘要包含「后台注销用户账户」
- **GIVEN** 目标用户状态为已注销
- **WHEN** 再次调用 `targetStatus=3` 或 `targetStatus=1`
- **THEN** 返回 400「已注销用户不能变更状态。」
- **WHEN** 该用户持既有访问令牌请求受保护接口
- **THEN** 返回 401「账户已被禁用或注销。」
- **WHEN** 该用户提交登录或以原登录身份重新注册
- **THEN** 登录返回 400「当前账户已被禁用或注销，无法登录。」，注册返回 400「该登录身份已存在，不能重复注册。」

#### Scenario: 目标状态与当前一致时幂等返回

- **GIVEN** 目标用户当前状态为禁用
- **WHEN** 管理员再次调用 `targetStatus=2`
- **THEN** 返回 204，不刷新 `UpdatedAt`、不重复写入审计

#### Scenario: 禁止禁用或注销当前登录账户与已注销用户

- **GIVEN** 管理员尝试对自身账户调用 `targetStatus=2`
- **THEN** 返回 400「不能禁用当前登录的账户。」
- **GIVEN** 管理员尝试对自身账户调用 `targetStatus=3`
- **THEN** 返回 400「不能注销当前登录的账户。」
- **GIVEN** 目标用户状态为已注销
- **THEN** 返回 400「已注销用户不能变更状态。」
- **GIVEN** 目标用户不存在
- **THEN** 返回 404「用户不存在。」

#### Scenario: 无权限或操作人不可用

- **GIVEN** 调用者为平台审核员或普通用户（无 `RBAC_MANAGE`）
- **WHEN** 调用该接口
- **THEN** 返回 403「无权变更用户账户状态。」
- **AND** 写入一条 `ACCESS_DENIED` 失败审计（`ResourceId` 为目标用户 ID）
- **GIVEN** 调用者账户已禁用
- **THEN** 返回 400「操作人账户不可用。」

#### Scenario: 非法参数与并发冲突

- **GIVEN** 管理员已登录
- **WHEN** `targetStatus` 为非法枚举值
- **THEN** 返回 400
- **WHEN** `rowVersion` 为空
- **THEN** 返回 400
- **WHEN** `rowVersion` 已过期
- **THEN** 返回 409

#### Scenario: 禁用后令牌与登录立即失效

- **GIVEN** 某用户已被后台禁用
- **WHEN** 该用户携带既有访问令牌请求受保护接口
- **THEN** 返回 401「账户已被禁用或注销。」
- **WHEN** 该用户提交登录
- **THEN** 返回 400「当前账户已被禁用或注销，无法登录。」
- **WHEN** 管理员恢复其账户后重新登录
- **THEN** 登录成功

### Requirement: REQ-AUTH-016 微信登录

后端 MUST 提供匿名端点 `POST /api/auth/wechat/login`：接收小程序 `wx.login` 的 `code`（必填）与可选昵称，经微信 `jscode2session` 换取 `openid`，以 `ProviderCode=WECHAT`、`ProviderAppScope=CITYRELAY_MINI` 解析既有身份；身份存在且用户状态正常时 MUST 签发访问令牌与刷新令牌（响应结构与 `REQ-AUTH-004` 一致）；身份不存在时 MUST 自动创建用户与身份并签发令牌（密码字段以不可猜测随机值哈希填充）。微信 `AppId`/`AppSecret` MUST 经配置提供，缺失时 MUST 返回业务错误且不发起外呼。微信侧返回错误或账户状态非正常时 MUST 返回业务错误。审计口径与既有手机号密码登录通道保持一致（均不写审计日志）。既有手机号密码注册与登录接口语义 MUST 保持不变。

#### Scenario: 首次微信登录自动注册

- **GIVEN** 未配置微信身份的合法 `code`，微信侧返回有效 `openid`
- **WHEN** 客户端调用 `POST /api/auth/wechat/login`
- **THEN** 创建新用户（昵称取请求昵称或自动生成）与 `WECHAT`/`CITYRELAY_MINI` 身份，返回 `AuthTokenResponse`

#### Scenario: 二次微信登录返回同一用户

- **GIVEN** 同一 `openid` 已存在身份且用户状态正常
- **WHEN** 客户端再次调用该端点
- **THEN** 返回同一 `userId` 的新令牌对

#### Scenario: 未配置微信凭据

- **GIVEN** 配置缺失 `AppId` 或 `AppSecret`
- **WHEN** 调用该端点
- **THEN** 返回 400 业务错误且不发起对微信接口的外呼

### Requirement: REQ-AUTH-009 受保护接口的令牌校验与账户状态校验

除显式匿名的接口外，系统 MUST 要求请求携带有效访问令牌，并对令牌执行签名、签发方、接收方与有效期校验。

令牌校验参数 MUST 与令牌签发参数保持同一来源，签名算法 MUST 限定为 HS256，不得接受其他算法。

已认证请求 MUST 校验账户状态：账户被禁用或注销时，系统 MUST 拒绝该请求，且不得执行业务操作。

被禁用或注销账户持有的既有令牌 MUST 立即失效，不得等到令牌自然过期。

#### Scenario: 未携带令牌访问受保护接口

- GIVEN 用户尚未登录
- WHEN 客户端访问受保护接口
- THEN 系统返回未认证
- AND 不返回任何业务数据

#### Scenario: 携带有效令牌访问受保护接口

- GIVEN 用户已完成登录并持有有效访问令牌
- WHEN 客户端在请求中携带该令牌访问受保护接口
- THEN 系统校验通过
- AND 按令牌中的用户主键确定操作主体
- AND 不接受客户端传入的用户主键

#### Scenario: 账户被禁用后使用既有令牌

- GIVEN 用户持有有效访问令牌
- AND 账户随后被禁用
- WHEN 客户端继续使用该令牌访问受保护接口
- THEN 系统拒绝该请求
- AND 不执行业务操作

#### Scenario: 账户被注销后使用既有令牌

- GIVEN 用户持有有效访问令牌
- AND 账户随后被注销
- WHEN 客户端继续使用该令牌访问受保护接口
- THEN 系统拒绝该请求
- AND 不执行业务操作

#### Scenario: 令牌签名被篡改

- GIVEN 客户端持有访问令牌
- WHEN 客户端篡改令牌签名后发起请求
- THEN 系统拒绝该请求

#### Scenario: 令牌已过期

- GIVEN 访问令牌已超过有效期
- WHEN 客户端使用该令牌发起请求
- THEN 系统拒绝该请求

### Requirement: REQ-AUTH-010 登录身份绑定与解绑

系统 MUST 支持用户为既有账户绑定新的登录身份，绑定记录 MUST 保存身份提供方、应用范围、身份值密文与带密钥摘要。

同一身份提供方、应用范围与身份值摘要 MUST 只能绑定一个账户，重复绑定 MUST 被拒绝。

解绑 MUST 只影响被指定的登录身份，且 MUST 属于本人。

用户 MUST 至少保留一个可用的登录身份，解绑最后一个登录身份 MUST 被拒绝。

系统 MUST NOT 向客户端返回身份值密文或身份摘要。

#### Scenario: 绑定新的登录身份

- GIVEN 用户已登录
- WHEN 用户提交新的身份提供方、应用范围与身份值
- THEN 系统保存身份记录
- AND 身份值以密文保存
- AND 身份摘要在唯一维度上保持唯一

#### Scenario: 绑定已被占用的登录身份

- GIVEN 某身份已被一个用户绑定
- WHEN 另一个用户绑定完全相同的身份提供方、应用范围与身份值
- THEN 系统拒绝绑定
- AND 既有身份记录保持不变

#### Scenario: 解绑非最后一个登录身份

- GIVEN 用户拥有两个登录身份
- WHEN 用户解绑其中一个
- THEN 该身份绑定被移除
- AND 用户仍可使用剩余身份登录

#### Scenario: 解绑最后一个登录身份

- GIVEN 用户只拥有一个登录身份
- WHEN 用户尝试解绑该身份
- THEN 系统拒绝解绑
- AND 用户仍保留可登录的身份

### Requirement: REQ-AUTH-011 用户资料管理

系统 MUST 支持用户查询与修改本人账户资料，包括昵称与头像。

昵称 MUST 非空且长度不超过 50 个字符。

头像文件 MUST 存在、归属本人、分类为用户头像且状态可用，MUST NOT 引用他人文件或不可用文件。

用户 MUST NOT 修改他人资料。

#### Scenario: 查询本人资料

- GIVEN 用户已登录
- WHEN 用户查询本人资料
- THEN 系统返回用户业务编号、昵称、头像、账户状态与时间字段
- AND 不返回身份摘要或身份密文

#### Scenario: 修改昵称

- GIVEN 用户已登录
- WHEN 用户提交新的昵称
- THEN 系统更新昵称
- AND 记录更新时间

#### Scenario: 设置他人文件为头像

- GIVEN 用户甲上传了一个文件
- WHEN 用户乙尝试把该文件设置为自己的头像
- THEN 系统拒绝修改

### Requirement: REQ-AUTH-012 账户注销

系统 MUST 支持用户注销本人账户，注销后账户状态 MUST 变为已注销。

注销 MUST 撤销该用户的全部会话，注销后的账户 MUST NOT 登录或刷新令牌。

注销 MUST 保留登录身份绑定，以避免同一身份被用于注册重复账户。

已注销账户 MUST NOT 再次注销，业务历史数据 MUST NOT 因注销被删除。

#### Scenario: 注销账户

- GIVEN 用户账户处于正常状态
- WHEN 用户提交注销
- THEN 系统把账户状态置为已注销
- AND 撤销该用户的全部会话
- AND 保留登录身份绑定
- AND 保留既有业务历史

#### Scenario: 注销后登录

- GIVEN 用户账户已被注销
- WHEN 用户使用原身份尝试登录
- THEN 系统拒绝登录
- AND 不创建有效会话

#### Scenario: 重复注销

- GIVEN 用户账户已被注销
- WHEN 用户再次提交注销
- THEN 系统拒绝该操作

### Requirement: REQ-AUTH-017 后台管理专用登录

系统 MUST 提供后台管理专用登录接口 `POST /api/auth/admin/login`，请求体与响应结构分别沿用 `LoginRequest` 与 `AuthTokenResponse`，身份定位口径（`ProviderCode + ProviderAppScope + IdentityValueHash`）与普通登录一致。

除账户存在且状态正常外，该接口 MUST 要求账号至少通过一个启用状态的后台角色获得一个启用状态的权限（`UserRoles → Roles(IsEnabled=Enabled) → RolePermissions → Permissions(IsEnabled=true)`）。不满足时 MUST 返回 403 且 MUST NOT 创建登录会话或更新用户登录时间。普通登录接口 `POST /api/auth/login` 的行为 MUST 保持不变。

#### Scenario: 管理员通过后台登录接口登录

- **GIVEN** 账号状态正常且持有启用角色 `PLATFORM_ADMIN`（或 `PLATFORM_AUDITOR`）及对应启用权限
- **WHEN** 调用 `POST /api/auth/admin/login` 提交该账号的登录身份
- **THEN** 返回 200 与访问令牌、刷新令牌、用户信息
- **AND** 创建登录会话记录

#### Scenario: 无后台权限的普通账号被拒绝

- **GIVEN** 账号状态正常但未持有任何后台角色或有效权限
- **WHEN** 调用 `POST /api/auth/admin/login` 提交该账号的登录身份
- **THEN** 返回 403，提示当前账号不具备后台管理权限
- **AND** 不创建登录会话记录，不更新用户最后登录时间
- **AND** 该账号仍可通过 `POST /api/auth/login` 正常登录

#### Scenario: 账户不可用或身份不存在

- **GIVEN** 身份不存在，或账号处于禁用/注销状态
- **WHEN** 调用 `POST /api/auth/admin/login`
- **THEN** 返回 400 与明确错误信息
- **AND** 不创建登录会话记录

#### Scenario: 角色或权限失效后拒绝后台登录

- **GIVEN** 账号原本持有后台角色，但其全部启用角色被禁用，或其全部权限被禁用
- **WHEN** 调用 `POST /api/auth/admin/login`
- **THEN** 返回 403 且不签发令牌

#### Scenario: 普通登录入口不受影响

- **GIVEN** 管理员账号或普通账号
- **WHEN** 调用 `POST /api/auth/login`
- **THEN** 原有登录校验与令牌签发行为保持不变

### Requirement: REQ-AUTH-013 登录密码凭据与默认密码初始化

用户注册 MUST 设置登录密码，密码长度 MUST 为 6 至 64 个字符。密码 MUST 仅以单向摘要保存于 `Users.PasswordHash`（PBKDF2-HMAC-SHA256、随机盐、固定时间比较），MUST NOT 保存明文或可逆加密结果。历史未设置密码的账号 MUST 由启动幂等种子写入统一初始密码 `123456`（可通过配置项 `Security:DefaultUserPassword` 覆盖），已有密码的账号 MUST NOT 被覆盖。

#### Scenario: 注册必须设置密码

- **WHEN** 用户注册并提交符合长度要求的密码
- **THEN** 系统创建用户并保存密码摘要
- **AND** 数据库中不保存密码明文

#### Scenario: 注册密码不合规被拒绝

- **WHEN** 注册请求的密码为空或长度不在 6 至 64 个字符之间
- **THEN** 系统拒绝注册并返回可读错误
- **AND** 不创建用户记录

#### Scenario: 存量无密码账号初始化默认密码

- **GIVEN** 数据库中存在未设置密码的存量账号（如初始管理员）
- **WHEN** 应用启动并执行初始密码种子
- **THEN** 系统为该账号写入默认密码 `123456` 的摘要
- **AND** 已有密码的账号保持不变
- **AND** 再次启动不重复写入

#### Scenario: 默认密码可按配置覆盖

- **WHEN** 配置项 `Security:DefaultUserPassword`（环境变量 `Security__DefaultUserPassword`）非空
- **THEN** 初始密码种子使用该配置值而非 `123456`

### Requirement: REQ-AUTH-014 后台用户列表查询

系统 MUST 提供 `GET /api/admin/users` 后台用户列表接口，仅允许账户状态正常且持有 `RBAC_MANAGE` 权限的调用者访问；拒绝时 MUST 返回 403 并写入失败审计（`ModuleCode = RBAC`、`ActionCode = ACCESS_DENIED`、`ResourceType = USER`、`ActionResult = Failure`）。接口 MUST 支持分页、关键字搜索、账户状态筛选与白名单排序，非法参数 MUST 返回 400；列表项中的登录身份 MUST 仅返回脱敏值。

#### Scenario: 管理员查询用户列表

- **GIVEN** 管理员持有启用角色 `PLATFORM_ADMIN`（含 `RBAC_MANAGE` 权限），平台存在多个用户
- **WHEN** 调用 `GET /api/admin/users?pageNumber=1&pageSize=20`
- **THEN** 返回 200 与分页结果，包含用户总数与用户项
- **AND** 用户项包含用户 ID、用户编号、昵称、账户状态、脱敏登录身份、后台角色编码、注册时间、最近登录时间与更新时间
- **AND** 登录身份不返回明文、密文或摘要

#### Scenario: 按完整手机号精确检索用户

- **GIVEN** 某用户绑定登录身份手机号 `13911112222`
- **WHEN** 管理员以 `keyword=13911112222` 查询
- **THEN** 返回该用户且身份值展示为 `139****2222`
- **WHEN** 管理员以不完整片段 `1391111` 查询
- **THEN** 不因手机号命中该用户

#### Scenario: 按状态筛选与排序

- **GIVEN** 平台存在正常与禁用状态的用户
- **WHEN** 管理员按 `userStatus=2` 筛选并按 `createdAt` 排序
- **THEN** 仅返回禁用状态用户且按指定方向有序
- **AND** 未指定排序时默认按 `id desc` 排列

#### Scenario: 无权限或未认证访问被拒绝

- **GIVEN** 调用者为平台审核员或普通用户（无 `RBAC_MANAGE`）
- **WHEN** 调用 `GET /api/admin/users`
- **THEN** 返回 403「无权查询后台用户列表。」
- **AND** 写入一条失败审计记录
- **GIVEN** 调用者未携带有效令牌
- **WHEN** 调用 `GET /api/admin/users`
- **THEN** 返回 401

#### Scenario: 非法排序或分页参数

- **GIVEN** 管理员已登录
- **WHEN** 传入不在白名单的 `sortBy`（白名单：`id`、`userNo`、`nickname`、`userStatus`、`createdAt`、`lastLoginAt`、`updatedAt`）
- **THEN** 返回 400 与明确错误信息
- **WHEN** 传入超出范围的 `pageSize`（允许 1–100）或小于 1 的 `pageNumber`
- **THEN** 返回 400 与明确错误信息

## 业务约束

- 用户账户与登录身份分离。
- 一个用户可以拥有多个登录身份，但身份唯一性必须受到约束。
- 不能通过更换登录身份创建重复账户。
- 用户业务身份不等于后台 RBAC 角色。
- 禁用账户不得继续执行受保护业务操作。

## 安全要求

- 不存储明文 Refresh Token。
- 不记录密码明文。
- 不记录身份凭证明文。
- 不向客户端暴露身份 Hash。
- 令牌校验必须考虑过期和撤销。
- 敏感信息必须有访问控制。

## 验收标准

- 能够创建个人用户。
- 能够创建登录身份。
- 重复身份能够被唯一约束拦截。
- 能够完成登录。
- 能够创建 Refresh Token 会话。
- 能够刷新并轮换 Token。
- 旧 Token 无法重复使用。
- 能够主动退出。
- 被撤销的会话无法继续刷新。
- 头像文件只能通过授权方式访问。

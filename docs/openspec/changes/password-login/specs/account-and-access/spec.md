## MODIFIED Requirements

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

## ADDED Requirements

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

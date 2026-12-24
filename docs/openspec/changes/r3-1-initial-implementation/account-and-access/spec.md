## ADDED Requirements

### Requirement: 个人用户注册

系统 SHALL 支持个人用户创建平台账户，并为每个用户分配唯一的内部用户标识。

#### Scenario: 注册成功

- **WHEN** 用户提交符合注册规则的身份凭证及必要信息
- **THEN** 系统创建个人用户账户
- **AND** 创建对应的登录身份记录
- **AND** 返回注册成功结果

#### Scenario: 登录身份已存在

- **WHEN** 用户提交的登录身份已被其他账户使用
- **THEN** 系统拒绝创建重复身份
- **AND** 返回明确的业务错误

### Requirement: 用户登录

系统 SHALL 支持已注册用户通过有效登录身份完成身份认证。

#### Scenario: 登录成功

- **WHEN** 用户提交有效的登录凭证
- **THEN** 系统签发 JWT Access Token
- **AND** 创建 Refresh Token 会话
- **AND** 数据库仅保存 Refresh Token 的安全摘要，不保存明文 Token

#### Scenario: 登录凭证错误

- **WHEN** 用户提交错误或无效的登录凭证
- **THEN** 系统拒绝登录
- **AND** 不签发有效访问令牌

#### Scenario: 用户账户已禁用

- **WHEN** 用户账户处于禁用状态
- **THEN** 系统拒绝该用户登录
- **AND** 不允许该用户执行受保护的业务操作

### Requirement: Refresh Token 轮换

系统 SHALL 支持 Refresh Token 轮换、过期和撤销。

#### Scenario: 正常刷新

- **WHEN** 用户使用有效且未使用过的 Refresh Token 刷新会话
- **THEN** 系统签发新的访问令牌和 Refresh Token
- **AND** 原 Refresh Token 对应的会话被标记为已替换或撤销
- **AND** 新旧会话关系得到正确记录

#### Scenario: 使用已轮换 Token

- **WHEN** 用户再次使用已经被轮换的 Refresh Token
- **THEN** 系统拒绝本次刷新
- **AND** 按安全策略处理可能存在的 Token 重放风险

#### Scenario: 用户主动退出

- **WHEN** 用户主动退出当前会话
- **THEN** 系统撤销当前 Refresh Token 会话
- **AND** 被撤销的 Refresh Token 不得再次用于刷新

### Requirement: 用户与业务身份分离

系统 SHALL 将个人用户账户与货主、司机业务身份分离。

#### Scenario: 同一用户具有多种业务身份

- **WHEN** 一个个人用户同时拥有货主和司机资料
- **THEN** 系统允许其使用同一用户账户访问相应业务
- **AND** 不要求创建重复用户账户

#### Scenario: 用户身份不等同于后台角色

- **WHEN** 用户具有货主或司机业务身份
- **THEN** 系统不得自动将其认定为平台后台管理角色
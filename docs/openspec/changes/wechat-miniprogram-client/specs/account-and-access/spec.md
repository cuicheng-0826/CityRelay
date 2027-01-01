## ADDED Requirements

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

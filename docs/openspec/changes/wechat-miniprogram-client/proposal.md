# 变更提案：微信小程序客户端（双端核心流程）与微信登录

## 1. 变更背景

平台已有 Web 用户端与后台管理端（Vue 3），后端已具备货源发布/浏览、报价协商、成交记录、司机与车辆/证件管理等完整业务能力。移动场景下货主与司机依赖网页操作不便，需要提供微信小程序端承载双端核心流程。

用户确认（2027-01-01）：

1. 数据对接：小程序直接调用现有后端 API（`cityrelay-api`），与 Web 端数据实时互通，不改既有业务接口语义。
2. 首期范围：双端核心流程——货主（发布货源、我的货源、查看报价、确认成交、我的订单）与司机（货源大厅、报价、我的成交、司机档案、车辆与证件提交），含登录注册与个人中心。
3. 登录方式：微信一键登录为主、手机号+密码为辅；后端需新增微信登录支持。
4. 技术栈：原生小程序（WXML/WXSS/JS）。

## 2. 变更目标

1. 后端新增微信登录：`POST /api/auth/wechat/login`（`code` 换 openid，自动注册或登录，返回既有 `AuthTokenResponse`）；身份存储为 `ProviderCode=WECHAT`、`ProviderAppScope=CITYRELAY_MINI`，复用既有身份 HMAC/加密与用户会话体系；微信 AppId/AppSecret 走配置，未配置时返回业务错误；既有 `PHONE` provider 与 `/api/auth/login`、`/api/auth/register` 语义不变。
2. 新建原生小程序工程 `src/cityrelay-miniprogram`：请求层封装（Bearer 令牌、401 刷新重放、错误提示）、登录注册（微信一键 + 手机号密码）、货源大厅与详情、货主端核心流程、司机端核心流程、个人中心；页面结构与交互风格对齐既有业务语义（状态口径、审核开关提示、报价协商动作）。
3. 小程序不承载后台管理能力；管理员操作仍走 Web 后台。

## 3. 范围

### 3.1 包含

- 后端：`IWechatAuthService`/`WechatAuthService`（jscode2session 调用、openid 身份解析、自动注册）、`AuthController` 新端点、`Security:Wechat` 配置项、集成测试（mock jscode2session）。
- 小程序：原生工程（TabBar：货源大厅 / 发布 / 我的），页面见 `specs/miniprogram-client/spec.md`。

### 3.2 不包含

- 微信支付、虚拟支付、模板消息、订阅消息。
- 后台管理功能（已有 Web 端）。
- 不改既有业务接口语义、权限码与数据库结构（微信登录复用既有表，无新迁移）。

## 4. 影响

- 新增对外端点一个（匿名）；新增配置项 `Security:Wechat:AppId`/`AppSecret`（未配置时微信登录不可用，手机号密码登录不受影响）。
- 小程序为新增独立工程，不影响 Web 端构建与部署。

# 设计：微信小程序客户端与微信登录

## 1. 后端微信登录

### 1.1 端点与请求

- `POST /api/auth/wechat/login`（匿名）：请求 `{ code, nickname? }`；`code` 必填（≤512 字符）；`nickname` 可选（≤30 字符，取自小程序端用户资料，缺省自动生成「微信用户」+ 随机后缀）。
- 响应复用 `AuthTokenResponse`（`userId/userNo/nickname/accessToken/accessTokenExpiresAt/refreshToken/refreshTokenExpiresAt`）。
- 错误映射沿用既有约定：参数与业务错误 400（`InvalidOperationException`），账户禁用 400，配置缺失 400。

### 1.2 服务实现（`WechatAuthService`）

- 配置 `SecurityOptions.Wechat`（`AppId`、`AppSecret`，均可空）：任一缺失时抛「微信登录未配置」，不发起外呼。
- `HttpClient`（命名客户端 `wechat`，超时 10s）调用 `GET https://api.weixin.qq.com/sns/jscode2session`（`appid`、`secret`、`js_code`、`grant_type=authorization_code`）。
- 响应处理：`errcode` 非 0 或缺 `openid` 时按业务错误返回「微信登录失败」（不透出 secret 与原始报文）；`errcode=-1`（系统繁忙）透传提示。
- 身份解析：`IdentityValue = openid`，`IdentityValueHash = ComputeIdentityHmac(openid)`，`ProviderCode=WECHAT`、`ProviderAppScope=CITYRELAY_MINI`。
- 自动注册（身份不存在时）：串行化事务内防并发重复；`User` 的 `PasswordHash` 使用随机 32 字符密码哈希（该账户无法用密码登录，后续可绑定手机号身份补设密码）；`UserStatus=Normal`；`IdentityValueCiphertext = EncryptSensitive(openid)`；`IsVerified=true`。
- 登录（身份存在）：校验 `User.UserStatus=Normal`（禁用/注销拒绝），更新 `LastLoginAt`，`CreateSessionAndTokens` 签发（与 `AuthService` 一致：会话轮换、刷新令牌哈希存储）。
- 审计口径：与既有手机号密码登录通道一致（`AuthService` 不写审计日志），微信登录不新增审计码；无失败审计需求（配置缺失与微信侧错误均返回 400 业务错误，由请求方感知）。
- 新增用户级成交列表接口：`GET api/deals/mine`（`IFreightDealService.GetMyDealsAsync`，作为货主或司机参与的成交按时间倒序分页），供小程序「我的订单」页使用，Web 端亦可复用。

### 1.3 测试

- 集成测试以 `HttpMessageHandler` mock jscode2session（`WechatApiOptions` 注入 handler 或命名客户端替换）：覆盖首次登录自动注册、二次登录同一用户、错误 code 400、未配置 400、禁用账户拒绝。
- 既有 `PHONE` 全量测试回归，不改动。

## 2. 小程序工程

### 2.1 工程与请求层

- 原生工程 `src/cityrelay-miniprogram`（scaffold 生成基础文件后增量开发），`project.config.json` 指定 `appid` 占位（touristappid），开发期在开发者工具中替换。
- `utils/request.js`：封装 `wx.request`——`BASE_URL`（开发 `http://localhost:5237`，开发者工具勾选不校验合法域名；上线前替换为 HTTPS 域名）、自动附 `Authorization: Bearer <accessToken>`、401 时用 `refreshToken` 调 `/api/auth/refresh` 单飞重放（失败清登录态并跳登录页）、非 2xx 统一 `wx.showToast` 错误提示、`Promise` 化。
- `utils/token.js`：`wx.setStorageSync` 持久化 `accessToken/refreshToken/user`。
- `utils/api.js`：业务接口清单封装（auth/freight/quotation/deal/driver/vehicle/certificates/profile），DTO 对齐 Web 端 `types/models.ts`。

### 2.2 页面结构（双端核心流程）

- TabBar 三页：`pages/index/index`（货源大厅）、`pages/publish/publish`（发布货源，货主）、`pages/profile/profile`（我的）。
- 登录注册：`pages/auth/login`（微信一键登录按钮 + 手机号密码登录/注册切换）。
- 货源：`pages/freight/detail`（详情 + 司机报价入口 + 货主报价列表）、`pages/freight/mine`（我的货源管理，上下架/编辑）。
- 报价：`pages/quotation/submit`（司机报价）、`pages/quotation/list`（货主查看报价与确认成交）、协商动作（还价/接受/拒绝/撤回，按状态显示）。
- 成交：`pages/deal/mine`（我的订单）、`pages/deal/detail`（详情 + 历史记录 + 解除申请）。
- 司机端：`pages/driver/profile`（司机档案提交/编辑）、`pages/vehicle/list`（车辆列表）、`pages/vehicle/edit`（车辆提交）、`pages/vehicle/certificates`（车辆证件提交）、`pages/driver/certificates`（司机证件提交）。
- 个人中心：资料展示/昵称修改、身份入口分流（货主：发布/我的货源/收到的报价/我的订单；司机：报价/我的订单/档案/车辆/证件）、退出登录。
- 审核开关口径：司机/车辆/证件页读取对应 `toggle` 接口，关闭时提示「提交后自动审核通过」，开启时提示「需人工审核」；与 Web 端语义一致。

### 2.3 权限与状态口径

- 货主/司机能力按后端权限与角色判定（司机档案存在与否分流司机入口），前端仅控制入口显隐，真实授权由后端判定。
- 金额单位、地区编码、时间类型、货源状态等枚举口径与 Web 端 `types/enums.ts` 一致。

# tasks: wechat-miniprogram-client

## 1. 后端微信登录

- [x] 1.1 `SecurityOptions` 新增 `Wechat`（`AppId`/`AppSecret`），appsettings 与 docker-compose 环境变量补位
- [x] 1.2 新增 `IWechatAuthService`/`WechatAuthService`（jscode2session 调用、openid 身份解析、自动注册、登录签发、审计）
- [x] 1.3 `AuthController` 新增 `POST /api/auth/wechat/login`（匿名，400 错误映射）
- [x] 1.4 集成测试（mock jscode2session）：自动注册、二次登录、错误 code、未配置、禁用账户、审计

## 2. 小程序工程

- [x] 2.1 scaffold 原生工程 `src/cityrelay-miniprogram`，读取模板约定，配置占位 appid
- [x] 2.2 请求层与令牌存储（`utils/request.js`、`utils/token.js`、`utils/api.js`）
- [x] 2.3 登录注册页（微信一键 + 手机号密码登录/注册）
- [x] 2.4 TabBar 三页：货源大厅、发布货源、我的
- [x] 2.5 货源详情页（司机报价入口、货主报价列表与确认成交）
- [x] 2.6 我的货源管理（上下架/编辑）与我的订单（详情/历史/解除申请）
- [x] 2.7 司机端：司机档案、车辆列表与提交、车辆证件、司机证件（含审核开关提示）
- [x] 2.8 个人中心（资料/昵称/身份分流/退出）

## 3. 验证

- [x] 3.1 后端 `dotnet build` 0 错误 0 警告，定向集成测试通过（微信登录 6 项 + 认证回归 10 项，16/16）
- [x] 3.2 小程序基础校验通过并完成预览验证（静态校验：JSON 严格、页面文件齐全、JS 语法、require 引用、WXML 处理器绑定全部通过；应用卡预览 ok）
- [x] 3.3 容器重建与端到端验证（微信登录接口 400/成功链路、小程序源码文案断言）
- [x] 3.4 `openspec validate --all --strict` 通过

## 4. 文档

- [x] 4.1 同步 `README.md`、`docs/AI_HANDOFF_PROMPT.md`、`docs/openspec/docs/08-已知限制与待验证事项.md` 与项目日志
- [x] 4.2 应用卡交付（.genie，`wbapp_Pb8XDAz6XCZm74s8O4Hu9f`「城际物流小程序」，预览卡已创建）

# 设计：密码登录（password-login）

## 1. 数据模型与摘要格式

- `Users.PasswordHash VARBINARY(512) NULL`：可空以兼容历史账号；非空时保存 PBKDF2-HMAC-SHA256 摘要。
- 摘要定长 53 字节：`[1 字节版本=1][4 字节迭代次数 big-endian][16 字节随机盐][32 字节派生密钥]`；默认 100,000 次迭代；盐由 `RandomNumberGenerator.GetBytes(16)` 生成，每个账号独立。
- 校验使用 `CryptographicOperations.FixedTimeEquals` 做固定时间比较；版本不符、长度不符、迭代次数非正一律视为校验失败。
- 不保存明文，不使用可逆加密；日志、审计不写入密码或摘要内容。

## 2. 认证流程（`AuthService`）

- 注册（`RegisterAsync`）：
  1. 既有必填校验（Provider / Scope / Identity / Nickname）不变；
  2. 校验密码：非空、长度 6–64（失败抛 `InvalidOperationException`，控制器映射 400）；
  3. 在用户创建时写入 `PasswordHash = PasswordHasher.Hash(password)`；其余（身份唯一性、会话与令牌）不变。
- 登录 / 后台登录（`AuthenticateAsync`）：
  1. 密码为空直接拒绝（「请输入登录密码。」）；
  2. 按 Provider / Scope / IdentityValueHash 查身份，不存在报「登录身份不存在或凭证无效。」；
  3. `PasswordHasher.Verify` 校验失败（含账号未设置密码）报「登录账号或密码错误。」，不区分具体原因；
  4. 后续账户状态（禁用/注销拒绝）、后台权限校验（`AdminLoginAsync` 无有效权限 403）不变。

## 3. 存量账号初始密码

- 新增 `UserPasswordSeeder.SeedAsync(dbContext, configuredPassword, ct)`：
  - 默认密码取值：配置项 `Security:DefaultUserPassword`（环境变量 `Security__DefaultUserPassword`）非空时使用该值，否则使用 `123456`；
  - 查询 `Users` 中 `PasswordHash IS NULL` 的账号，逐个生成随机盐摘要并写回（同步更新 `UpdatedAt`）；
  - 已有密码（非空）的账号不处理，重复启动幂等（第二次执行处理 0 条）。
- `Program.cs` 在 RBAC 种子之后执行，失败仅记录错误日志、不阻断启动；写入条数大于 0 时记录信息日志（不输出密码）。

## 4. 前端

- 登录页（`LoginView.vue`、`AdminLoginView.vue`）：新增「密码」输入框（`type=password`、`show-password`），必填，随登录请求提交 `password`；错误提示更新为「登录失败，请检查账号与密码。」。
- 注册页（`RegisterView.vue`）：新增「密码」（6–64 位）与「确认密码」（自定义校验两次一致），随注册请求提交 `password`。
- `types/models.ts`：`RegisterRequest`、`LoginRequest` 增加 `password: string`。

## 5. 测试

- 单元测试（`PasswordHasherTests`，4 项）：摘要长度/版本、同密码不同盐、错误密码/空摘要/篡改摘要校验失败、空密码抛异常。
- 集成测试：
  - `AuthServiceIntegrationTests`：既有注册-登录-刷新-退出链路改为带密码；新增注册摘要非明文且可校验、注册密码不合规被拒绝且不建用户、登录密码错误/缺失/存量无密码账号被拒绝。
  - `AdminLoginIntegrationTests`：全部用例改为带密码；新增后台登录密码错误返回 400 可读错误。
  - `UserPasswordSeederTests`（2 项）：仅补齐无密码账号且已有密码不覆盖、第二次幂等；配置密码为空时回落 `123456`。

## 6. 已知边界

- 未做修改密码/找回密码/失败锁定；初始密码 `123456` 仅用于本地开发与初始管理员开通，生产部署前应通过 `Security__DefaultUserPassword` 指定强口令并尽快变更（修改密码功能待后续变更）。
- 旧客户端（未提交 `password`）调用登录/注册接口将收到 400。

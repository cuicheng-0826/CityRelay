# 密码登录（password-login）

## 背景

现网登录（普通端 `POST /api/auth/login`、后台 `POST /api/auth/admin/login`）仅校验登录身份（`ProviderCode` + `ProviderAppScope` + `IdentityValue`）是否存在，不校验任何用户口令，知道手机号/邮箱即可登录。需要改为密码登录：登录必须提供密码并通过校验；同时要求管理员账号默认密码为 `123456`，存量无密码账号可正常登录。

## 目标

1. `Users` 表新增可空列 `PasswordHash VARBINARY(512)` 保存密码的单向摘要（PBKDF2-HMAC-SHA256，带随机盐），不保存明文或可逆加密结果。
2. 注册接口必须设置密码（6–64 个字符），登录与后台登录接口必须校验密码；密码错误拒绝登录且返回可读错误。
3. 启动时为存量无密码账号写入统一初始密码 `123456`（仅首次，已有密码不覆盖）；密码值可通过 `Security:DefaultUserPassword`（环境变量 `Security__DefaultUserPassword`）覆盖。
4. 前端登录页（普通端与后台）、注册页增加密码输入（注册含确认密码）。

## 范围

### 数据库结构变更说明

- 经项目负责人批准的 R3.1 基线差异：`Users` 新增列 `PasswordHash VARBINARY(512) NULL`；表数量（25 张）、表名、其余列、约束与索引不变。
- EF 迁移 `20261231131429_AddUserPasswordHash`（仅 `AddColumn<byte[]>`，`Down` 为 `DropColumn`），模型快照同步，R3.1 建库脚本保持原样。

### 接口变更

| 接口 | 变更 |
| --- | --- |
| `POST /api/auth/register` | 请求体新增必填 `password`（6–64 字符）；响应不变 |
| `POST /api/auth/login` | 请求体新增必填 `password`；身份不存在、密码错误分别返回 400 可读错误 |
| `POST /api/auth/admin/login` | 同上，先校验密码再校验后台权限（无权限仍 403） |

### 范围外

- 不提供修改密码、忘记密码/验证码重置、登录失败锁定与限流（后续按需另立变更）。
- 不改变 Refresh Token、退出登录、会话轮换等既有机制。

## 影响

- 后端：`User` 实体、`UserConfiguration`、`AuthDtos`（`RegisterRequest` / `LoginRequest` 增加 `Password`）、`AuthService`、新增 `PasswordHasher`（Infrastructure.Security）与 `UserPasswordSeeder`（Infrastructure.Services.Auth）、`Program.cs` 启动种子、EF 迁移。
- 测试：认证集成测试更新并新增密码相关用例；新增 `UserPasswordSeeder` 集成测试与 `PasswordHasher` 单元测试。
- 前端：`types/models.ts`、`LoginView.vue`、`AdminLoginView.vue`、`RegisterView.vue`。
- 文档：`README.md`、`docs/AI_HANDOFF_PROMPT.md`、数据库文档（`01_Users.md`、`02-数据表字典.md`、`06-R3.1建库核验与差异报告.md`）、`docs/openspec/docs/08-已知限制与待验证事项.md`。

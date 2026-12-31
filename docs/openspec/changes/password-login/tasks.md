# 任务清单：密码登录

## 1. 数据模型与迁移

- [x] 1.1 `User` 实体新增 `PasswordHash`（`byte[]?`），`UserConfiguration` 映射为 `varbinary(512) NULL`。
- [x] 1.2 新增 `PasswordHasher`（PBKDF2-HMAC-SHA256，版本 + 迭代次数 + 16 字节盐 + 32 字节密钥，固定时间比较）。
- [x] 1.3 生成 EF 迁移 `20261231131429_AddUserPasswordHash`（仅 `Users.PasswordHash` 新增列），`has-pending-model-changes` 无待变更，R3.1 建库脚本未改动。

## 2. 认证服务与种子

- [x] 2.1 `RegisterRequest` / `LoginRequest` 增加 `Password`；注册校验密码（6–64 位）并保存摘要。
- [x] 2.2 登录与后台登录校验密码：缺失/错误/账号未设密码均拒绝；后台权限校验保持在密码校验之后。
- [x] 2.3 新增 `UserPasswordSeeder`：启动时为所有未设密码的存量账号写入初始密码 `123456`（可由 `Security:DefaultUserPassword` 覆盖，已有密码不覆盖、幂等）。
- [x] 2.4 `Program.cs` 在 RBAC 种子之后执行初始密码种子，失败记录日志不阻断启动。

## 3. 测试

- [x] 3.1 单元测试 `PasswordHasherTests` 4 项。
- [x] 3.2 更新 `AuthServiceIntegrationTests` 并新增密码摘要/密码不合规/登录密码错误与缺失用例。
- [x] 3.3 更新 `AdminLoginIntegrationTests` 并新增密码错误用例。
- [x] 3.4 新增 `UserPasswordSeederTests` 2 项。
- [x] 3.5 构建 0 错误 0 警告；单元测试与认证相关集成测试通过；全量集成测试通过。

## 4. 前端

- [x] 4.1 登录页（普通端、后台）新增密码输入并提交 `password`。
- [x] 4.2 注册页新增密码与确认密码（6–64 位、两次一致）。
- [x] 4.3 `vue-tsc --noEmit` 0 错误，`npm run build` 成功。

## 5. 验证与文档

- [x] 5.1 `openspec validate --all --strict` 通过。
- [x] 5.2 容器重建应用新迁移 `20261231131429_AddUserPasswordHash` 并为存量账号初始化密码；经 `http://localhost:8080` 端到端验证：管理员 `13800138000` 以 `123456` 登录普通端与后台成功、错误密码/缺失密码 400、存量普通用户 `13800138001` 以 `123456` 登录成功、注册带密码新用户并可登录。
- [x] 5.3 同步 `README.md`、`docs/AI_HANDOFF_PROMPT.md`、数据库文档与 `docs/openspec/docs/08-已知限制与待验证事项.md`。

## 6. 遗留

- 未提供修改密码、忘记密码、登录失败锁定/限流；生产环境应以 `Security__DefaultUserPassword` 覆盖初始密码。

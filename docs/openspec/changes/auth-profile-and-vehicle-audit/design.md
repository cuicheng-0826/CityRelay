
# 技术设计说明

## 1. 认证与授权管道

### 1.1 令牌签发与校验的单一来源

签发端为 `SecurityCryptoService.IssueAccessToken`，手写 HS256 JWT：

- 密钥字节：`Encoding.UTF8.GetBytes(SecurityOptions.JwtSigningKey)`
- 算法：HS256
- 声明：`sub`（用户主键字符串）、`userNo`、`nickname`、`iss`、`aud`、`iat`、`exp`

校验端必须使用完全一致的参数，否则登录成功但所有受保护接口返回 401。
为此把校验参数收敛到 `JwtTokenValidationFactory.Create(SecurityOptions)`，
`Program.cs` 与集成测试共用同一实现，避免两处参数漂移。

要点：

- `MapInboundClaims = false`：不改写 `sub` 声明名，`CurrentUserContext` 直接按 `sub` 读取；
  同时兼容 `ClaimTypes.NameIdentifier` 作为兜底。
- `ValidAlgorithms = [SecurityAlgorithms.HmacSha256]`：禁止算法混淆。
- `ClockSkew = 1 分钟`：容忍多节点时钟偏差。
- `RequireHttpsMetadata` 在非开发环境为 `true`。

### 1.2 授权策略

`AuthorizationOptions.FallbackPolicy` 要求已认证用户，因此新增接口默认受保护，
无需逐个标注 `[Authorize]`。注册、登录、刷新与健康检查显式标注 `[AllowAnonymous]`。

### 1.3 账户状态校验中间件

JWT 无状态，签发后在过期前一直有效。基线业务约束要求
"禁用账户不得继续执行受保护业务操作"，因此增加 `AccountStatusMiddleware`：

- 已认证请求按用户主键查询 `Users.UserStatus`（主键唯一索引单行查询）。
- 账户非 `Normal` 或不存在时返回 401。
- 标注 `[AllowAnonymous]` 的端点跳过该校验，
  避免"注销后重新登录"被既有令牌拦截而返回 401 而非凭证错误。

该中间件每请求一次数据库访问，属于本阶段为满足规范而付出的确定性成本；
后续如引入缓存，必须以账户状态变更为准失效。

### 1.4 调用者身份

`CurrentUserContext` 从 `HttpContext.User` 解析 `sub`。
控制器一律以令牌中的用户主键作为操作主体，不接受客户端传入的用户主键；
退出登录的 `UserId` 由控制器用令牌覆盖。

## 2. 车辆资料审核

### 2.1 状态流转

`Vehicles.AuditStatus`：未提交 → 待审核 → 通过 / 拒绝 → （拒绝后）重新提交 → 待审核。

对应 `VehicleAuditRecords.AuditAction`：

| 动作 | AuditAction | OperatorType |
| --- | --- | --- |
| 提交 | 1 Submitted | 1 普通用户 |
| 通过 | 2 Approved | 2 平台后台管理员 |
| 拒绝 | 3 Rejected | 2 平台后台管理员 |
| 重新提交 | 4 Resubmitted | 1 普通用户 |

### 2.2 事务与并发

车辆主表状态更新与审核历史新增在同一事务内提交（对齐 REQ-DV-018）。
客户端提交 `RowVersion`，服务端将其设为原值作为并发检查基准，
版本不一致时由 EF Core 抛出 `DbUpdateConcurrencyException`。

### 2.3 权限边界

审核人必须存在且账户为正常状态。**后台角色权限判定尚未实现**：
`Roles`/`Permissions` 尚无内置数据，RBAC 服务属于后续工作，
当前审核接口的越权风险由"审核人账户有效"这一最低限度校验覆盖，
必须在 RBAC 服务落地后补充权限判定并新增对应测试。

## 3. 登录身份、资料与注销

### 3.1 绑定

- 身份值使用带密钥 HMAC-SHA256 生成摘要用于查重，明文以 AES-256-GCM 加密保存。
- 唯一维度 `(ProviderCode, ProviderAppScope, IdentityValueHash)`，
  由数据库唯一约束 `UQ_UserIdentities_ProviderScopeHash` 兜底并发写入。
- 事务隔离级别 `Serializable`。

### 3.2 解绑

解绑删除绑定记录（`UserIdentities` 只保存当前绑定，不是业务历史）。
约束：用户必须至少保留一个登录身份，否则拒绝解绑。

### 3.3 资料

- 昵称长度上限 50，与基线 `NVARCHAR(50)` 一致。
- 头像文件必须存在、归属本人、分类为用户头像且状态可用。

### 3.4 注销

注销把 `Users.UserStatus` 置为已注销，并撤销全部会话。
**登录身份绑定必须保留**：若随注销一并删除，同一身份即可被再次注册为新账户，
违反"不能通过更换登录身份创建重复账户"的业务约束。

## 4. 枚举统一

新增枚举一律以 `byte` 为底层类型，使 EF Core 直接映射为 `TINYINT`，
与 R3.1 基线列类型一致，无需值转换器。

`Roles.IsEnabled` 基线为 `BIT`，实体改为 `BackendRoleStatus` 后需要显式值转换器：

```csharp
.HasConversion(
    status => status == BackendRoleStatus.Enabled,
    enabled => enabled ? BackendRoleStatus.Enabled : BackendRoleStatus.Disabled)
```

注意：`HasConversion<bool>()` 在 EF Core 10 上不能为枚举属性选出转换器，
会抛出"provider does not support this type"，必须显式提供转换委托。

## 5. 数据库验证

- `dotnet ef migrations has-pending-model-changes`：无待变更，迁移与当前模型一致。
- `dotnet ef database update` 在空库上应用 `20261230091620_InitialCreate` 成功。
- `docs/database/sql/03_EF模型与基线结构比对.sql`：模型库与迁移库对
  `CityRelay_R31_Verify` 的表/列/外键/索引/CHECK 差异均为 0。
- `docs/database/sql/02_建库后结构核验.sql`：25 张表全部通过。

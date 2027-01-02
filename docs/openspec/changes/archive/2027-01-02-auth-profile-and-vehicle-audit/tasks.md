# 任务清单

> 勾选状态以真实代码与实际执行的构建/测试结果为准。最近更新：2026-12-30（第二项工作：认证管道、车辆资料审核、枚举统一、凭证绑定与资料管理）。

## 1. 认证与授权管道

- [x] 把 JWT 令牌校验参数收敛到 `JwtTokenValidationFactory`，签发端与校验端共用同一来源。
- [x] 在 `Program.cs` 接入 JWT Bearer 认证中间件，校验签名、签发方、接收方与有效期，限定 HS256。
- [x] 配置默认授权策略（`FallbackPolicy` 要求已认证用户）。
- [x] 注册、登录、刷新与健康检查显式标注 `[AllowAnonymous]`。
- [x] 新增 `AccountStatusMiddleware`：禁用或注销账户的既有令牌立即失效；匿名端点跳过校验。
- [x] 新增 `CurrentUserContext`，控制器一律以令牌中的用户主键作为操作主体。
- [x] 退出登录接口改为使用令牌中的用户主键，不再接受客户端传入的用户主键。
- [x] 新增 `SecurityOptionsValidator`：密钥长度、必填项与非开发环境禁用内置默认密钥。
- [x] 清理 `WeatherForecastController` 与 `WeatherForecast` 模板残留。

## 2. 车辆资料审核

- [x] 实现 `IVehicleAuditService`：提交审核、通过、拒绝、待审核分页、审核历史。
- [x] 车辆状态更新与审核历史新增在同一事务内提交。
- [x] 提交与审核使用 `RowVersion` 做并发检查，版本不一致时抛出 `DbUpdateConcurrencyException`。
- [x] 拒绝审核时校验审核意见非空。
- [x] 重新提交与首次提交使用不同 `AuditAction` 记录。
- [x] 新增 `VehicleController`（新增、修改、详情、分页、状态变更、提交审核、审核历史）。
- [x] 新增 `VehicleAuditController`（待审核列表、通过、拒绝）。
- [x] 新增 `CityRelayControllerBase` 统一把服务层异常映射为 HTTP 状态码。

## 3. 枚举统一

- [x] 补建账户状态、后台角色状态、司机证件类型与状态、车辆授权类型、报价操作人类型、文件存储提供方、文件分类、文件状态、审核动作、审核操作人类型、审计操作结果共 12 个枚举。
- [x] 枚举统一以 `byte` 为底层类型，库结构仍为 `TINYINT`。
- [x] `Roles.IsEnabled` 保持 `BIT`，实体改用 `BackendRoleStatus` 并配置显式值转换器。
- [x] 与 R3.1 建库脚本 CHECK 约束逐项核对取值一致性。

## 4. 登录身份、资料与注销

- [x] 实现 `IUserProfileService`：资料查询、资料修改、身份绑定、身份解绑、身份列表、账户注销。
- [x] 身份值以 AES-256-GCM 密文保存，摘要使用带密钥 HMAC-SHA256。
- [x] 身份绑定唯一性由服务层检查 + `UQ_UserIdentities_ProviderScopeHash` 兜底。
- [x] 解绑最后一个登录身份时拒绝操作。
- [x] 头像文件校验存在性、归属、分类与状态。
- [x] 账户注销保留登录身份绑定并撤销全部会话。
- [x] 新增 `UserProfileController`（资料查询与修改、身份绑定与解绑、账户注销）。

## 5. 测试与验证

- [x] `JwtTokenTests`：签发与校验一致性、签名篡改、密钥不一致、签发方/接收方不一致、过期令牌、主体解析。
- [x] `JwtAuthenticationPipelineTests`：未带令牌 401、匿名端点 200、合法令牌访问受保护接口、非法令牌 401、账户禁用后 401、账户注销后 401 且无法登录。
- [x] `VehicleAuditServiceTests`：提交与通过、拒绝与重新提交、拒绝缺少意见、重复提交、版本过期、非车主提交、待审核分页、审核历史越权。
- [x] `UserProfileServiceTests`：身份绑定与重复拦截、跨用户占用、解绑最后一个、解绑正常、资料修改、头像越权、注销与会话撤销。
- [x] `dotnet build CityRelay.sln --no-incremental`：0 错误 0 警告。
- [x] 单元测试 30/30、集成测试 85/85。
- [x] `dotnet ef migrations has-pending-model-changes`：无待变更。
- [x] `dotnet ef database update` 在空库上应用初始迁移成功。
- [x] `03_EF模型与基线结构比对.sql`：模型库与迁移库对 R3.1 基线差异为 0。
- [x] `02_建库后结构核验.sql`：25 张表全部通过。
- [ ] 补充变更归档：合并基线 `account-and-access` 与 `driver-and-vehicle` 规范。

## 6. 遗留与待确认

- [ ] 后台 RBAC 权限判定：审核接口当前只校验审核人账户有效性，
      角色权限服务落地后必须补充权限判定与对应测试。
- [ ] 确认 `FileRecords.FileCategory` 6—9 的业务语义，当前为 `Reserved6`—`Reserved9` 占位。
- [ ] 确认 `FileRecords.FileStatus = 3` 的业务语义，当前按"已归档"处理。
- [ ] 确认 `QuotationRecords.OperatorType` / `FreightDealRecords.OperatorType` 1—4 的业务语义。
- [ ] 司机审核服务与货源审核服务尚未实现，其枚举已就位。

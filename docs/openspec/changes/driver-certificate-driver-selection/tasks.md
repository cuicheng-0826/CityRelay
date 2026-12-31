# 任务清单：司机证件新增时选择所属司机

## 1. 后端查询接口

- [x] 1.1 `IDriverManagementService` 新增 `GetListByUserIdAsync(long userId, CancellationToken)`。
- [x] 1.2 `DriverManagementService.GetListByUserIdAsync` 返回本人全部司机档案（含已注销，按 `Id` 倒序最新在前）。
- [x] 1.3 `DriverController` 新增 `GET api/drivers/mine`。
- [x] 1.4 `dotnet ef migrations has-pending-model-changes` 无待变更（无结构变更）。

## 2. 集成测试

- [x] 2.1 `DriverManagementServiceTests` 新增 `GetListByUserIdAsync_ShouldReturnAllProfilesLatestFirst`（多档案含注销、最新在前）。
- [x] 2.2 `DriverManagementServiceTests` 新增 `GetListByUserIdAsync_ShouldReturnOnlyOwnProfiles`（无档案空列表、仅本人档案）。
- [x] 2.3 构建 0 错误 0 警告；司机模块集成测试通过；全量集成测试通过。

## 3. 前端

- [x] 3.1 `api/index.ts` 新增 `getMyDriversApi()`（`GET /api/drivers/mine`）。
- [x] 3.2 `DriverCertificatesView.vue` 头部新增「所属司机」下拉（本人全部档案、默认最新未注销、切换加载对应证件、已注销只读）。
- [x] 3.3 新增证件弹窗新增「所属司机」必选项（仅未注销档案），保存按所选 `driverId` 关联创建并在创建后切换到该档案。
- [x] 3.4 `vue-tsc --noEmit` 0 错误，`npm run build` 成功。

## 4. 验证与文档

- [x] 4.1 `openspec validate --all --strict` 通过。
- [x] 4.2 容器重建后经 `http://localhost:8080` 端到端验证：登录 → `GET api/drivers/mine` 返回多档案 → 按所选司机查询证件 → 为所选司机新增证件并按所选档案展示。
- [x] 4.3 同步 `README.md`、`docs/AI_HANDOFF_PROMPT.md`、`docs/openspec/docs/08-已知限制与待验证事项.md` 与项目日志。

## 5. 遗留

- 受过滤唯一索引约束，同一用户未注销档案最多一份，新增弹窗所属司机候选通常仅 1 项；多档案主要体现在已注销历史档案的只读查看。

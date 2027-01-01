# 任务清单

> 勾选状态以真实代码与实际执行的构建/测试结果为准。

## 1. 后端模型与接口

- [x] `AdminQueryModels` 新增 `AdminDriverCertificateQueryRequest`、`AdminDriverCertificateListItemDto`、`AdminDriverCertificatePageDto`。
- [x] `IAdminQueryService` 新增 `GetDriverCertificatesPageAsync`。

## 2. 后端服务与控制器

- [x] `AdminQueryService.GetDriverCertificatesPageAsync`：分页/枚举/排序白名单校验；`DRIVER_AUDIT` 权限校验（无权限写 `DRIVER`/`ACCESS_DENIED`/`DRIVER` 失败审计，摘要含 `DRIVER_AUDIT`）；司机姓名模糊、手机号 HMAC 精确匹配（部分号码返回空集）、状态与更新时间范围筛选；排序白名单与稳定次序；页内批量脱敏所属用户手机号。
- [x] `AdminController` 新增 `GET /api/admin/driver-certificates`。
- [x] `RbacRules` 中 `DRIVER_AUDIT` 说明补充「查询司机证件审核列表」（不新增权限码）。
- [x] `dotnet build CityRelay.sln`：0 错误 0 警告。

## 3. 前端

- [x] `types/models.ts` 新增 `AdminDriverCertificateListItemDto`、`AdminDriverCertificatePageDto`。
- [x] `api/index.ts` 新增 `getAdminDriverCertificatesApi`、`approveDriverCertificateAuditApi`、`rejectDriverCertificateAuditApi`。
- [x] 新增 `views/admin/DriverCertificateAuditPanel.vue`（筛选表单：姓名/手机号/状态/时间范围；列表含版本与状态标签、证件材料摘要；详情弹窗含审核记录区；通过/拒绝弹窗与拒绝必填意见；`rowVersion` 透传）。
- [x] `AdminAuditView.vue` 新增「司机证件审核」标签页（`DRIVER_AUDIT`）。
- [x] `npx vue-tsc --noEmit -p tsconfig.json`：0 错误。
- [x] `npm run build`：成功（14.26s）。

## 4. 测试

- [x] 新增 `Admin/DriverCertificateAuditQueryTests` 集成测试 10 项（列表字段与脱敏手机号、姓名模糊筛选、手机号精确匹配与部分号码空集、状态筛选、时间范围、无权限失败审计、操作人禁用、非法分页/状态/排序字段）。
- [x] 新增定向测试 10/10 通过；既有 `AdminQueryServiceTests` 12/12 回归通过；`CityRelay.UnitTests` 134/134 通过。

## 5. 容器与端到端验证

- [x] `dotnet publish` + `docker-compose build` + `docker-compose up -d` 重建并启动容器（`cityrelay-api`、`cityrelay-web` 均 `healthy`，`GET /health` 200）。
- [x] 端到端验证（真实容器，30 项实质断言全部通过）：管理员查询列表含刘飒遗留待审核证件与脱敏手机号（138****8000）；姓名模糊/状态/时间范围筛选；新注册司机完整手机号精确命中、部分号码空集；pageNumber=0、pageSize=101、非法状态、非法排序字段均 400；普通用户 403「无权查询司机证件审核列表。」；拒绝缺意见 400、带空白包裹意见拒绝 204（状态 4、意见去空白、审核人为管理员）；刘飒遗留证件审核通过 204（状态 3）；已拒绝再审核 400。脚本第 6 项断言为脚本自身恒假条件，已单独复核修正，非产品缺陷。
- [x] 全量集成测试回归通过：360/360 通过，0 失败 0 跳过（21m18s；较上轮 350 新增 10 项）。

## 6. OpenSpec 与文档

- [ ] 新增 `docs/openspec/changes/admin-driver-certificate-audit/`（proposal、design、tasks、spec delta：ADDED `REQ-DV-034`、`REQ-ADMIN-FE-014`）。
- [x] `openspec validate --all --strict` 全部通过（30 passed, 0 failed：9 个基线 spec + 21 个活跃变更）。
- [x] 更新 `README.md`、`docs/AI_HANDOFF_PROMPT.md`、`docs/openspec/docs/08-已知限制与待验证事项.md`、`.workbuddy/memory/2027-01-01.md`。
- [x] 清理本轮临时文件（`.workbuddy/tmp/integration-dcert.log`）。

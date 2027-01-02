# 前端工程（Vue 3）与核心业务主流程 任务清单

## 1. 工程骨架

- [x] 1.1 新建 `src/cityrelay-web/`：`package.json`、`vite.config.ts`（`/api`、`/health` 代理到 `http://localhost:5237`，支持 `CITYRELAY_API_TARGET` 覆盖）、`tsconfig.json`、`tsconfig.node.json`、`env.d.ts`、`index.html`、`.gitignore`。
- [x] 1.2 安装依赖（vue、vue-router、pinia、element-plus、@element-plus/icons-vue、axios、vite、@vitejs/plugin-vue、typescript、vue-tsc）。
- [x] 1.3 入口与样式：`main.ts`（Pinia、Router、Element Plus 中文语言包、图标全局注册）、`App.vue`、`styles/main.css`。

## 2. 类型与 API 封装

- [x] 2.1 `types/enums.ts`：与后端 `CityRelay.Domain.Enums` 一致的枚举常量与中文标签；开放上传分类 1—5；单位字典暂定选项（待后端确认）。
- [x] 2.2 `types/models.ts`：认证、用户资料、司机档案与证件、车辆、货源与附件/指定司机、报价、成交、文件 DTO 类型。
- [x] 2.3 `utils/token.ts`：令牌与用户摘要本地存储封装。
- [x] 2.4 `api/http.ts`：axios 实例、令牌注入、401 单飞刷新与请求重放、统一错误消息提取与提示、`silent` 静默请求、`downloadBlob`。
- [x] 2.5 `api/index.ts`：全部业务接口函数封装（认证、用户、司机与证件、车辆、货源与附件/指定司机、报价、成交、文件）。

## 3. 认证、路由与布局

- [x] 3.1 `stores/auth.ts`：登录/注册/退出、令牌与用户摘要、资料与司机档案加载、`isDriver` 判定。
- [x] 3.2 `router/index.ts`：路由表与守卫（未登录跳转登录并保留 `redirect`，已登录访问登录/注册页跳转工作台）、页面标题。
- [x] 3.3 `layouts/AppLayout.vue`：侧边菜单（按司机身份展示司机证件与货源浏览，后台管理占位子菜单）、顶栏用户下拉与退出。
- [x] 3.4 `LoginView`、`RegisterView`：登录方式（PHONE/EMAIL）、账号、昵称，`providerAppScope = CITYRELAY_WEB`。

## 4. 核心业务页面

- [x] 4.1 `HomeView`：欢迎、资料与司机档案概览、报价资格逐项判定、快捷入口。
- [x] 4.2 `ProfileView`：资料展示、修改昵称、头像上传与清除、登录身份绑定与解绑、注销账户。
- [x] 4.3 `DriverProfileView`：建立档案、修改姓名、提交审核、注销档案、审核历史。
- [x] 4.4 `DriverCertificatesView`：证件列表（含历史版本）、新增、修改、换发、提交审核；`FileUploadField` 上传正反面。
- [x] 4.5 `VehicleListView`、`VehicleDetailView`：分页列表、新增、修改、状态变更（禁用/恢复/注销）、提交审核、审核历史。
- [x] 4.6 `FreightMineView`、`FreightEditView`：我的货源分页与状态操作（暂停/恢复/下架）；发布与修改货源表单（数值单位配对、装货时间联动、定价联动、UTC 时间转换、`RowVersion`）。
- [x] 4.7 `FreightDetailView`：货源详情、提交审核、审核历史、收到的报价（接受/拒绝/发起议价）、成交记录、附件管理、指定司机名单。
- [x] 4.8 `FreightBrowseView`、`FreightBrowseDetailView`：货源浏览筛选与分页、详情（敏感字段按权限展示）、报价资格提示、提交报价（选择已审核通过的正常车辆）、我的报价列表。
- [x] 4.9 `QuotationDetailView`：报价详情、司机侧（修改金额/还价/接受货主议价/撤回）与货主侧（接受/发起议价/拒绝）操作、报价历史。
- [x] 4.10 `DealDetailView`：成交详情、成交历史、申请解除成交。
- [x] 4.11 `FileListView`：文件筛选分页、上传（分类 1—5）、下载、删除。
- [x] 4.12 `AdminPlaceholderView`、`NotFoundView`：后台管理占位说明与 404 页面。

## 5. 后端补齐

- [x] 5.1 `DriverAuditController` 新增 `POST api/driver-audits/{driverId}/submit` 与 `GET api/driver-audits/{driverId}/history`（复用既有服务，权限口径与车辆/货源审核接口一致）。
- [x] 5.2 `dotnet build src/CityRelay.WebApi/CityRelay.WebApi.csproj`：0 错误 0 警告。

## 6. 验证

- [x] 6.1 `npx vue-tsc --noEmit -p tsconfig.json`：0 错误。
- [x] 6.2 `npm run build`：类型检查与 Vite 构建成功。
- [x] 6.3 启动后端（http 5237）与前端开发服务器（5173）冒烟：首页 200、`/health` 经代理 200、`/api/vehicles` 与 `/api/rbac/roles` 未认证 401、空登录请求 400。
- [x] 6.4 `dotnet build CityRelay.sln --no-incremental`：0 错误 0 警告。
- [x] 6.5 单元测试全部通过（须带 `--settings src/CityRelay.IntegrationTests/.runsettings`）：130/130。
- [x] 6.6 集成测试全部通过：287/287（0 失败 0 跳过）。
- [x] 6.7 `openspec validate --all --strict` 通过（18/18：8 基线 spec + 10 变更）。
- [x] 6.8 `dotnet ef migrations has-pending-model-changes` 无待变更。

## 7. 文档同步

- [x] 7.1 `README.md`：新增前端工程说明、变更清单、能力清单、验证记录、待办清单。
- [x] 7.2 `docs/AI_HANDOFF_PROMPT.md`：工作顺序、已确认语义、测试基线。
- [x] 7.3 `docs/openspec/docs/08-已知限制与待验证事项.md`：前端工程进展与待完成项。
- [x] 7.4 `.workbuddy/memory/2026-12-31.md`：追加本阶段工作日志。

## 8. 遗留与待确认

- [ ] 后台审核、角色权限、系统配置、审计日志页面（占位页）。
- [ ] 当前用户权限码查询接口与按钮级可见性控制（当前仅按业务身份展示入口）。
- [ ] `Freights.WeightUnit`、`VolumeUnit`、`QuantityUnit` 字典取值裁定（前端暂按常见约定展示）。
- [ ] 前端单元测试/E2E 测试与 ESLint/Prettier 工具链。
- [ ] 生产部署方案（前后端同源静态托管或独立域名 + 网关）。

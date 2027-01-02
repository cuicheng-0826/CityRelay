# 变更提案：前端工程（Vue 3）与核心业务主流程

## 1. 变更背景

后端八个模块（认证与用户、司机与证件、车辆与审核、货源发布与浏览、报价与议价、撮合成交、文件与系统配置、审计日志）以及后台 RBAC 权限判定均已落地并通过自动化验证，但仓库 `src/` 下只有后端工程，缺少前端工程与页面，无法进行前后端联调与业务主流程演示。技术架构规范（`docs/openspec/docs/02-技术架构与开发规范.md` 第 1、8 节）已明确前端技术栈为 Vue 3 + TypeScript + Element Plus + Pinia + Vue Router。

## 2. 变更目标

1. 在 `src/cityrelay-web/` 建立独立前端工程（Vue 3 + TypeScript + Element Plus + Pinia + Vue Router + Vite）。
2. 建立统一 HTTP 客户端：令牌注入、401 自动刷新（单飞）、统一错误提示、文件下载（携带令牌）。
3. 建立认证页面（注册/登录/退出）、路由守卫与按业务身份展示的侧边菜单布局。
4. 落地核心业务主流程页面：个人资料与登录身份、司机档案与司机证件、车辆列表与详情、货源发布与修改、我的货源、货源浏览与详情、报价详情与议价、成交详情、文件列表。
5. 补齐后端司机资料审核控制器缺失的 `submit` 与 `history` 两个端点（服务层已实现，仅缺控制器暴露）。
6. 后台审核、RBAC、系统配置与审计日志页面以占位页呈现，后续阶段实现。

## 3. 范围

### 3.1 包含

- 前端工程：`package.json`、`vite.config.ts`、`tsconfig.json`、`tsconfig.node.json`、`env.d.ts`、`index.html`、`.gitignore`。
- `src/api/http.ts`：axios 实例、请求令牌注入、401 刷新单飞与重放、统一错误消息提取与提示、`silent` 静默请求、Blob 下载。
- `src/api/index.ts`：认证、用户资料、司机档案与证件、车辆、货源与附件/指定司机、报价与议价、成交、文件的全部接口封装。
- `src/types/enums.ts`、`src/types/models.ts`：领域枚举中文标签与后端 DTO 类型定义。
- `src/stores/auth.ts`：登录态、用户摘要、资料与司机档案加载。
- `src/router/index.ts`、`src/layouts/AppLayout.vue`：路由表、守卫、布局与菜单。
- 页面：`LoginView`、`RegisterView`、`HomeView`、`ProfileView`、`DriverProfileView`、`DriverCertificatesView`、`VehicleListView`、`VehicleDetailView`、`FreightMineView`、`FreightEditView`、`FreightDetailView`、`FreightBrowseView`、`FreightBrowseDetailView`、`QuotationDetailView`、`DealDetailView`、`FileListView`、`AdminPlaceholderView`、`NotFoundView`。
- 通用组件：`FileUploadField.vue`（上传并回传文件主键）。
- 后端：`DriverAuditController` 新增 `POST api/driver-audits/{driverId}/submit` 与 `GET api/driver-audits/{driverId}/history`。

### 3.2 不包含

- 后台审核、角色权限、系统配置、审计日志页面（占位页，后续阶段）。
- 当前用户权限码接口与按钮级权限控制；前端仅按业务身份展示入口，授权仍由后端执行。
- 修改后端 CORS 配置（开发环境使用 Vite 代理，生产环境前后端同源部署）。
- 修改数据库结构、EF 模型快照或 Migration。
- 重量/体积/数量单位字典的最终裁定（后端尚未确认，前端按常见约定暂定展示）。
- 前端自动化测试（单元/E2E）与代码检查工具链。

## 4. 影响

- 新增 `src/cityrelay-web/` 目录；`CityRelay.sln` 不包含前端工程（前端由 npm 独立管理）。
- 后端新增两个端点，不改变既有接口契约、数据库结构与权限判定逻辑。
- 现有集成测试、单元测试与 OpenSpec 基线规格不受影响。

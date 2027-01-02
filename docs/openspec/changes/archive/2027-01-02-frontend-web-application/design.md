# 变更设计：前端工程（Vue 3）与核心业务主流程

## 1. 技术选型与工程结构

- Vue 3（Composition API + `<script setup>`）、TypeScript、Element Plus（全量引入 + 中文语言包）、Pinia、Vue Router（HTML5 History）、axios、Vite 6。
- 目录结构：

```
src/cityrelay-web/
├── package.json
├── vite.config.ts          # /api 与 /health 代理到 http://localhost:5237（可由 CITYRELAY_API_TARGET 覆盖）
├── tsconfig.json / tsconfig.node.json
├── env.d.ts
├── index.html
└── src/
    ├── main.ts / App.vue / styles/main.css
    ├── api/http.ts         # axios 封装
    ├── api/index.ts        # 各模块接口函数
    ├── types/enums.ts      # 枚举常量与中文标签
    ├── types/models.ts     # 后端 DTO 类型
    ├── stores/auth.ts      # 认证与当前用户状态
    ├── router/index.ts     # 路由与守卫
    ├── layouts/AppLayout.vue
    ├── components/FileUploadField.vue
    ├── utils/token.ts / format.ts
    └── views/...           # 认证、工作台、个人资料、司机、车辆、货源、浏览、报价、成交、文件、后台占位、404
```

## 2. HTTP 封装与令牌处理

- 令牌统一由 `utils/token.ts` 读写 `localStorage`，`api/http.ts` 在请求拦截器注入 `Authorization: Bearer <accessToken>`。
- 响应拦截器遇到 401 且非认证端点、非重试请求时，使用裸 axios 调用 `/api/auth/refresh` 续期；刷新 Promise 单飞，并发 401 共享同一结果；成功后更新令牌并重放原请求（`_retry` 标记防止循环）。刷新失败清空令牌并跳转 `/login?redirect=...`。
- 错误消息提取优先读取响应体 `message`，Blob 响应异步解析文本；按状态码给出兜底文案（401/403/404/409/400/超时/无响应）。
- 统一提示由拦截器完成，登录/注册/刷新接口除外（由页面自行提示）；`silent` 配置用于「未建立司机档案返回 404」等正常业务态。
- 文件下载使用 `responseType: 'blob'` 并通过 `downloadBlob` 解析 `Content-Disposition` 文件名后触发浏览器保存，避免无鉴权 URL。

## 3. 认证与状态

- `useAuthStore`：`user`（本地摘要）、`profile`（用户资料）、`driver`（当前司机档案，未建档为 `null`）、`isAuthenticated`、`isDriver`。
- 登录/注册成功写入令牌与用户摘要并重置司机/资料状态；退出登录先调用后端退出接口，失败也清空本地状态。
- `loadDriver()` 使用静默请求判断是否已建立司机档案，供菜单与页面使用；后端仍执行真实授权。

## 4. 路由与布局

- 公开路由：`/login`、`/register`、404；其余路由位于 `AppLayout` 之下。
- 守卫：未登录访问受保护路由跳转登录页并携带 `redirect`；已登录访问登录/注册页跳转工作台。
- 侧边菜单：工作台、个人资料、司机档案、司机证件（仅司机）、我的车辆、我的货源、货源浏览（仅司机）、我的文件、后台管理（子菜单占位）。
- 后台路由 `/admin` 与 `/admin/:module` 统一由 `AdminPlaceholderView` 呈现占位说明，不调用后台管理接口。

## 5. 页面与接口映射

| 页面 | 主要接口 |
| --- | --- |
| 登录/注册 | `POST api/auth/login`、`POST api/auth/register` |
| 工作台 | `GET api/users/me`、`GET api/drivers/current`、`GET api/drivers/qualification` |
| 个人资料 | `GET/PUT api/users/me`、`GET/POST/DELETE api/users/me/identities`、`POST api/users/me/deactivate`、`POST api/files` |
| 司机档案 | `POST/GET/PUT api/drivers`、`PUT api/drivers/{id}/status`、`POST api/driver-audits/{id}/submit`、`GET api/driver-audits/{id}/history` |
| 司机证件 | `GET api/driver-certificates/drivers/{driverId}`、`POST api/driver-certificates/drivers/{driverId}`、`PUT api/driver-certificates/{id}`、`POST api/driver-certificates/{id}/versions`、`POST api/driver-certificates/{id}/audit` |
| 车辆 | `GET/POST api/vehicles`、`GET/PUT api/vehicles/{id}`、`PUT api/vehicles/{id}/status`、`POST api/vehicles/{id}/audit`、`GET api/vehicles/{id}/audit-history` |
| 我的货源 | `GET api/freights/mine`、`POST api/freights`、`GET/PUT api/freights/{id}`、`PUT api/freights/{id}/status`、`POST api/freight-audits/{id}/submit`、`GET api/freight-audits/{id}/history` |
| 货源详情（货主） | 报价列表与接受/拒绝/议价、`GET api/deals/by-freight/{id}`、附件与指定司机名单接口 |
| 货源浏览（司机） | `GET api/freight-browse`、`GET api/freight-browse/{id}`、`POST api/quotations`、`GET api/quotations/by-freight/{id}` |
| 报价详情 | `GET api/quotations/{id}`、`GET api/quotations/{id}/history`、修改金额/议价/还价/接受议价/接受/拒绝/撤回 |
| 成交详情 | `GET api/deals/{id}`、`GET api/deals/{id}/records`、`POST api/deals/{id}/close-request` |
| 我的文件 | `GET/POST api/files`、`GET api/files/{id}/content`、`DELETE api/files/{id}` |

## 6. 契约约定

- `RowVersion` 为 `byte[]` 的 base64 字符串，前端原样透传：请求体字段 `rowVersion`，查询参数 `rowVersion`（axios 负责 URL 编码）。列表项不含 `RowVersion` 时，操作前先读取详情获取最新令牌（如货源列表状态操作）。
- 时间：后端返回 UTC ISO 字符串，展示层统一按 UTC 解析后转为本地时间；提交时使用 `toUtcIso` 转为 UTC ISO。`DateOnly` 字段使用 `YYYY-MM-DD` 字符串。
- 枚举：后端输出数值，前端 `types/enums.ts` 维护与 `CityRelay.Domain.Enums` 一致的常量与中文标签。
- 单位字典：`WeightUnit`/`VolumeUnit`/`QuantityUnit` 后端尚未裁定字典取值，前端暂按常见约定（吨/千克、立方米/升、件/托/箱）展示，并在代码注释与 README 标注待确认。
- 报价/成交的货主身份判断：通过静默读取 `GET api/freights/{freightId}`（非发布人失败返回 null）与 `auth.driver.id === quotation.driverId` 判断司机身份。

## 7. 后端补齐端点

`DriverAuditController` 新增两个端点，复用既有服务方法，不改变服务逻辑：

- `POST api/driver-audits/{driverId}/submit`：请求体 `SubmitDriverAuditRequest`（`rowVersion`），调用 `IDriverAuditService.SubmitAsync(userId, driverId, request)`。
- `GET api/driver-audits/{driverId}/history`：调用 `IDriverAuditService.GetHistoryAsync(userId, driverId)`，返回 `null` 时 404。

## 8. 验证方式

- `npx vue-tsc --noEmit -p tsconfig.json`：类型检查通过（0 错误）。
- `npm run build`：类型检查 + Vite 构建成功，产物输出 `dist/`。
- 启动后端（http 5237）与前端开发服务器（5173）：首页返回 200，`/health` 经代理返回后端 `Healthy`，`/api/vehicles` 与 `/api/rbac/roles` 未认证返回 401，空登录请求返回 400。
- 后端 `dotnet build` 0 错误 0 警告；既有单元测试与集成测试基线不受影响（另行复跑确认）。

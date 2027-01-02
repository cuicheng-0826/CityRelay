# frontend-web Specification

## Purpose

前端工程（`src/cityrelay-web`）的技术栈、统一请求与认证、路由守卫、核心业务主流程页面及后台管理页面规范。

## Requirements

### Requirement: REQ-FE-001 前端工程与技术栈

仓库 MUST 在 `src/cityrelay-web/` 提供独立前端工程，采用 Vue 3、TypeScript、Element Plus、Pinia、Vue Router 与 Vite 构建。前端 MUST 通过统一 HTTP 客户端访问 `/api` 下的后端接口；开发环境 MUST 由 Vite 代理转发到后端（默认 `http://localhost:5237`），后端 MUST NOT 为前端单独开放 CORS。

#### Scenario: 生产构建通过

- **WHEN** 在 `src/cityrelay-web` 执行 `npm run build`
- **THEN** TypeScript 类型检查与 Vite 构建均成功，产物输出到 `dist/`

#### Scenario: 开发代理转发

- **GIVEN** 后端在 `http://localhost:5237` 运行
- **WHEN** 前端开发服务器接收 `/api` 或 `/health` 请求
- **THEN** 请求被代理到后端并返回后端响应

### Requirement: REQ-FE-002 认证与令牌处理

前端 MUST 提供注册、登录与退出登录页面，登录身份字段为 `providerCode`、`providerAppScope`、`identityValue`（注册额外包含 `nickname`）。令牌 MUST 统一封装存储；请求 MUST 携带 `Authorization: Bearer <accessToken>`；访问令牌失效（401）时 MUST 使用刷新令牌续期并重放原请求，并发 401 MUST 只发起一次刷新；刷新失败 MUST 清除本地令牌并跳转登录页。

#### Scenario: 登录成功保存令牌

- **GIVEN** 用户在登录页填写合法的登录方式与账号
- **WHEN** 登录接口返回令牌
- **THEN** 前端保存访问令牌与刷新令牌并进入工作台

#### Scenario: 访问令牌过期自动续期

- **GIVEN** 本地访问令牌已过期且刷新令牌有效
- **WHEN** 业务接口返回 401
- **THEN** 前端调用刷新接口更新令牌并重放原请求
- **AND** 多个并发 401 请求共享同一次刷新结果

#### Scenario: 刷新失败回到登录页

- **GIVEN** 刷新令牌无效或已过期
- **WHEN** 业务接口返回 401
- **THEN** 前端清除本地令牌并跳转到登录页

### Requirement: REQ-FE-003 路由守卫与功能入口

前端 MUST 通过路由守卫保护业务页面：未登录访问受保护路由 MUST 跳转登录页并保留原始地址，已登录访问登录页或注册页 MUST 跳转工作台。侧边菜单 MUST 按用户业务身份展示入口（建立司机档案后才展示司机证件与货源浏览），后端仍 MUST 执行真实授权。

#### Scenario: 未登录被拦截

- **GIVEN** 本地没有有效访问令牌
- **WHEN** 用户访问 `/freights`
- **THEN** 页面跳转到 `/login` 且登录后回到 `/freights`

#### Scenario: 司机入口按档案展示

- **GIVEN** 当前用户尚未建立司机档案
- **WHEN** 打开侧边菜单
- **THEN** 不展示「司机证件」与「货源浏览」入口

### Requirement: REQ-FE-004 核心业务主流程页面

前端 MUST 提供一期核心业务主流程页面：个人资料与登录身份、司机档案与司机证件、车辆列表与详情、货源发布与修改、我的货源、货源浏览与详情、报价提交与详情、成交详情、文件列表。写操作 MUST 使用后端返回的 `RowVersion` 或对应业务版本作为并发令牌原样回传。

#### Scenario: 司机主流程可完成

- **GIVEN** 用户已登录且已建立司机档案
- **WHEN** 用户依次维护证件、提交司机审核、新增车辆并提交审核、浏览货源并提交报价
- **THEN** 每一步调用对应后端接口并刷新页面状态

#### Scenario: 货主主流程可完成

- **GIVEN** 用户已登录
- **WHEN** 用户发布货源草稿、自行上架、查看收到的报价并接受报价
- **THEN** 货源状态与报价状态按后端返回更新
- **AND** 接受报价后可查看成交记录

### Requirement: REQ-FE-005 统一错误处理

前端 MUST 统一处理后端错误响应：提取 `message` 字段并向用户提示；并发冲突（409）MUST 提示刷新后重试；登录相关接口的错误由页面自行提示，不得重复提示；无权限（403）MUST 展示后端返回的拒绝原因。

#### Scenario: 后端返回业务错误

- **GIVEN** 后端返回 400 且响应体包含 `message`
- **WHEN** 页面调用该接口失败
- **THEN** 页面提示该 `message` 内容

#### Scenario: 乐观并发冲突

- **GIVEN** 记录已被其他操作修改导致 `RowVersion` 过期
- **WHEN** 提交写操作返回 409
- **THEN** 页面提示数据已被修改并引导刷新后重试

### Requirement: REQ-FE-006 文件上传与下载

前端 MUST 以 `multipart/form-data` 上传文件（字段 `file` 与 `fileCategory`），文件分类 MUST 只允许 1—5 中的开放分类。文件内容下载 MUST 通过携带令牌的请求获取，MUST NOT 直接暴露无鉴权的内容地址。

#### Scenario: 上传头像

- **GIVEN** 用户已登录
- **WHEN** 用户选择图片作为头像
- **THEN** 前端以分类 1（用户头像）上传并调用资料修改接口保存头像文件 ID

#### Scenario: 下载附件

- **GIVEN** 用户有权访问某个文件
- **WHEN** 用户点击下载
- **THEN** 前端携带令牌请求文件内容并触发浏览器保存

### Requirement: REQ-FE-007 司机审核提交与历史接口

后端 MUST 为司机资料审核补齐 `POST /api/driver-audits/{driverId}/submit` 与 `GET /api/driver-audits/{driverId}/history` 两个端点，分别调用既有服务完成本人提交审核与审核历史查询，权限口径与车辆审核接口保持一致。

#### Scenario: 本人提交司机审核

- **GIVEN** 司机档案处于未提交或已拒绝状态
- **WHEN** 本人提交当前 `RowVersion` 调用提交审核接口
- **THEN** 档案审核状态变为待审核并返回 204

#### Scenario: 查询本人审核历史

- **GIVEN** 司机档案属于当前用户
- **WHEN** 调用审核历史接口
- **THEN** 返回该档案的审核记录列表
- **AND** 非本人调用返回 404

### Requirement: REQ-FE-008 后台管理页面范围

本次前端交付 MUST NOT 包含后台审核、角色权限、系统配置与审计日志页面，这些入口 MUST 以占位页提示后续实现。前端 MUST NOT 依赖当前用户权限码接口进行按钮级控制。

#### Scenario: 访问后台占位页

- **WHEN** 已登录用户访问 `/admin/audits` 等后台路由
- **THEN** 页面展示占位说明，不调用后台管理接口

# deployment Specification

## Purpose

本地容器化部署规范：后端 API 运行镜像、前端 Nginx 静态托管与反向代理、docker-compose 编排与环境配置。

## Requirements

### Requirement: REQ-DEPLOY-001 后端容器镜像

仓库 MUST 在 `src/CityRelay.WebApi/Dockerfile` 提供运行镜像定义：基于 `mcr.microsoft.com/dotnet/aspnet:10.0`，复制宿主机 `dotnet publish src/CityRelay.WebApi/CityRelay.WebApi.csproj -c Release -o publish` 生成的发布产物，镜像内 MUST NOT 包含 SDK、源码与测试工程。镜像 MUST 以非 root 用户运行，MUST 监听 `http://+:8080`，`/app/file-storage` MUST 可写。宿主机发布目录 `publish/` 与构建上下文 MUST 被 `.gitignore` 与 `.dockerignore` 正确处理。

#### Scenario: 发布并构建镜像成功

- **WHEN** 在仓库根目录执行 `dotnet publish src/CityRelay.WebApi/CityRelay.WebApi.csproj -c Release -o publish` 与 `docker-compose build`
- **THEN** 镜像 `cityrelay-api:local` 构建成功，构建上下文只包含 `publish/` 发布产物

#### Scenario: 非 root 运行

- **WHEN** 启动后端容器
- **THEN** 进程以镜像内创建的 `cityrelay` 非 root 用户运行，可写入 `/app/file-storage`

### Requirement: REQ-DEPLOY-002 本地编排与配置注入

仓库 MUST 在根目录提供 `docker-compose.yml`，定义 `cityrelay-api` 服务：映射宿主机 `5237` 到容器 `8080`，通过 `env_file` 读取 `.env` 注入连接串与安全密钥，将文件存储挂载为命名卷，并配置容器健康检查。仓库 MUST 提供 `.env.example` 模板；`.env` 与 `.env.*`（`.env.example` 除外）MUST 被 `.gitignore` 与 `.dockerignore` 忽略。

#### Scenario: 启动参数生效

- **GIVEN** 已按 `.env.example` 填写 `.env`
- **WHEN** 执行 `docker-compose up -d`
- **THEN** 容器以 `Production` 环境运行，连接串、安全密钥与可选 `Rbac__BootstrapAdminUserIds` 均从环境变量读取
- **AND** 数据库连接串中的主机名可由宿主机解析（`host.docker.internal`）

#### Scenario: 敏感配置不入库

- **WHEN** 执行 `git status` 与镜像构建
- **THEN** `.env` 不被版本控制跟踪，也不进入镜像构建上下文

### Requirement: REQ-DEPLOY-003 可配置的启动数据库迁移

应用 MUST 支持配置项 `Database:ApplyMigrationsOnStartup`（默认 `false`）：为 `true` 时 MUST 在 RBAC 种子数据写入之前应用挂起的 EF Core 迁移；迁移失败 MUST 终止启动并记录错误日志。默认关闭时 MUST NOT 改变开发与测试环境的启动行为。

#### Scenario: 开启迁移时自动建库

- **GIVEN** `Database__ApplyMigrationsOnStartup=true` 且目标数据库为空
- **WHEN** 应用启动
- **THEN** 应用先创建并迁移数据库，再执行 RBAC 种子数据写入
- **AND** `/health` 返回 `Healthy`

#### Scenario: 默认关闭不影响既有行为

- **GIVEN** 未配置 `Database:ApplyMigrationsOnStartup`
- **WHEN** 应用启动
- **THEN** 应用不执行数据库迁移，既有开发与集成测试行为保持不变

### Requirement: REQ-DEPLOY-004 容器化运行验证

容器启动后 MUST 能通过宿主机端口访问健康检查与受保护接口；RBAC 种子 MUST 幂等生效，具备权限的管理员 MUST 可访问后台管理接口。

#### Scenario: 健康检查与鉴权

- **WHEN** 请求 `GET http://localhost:5237/health`
- **THEN** 返回 `200` 且状态为 `Healthy`

#### Scenario: 未认证访问受保护接口

- **WHEN** 未携带令牌请求 `GET http://localhost:5237/api/vehicles`
- **THEN** 返回 `401`

#### Scenario: 管理员可访问 RBAC 管理接口

- **GIVEN** 已注册用户并配置 `Rbac__BootstrapAdminUserIds` 指向该用户
- **WHEN** 该用户登录后请求 `GET http://localhost:5237/api/rbac/roles`
- **THEN** 返回 `200` 且包含默认角色 `PLATFORM_ADMIN` 与 `PLATFORM_AUDITOR`

### Requirement: REQ-DEPLOY-005 前端容器镜像

仓库 MUST 在 `src/cityrelay-web/Dockerfile` 提供前端运行镜像定义：基于 `nginx:1.27-alpine`，复制宿主机在 `src/cityrelay-web` 下执行 `npm run build` 生成的 `dist/` 与 Nginx 站点配置；镜像内 MUST NOT 包含 Node.js、前端源码、`node_modules` 与开发服务器。前端构建上下文 MUST 只包含 `dist/` 与 Nginx 配置（`src/cityrelay-web/.dockerignore` 白名单），`dist/` MUST 被忽略不入库。

#### Scenario: 构建前端镜像成功

- **WHEN** 在 `src/cityrelay-web` 下执行 `npm run build` 后，在仓库根目录执行 `docker-compose build cityrelay-web`
- **THEN** 镜像 `cityrelay-web:local` 构建成功，镜像内包含 `dist/` 静态产物与自定义 Nginx 配置，不包含前端源码与依赖

#### Scenario: 前端构建上下文仅含产物与配置

- **WHEN** 执行 `docker-compose build cityrelay-web`
- **THEN** 构建上下文只包含 `dist/` 与 `nginx/` 站点配置，`node_modules`、源码与开发配置不进入镜像

### Requirement: REQ-DEPLOY-006 静态站点与单页应用路由回落

前端容器 MUST 在 80 端口托管 `dist/` 静态资源；前端 history 路由（如 `/login`、`/vehicles/1`）MUST 回落返回 `index.html`；带内容哈希的 `/assets/` 资源 MUST 使用长期缓存，`index.html` MUST NOT 被强缓存；静态资源与文本响应 MUST 启用 gzip 压缩并携带基础安全响应头。

#### Scenario: 首页与前端路由回落

- **WHEN** 请求 `GET http://localhost:8080/`、`GET http://localhost:8080/login` 与 `GET http://localhost:8080/vehicles/1`
- **THEN** 均返回 `200` 且响应内容为 `index.html`

#### Scenario: 静态资源缓存与压缩

- **WHEN** 请求 `GET http://localhost:8080/assets/<构建产物>` 并携带 `Accept-Encoding: gzip`
- **THEN** 返回 `200`，响应包含静态资源 `Content-Type`、`Cache-Control: max-age=604800`、`Content-Encoding: gzip` 与基础安全响应头
- **AND** 响应 `GET http://localhost:8080/index.html` 的 `Cache-Control` 为 `no-cache`

### Requirement: REQ-DEPLOY-007 同源反向代理

前端容器 MUST 将 `/api/` 前缀的请求原样反向代理到 `cityrelay-api:8080`，并将 `/health` 代理到后端健康检查；代理 MUST 传递 `Host`、`X-Real-IP`、`X-Forwarded-For`、`X-Forwarded-Proto` 请求头。请求体上限 MUST 兼容后端单文件 10 MiB 上限（当前为 12 MiB，预留 multipart 开销），超过上限的请求 MUST 由 Nginx 返回 `413`。后端容器重建更换地址后，代理 MUST 在有限时间内恢复解析而无需重启前端容器。

#### Scenario: 健康检查经统一入口

- **WHEN** 请求 `GET http://localhost:8080/health`
- **THEN** 返回 `200`，响应为后端 `{"status":"Healthy","application":"CityRelay.WebApi"}`

#### Scenario: 业务接口经代理且鉴权口径不变

- **WHEN** 未携带令牌请求 `GET http://localhost:8080/api/vehicles` 与 `GET http://localhost:8080/api/rbac/roles`
- **THEN** 未认证请求返回 `401`

#### Scenario: 经代理注册登录与权限判定

- **GIVEN** 经代理注册新用户并登录取得令牌
- **WHEN** 携带令牌请求 `GET http://localhost:8080/api/vehicles` 与 `GET http://localhost:8080/api/rbac/roles`
- **THEN** `/api/vehicles` 返回 `200`，普通用户访问 `/api/rbac/roles` 返回 `403`

#### Scenario: 文件上传经代理与超限拒绝

- **GIVEN** 已登录用户持有有效令牌
- **WHEN** 经代理以 `multipart/form-data` 上传 PNG 文件（`FileCategory=1`），并上传 13 MB 文件
- **THEN** PNG 上传返回 `200` 并返回文件元数据，经代理下载内容与上传文件一致且保留 `Content-Disposition`
- **AND** 13 MB 上传由 Nginx 返回 `413`

### Requirement: REQ-DEPLOY-008 统一入口编排与运行健康

仓库 `docker-compose.yml` MUST 定义 `cityrelay-web` 服务：构建上下文 `src/cityrelay-web`，映射宿主机 `8080` 到容器 `80`，在后端 `cityrelay-api` 健康后启动，并配置容器健康检查；`http://localhost:8080` MUST 作为同时提供前端页面与后端接口的统一入口；后端宿主机端口 `5237` MUST 保留用于 Vite 开发代理与接口直连调试。

#### Scenario: 统一入口同时提供页面与接口

- **WHEN** 执行 `docker-compose up -d` 后请求 `http://localhost:8080/` 与 `http://localhost:8080/health`
- **THEN** 页面返回 `200`（`text/html`），`/health` 返回 `200` 且状态为 `Healthy`，两个容器均为 `healthy`

#### Scenario: 后端直连端口保留

- **WHEN** 请求 `GET http://localhost:5237/health`
- **THEN** 返回 `200`，前端开发服务器与接口直连调试不受影响

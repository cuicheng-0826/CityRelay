# 变更提案：本地 Docker 部署（后端 API 与前端容器化）

## 1. 变更背景

后端业务服务与 Web API（含后台 RBAC）已全部落地并通过自动化验证，前端工程（`src/cityrelay-web`）首期也已完成；但仓库此前缺少容器化部署文件。后端只能通过 `dotnet run` 在宿主机启动，前端依赖 Vite 开发服务器，且后端未开放 CORS，需要前后端同源的部署形态。本机已有 Docker Desktop、SQL Server 2025 容器（`sql2025`，1433 端口）与 Nginx 镜像（`nginx:1.27-alpine`），具备直接落地条件。

## 2. 变更目标

1. 提供后端运行镜像 `Dockerfile`（基于 ASP.NET Core 10 运行时，复制宿主机 `dotnet publish` 产物，非 root 运行，暴露 8080）。
2. 提供前端运行镜像 `Dockerfile`（基于 `nginx:1.27-alpine`，复制宿主机 `npm run build` 产物 `dist/` 与站点配置，暴露 80），在容器内托管单页应用并将 `/api/` 与 `/health` 反向代理到 `cityrelay-api:8080`。
3. 提供根目录 `docker-compose.yml` 与 `.env.example`：`cityrelay-api` 与 `cityrelay-web` 两个服务；`http://localhost:8080` 作为同时提供页面与接口的统一入口，后端 `5237` 端口保留用于 Vite 开发代理与接口直连调试；文件存储使用命名卷，配置健康检查。
4. 应用支持 `Database:ApplyMigrationsOnStartup`（默认关闭）：容器部署时开启，启动先应用迁移再执行 RBAC 种子，避免手工建库。
5. 生成被忽略的本地 `.env`，完成前后端镜像构建、容器启动与端到端验证（静态页面、SPA 路由回落、静态资源缓存与压缩、`/health`、未认证 401、注册登录与鉴权、权限 403、multipart 上传下载与 413 大小限制）。

## 3. 范围

### 3.1 包含

- 后端：`src/CityRelay.WebApi/Dockerfile`、根目录 `.dockerignore`、`Program.cs` 启动迁移开关。
- 前端：`src/cityrelay-web/Dockerfile`、`src/cityrelay-web/nginx/default.conf`、`src/cityrelay-web/.dockerignore`。
- 编排：根目录 `docker-compose.yml`（`cityrelay-api`、`cityrelay-web`）、`.env.example`；`.gitignore` 增加 `.env` / `.env.*`（保留 `.env.example`）。
- 本地 `.env`（不提交），连接串指向宿主机 SQL Server 容器，安全密钥随机生成。

### 3.2 不包含

- 在 compose 中另起 SQL Server 实例（复用宿主机现有 `sql2025` 容器，减少资源占用）。
- 修改数据库结构、EF 模型快照或 Migration。
- 修改既有接口契约、权限判定逻辑与前端业务源码。
- 在镜像内执行 Node.js 构建（沿用宿主机 `npm run build` 产出 `dist/`，镜像不引入 Node 运行时）。
- HTTPS 证书与 TLS 终止、CI/CD 流水线、镜像仓库推送与生产编排。

## 4. 影响

- 新增部署文件，不改变业务代码行为；`Database:ApplyMigrationsOnStartup` 默认关闭，开发与测试环境启动路径不变。
- 前端与后端同源后，浏览器经统一入口 `http://localhost:8080` 访问，无需开放后端 CORS；前端既有相对路径 `/api` 无需改动。
- 容器以 `Production` 环境运行，安全密钥必须由环境变量提供（既有 `SecurityOptionsValidator` 已强制）。
- 既有单元测试、集成测试与 OpenSpec 基线规格不受影响。

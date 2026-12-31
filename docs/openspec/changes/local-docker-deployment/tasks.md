# 任务清单：本地 Docker 部署（后端 API 与前端容器化）

## 1. 镜像与编排文件

- [x] 1.1 新增 `src/CityRelay.WebApi/Dockerfile`（多阶段、非 root、8080 端口）。
- [x] 1.2 新增根目录 `.dockerignore`，排除构建输出、前端、文档与本地环境变量。
- [x] 1.3 新增根目录 `docker-compose.yml`（端口 5237:8080、env_file、文件卷、健康检查、`host.docker.internal`）。
- [x] 1.4 新增 `.env.example`，`.gitignore` 增加 `.env` / `.env.*`（保留 `.env.example`）。

## 2. 启动迁移开关

- [x] 2.1 `Program.cs` 增加 `Database:ApplyMigrationsOnStartup`（默认关闭），在 RBAC 种子之前执行迁移，失败终止启动。
- [x] 2.2 本地编译通过。

## 3. 构建与运行验证

- [x] 3.1 生成本地 `.env`（连接串 + 随机安全密钥，不提交）。
- [x] 3.2 `docker-compose build` 成功构建 `cityrelay-api:local`。
- [x] 3.3 `docker-compose up -d` 启动，日志确认迁移与 RBAC 种子成功，容器健康。
- [x] 3.4 `GET /health` 返回 200；未认证访问受保护接口返回 401。
- [x] 3.5 注册用户、配置 `RBAC_BOOTSTRAP_ADMIN_USER_IDS` 并重启，管理员访问 `GET /api/rbac/roles` 返回默认角色。

## 4. 回归与文档

- [x] 4.1 `dotnet build CityRelay.sln --no-incremental` 0 错误 0 警告。
- [x] 4.2 单元测试全部通过（带 `--settings src/CityRelay.IntegrationTests/.runsettings`）。
- [x] 4.3 集成测试全部通过。
- [x] 4.4 `openspec validate --all --strict` 通过。
- [x] 4.5 `dotnet ef migrations has-pending-model-changes` 无待变更。
- [x] 4.6 同步 `README.md`、`docs/AI_HANDOFF_PROMPT.md`、`docs/openspec/docs/08-已知限制与待验证事项.md` 与项目日志。

## 5. 前端容器化与反向代理（2026-12-31 补充）

- [x] 5.1 新增 `src/cityrelay-web/nginx/default.conf`：静态托管、SPA 路由回落、`/api/` 与 `/health` 反向代理、Docker DNS 动态解析、`client_max_body_size 12m`、静态缓存、gzip 与基础安全响应头。
- [x] 5.2 新增 `src/cityrelay-web/Dockerfile`（`nginx:1.27-alpine`，复制 `dist/` 与站点配置，暴露 80）与 `src/cityrelay-web/.dockerignore`（白名单 `dist/` 与 `nginx/`）。
- [x] 5.3 `docker-compose.yml` 新增 `cityrelay-web` 服务（`8080:80`、`depends_on` 后端健康、`wget` 健康检查）；保留后端 `5237:8080` 用于 Vite 开发代理与直连调试。
- [x] 5.4 `npm run build` 后 `docker-compose build cityrelay-web` 成功构建 `cityrelay-web:local`；`docker-compose up -d` 后两个容器均为 `healthy`。
- [x] 5.5 验证首页与前端路由回落 200、静态资源缓存/gzip/安全头、`/health` 经代理 200、未认证 401、经代理注册登录与鉴权、普通用户 403、multipart 上传下载、13 MB 上传返回 413。
- [x] 5.6 前端容器化阶段复跑后端全量回归（编译、单元、集成）、OpenSpec 校验与迁移一致性检查通过。
- [x] 5.7 同步 `README.md`、`docs/AI_HANDOFF_PROMPT.md`、`docs/openspec/docs/08-已知限制与待验证事项.md` 与项目日志。

## 6. 遗留

- compose 内置 SQL Server 服务（当前复用宿主机 `sql2025` 容器）。
- 镜像仓库推送与 CI 流水线。
- HTTPS 证书与 TLS 终止（当前仅 HTTP）。

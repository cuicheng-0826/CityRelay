# 设计说明：本地 Docker 部署（后端 API 与前端容器化）

## 1. 后端镜像设计

- **发布与镜像分离**：本机访问 MCR 带宽受限（实测 SDK 镜像约 800MB，单层约 25KB/s），拉取 `dotnet/sdk:10.0` 预计耗时数小时，因此构建与发布在宿主机完成：`dotnet publish src/CityRelay.WebApi/CityRelay.WebApi.csproj -c Release -o publish`，镜像只基于本地已有的 `mcr.microsoft.com/dotnet/aspnet:10.0` 运行时。
- **运行镜像**：`WORKDIR /app`，复制 `publish/` 发布产物；创建 `cityrelay` 系统用户与 `/app/file-storage` 目录并授权，以 `USER cityrelay` 运行。
- **端口与环境**：`ASPNETCORE_URLS=http://+:8080`、`ASPNETCORE_ENVIRONMENT=Production`、`FileStorage__LocalRoot=/app/file-storage` 作为镜像默认值，可由 compose 覆盖。
- **构建上下文**：根目录 `.dockerignore` 采用白名单（`*` + `!publish/`），仅上传发布产物；`publish/` 与 `.env` 均在 `.gitignore` 中。

## 2. 前端镜像设计

- **发布与镜像分离**：沿用后端「宿主机构建 + 运行时镜像」模式：在 `src/cityrelay-web` 下执行 `npm run build`（`vue-tsc --noEmit` + Vite 构建）生成 `dist/`；镜像只基于 `nginx:1.27-alpine`，不拉取 Node 镜像、不在镜像内安装依赖或执行构建，镜像内不包含源码、`node_modules` 与 Vite。
- **镜像内容**：删除镜像自带 `/etc/nginx/conf.d/default.conf`，复制 `nginx/default.conf` 与 `dist/` 到 `/usr/share/nginx/html`，暴露 80 端口。
- **构建上下文**：`src/cityrelay-web/.dockerignore` 采用白名单（`*` + `!dist/` + `!nginx/`），仅上传构建产物与站点配置；`dist/` 已在前端 `.gitignore` 中忽略。
- **站点配置**：
  - `root /usr/share/nginx/html`，`location / { try_files $uri $uri/ /index.html; }` 支持 Vue Router history 模式路由刷新回落。
  - `/assets/` 使用 `expires 7d`（Vite 产物文件名带内容哈希）；`= /index.html` 使用 `expires -1`，避免新版发布后入口页被强缓存。
  - 开启 gzip（文本、CSS、JS、JSON、SVG，最小 1024 字节，代理响应同样压缩）；服务端统一添加 `X-Content-Type-Options`、`X-Frame-Options`、`Referrer-Policy` 基础安全头（子 location 使用 `expires` 而非 `add_header`，保证安全头可继承）。
  - **反向代理**：`location /api/` 与 `location = /health` 代理到 `http://cityrelay-api:8080`，原样透传请求 URI，并设置 `Host`、`X-Real-IP`、`X-Forwarded-For`、`X-Forwarded-Proto`、`X-Forwarded-Host`；`proxy_read_timeout 60s` 高于前端 axios 的 30s 超时。
  - **域名解析**：使用 Docker 内置 DNS `resolver 127.0.0.11 valid=10s ipv6=off` 配合变量 `$cityrelay_api`，后端容器重建更换 IP 后无需重启 Nginx，最多 10 秒内刷新解析；同时避免 Nginx 启动时因后端尚未解析而失败。
  - **上传体积**：`client_max_body_size 12m`，对应后端 `FileStorage:MaxFileSizeBytes` 默认 10 MiB 的单文件上限并预留 multipart 表单开销；超出由 Nginx 直接返回 413。
- **同源效果**：后端未开放 CORS，前端 axios 使用相对路径 `/api`，经统一入口访问即为同源，无需修改前端代码与后端 CORS 配置。

## 3. 编排设计

- `cityrelay-api`：`build.context=.`、`dockerfile=src/CityRelay.WebApi/Dockerfile`，镜像标签 `cityrelay-api:local`；端口映射 `5237:8080`，与前端 Vite 开发代理默认目标一致，保留用于接口直连调试。
- `cityrelay-web`：`build.context=src/cityrelay-web`、`dockerfile=Dockerfile`，镜像标签 `cityrelay-web:local`；端口映射 `8080:80`，作为同时提供前端页面与后端接口的统一入口；`depends_on: cityrelay-api: condition: service_healthy`；健康检查使用 BusyBox `wget` 探测容器内 80 端口。
- `env_file: .env` 注入 `ConnectionStrings__DefaultConnection`、`Security__JwtSigningKey`、`Security__HmacKey`、`Security__EncryptionKey`、`RBAC_BOOTSTRAP_ADMIN_USER_IDS`；compose `environment` 固定 `Database__ApplyMigrationsOnStartup=true`、`FileStorage__LocalRoot` 与 `Rbac__BootstrapAdminUserIds`（引用 `.env` 中变量）。
- `extra_hosts: host.docker.internal:host-gateway` 保证 Linux 容器可解析宿主机；连接串使用 `Server=host.docker.internal,1433` 访问宿主机 SQL Server 容器。
- 命名卷 `cityrelay-files` 挂载到 `/app/file-storage`，容器重建后上传文件仍保留。
- 后端健康检查使用 `bash` 的 `/dev/tcp` 探测 8080 端口（ASP.NET Core 运行时镜像不含 curl/wget）；前端健康检查使用 BusyBox `wget`。

## 4. 启动迁移

- `Program.cs` 在 `builder.Build()` 之后、RBAC 种子之前读取 `Database:ApplyMigrationsOnStartup`（默认 `false`）。
- 开启时通过独立作用域解析 `CityRelayDbContext` 并调用 `Database.MigrateAsync()`；失败记录错误日志后重新抛出，容器按 `restart` 策略重启，避免以不完整结构对外服务。
- 关闭时不执行任何迁移，既有开发与集成测试启动路径不变（集成测试使用 `EnsureCreatedAsync` 自建测试库）。

## 5. 配置与密钥

- `.env` 不入库、不进镜像上下文；仓库仅保留 `.env.example` 模板。
- 本地 `.env` 由脚本从测试运行设置中复用 SQL Server 凭据生成，连接串仅替换主机名与数据库名为 `host.docker.internal,1433` 与 `CityRelay`；三项安全密钥随机生成且长度满足 `SecurityOptionsValidator` 的最小 32 字符要求。
- `Production` 环境禁止内置默认密钥，由既有校验器兜底。

## 6. 验证方式

- 后端镜像：`dotnet publish src/CityRelay.WebApi/CityRelay.WebApi.csproj -c Release -o publish` 后执行 `docker-compose build`；`docker-compose up -d` 启动容器并查看日志确认迁移与 RBAC 种子执行结果。
- 后端接口：`GET /health` 返回 200；未认证访问 `/api/vehicles`、`/api/rbac/roles` 返回 401；普通用户访问 `GET /api/rbac/roles` 返回 403；配置 `RBAC_BOOTSTRAP_ADMIN_USER_IDS` 后管理员访问 `GET /api/rbac/roles` 返回默认角色。
- 前端镜像：在 `src/cityrelay-web` 下执行 `npm run build` 后 `docker-compose build cityrelay-web` 构建 `cityrelay-web:local`；`docker-compose up -d` 后两个容器均为 `healthy`。
- 统一入口 `http://localhost:8080`：`GET /` 返回 200；`GET /login`、`GET /vehicles/1` 回落返回 `index.html`；`/assets/*` 返回 200 且带 `Cache-Control: max-age=604800`、gzip 与安全响应头；`GET /health` 经代理返回 200 `Healthy`；未认证 `/api/vehicles`、`/api/rbac/roles` 返回 401；经代理注册新用户后登录 200、携带令牌访问 `/api/vehicles` 200、普通用户访问 `/api/rbac/roles` 403；经代理 multipart 上传 PNG 返回 200、下载 200 且内容一致、保留 `Content-Disposition`；13 MB 上传被 Nginx 返回 413。
- 容器日志中的 `Failed to determine the https port for redirect.` 为纯 HTTP 监听下的预期告警，不影响接口访问。

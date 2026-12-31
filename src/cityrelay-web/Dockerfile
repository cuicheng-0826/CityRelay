# syntax=docker/dockerfile:1

# 前端运行镜像：Nginx 托管 Vite 构建产物，并反向代理 /api 与 /health 到后端服务。
# 构建产物由宿主机在 src/cityrelay-web 下执行 `npm run build` 生成 dist/ 后复制进镜像；
# 镜像内不包含 Node.js、源码、依赖与开发服务器。
FROM nginx:1.27-alpine

# 移除镜像自带的默认站点配置，替换为 CityRelay 站点与反向代理配置。
RUN rm -f /etc/nginx/conf.d/default.conf

COPY nginx/default.conf /etc/nginx/conf.d/default.conf
COPY dist/ /usr/share/nginx/html/

EXPOSE 80

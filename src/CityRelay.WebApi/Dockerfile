# syntax=docker/dockerfile:1

# 运行镜像：基于 ASP.NET Core 10 运行时。
# 发布产物由宿主机执行 `dotnet publish src/CityRelay.WebApi/CityRelay.WebApi.csproj -c Release -o publish` 生成，
# 再复制进镜像；镜像内不包含 SDK、源码与测试工程。
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    FileStorage__LocalRoot=/app/file-storage

RUN groupadd --system cityrelay \
    && useradd --system --gid cityrelay --create-home cityrelay \
    && mkdir -p /app/file-storage \
    && chown -R cityrelay:cityrelay /app

COPY --chown=cityrelay:cityrelay publish/ .

USER cityrelay
EXPOSE 8080

ENTRYPOINT ["dotnet", "CityRelay.WebApi.dll"]

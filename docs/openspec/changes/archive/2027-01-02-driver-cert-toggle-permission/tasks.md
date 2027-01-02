# Tasks

## 1. 后端权限放宽

- [x] 1.1 `DriverCertificateService.GetToggleStateAsync`：改为 `EnsureActiveOperatorAsync` + 条件 `HasPermissionAsync(DRIVER_AUDIT)`；`pendingCount` 仅权限持有者返回，其余 0。
- [x] 1.2 `VehicleCertificateService.GetToggleStateAsync`：同样处理（`VEHICLE_AUDIT`）。
- [x] 1.3 更新 `DriverCertificateController` / `VehicleCertificateController` toggle 端点 XML 注释。

## 2. 测试

- [x] 2.1 `DriverCertificateServiceTests.GetToggleState_ShouldReflectConfigurationAndPendingCount` 补断言：普通用户可读开关、`PendingCount == 0`。
- [x] 2.2 `VehicleCertificateAutoApproveToggleTests` 同步补断言。
- [x] 2.3 定向集成测试 2/2 通过；解决方案构建 0 警告 0 错误。

## 3. 小程序弹层修复

- [x] 3.1 driver/vehicle certificates、deal/detail、freight/detail×3、index 共 8 处 `catchtap=""` → `catchtap="noop"`。
- [x] 3.2 对应 5 个页面 JS 增加 `noop` 方法；`node --check` 与全量静态校验通过。

## 4. 发布与实测

- [x] 4.1 `dotnet publish -c Release -o publish` 后 `docker-compose up -d --build cityrelay-api`，容器 healthy。
- [x] 4.2 实测：普通用户（MINI）driver/vehicle toggle 均 200（此前 403）；未认证 401；管理员 200。

## 5. 归档与文档

- [x] 5.1 `openspec validate --all --strict` 通过后 `openspec archive` 归档本变更。
- [x] 5.2 同步 README.md、docs/AI_HANDOFF_PROMPT.md、docs/openspec/docs/08-已知限制与待验证事项.md 计数与条目；追加工作日志。

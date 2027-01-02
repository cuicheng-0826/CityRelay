# 司机/车辆证件审核开关查询接口对已认证用户开放

## 1. Why

小程序司机「我的证件」页与车辆证件页按基线 `REQ-MINI-004` 要求读取证件人工审核开关（`GET /api/driver-certificates/toggle` / `GET /api/vehicle-certificates/toggle`），但两接口在服务层强制要求 `DRIVER_AUDIT` / `VEHICLE_AUDIT` 权限，普通司机/车主调用必然返回 403，页面控制台持续报错（`GET http://localhost:5237/api/driver-certificates/toggle 403 (Forbidden)`）。开关状态本身（提交后将自动审核通过或需人工审核）正是司机/车主需要感知的信息，403 属于权限口径错误。

## 2. What Changes

1. `DriverCertificateService.GetToggleStateAsync` / `VehicleCertificateService.GetToggleStateAsync` 权限放宽：任何账户正常的已认证调用者均可读取 `manualAuditEnabled`；当前待审核数量（`pendingCount`）仅对持有 `DRIVER_AUDIT` / `VEHICLE_AUDIT` 权限的调用者返回，其余调用者返回 0；不再对普通用户返回 403，也不再写入失败审计。
2. 同步 MODIFIED `REQ-DV-037`（司机证件人工审核开关）与 `REQ-DV-039`（车辆证件人工审核开关）：补充开关状态查询接口的读取口径与场景。
3. 小程序缺陷修复（无基线需求约束弹层交互，不新增/修改需求）：司机证件、车辆证件、成交详情、货源详情、货源大厅共 8 处弹层 `catchtap=""` 空处理器在基础库 3.19.0 下不拦截冒泡，点击弹层内输入元素触发遮罩 `closeForm` 导致弹层自动收回；统一改为 `catchtap="noop"` 并在对应页面 JS 增加 `noop` 方法。

## 3. 范围

- 包含：`src/CityRelay.Infrastructure/Services/Drivers/DriverCertificateService.cs`、`src/CityRelay.Infrastructure/Services/Vehicles/VehicleCertificateService.cs`、`src/CityRelay.WebApi/Controllers/DriverCertificateController.cs`、`src/CityRelay.WebApi/Controllers/VehicleCertificateController.cs`、两个集成测试；小程序 5 个页面的 WXML/JS。
- 排除：审核操作（approve/reject/auto-approve-pending）权限与审计口径不变；`deal-record` 的 `close-review/toggle` 不在本次范围。

# 变更提案：司机证件新增时选择所属司机

## 1. 变更背景

`driver-reregistration` 变更后，同一用户可保留多份司机档案（已注销历史档案可多条，未注销档案最多一份），当前档案取最新一份。司机证件页（`DriverCertificatesView.vue`）仍固定以登录态中的当前档案（`auth.driver`）作为证件归属：

1. 新增证件时直接调用 `POST /api/driver-certificates/drivers/{当前档案Id}`，界面没有「选择所属司机」的入口。
2. 页面上没有查询本人全部司机档案的接口，既无法选择，也无法切换到其他档案查看对应证件。

用户要求：**司机证件新增时需要选择所属司机进行关联**。

## 2. 变更目标

1. 新增接口 `GET /api/drivers/mine`（`IDriverManagementService.GetListByUserIdAsync`），返回当前登录用户全部司机档案（含已注销历史档案），按主键倒序（最新在前），不返回他人档案。
2. 司机证件页头部新增「所属司机」下拉，列出本人全部档案；默认选中最新未注销档案（全部已注销时选中最新档案只读查看）；切换后按所选 `driverId` 加载对应证件。
3. 新增证件弹窗新增「所属司机」下拉，仅列出本人未注销档案（默认当前所选未注销档案，否则首个未注销档案）；保存时按所选 `driverId` 调用既有 `POST /api/driver-certificates/drivers/{driverId}` 关联创建，创建后切换到该档案并刷新列表。
4. 所选档案为已注销时：隐藏「新增证件」「换发」与行内修改/提交操作，展示只读提示；后端既有校验（非本人档案、已注销档案拒绝新增/修改/换发）保持不变。

## 3. 范围

### 3.1 包含

- 后端：
  - `IDriverManagementService` / `DriverManagementService` 新增 `GetListByUserIdAsync(long userId, CancellationToken)`。
  - `DriverController` 新增 `GET api/drivers/mine`。
  - 集成测试：`DriverManagementServiceTests` 新增 2 项（多档案含注销按最新在前返回；仅返回本人档案、无档案返回空列表）。
- 前端：
  - `api/index.ts` 新增 `getMyDriversApi()`。
  - `views/driver/DriverCertificatesView.vue`：所属司机下拉（头部与新增弹窗）、按所选档案加载证件、按所选档案关联创建、已注销档案只读。

### 3.2 不包含

- 不修改 `DriverCertificates` 表结构、索引与约束，不新增/删除表，不新增 EF 迁移。
- 不修改证件新增/修改/换发/审核的后端服务逻辑（`DriverCertificateService` 已按路径 `driverId` 校验归属与状态）。
- 不调整司机端其他页面（司机档案页、车辆页）与后台审核页面。
- 不恢复已注销档案，也不允许为已注销档案新增证件。

## 4. 数据库结构变更说明

- 本变更仅新增只读查询接口与前端交互，**无数据库结构变更**：不新增迁移，`has-pending-model-changes` 保持无待变更，R3.1 建库脚本不修改。

## 5. 影响

- 司机证件页在本人存在多份档案（注销后重建）时，可按所选档案查看与新增证件；已注销历史档案的证件只读可见。
- 证件新增请求仍走既有接口与服务端校验（非本人档案 404、已注销档案 400），不降低原有授权与状态约束。
- OpenSpec 变更涉及 `driver-and-vehicle` 能力（MODIFIED `REQ-DV-004`，ADDED `REQ-DV-028`）。

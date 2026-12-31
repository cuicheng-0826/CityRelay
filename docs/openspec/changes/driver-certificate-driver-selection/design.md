# 设计说明：司机证件新增时选择所属司机

## 1. 查询接口

### 1.1 `IDriverManagementService.GetListByUserIdAsync`

```csharp
Task<List<DriverDto>> GetListByUserIdAsync(
    long userId,
    CancellationToken cancellationToken = default);
```

- 实现（`DriverManagementService`）：`Drivers.AsNoTracking().Where(x => x.UserId == userId).OrderByDescending(x => x.Id)` 投影为 `DriverDto` 列表。
- 口径：
  - 返回本人**全部**档案，含 `DriverStatus = 3`（已注销）历史档案；
  - 最新在前（`Id` 倒序，与 `GetByUserIdAsync` 取最新档案口径一致）；
  - 只按 `UserId == 当前登录用户` 过滤，不返回他人档案；无档案返回空列表（200 + `[]`）。
- 与 `GetByUserIdAsync`（当前档案，取最新一份）不冲突，后者继续用于 `GET api/drivers/current`。

### 1.2 控制器路由

- `DriverController` 新增 `[HttpGet("mine")]`：`GET api/drivers/mine`，返回 `List<DriverDto>`。
- 与既有 `[HttpGet("{driverId:long}")]` 通过路由约束区分：字面量段 `mine` 不属于 `long`，不冲突。

## 2. 前端交互（`DriverCertificatesView.vue`）

### 2.1 所属司机下拉与档案切换

- 页面加载：`auth.loadDriver(true)` 后调用 `getMyDriversApi()` 获取本人全部档案（失败时回退为 `auth.driver` 单元素或空列表）。
- 头部「所属司机」下拉：列出本人全部档案，标签为「`{DriverNo} {DriverName}（{状态}）`」，已注销档案同样列出（只读查看历史证件）。
- 默认选中：最新未注销档案；全部已注销时选中最新档案（只读）。
- 切换档案：`selectedDriverId` 变化后按所选 `driverId` 调用 `GET api/driver-certificates/drivers/{driverId}` 重新加载证件列表。
- 空档案（本人没有任何档案）：展示「请先建立司机档案后再维护证件。」并引导前往司机档案页。

### 2.2 新增证件弹窗选择所属司机

- 弹窗在 `create` 模式新增必填项「所属司机」：选项仅包含本人**未注销**档案（`driverStatus ≠ 3`），默认选中当前正在查看的未注销档案，否则首个未注销档案。
- 保存时若未选择所属司机，提示「请选择所属司机」并不提交。
- 调用既有 `POST api/driver-certificates/drivers/{所选 driverId}`；成功后把所选司机设为当前查看档案并刷新证件列表。
- 修改、换发沿用所选证件自身的 `certificateId` 接口，不涉及司机切换。

### 2.3 已注销档案只读

- 所选档案 `driverStatus === 3` 时：展示「所选司机档案已注销，不能维护证件…」警告与「前往司机档案」入口；隐藏「新增证件」「换发」；行内「修改」「提交审核」不显示。

## 3. 服务端校验（既有，不改动）

| 场景 | 校验位置 | 结果 |
| --- | --- | --- |
| 为他人档案新增证件 | `DriverCertificateService.CreateAsync`（`x.Id == driverId && x.UserId == userId`） | `KeyNotFoundException` → 404 |
| 为已注销档案新增证件 | `DriverCertificateService.CreateAsync`（`DriverStatus == Cancelled`） | `InvalidOperationException` → 400「已注销司机档案不能新增证件。」 |
| 查询他人档案证件 | `DriverCertificateService.GetByDriverAsync`（司机归属校验） | 返回 null → 404 |
| 同类型已有当前版本 | `DriverCertificateService.CreateAsync` | 400「该证件类型已存在当前版本，请使用证件换发功能。」 |

## 4. 测试

- `DriverManagementServiceTests`（新增 2 项）：
  - `GetListByUserIdAsync_ShouldReturnAllProfilesLatestFirst`：注销后重建，返回 2 份档案且最新在前、状态与 `DriverNo` 正确。
  - `GetListByUserIdAsync_ShouldReturnOnlyOwnProfiles`：无档案返回空列表；仅返回本人档案，不含他人档案。
- 前端：`vue-tsc --noEmit` 0 错误、`npm run build` 成功。

## 5. 已知边界

- 受过滤唯一索引约束，同一用户未注销档案最多一份，因此新增弹窗的「所属司机」候选项通常为 1 项（多档案场景主要为已注销历史档案），该字段用于明确归属并防止多档案场景下误关联。
- 已注销档案的历史证件仅可在前端只读查看，不提供恢复或补录。

# Tasks

- [x] `pages/vehicle/detail.wxml`：基本信息卡去除头部「编辑」按钮并整卡绑定 `goEdit`；审核状态行右侧新增 `catchtap="submitAudit"` 的「提交审核」按钮（`canSubmitAudit` 控制）；业务状态改为带圆点胶囊；文案「车辆类型」改为「车辆车型」；底部新增「更新提示 / 提示点击更新车辆基本信息 / 去更新 →」行；证件卡移除头部「提交证件」按钮与空态提示，列表下方新增虚线加号「新增车辆证件」卡
- [x] `pages/vehicle/detail.wxss`：新增提交审核按钮、更新提示行、业务状态胶囊容器与新增证件虚线卡 / 圆形加号样式；移除头部按钮与旧状态色点样式；车牌框改为浅底细描边
- [x] `pages/vehicle/detail.js`：新增 `rowVersion` / `canSubmitAudit` / `auditSubmitting` / `statusPillClass` 与 `submitAudit`（确认后送审并刷新），抽取 `fetchDetail` 复用
- [x] `utils/api.js`：新增并导出 `submitVehicleAuditApi(vehicleId, rowVersion)`
- [x] 验证：JS `node --check`、WXML 事件处理器 / 图标登记 / 标签配对静态检查通过；Node mock 断言通过（字段映射、整卡跳转、送审确认 / 取消 / 携带 rowVersion / 自动通过提示、`canSubmitAudit` 状态组合、新增证件卡打开弹层与提交）；本地静态 HTML 无头 Edge 截图与设计图核对一致
- [x] OpenSpec `validate miniprogram-vehicle-detail-basic-adjust --strict` 通过；归档并同步 README、交接提示、已知限制与工作日志

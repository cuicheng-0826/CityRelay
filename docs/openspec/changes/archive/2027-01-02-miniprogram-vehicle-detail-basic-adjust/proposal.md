# Proposal: 车辆详情页基本信息与证件入口调整

## Why

车辆详情页（`pages/vehicle/detail`）的车辆基本信息卡需按最新设计图调整：去掉头部「编辑」按钮，改为整张卡片点击进入编辑页；审核状态行右侧提供蓝色「提交审核」按钮，卡片底部以分隔线隔出「更新提示 / 提示点击更新车辆基本信息 / 去更新 →」行；业务状态改用浅色胶囊；字段文案恢复为「车辆车型」。车辆证件信息卡需移除头部「提交证件」按钮，并在证件列表下方新增虚线加号「新增车辆证件」占位卡作为新证件提交入口。

## What Changes

- `pages/vehicle/detail.wxml`：基本信息卡去除头部「编辑」按钮并绑定整卡点击跳转编辑页；审核状态行右侧新增「提交审核」蓝色按钮（`catchtap` 阻止冒泡，仅未注销且未提交 / 已拒绝时显示）；业务状态改为带圆点浅色胶囊；「车辆类型」文案改为「车辆车型」；卡片底部新增分隔线与「更新提示 / 提示点击更新车辆基本信息 / 去更新 →」行。证件信息卡移除头部「提交证件」按钮与空态文字行，证件列表下方新增虚线圆角「新增车辆证件」卡（蓝色圆形加号 + 标题 + 动态提示文案）。
- `pages/vehicle/detail.wxss`：移除头部描边按钮与旧状态色点 / 文本样式，新增提交审核按钮、更新提示行、业务状态胶囊容器与「新增车辆证件」虚线卡 / 圆形加号样式；车牌框改为浅底细描边。
- `pages/vehicle/detail.js`：记录 `rowVersion`、`canSubmitAudit`、`auditSubmitting` 与 `statusPillClass`；新增 `submitAudit`（确认后调用车辆送审接口，按返回的审核状态提示并刷新详情）；抽取 `fetchDetail` 供 `onShow` 与送审成功后复用；`openSubmitCert` 改由「新增车辆证件」卡触发；移除未再使用的业务状态色点映射。
- `utils/api.js`：新增 `submitVehicleAuditApi(vehicleId, rowVersion)`，调用既有 `POST /api/vehicles/{id}/audit`。
- 更新 OpenSpec 基线 `REQ-MINI-023`（新增「基本信息提交审核」场景）。
- 不改后端接口、数据库、精灵图与其他页面。

## Scope

- 包含：车辆详情页基本信息卡与证件信息卡布局 / 交互调整、车辆送审入口接入、OpenSpec 基线更新。
- 不包含：后端接口与数据库变更；精灵图与图标登记变更；机动车送审后的状态流转改造；真机 / 微信开发者工具实测。

## Impact

- Affected specs: `miniprogram-client`（MODIFIED `REQ-MINI-023`）
- Affected code: `pages/vehicle/detail.wxml`、`pages/vehicle/detail.wxss`、`pages/vehicle/detail.js`、`utils/api.js`
- 无数据库、后端接口与部署变更。

# Proposal: 车辆详情页按设计图重构

## Why

车辆详情页（`pages/vehicle/detail`）当前为通用卡片 + 底部固定「编辑 / 提交审核」操作栏，与参考设计图不一致。设计图以两张带蓝色竖条标题的卡片组织：基本信息卡头部提供「编辑」按钮、灰底车牌框展示车牌与带圆点审核胶囊、行项配线框图标；证件信息卡头部提供「提交证件」按钮，审核提示条、证件标题行状态胶囊、虚线框缩略图「更新此证件」入口与签发 / 有效期行、卡片右下更新链接，底部不再保留固定操作栏。

## What Changes

- 精灵图 `assets/icons/sprite.png` 扩展为 8 列 × 7 行（768×672），第 7 行新增 8 个线框/信息图标：`ic-edit-line`、`ic-upload-line`、`ic-truck-line`、`ic-weight-line`、`ic-layers-line`、`ic-shield-check-line`、`ic-cert-line`、`ic-info-blue`；`utils/icons.js` 更新为 7 行、51 个登记图标（第 6 行空位以占位符对齐，既有 43 个图标坐标与像素不变）。
- `pages/vehicle/detail.json`：注册 `sprite-icon` 组件，显式配置蓝色导航栏与白色文字。
- `pages/vehicle/detail.wxml`：重排为「车辆基本信息」「车辆证件信息」两张卡片；头部「编辑 / 提交证件」按钮；车牌框（卡车图标 + 车牌 + 状态胶囊）；带图标的基本信息行（「车辆车型」文案改为「车辆类型」）；审核提示条配蓝色信息图标；证件标题行配证件图标与状态胶囊；虚线框缩略图「更新此证件」入口；卡片底部「更新此证件 →」；移除底部固定操作栏。保留证件提交 / 更新弹层与字段校验。
- `pages/vehicle/detail.wxss`：按设计图重写卡片、标题竖条、描边按钮、车牌框、状态胶囊 / 色点、提示条、虚线上传框与缩略图样式，移除底部操作栏样式。
- `pages/vehicle/detail.js`：新增审核 / 证件状态胶囊类名与业务状态色点计算（未提交与待审核琥珀色、已通过绿色、已拒绝与已过期红色；业务状态 1 绿色、2 红色、3 灰色），`mapCertificates` 补充 `pillClass`；编辑、证件提交与更新接口口径不变。
- 更新 OpenSpec 基线 `REQ-MINI-023`、`REQ-MINI-024`。
- 不改后端接口、数据库与其他页面。

## Scope

- 包含：车辆详情页视觉与信息层级重构、状态胶囊配色、精灵图新增车辆详情图标；OpenSpec 基线更新。
- 不包含：后端接口与数据库变更；我的车辆列表页与证件弹层字段口径；真机 / 微信开发者工具实测。

## Impact

- Affected specs: `miniprogram-client`（MODIFIED `REQ-MINI-023`、`REQ-MINI-024`）
- Affected code: `pages/vehicle/detail.wxml`、`pages/vehicle/detail.wxss`、`pages/vehicle/detail.js`、`pages/vehicle/detail.json`、`assets/icons/sprite.png`、`utils/icons.js`
- 无数据库、后端接口与部署变更。

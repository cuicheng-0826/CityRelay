# Proposal: 我的证件页面参照效果图重构（彩色证件卡缩略图、查看证件与去上传入口）

## Why

「我的证件」（`pages/driver/certificates`）上一轮仅将缩略图替换为线框图标，与新版效果图仍有明显差距：缩略图应为彩色证件卡插图；已上传的身份证、驾驶证分组右上角缺少「查看证件 >」入口；未上传的从业资格证分组应显示「未上传」状态、虚线加号占位与「＋ 去上传」按钮；主卡标题缺少副标题、提示条缺少右侧箭头、拍摄指南示例卡造型也偏简单。

## What Changes

- 精灵图 `assets/icons/sprite.png` 扩展为 8 列 × 6 行（768×576），在新增第 6 行追加 3 个彩色证件卡插图图标（沿用参考图配色与构图）：
  - `ic-id-card-color`：蓝紫色身份证卡（头像 + 信息条）。
  - `ic-driver-license-color`：绿色驾驶证卡（顶部标题条、橙色表格、头像、信息条）。
  - `ic-qualification-cert-color`：金色从业资格证卡（信息条、印章、头像）。
  - 原 40 个图标位置与像素不变，图片文件数不增加。
- `utils/icons.js`：`ROWS` 由 5 改为 6，`NAMES` 追加上述 3 个名称（总数 43）。
- `pages/driver/certificates.js`：三类证件缩略图改用彩色卡图标；空状态文案由「未生成」改为「未上传」（状态标签、空提示文案同步）。
- `pages/driver/certificates.wxml` / `.wxss`：按参考图重构分组卡：主卡标题增加副标题「确保信息真实有效，保障接单权益」；提示条增加右侧箭头；已上传分组渲染彩色证件卡缩略图，右上角增加「查看证件 >」；未上传分组渲染加号虚线占位与「未上传」文案，右下角增加「＋ 去上传」胶囊按钮；点击分组、查看证件或去上传均跳转对应类型详情页；拍摄指南三张示例改为迷你证件卡造型。
- 不改后端代码、接口契约与数据库结构。

## Scope

- 包含：「我的证件」列表页布局与文案调整、3 个彩色证件卡图标合并入精灵图、相关 OpenSpec 基线更新（`REQ-MINI-024`、`REQ-MINI-027`）。
- 不包含：证件详情页、车辆证件页、其他页面；后端接口与数据结构调整；真机/微信开发者工具实测。

## Impact

- Affected specs: `miniprogram-client`（MODIFIED `REQ-MINI-024`、MODIFIED `REQ-MINI-027`）
- Affected code: `assets/icons/sprite.png`、`utils/icons.js`、`pages/driver/certificates.js` / `.wxml` / `.wxss`
- 无数据库、后端接口与部署变更。

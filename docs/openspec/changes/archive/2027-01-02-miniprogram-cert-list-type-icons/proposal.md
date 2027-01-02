# Proposal: 我的证件列表按证件类型展示对应图标

## Why

「我的证件」（`pages/driver/certificates`）三类证件分组卡左侧的缩略图目前统一为「+ / 已生成」，无法从图形上区分身份证、驾驶证与从业资格证，与证件类型语义脱节。需求要求三类证件分别使用身份证标识、驾驶证图标与从业资格证图标。

## What Changes

- 在合并精灵图 `assets/icons/sprite.png` 第 5 行剩余两个空白格（第 7、8 格）追加两个线框风格图标，与既有 `ic-id-card` 配色、线宽与圆角保持一致：
  - `ic-driver-license`：证件卡 + 方向盘 + 两行文字，表示驾驶证。
  - `ic-qualification-cert`：竖版证书 + 两行文字 + 奖章丝带，表示从业资格证。
- `utils/icons.js`：在 `NAMES` 末尾登记 `ic-driver-license`（第 6 列第 5 行）与 `ic-qualification-cert`（第 7 列第 5 行），图标总数由 38 个增至 40 个；前 38 个图标坐标与既有精灵图内容不变。
- `pages/driver/certificates.js`：`CERT_DEFS` 为三类证件补充 `icon` 字段，分组数据新增 `iconName`：身份证 `ic-id-card`、驾驶证 `ic-driver-license`、从业资格证 `ic-qualification-cert`。
- `pages/driver/certificates.wxml`：缩略图由「+」号占位改为 `<sprite-icon name="{{item.iconName}}" size="64" />`，保留「已生成 / 未生成」文案。
- `pages/driver/certificates.wxss`：移除 `.thumb-plus` 样式，新增 `.thumb-icon`：未生成时图标透明度 0.4 弱化，已生成时正常显示（`thumb-done`）。
- 不改后端代码、接口契约与数据库结构，不新增独立图片文件。

## Scope

- 包含：「我的证件」列表三类证件分组缩略图的图标化呈现、两个新图标的精灵图追加与坐标登记、相关 OpenSpec 基线更新（`REQ-MINI-024`、`REQ-MINI-027`）。
- 不包含：证件详情页双联照片卡、证件表单上传位、车辆证件列表、其他页面图标替换；后端接口与数据结构调整。

## Impact

- Affected specs: `miniprogram-client`（MODIFIED `REQ-MINI-024`、MODIFIED `REQ-MINI-027`）
- Affected code: `assets/icons/sprite.png`、`utils/icons.js`、`pages/driver/certificates.js` / `.wxml` / `.wxss`
- 无数据库、后端接口与部署变更。

# 司机档案视觉美化与精灵图扩格

## Why

用户要求「司机档案」按效果图美化并复用既有单张精灵图，缺少的小图标补充后合并进同一张精灵图，避免新增独立图片文件。原页面为纯表单卡片列表，与效果图的信息层级、蓝色头部与证件概览差距明显；原精灵图 8×4 共 32 格已全部占满，需扩格并新增 6 个线框/证件/复制/提示图标。

## What Changes

- `pages/driver/profile` 按效果图重构：蓝色渐变头部与装饰圆、悬浮档案总览卡（头像与绿色认证徽章、姓名与身份胶囊、档案状态标签、司机编号与复制入口、业务状态绿点、用户编号与注册时间）、基本信息卡（姓名、服务状态、审核意见）、证件资质审核卡（三类证件当前版本状态与「已认证 X/2」概览）、底部固定「进入我的证件」按钮与提示语；保留未登录、加载中、未建档与姓名编辑流程。
- 精灵图 `assets/icons/sprite.png` 由 8×4（32 格）扩展为 8×5（40 格、38 个已登记图标），前 32 格坐标不变，第 5 行新增 `ic-person-line`、`ic-check-circle-line`、`ic-id-card`、`ic-id-card-white`、`ic-copy`、`ic-info-circle`；`utils/icons.js` 登记新坐标，仍由 `components/sprite-icon` 统一裁剪。
- 展示字段全部取自既有 `GET /api/drivers/current`、`GET /api/users/me`、`GET /api/users/me/identities`、`GET /api/driver-certificates/drivers/{driverId}`，不臆造设计图中的手机号掩码或准驾车型信息。

## Impact

- Affected specs: `miniprogram-client`（MODIFIED `REQ-MINI-024`，ADDED `REQ-MINI-025`）
- Affected code: `src/cityrelay-miniprogram`（`assets/icons/sprite.png`、`utils/icons.js`、`pages/driver/profile.*`）
- 图片文件数不变（仍为精灵图 + 2 张大业务图）；无后端改动、无建库脚本改动。

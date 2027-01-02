# 个人中心视觉美化与全项目小图标精灵图

## Why

用户要求个人中心按设计效果图美化并增加菜单与统计小图标，同时把整个项目的小图标合并到一张图中以减少图片存储与文件数。此外，上一轮司机工作台新增 Tab 的实现遗漏了司机端集合中的「工作台」项，导致从个人中心进入工作台时高亮仍停留在个人中心，需一并修复并固化高亮回退约束。

## What Changes

- 个人中心（`pages/profile`）按效果图重构：蓝色渐变头部与装饰圆、头像与认证徽章、身份胶囊、编号与资质标识、切换身份入口、悬浮统计卡（带彩色小图标与撮合绿点）、分组菜单彩色小图标与右侧箭头；保留双版分组、统计口径与退出登录。
- 全项目小图标合并为单张 `assets/icons/sprite.png`（8 列 × 4 行、32 格、96×96 逻辑像素）：含原 16 个 tabbar 图标、微信图标及 15 个新增彩色小图标；新增 `utils/icons.js` 坐标映射与 `components/sprite-icon` 裁剪组件；删除原 `assets/tabbar/` 16 个文件与 `assets/icons/wechat.png`。
- `custom-tabbar` / 登录页 / 个人中心统一改用精灵图标；补齐司机端「工作台」Tab 项并增加当前页标识不在集合内时回落集合首项的防御，修复工作台高亮落在个人中心的问题。

## Impact

- Affected specs: `miniprogram-client`（MODIFIED `REQ-MINI-005`、`REQ-MINI-007`，ADDED `REQ-MINI-024`）
- Affected code: `src/cityrelay-miniprogram`（`assets/icons`、`components/sprite-icon`、`components/custom-tabbar`、`utils/icons.js`、`pages/profile`、`pages/auth/login`）
- 图片资源由 19 个文件（含 2 张大业务图）收敛为 3 个文件（精灵图 + 2 张大业务图）；无后端改动。

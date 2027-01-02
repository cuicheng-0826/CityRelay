# 变更：发布货源步骤操作栏透明背景并移除页内底部导航

## 1. 背景

用户反馈：发布新货源进入步骤时下方的底部导航不应展示（该调整已由用户在 WXML 中移除 `custom-tabbar`）；吸底操作栏按钮紧贴屏幕最底部；操作栏的白色背景条视觉不佳。

## 2. 变更内容

1. `pages/publish/publish.wxml`：移除 `custom-tabbar`（用户已处理）与根节点 `has-tabbar` 类；`publish.json` 清理 `custom-tabbar` 组件注册。
2. `pages/publish/publish.wxss`：`.submit-area` 改为透明背景（移除白底、上边框与阴影），`bottom` 为 `calc(24rpx + env(safe-area-inset-bottom))`（不贴屏幕底边）；`.page` 底部留白调整为 `calc(200rpx + env(safe-area-inset-bottom))`。
3. OpenSpec：MODIFIED `REQ-MINI-018`——发布页不再展示自绘底部导航，步骤操作栏吸底于页面底部（安全区上方、不贴屏幕底边）、背景透明；同步修正场景表述。

## 3. 范围

- 包含：`src/cityrelay-miniprogram/pages/publish/publish.{wxml,wxss,json}`；`miniprogram-client` MODIFIED `REQ-MINI-018`。
- 不包含：向导流程逻辑、步骤校验与草稿行为（不变）；其余带 `custom-tabbar` 的 Tab 页面（不变）。

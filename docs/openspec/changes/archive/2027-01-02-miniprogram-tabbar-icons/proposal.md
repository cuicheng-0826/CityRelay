# 变更提案：小程序底部导航图标与当前栏目高亮

## 1. 变更背景

2027-01-02 小程序双端走查发现两处问题：

1. 自绘底部导航仅展示文字，缺少图标与样式，与设计图（`docs/design-img/01_CityRelay_总览图拆分/`）不一致。
2. 点击底部导航或页面内入口切换栏目后，当前栏目未高亮——`index.wxml` 中 `class="tabbar-item {{key === current ? 'active' : ''}}"` 引用了未定义变量 `key`（应为循环项 `tab.key`），导致 `active` 类永不生效。

## 2. 变更目标

1. 为三套 Tab 集合的每个 Tab 提供图标（未选中灰色、选中品牌蓝）与文字组合样式，图标资源置于 `src/cityrelay-miniprogram/assets/tabbar/`：
   - 货主端：发货（卡车）、我的货源（清单）、撮合成交（握手）、个人中心（用户）；
   - 司机端：货源大厅（店铺）、我的报价（清单）、成交记录（时钟）、个人中心（用户）；
   - 未登录态：首页（房子）、货源大厅（店铺）、登录（钥匙）、个人中心（用户）。
2. 修复高亮判定为 `tab.key === current`，并监听 `active` 属性变化同步当前项；页面通过 `active` 标识的当前栏目与 Tab 集合 key 一致时，图标与文字同步高亮。
3. 个人中心货主版菜单「我的货源管理 / 我的货源附件」改为重定向到 Tab 页（`tab:/pages/freight/mine`），与其它 Tab 入口的层级口径一致。

## 3. 范围

- 包含：`src/cityrelay-miniprogram/components/custom-tabbar/{index.js,index.wxml,index.wxss}`、`assets/tabbar/*.png`（16 个，8 图标 × 2 状态）、`pages/profile/profile.js` 菜单跳转口径；`miniprogram-client` MODIFIED `REQ-MINI-007`。
- 不包含：后端、Web 前端、数据库结构、页面业务逻辑。

## 4. 影响

- 仅小程序端底部导航视觉与高亮定位，不改变接口契约与权限判定。

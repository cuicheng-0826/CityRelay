# tasks: miniprogram-tabbar-icons

## 1. 图标与样式

- [x] 1.1 生成 `assets/tabbar/` 下 8 个图标 × 2 状态（灰 `#8a919f` / 蓝 `#1f6feb`）共 16 个 PNG（96×96）
- [x] 1.2 `custom-tabbar` 三套 Tab 集合补充 `icon` / `iconActive`，模板增加图标与文字结构
- [x] 1.3 样式调整为白底、上分隔线、图标在上文字在下、选中蓝色高亮（移除原顶部指示条）

## 2. 高亮定位

- [x] 2.1 修复 WXML 高亮判定为 `tab.key === current`
- [x] 2.2 组件监听 `active` 属性变化同步 `current`
- [x] 2.3 个人中心货主版菜单「我的货源管理 / 我的货源附件」改为 `tab:` 重定向前缀

## 3. 验证

- [x] 3.1 小程序静态校验（21 页 / 33 个 JS 文件 / 组件 WXML 绑定 / 图标资源存在 / 页面 `active` 值均属于 Tab 集合）0 错误
- [x] 3.2 `openspec validate --all --strict` 通过

## 4. 文档

- [x] 4.1 同步 `docs/AI_HANDOFF_PROMPT.md`、`README.md`、`docs/openspec/docs/08-已知限制与待验证事项.md` 与项目日志

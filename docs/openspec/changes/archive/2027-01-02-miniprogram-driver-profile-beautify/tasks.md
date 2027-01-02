# 实施任务：司机档案视觉美化与精灵图扩格

- [x] 将 `assets/icons/sprite.png` 扩展为 8×5 格并绘制 6 个新图标，前 32 格保持不变
- [x] 更新 `utils/icons.js` 行列数与图标名映射（`ROWS = 5`、`NAMES` 38 项）
- [x] 按效果图重构 `pages/driver/profile` 的 JS / WXML / WXSS / JSON，注册 `sprite-icon`
- [x] 从档案、用户资料、登录身份与司机证件接口聚合真实展示字段，保留建档与姓名编辑流程
- [x] 全量 JS/JSON 静态校验、图标引用与像素核对、Node mock 五场景验证
- [x] 归档变更并同步 README / AI_HANDOFF / 08 已知限制文档

# tasks: miniprogram-publish-wizard

## 1. 实现

- [x] 1.1 `pages/publish/publish.js`：新增 `step` / `steps` / `pricingType` / `pricingTypes` 状态与四步向导，`goNext` 先校验当前步骤并 `persistDraft` 保存本地草稿后再进入下一步，`prevStep` 保存并回退
- [x] 1.2 `pages/publish/publish.js`：`buildDefaultTitle` / `syncDefaultTitle` / `cityDisplayName` 按起终点生成默认标题（直辖市占位名回退省级名称），`onTitleInput` 手改后不再被覆盖、清空后重新生成
- [x] 1.3 `pages/publish/publish.js`：`validateStep` 分步校验（步骤 3 司机报价不要求期望运费），`validate` 全量校验返回首个失败步骤，提交失败自动切到对应步骤；`buildPayload` 按 `pricingType` 提交 `expectedPrice`（司机报价为 `null`）
- [x] 1.4 `pages/publish/publish.js`：`restoreDraft` / `clearDraft` / `resetForm` 恢复与清理本地步骤草稿 `cityrelay_publish_draft`
- [x] 1.5 `pages/publish/publish.wxml`：四步向导头部、四步卡片分组、定价模式三选项卡片、可见范围卡片、底部「上一步 / 保存草稿 / 保存并下一步 / 确认并自行上架」操作栏
- [x] 1.6 `pages/publish/publish.wxss`：步骤条、定价与可见范围选项、操作栏样式

## 2. 验证

- [x] 2.1 `node --check` 校验 `pages/publish/publish.js`；全量小程序 JS/JSON/WXML 静态校验通过
- [x] 2.2 Node mock 验证分步校验与保存前进、默认标题生成/手改保护/清空重生成、定价模式 payload（1/2/3）、草稿恢复与清理、提交与保存草稿
- [x] 2.3 Edge 渲染四步预览核对步骤条、定价选项与底部操作栏布局
- [x] 2.4 `openspec validate --all --strict` 通过

## 3. 文档

- [x] 3.1 同步 `docs/AI_HANDOFF_PROMPT.md`、`README.md`、`docs/openspec/docs/08-已知限制与待验证事项.md` 与项目日志

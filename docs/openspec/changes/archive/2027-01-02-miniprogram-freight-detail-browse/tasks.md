# Tasks

## 1. 小程序修复

- [x] 1.1 `utils/api.js` 新增 `getFreightBrowseDetailApi(freightId, options)` 并导出。
- [x] 1.2 `pages/freight/detail.js` `loadDetail` 改用浏览详情接口（发布人自身场景的列表补全/状态操作仍用本人接口）。

## 2. 验证

- [x] 2.1 `node --check`、全量 34 JS / 28 JSON / 23 WXML 事件处理器静态校验通过。
- [x] 2.2 Node mock：发布人查看自身货源（browse 200，isPublisher=true）、司机查看他人货源（browse 200，isPublisher=false）、货源不存在（browse 404 → loadError 错误态）三类场景通过。

## 3. 归档与文档

- [x] 3.1 `openspec validate --all --strict` 通过后归档本变更（ADDED `REQ-MINI-021`）。
- [x] 3.2 同步 README.md、docs/AI_HANDOFF_PROMPT.md、docs/openspec/docs/08-已知限制与待验证事项.md 计数与条目；追加工作日志。

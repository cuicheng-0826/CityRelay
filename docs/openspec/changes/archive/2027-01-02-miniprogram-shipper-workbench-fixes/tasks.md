# tasks: miniprogram-shipper-workbench-fixes

## 1. 修复与改名

- [x] 1.1 我的货源动作确认文案按 `data-action` 显式取值（修复「上架」误提示「下架」）
- [x] 1.2 底部导航货主端/未登录态末项改为「个人中心」
- [x] 1.3 个人中心页标题、共用页标题映射与登录提示同步为「个人中心」

## 2. 验证

- [x] 2.1 小程序静态校验（JSON / JS 语法 / require / WXML 绑定）0 错误
- [x] 2.2 重新发布并重建 `cityrelay-api` 容器，`GET /api/quotations/mine?pageIndex=1&pageSize=10` 不再 404（未认证 401、已认证 200）
- [x] 2.3 `openspec validate --all --strict` 通过

## 3. 文档

- [x] 3.1 同步 `docs/AI_HANDOFF_PROMPT.md`、`README.md`、`docs/openspec/docs/08-已知限制与待验证事项.md` 与项目日志

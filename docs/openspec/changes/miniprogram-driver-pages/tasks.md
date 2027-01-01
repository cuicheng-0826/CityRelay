# tasks: miniprogram-driver-pages

## 1. 后端只读查询扩展

- [ ] 1.1 `GET /api/quotations/mine`：本人全部司机档案报价分页（含货源摘要），服务实现与 `IFreightDealService.GetMyDealsAsync` 同构
- [ ] 1.2 `GET /api/deals/mine` 增加可选 `dealStatus` 参数（枚举校验、不传语义不变）
- [ ] 1.3 集成测试：quotation mine（司机报价可见、他人不可见、分页校验）、deal mine 状态筛选（合法/非法/缺省）

## 2. 页面开发

- [x] 2.1 `pages/driver/home` 司机工作台：头部与接单状态只读、统计（「已报价」待 `GET /api/quotations/mine` 接入）、资质自检清单、车辆管理入口、推荐货源；司机端 Tab 1 与闪屏/登录/未登录首页司机入口改指工作台
- [ ] 2.2 `pages/index/index` 货源大厅增强：卡片信息密度、内联报价表单（资格前置、车辆下拉、备注）
- [ ] 2.3 `pages/quote/mine` 我的报价：状态筛选、报价卡片与议价提示、动作矩阵
- [ ] 2.4 `pages/freight/detail` 司机视角：当前报价卡、议价时间线、动作矩阵、成交达成卡片
- [ ] 2.5 `pages/deal/mine` 状态页签接入 `dealStatus` 参数

## 3. 验证

- [ ] 3.1 `dotnet build` 0 错误 0 警告，新增集成测试与定向回归通过
- [ ] 3.2 静态校验与场景走查：内联报价资格阻断、报价动作矩阵各状态、成交状态页签
- [ ] 3.3 `openspec validate --all --strict` 通过

## 4. 文档

- [ ] 4.1 同步 `README.md`、`docs/AI_HANDOFF_PROMPT.md`、`docs/openspec/docs/08-已知限制与待验证事项.md` 与项目日志

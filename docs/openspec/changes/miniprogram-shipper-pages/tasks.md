# tasks: miniprogram-shipper-pages

## 1. 页面开发

- [ ] 1.1 `pages/shipper/home` 货主工作台：统计头部、发布入口、页签、招募中货源卡片、收到的报价聚合区与快捷动作
- [ ] 1.2 `pages/publish/publish` 分组表单化：四个分组呈现、附件上传（`wx.chooseMedia`+`wx.uploadFile`）、指定司机可见（解除首期仅公开限制）
- [ ] 1.3 `pages/freight/detail` 货主视角：报价议价态呈现（已出价 / 待对方确认）、动作矩阵（接受 / 发起议价出价弹窗 / 拒绝）、底部货源操作
- [ ] 1.4 `pages/deal/detail` 货主视角单据化：成交横幅、固化快照、时间线、一键拨打、解除申请表单化弹层（原因多选映射）

## 2. 验证

- [ ] 2.1 静态校验：页面文件、JSON、JS 语法、require 引用、WXML 绑定
- [ ] 2.2 场景走查：发布含附件与指定司机可见全流程、报价聚合与动作矩阵各状态、成交单据展示与解除申请提交
- [ ] 2.3 `openspec validate --all --strict` 通过

## 3. 文档

- [ ] 3.1 同步 `README.md`、`docs/AI_HANDOFF_PROMPT.md`、`docs/openspec/docs/08-已知限制与待验证事项.md` 与项目日志

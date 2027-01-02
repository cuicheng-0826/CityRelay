# Tasks

- [x] 精灵图追加 `ic-driver-license`（证件卡 + 方向盘）与 `ic-qualification-cert`（证书 + 奖章丝带）两个 96×96 图标至第 5 行第 7、8 格，配色 `rgb(43,52,69)` 与既有 `ic-id-card` 一致
- [x] `utils/icons.js`：登记两个新图标名称与坐标（idx 38、39），总数为 40，前 38 个坐标不变
- [x] `pages/driver/certificates.js`：`CERT_DEFS` 增加 `icon`，分组数据输出 `iconName`（身份证 `ic-id-card`、驾驶证 `ic-driver-license`、从业资格证 `ic-qualification-cert`）
- [x] `pages/driver/certificates.wxml`：缩略图改渲染 `<sprite-icon class="thumb-icon" name="{{item.iconName}}" size="64" />`，保留已生成/未生成文案
- [x] `pages/driver/certificates.wxss`：移除 `.thumb-plus`，新增 `.thumb-icon` 未生成透明度 0.4、`thumb-done` 正常显示
- [x] 验证：`node --check` 语法检查；精灵图像素比对确认仅第 5 行第 7、8 格变化（diff bbox 581,389–753,475，尺寸仍为 768×480）；全量 JS / 31 个 JSON / 23 个 WXML 事件与标签配对检查 0 错误；Node mock 16 项断言全通过（40 个图标登记、三处坐标与裁剪样式、图标像素非空、列表三类分组 `iconName` 映射、已生成/未生成状态保持、WXML 不再含 `+` 号占位、WXSS 弱化规则）
- [x] OpenSpec `validate miniprogram-cert-list-type-icons --strict` 通过；归档并同步 README、交接提示、已知限制与工作日志

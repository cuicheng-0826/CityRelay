# Tasks

- [x] 绘制 3 个 96×96 彩色证件卡插图（身份证蓝紫卡、驾驶证绿色卡、从业资格证金色卡，均含头像/信息条/边框与柔和阴影）并合并入精灵图第 6 行第 1、2、3 格；精灵图扩展为 768×576（8 列 × 6 行），前 40 格像素不变
- [x] `utils/icons.js`：`ROWS` 改为 6，`NAMES` 追加 `ic-id-card-color`、`ic-driver-license-color`、`ic-qualification-cert-color`（总数 43）
- [x] `pages/driver/certificates.js`：三类证件图标改为彩色卡图标；无证件状态文案与空提示改为「未上传」
- [x] `pages/driver/certificates.wxml`：主卡标题副标题、提示条右箭头、已上传彩色卡缩略图 / 未上传加号虚线占位、右上角「查看证件 >」（`catchtap`）、右下角「＋ 去上传」（`catchtap`）
- [x] `pages/driver/certificates.wxss`：重写缩略图、分组字段、操作入口、拍摄指南迷你证件卡示例样式，移除旧线框/已生成样式
- [x] 验证：精灵图尺寸 768×576 且与 HEAD 比对仅第 6 行前 3 格变化；全量 JS `node --check`、31 个 JSON 解析、23 个 WXML 事件与标签配对检查 0 错误；Node mock 21 项断言全通过（43 图标登记与坐标/裁剪样式、三类分组图标映射、已认证/未上传状态与有效期限/准驾车型字段、查看证件/去上传分支、文案与样式断言）；本地静态 HTML 模拟页面截图核对与参考图布局一致
- [x] OpenSpec `validate miniprogram-cert-list-card-layout --strict` 通过；归档并同步 README、交接提示、已知限制与工作日志

# Tasks

- [x] `pages/driver/certificates.js`：`CERT_DEFS` 中驾驶证 `extraLabel` 由「准驾车型」改为「有效期限」，从业资格证由「从业类别」改为「有效期限」
- [x] `pages/driver/certificates.js`：有效期限计算扩展到三类证件（`issueDate` + `expiryDate` 展示范围，仅 `expiryDate` 展示有效期至，缺失降级 `--`）
- [x] 验证：全量 JS `node --check`、JSON 解析、WXML 事件与标签配对检查 0 错误；Node mock 断言三类分组 `extraLabel` 均为「有效期限」、驾驶证明细与从业资格证明细按日期拼接、未上传分组保持 `--`
- [x] OpenSpec `validate miniprogram-cert-list-expiry-field --strict` 通过；归档并同步 README、交接提示、已知限制与工作日志

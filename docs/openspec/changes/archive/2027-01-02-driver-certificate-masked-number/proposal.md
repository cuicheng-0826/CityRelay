# Proposal: 司机证件号码脱敏回显

## Why

小程序「我的证件」与证件详情页此前仅显示「已填写（不回显）」，用户无法核对已登记的身份证号。需要在数据库中继续加密保存的前提下，向证件所属司机回显经过隐藏处理的号码。

## What Changes

- `DriverCertificateDto` 新增 `MaskedCertificateNumber`；`DriverCertificateService.MapToDto` 解密密文并脱敏（18 位保留前 6 后 4，如 `110101********1234`；短号码按长度保留首尾），不返回明文、密文或 HMAC。
- 小程序 `pages/driver/certificates` 与 `pages/driver/certificate-detail` 展示服务端脱敏值；更新表单不预填脱敏值，提示重新输入完整号码。
- `DriverCertificateServiceTests` 增加脱敏与无明文泄露断言；构建、定向集成测试与容器端到端验证通过。
- ADDED `REQ-DV-040`，MODIFIED `REQ-MINI-027`。

## Impact

- 不改 R3.1 建库脚本、表结构、加密存储方式与 HMAC 查重；后台管理接口响应口径不变。

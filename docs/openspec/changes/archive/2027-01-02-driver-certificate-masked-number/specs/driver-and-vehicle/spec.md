## ADDED Requirements

### Requirement: REQ-DV-040 司机证件号码脱敏回显

司机证件查询接口 `GET /api/driver-certificates/drivers/{driverId}` 与 `GET /api/driver-certificates/{certificateId}` MUST 在 `DriverCertificateDto.MaskedCertificateNumber` 中返回脱敏后的证件号码；18 位身份证 MUST 保留前 6 位与后 4 位、中间以星号替代（如 `110101********1234`），短号码按长度保留首尾字符。未设置证件号码时 MUST 返回 null；响应 MUST NOT 包含证件号码明文、密文或 HMAC 摘要，数据库加密存储与查重语义 MUST 保持不变。脱敏值仅用于展示，不得作为再次提交的输入。

#### Scenario: 已设置身份证号的脱敏回显

- **GIVEN** 司机当前版本身份证已加密保存号码 `110101199001011234`
- **WHEN** 本人调用司机证件查询接口
- **THEN** 返回 `maskedCertificateNumber = 110101********1234`、`hasCertificateNumber = true`，响应中不包含明文、密文或 HMAC

#### Scenario: 未设置号码或解密异常

- **GIVEN** 证件未登记号码，或密文不可解密
- **WHEN** 调用司机证件查询接口
- **THEN** `maskedCertificateNumber` 为 null，不返回明文或异常详情

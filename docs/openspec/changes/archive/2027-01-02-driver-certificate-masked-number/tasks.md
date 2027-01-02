# Tasks: 司机证件号码脱敏回显

- [x] `DriverCertificateDto` 新增 `MaskedCertificateNumber`，`DriverCertificateService.MapToDto` 解密并脱敏，不返回明文、密文或 HMAC
- [x] 小程序「我的证件」列表与证件详情展示脱敏号码；更新表单不预填脱敏值并提示重新输入完整号码
- [x] `DriverCertificateServiceTests.Create_ShouldStoreCiphertextAndHashWithoutPlaintext` 增加 `110101********1234` 与无明文断言
- [x] 验证：`dotnet build` 0 警告 0 错误、`DriverCertificateServiceTests` 23/23、`dotnet publish` + `docker-compose up -d --build cityrelay-api`、端到端 `maskedCertificateNumber=110101********1234` 且响应无明文；小程序静态校验与 mock 3/3
- [x] OpenSpec 严格校验并归档，同步计数与文档

# File, Configuration and Audit

## Purpose
定义私有文件管理、非秘密配置和系统审计日志。

## Requirements

### Requirement: 文件私有存储
系统 MUST 将文件本体保存在文件系统或对象存储，数据库仅保存文件元数据与内部定位。

#### Scenario: 访问业务附件
- WHEN 用户请求访问文件
- THEN 系统 MUST 先校验对应业务资源权限
- AND MUST NOT 暴露永久公开文件地址。

### Requirement: 文件安全校验
系统 MUST 在服务端校验实际文件内容、大小和类型，不得信任客户端 MIME 类型或扩展名。

### Requirement: 非秘密配置
系统 MUST 仅在配置表保存非秘密配置；密钥、密码、Token 签名密钥和连接字符串 MUST NOT 存入配置表。

### Requirement: 审计日志
系统 MUST 对关键业务和管理操作记录审计信息。

#### Scenario: 写入审计日志
- WHEN 系统记录审计操作
- THEN MUST NOT 写入密码、Token、证件号明文、手机号明文或秘密凭据。
- AND 审计日志 MUST 采用只新增的业务访问策略。

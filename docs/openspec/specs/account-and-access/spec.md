# Account and Access

## Purpose
定义个人账户、登录会话及后台角色权限行为。

## Requirements

### Requirement: 统一个人账户
系统 MUST 使用统一个人账户表示自然人，不得为货主和司机分别创建互不关联的登录账户。

#### Scenario: 同一用户兼具货主与司机身份
- WHEN 一个用户建立司机档案并发布货源
- THEN 系统 MUST 将两类业务行为关联到同一个 `Users` 账户。

### Requirement: 安全登录会话
系统 MUST 支持登录、刷新、主动退出和会话撤销；Refresh Token MUST 仅以 Hash 形式保存。

#### Scenario: Refresh Token 轮换
- WHEN 用户成功轮换 Refresh Token
- THEN 旧会话撤销与新会话创建 MUST 在同一事务中完成
- AND 系统 MUST 能检测已撤销旧 Token 的重放使用。

### Requirement: 后台角色权限
系统 MUST 通过后台角色和权限控制管理端操作；货主与司机 MUST NOT 被建模为后台角色。

#### Scenario: 未授权用户执行审核
- WHEN 不具备相应后台权限的用户调用审核操作
- THEN 系统 MUST 拒绝该操作
- AND MUST 不得仅依赖前端隐藏按钮实现授权。

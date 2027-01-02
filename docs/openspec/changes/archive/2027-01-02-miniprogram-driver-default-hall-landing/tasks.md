# Tasks

- [x] `pages/auth/login.js`：`afterLogin()` 司机默认跳转 `/pages/index/index`，货主保持 `/pages/shipper/home`，来源页优先逻辑不变
- [x] `pages/splash/splash.js`：已登录司机闪屏分流改为 `/pages/index/index`
- [x] `pages/home/home.js`：已登录司机访问首页时重定向 `/pages/index/index`
- [x] 验证：全量 JS `node --check`、31 个 JSON 解析 0 错误；Node mock 断言登录（司机/货主/来源页优先）、闪屏与首页分流均按新口径跳转
- [x] OpenSpec `validate miniprogram-driver-default-hall-landing --strict` 通过；归档并同步 README、交接提示、已知限制与工作日志

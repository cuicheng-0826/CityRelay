# tasks: miniprogram-login-design

## 1. 资源与页面

- [x] 1.1 生成顶部品牌插画 `assets/images/login-hero.png`（750×440，城际楼群与货运卡车）与微信图标 `assets/icons/wechat.png`（120×120 RGBA）
- [x] 1.2 重排 `pages/auth/login.wxml`：插画头部、欢迎标题、微信主按钮、手机号密码次按钮、折叠表单、协议勾选、分隔线、常用身份单选项、底部说明
- [x] 1.3 重写 `pages/auth/login.wxss` 对齐设计图配色（微信绿 `#07c160`、白色卡片、浅蓝渐变头部）与间距；`login.json` 调整导航栏标题与背景
- [x] 1.4 `login.js` 增加 `formVisible` 状态与 `toggleForm` 方法，手机号密码表单默认折叠

## 2. 验证

- [x] 2.1 `node --check` 校验 `login.js`，JSON 解析校验 `login.json`，资源文件存在性校验
- [x] 2.2 `openspec validate --all --strict` 通过

## 3. 文档

- [x] 3.1 同步 `docs/AI_HANDOFF_PROMPT.md`、`README.md`、`docs/openspec/docs/08-已知限制与待验证事项.md` 与项目日志

# Proposal: 我的证件分组卡统一展示有效期限

## Why

「我的证件」（`pages/driver/certificates`）三类分组卡的第三行字段当前为身份证「有效期限」、驾驶证「准驾车型」、从业资格证「从业类别」。既有证件接口不提供准驾车型与从业类别字段，两行此前只能固定降级为 `--`，对司机没有信息价值；而接口已提供签发日期与有效期至，可统一展示为有效期限。本次将驾驶证与从业资格证的字段标签改为「有效期限」，并让三类证件均计算展示有效期限。

## What Changes

- `pages/driver/certificates.js`：
  - `CERT_DEFS` 中驾驶证、从业资格证的 `extraLabel` 均由「准驾车型」「从业类别」改为「有效期限」，与身份证一致。
  - 有效期限计算由仅身份证扩展到三类证件：当前版本同时存在 `issueDate` 与 `expiryDate` 时展示「签发日期 ~ 有效期至」，仅有 `expiryDate` 时展示有效期至，均缺失时降级为 `--`。
- 不改 WXML 结构、样式、图标、后端接口与数据库结构。
- 更新 OpenSpec 基线 `REQ-MINI-027`（补充三类分组字段统一为证件姓名、证件号码与有效期限，并新增对应场景）。

## Scope

- 包含：「我的证件」列表分组卡字段标签与有效期限取值逻辑；OpenSpec 基线更新（`REQ-MINI-027`）。
- 不包含：证件详情页、车辆证件页、其他页面；后端接口与数据结构调整；真机/微信开发者工具实测。

## Impact

- Affected specs: `miniprogram-client`（MODIFIED `REQ-MINI-027`）
- Affected code: `pages/driver/certificates.js`
- 无数据库、后端接口与部署变更。

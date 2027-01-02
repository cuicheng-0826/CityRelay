# Proposal: 修复司机档案页 WXML 编译报错

## Why

司机档案页 `pages/driver/profile.wxml` 在头像占位处使用 `{{(driver.driverName || nickname || '司')[0]}}`。微信 WXML 表达式不支持对括号运算结果直接做下标取值，导致页面编译报错。

## What Changes

- 在 `pages/driver/profile.js` 新增 `avatarInitial()` 与 `avatarText` 字段，分别在 `onShow()` 与 `loadDriver()` 的未建档/已建档分支计算头像占位首字。
- `pages/driver/profile.wxml` 改为绑定 `{{avatarText}}`，移除 WXML 内的括号表达式下标取值。
- MODIFIED `REQ-MINI-025`，补充 WXML 表达式兼容性约束与对应场景。

## Impact

- 仅影响 `pages/driver/profile`；不涉及后端、精灵图、权限或其他页面。
- 头像占位展示结果与修复前预期一致（姓名首字，缺省为「司」）。

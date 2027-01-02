## **一、tasks.md 与增量规格的对应关系**

为了避免后续 AI 开发时出现“有需求但没有任务”或“有任务却找不到需求来源”的情况，建议将之前的任务清单按以下关系核对。

| tasks.md 阶段               | 对应增量规格                                             |
| --------------------------- | -------------------------------------------------------- |
| 1. 项目环境与数据库基线核验 | database-baseline                                        |
| 2. EF Core 数据层建设       | database-baseline                                        |
| 3. 数据库 Migration         | database-baseline                                        |
| 4. 用户与身份认证           | account-and-access                                       |
| 5. 后台角色与权限           | role-and-permission                                      |
| 6. 司机管理                 | driver-and-vehicle                                       |
| 7. 车辆管理                 | driver-and-vehicle                                       |
| 8. 货源管理                 | freight-publishing                                       |
| 9. 报价与议价               | quotation-and-negotiation                                |
| 10. 撮合成交记录            | deal-record                                              |
| 11. 文件管理                | file-config-audit                                        |
| 12. 系统配置与审计          | file-config-audit                                        |
| 13. 前端业务页面            | 对应全部业务规格                                         |
| 14. 测试与质量验证          | 对应全部业务规格                                         |
| 15. 部署与交付              | database-baseline、account-and-access、file-config-audit |
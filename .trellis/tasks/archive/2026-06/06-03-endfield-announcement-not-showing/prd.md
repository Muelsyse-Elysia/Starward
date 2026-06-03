# 终末地公告不显示排查

## Goal

定位并修复终末地 `endfield_cn` / `endfield_bilibili` 喇叭入口仍不显示游戏内公告的问题，先通过日志和源码确认失败阶段，再实施最小有效修复。

## Requirements

- 先排查，不盲目改动：确认问题发生在入口触发、账号中心凭据捕获、OAuth/U8 交换、`gate_bulletin` URL 构造、公告 WebView 初始化/导航、内部导航白名单或页面渲染哪个阶段。
- 保持当前父任务边界：只支持 `endfield_cn` 与 `endfield_bilibili`；`endfield_global` 不启用公告入口。
- 终末地公告仍必须使用游戏内 WebView：`https://ef-webview.hypergryph.com/page/gate_bulletin`，不得回退到官网新闻页或未验证的 `/gameBulletin`。
- 短期凭据 `loginToken`、OAuth token、U8 token、Cookie、完整 token URL 不得写入数据库、配置、导出、持久 UI 状态或日志。
- 如果已有账号中心登录态，应尽量静默打开公告；如果没有登录态，可以在同一个公告窗口内引导登录，但不能弹第二个独立凭据窗口。
- 明日方舟公告窗口路径和 HoYo 公告/红点逻辑不能回退。
- 构建时按用户要求输出到 `D:/github/Starward/build/Starward`，但执行覆盖构建前必须确认风险。

## Acceptance Criteria

- [ ] 子任务记录排查结论：失败阶段、关键日志/源码证据、根因假设和最终根因。
- [ ] 如需修改代码，先给出最小修复计划，再实施。
- [ ] 修复后合同测试覆盖新边界或更新既有合同。
- [ ] 运行验证：`dotnet run --project src/Starward.ContractTests/Starward.ContractTests.csproj`、`dotnet build src/Starward/Starward.csproj -p:Platform=x64 --no-restore`、`git diff --check`、Trellis task validate。
- [ ] 如需 `build.ps1`，仅在主人确认后输出到 `build/Starward`，不新建额外构建目录。
- [ ] 记录剩余真实账号手工验证步骤。

## Notes

- 父任务：`.trellis/tasks/06-02-endfield-gacha-api-design`。
- 当前用户反馈：最新构建后，终末地游戏内公告仍不显示。

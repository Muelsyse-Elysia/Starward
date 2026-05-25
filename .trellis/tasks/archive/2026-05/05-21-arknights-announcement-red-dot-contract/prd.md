# 明日方舟公告红点与未读提醒 contract 研究

## Goal

验证 Hypergryph 是否存在稳定官方 unread/alert contract；没有 contract 前继续禁用红点。

## Parent Task

- Parent: `05-20-arknights-hoyo-platform-differences`
- Priority: P3

## Requirements

- 调查官方启动器或公开接口是否提供公告未读/提醒状态。
- 区分公开 feed 更新与个性化未读状态，不能用时间戳猜测未读。
- 不调用 HoYo `getAlertAnn`、GameNotice red-dot 或战绩 UID 路径。

## Acceptance Criteria

- [x] 研究记录明确是否存在官方 unread/alert contract。
- [x] 若不存在稳定 contract，结论保持不实现并说明原因。
- [x] 若存在 contract，后续实现任务列出请求字段、响应字段和隐私边界。

## Out of Scope

- 用本地打开历史伪造官方未读状态。
- 账号绑定红点能力实现。

## Completion Note (2026-05-26)

研究报告已产出：`research/red-dot-contract.md`。

最终结论为 **No-Go**：当前没有从官方 launcher web JS、公开 `batch_proxy get_url_config` / `get_announcement` 响应或 Starward 现有代码边界中证明稳定的 Hypergryph / Arknights unread / alert contract。`get_announcement` 只返回公开 feed 展示字段与单条 `jump_url`，`need_token` 只是官方 `openUrl` bridge 的登录提示，`start_ts` / `id` / `pin` 不能代表个性化未读状态。

因此本任务不写产品代码，不新增 Hypergryph 红点 service，不复用 HoYo `getAlertAnn` / `GameNoticeClient.IsNoticeAlertAsync` / UID 红点语义，也不使用本地打开历史或时间戳猜测未读。`arknights_cn` 继续只显示 P1 launcher feed，公告红点保持禁用。

# 明日方舟 Account Center 角色 UID 发现研究

## Goal

研究官方 Account Center WebView 是否能安全提供 UID、昵称、角色列表等非敏感信息。

## Parent Task

- Parent: `05-20-arknights-hoyo-platform-differences`
- Priority: P3

## Requirements

- 基于现有 Arknights gacha Account Center 经验，区分 transient credential 与可持久化非敏感标识。
- 不保存 x-account-token、x-role-token、Cookie 或请求头。
- 若可行，设计 provider-neutral role display model 或 Arknights 专用 role model。

## Acceptance Criteria

- [x] 研究结论说明可保存字段、禁止保存字段和刷新时机。
- [x] 若可行，拆后续实现任务；若不可行，记录原因。

## Research Result - 2026-05-26

- 研究记录：`research/role-uid-discovery.md`。
- 结论：Limited-Go。`/user/api/role/info` 可在用户显式 Account Center 捕获/同步会话中提供 `uid`、`name`、`channelId`，适合做本次会话内的校验或展示。
- 可保存字段：当前仅 `uid`；`name` 和 `channelId` 只能作为后续小任务的显示元数据候选，需单独定义陈旧数据策略。
- 禁止保存字段：`x-account-token`、`x-role-token`、`Cookie`、WebView 请求头、launcher token、device secret、私有签名材料。
- 刷新时机：仅限用户显式打开 Account Center WebView 或手动输入 token 的当前同步会话；无后台刷新 contract。
- 当前不拆 broad 实现任务。若后续实现，只能拆“同步成功后临时展示 role identity”这类小任务，且不得引入凭据持久化。

## Out of Scope

- 战绩/实时便笺实现。
- 账号登录/切换。

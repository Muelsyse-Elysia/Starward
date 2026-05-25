# 明日方舟账号登录与账号切换边界研究

## Goal

定义 Hypergryph 账号登录、账号切换、auth ticket 的安全边界，避免误套 HoYo 账号能力。

## Parent Task

- Parent: `05-20-arknights-hoyo-platform-differences`
- Priority: P3

## Requirements

- 梳理当前 HoYo 登录/账号切换/auth ticket 依赖的 stoken、mid、device_fp、GameBiz gating。
- 确认这些路径对 Arknights 均不适用，除非有独立官方 contract。
- 只允许研究 Account Center 非敏感角色/UID 发现，不研究游戏登录授权。

## Acceptance Criteria

- [x] 文档明确哪些能力禁止实现，哪些可以作为研究候选。
- [x] 没有 token/Cookie/device secret 持久化设计。

## Research Result - 2026-05-26

- 研究记录：`research/account-login-boundaries.md`。
- 结论：No-Go。当前不拆实现任务，不支持明日方舟游戏登录、账号切换或 auth ticket。
- HoYo 登录/auth ticket 依赖 `stoken`、`mid`、`device_fp`、HoYo `x-rpc-*` 请求头和米哈游 passport 接口；不能复用于 Hypergryph。
- HoYo 账号切换依赖 Unity/HoYo 注册表 ADL 字节和 HoYo UID 注册表键；不能复用于 Arknights。
- Arknights Account Center 当前仅验证了寻访记录同步所需的瞬时 `x-account-token` / `x-role-token` / 可选 `Cookie`，只允许用于当前 gacha 同步请求。
- 可作为后续研究候选：Account Center 非敏感角色/UID 发现；仍不得保存 token/Cookie/device secret。

## Out of Scope

- 自动登录/自动切号。
- 游戏 auth ticket。
- 保存账号 token/Cookie。
- 复用 HoYo/Miyoushe/HoYoLAB Cookie、角色、战绩、实时便笺或 SelfQuery 流程。

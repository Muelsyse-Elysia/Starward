# Hypergryph / Arknights 公告红点 Contract 研究

## 结论

**No-Go：暂不实现 Hypergryph / Arknights 公告红点或未读提醒。**

当前没有从官方 launcher web JS、公开 `batch_proxy` 响应或 Starward 现有能力边界中证明 Hypergryph 存在稳定、可公开调用的公告 unread / alert contract：

- 官方 launcher web JS 只观察到 `get_announcement_rsp.tabs` 被渲染为公告/新闻 feed。
- 公告和 banner 点击通过 `openUrl` 发送单条 `jump_url`，并携带 `isNeedToken` / `need_token` 作为官方 native bridge 打开链接时的登录提示。
- `get_announcement` 当前响应只有展示字段和跳转字段：`content`、`jump_url`、`start_ts`、`id`、`need_token`、`pin`、`tab_id`。
- 没有发现 `unread`、`alert`、`remind`、`read_state`、`last_read` 或类似字段可表达官方未读状态。
- `start_ts`、`id`、`pin` 和 feed 更新只能表达公开内容列表，不能代表个性化未读状态。
- Starward 现有红点实现是 HoYo `GameNoticeClient.IsNoticeAlertAsync` / `getAlertAnn` 路径，需要 HoYo game biz、region、UID；`arknights_cn` 没有 HoYoPlay `GameId`，`GameBannerAndPost.UpdateGameNoticeAlertAsync` 在 `CurrentGameId is null` 时直接隐藏 HoYo 公告按钮并返回。

因此本任务不写产品代码，不新增 Hypergryph 红点 service，不复用 HoYo `getAlertAnn` / `GameNoticeClient` / UID 红点语义，也不使用本地打开历史或时间戳猜测未读状态。Arknights 继续只显示 P1 launcher feed，并通过系统外部浏览器打开单条 `jump_url`。

## 研究边界与安全约束

本次研究只使用公开、低频、无账号态请求和本地静态代码阅读：

- 未发送账号 token。
- 未发送 Cookie。
- 未发送 device secret。
- 未发送真实 device id。
- 未发送私有签名。
- 未模拟 `HGJsBridge` / native bridge。
- 未调用 HoYo `getAlertAnn`。
- 未使用 HoYo UID、战绩 UID 或注册表 UID 参与 Arknights 判断。

## 已阅读的项目证据

- `src/Starward.Core/Hypergryph/HypergryphClient.cs`
  - 当前 Hypergryph launcher feed 只请求 `get_banner` 和 `get_announcement`。
  - 请求使用公开 launcher 参数：`appcode`、`channel`、`sub_channel`、`language`、`platform`、`source`。
- `src/Starward.Core/Hypergryph/HypergryphLauncherContent.cs`
  - 当前类型化模型覆盖 `banners[]` 与 `announcement tabs[]`。
  - Announcement item 模型只有 `content`、`jump_url`、`need_token`、`start_ts`。
- `src/Starward/Features/GameLauncher/HypergryphLauncherContentService.cs`
  - 只把公开 feed 转换为 `GameBanner` / `GamePostGroup`。
  - `start_ts` 仅格式化为展示日期。
- `src/Starward/Features/GameLauncher/GameBannerAndPost.xaml.cs`
  - `UpdateGameNoticeAlertAsync()` 在 `CurrentGameId is null` 时隐藏 `Button_InGameNotices` 并返回。
  - `arknights_cn` 没有 HoYoPlay `GameId`，因此不会进入 HoYo 红点请求。
- `src/Starward.Core/GameNotice/GameNoticeClient.cs`
  - HoYo 红点接口是 `getAlertAnn`，请求参数包含 HoYo game biz / region / UID。
  - 该语义不能用于 Hypergryph / Arknights。
- `src/Starward/Features/GameFeatureConfig.cs`
  - `arknights_cn` 未设置 `InGameNoticesWindow = true`。

## 官方 launcher web JS 证据

### Source

```text
D:/Hypergryph Launcher/1.3.1/res/web/index.b79717.js
```

### 搜索摘要

在官方 launcher web JS 中对相关关键词做去重统计：

| Pattern | Observed notable matches |
| --- | --- |
| `get_[a-z_]+` | `get_main_bg_image_rsp`、`get_single_ent_rsp`、`get_banner_rsp`、`get_announcement_rsp`、`get_sidebar_rsp`、`get_url_config_rsp` |
| `get_announcement` | 仅见 batch request / response 与 feed 渲染用途 |
| `need_token` / `isNeedToken` | 用于 `openUrl` bridge 参数 |
| `openUrl` | 用于打开 banner / announcement 的 `jump_url` |
| `launcher_notice` | 用于点击埋点，例如 `launcher_notice_jump_event` |
| `unread` / `getAlert` / `read_state` / `last_read` | 未发现可用 contract |

### Observed behavior

公告列表把 `get_announcement_rsp.tabs` 映射为 tab + item feed，item 字段来自单条 announcement：

```text
url: e.jump_url
title: e.content
date: ...
need_token: e.need_token
```

点击公告时调用官方 open bridge：

```text
hf.open({ url, isNeedToken: !!need_token }, {
  gameTarget: "announcement",
  launcherEventName: "launcher_notice_jump_event",
  launcherEventData: { appcode, jump_url, tab_id }
})
```

bridge 发送：

```text
SendMsgToNative("openUrl", { type, url, isNeedToken })
```

### Interpretation

官方 launcher JS 支持的是“公开 feed + 点击打开单条 URL”。`need_token` 是打开链接时的登录态提示，不是未读状态。埋点 `launcher_notice_jump_event` 记录点击行为，不是读取官方 unread / alert state。

## 公开请求 A：`get_url_config` + `get_announcement`

### Endpoint

```text
POST https://launcher.hypergryph.com/api/proxy/web/batch_proxy
Content-Type: application/json
```

### Request payload

```json
{
  "proxy_reqs": [
    {
      "kind": "get_url_config",
      "get_url_config_req": {
        "appcode": "GzD1CpaWgmSq1wew",
        "language": "zh-cn",
        "channel": "1",
        "sub_channel": "1",
        "platform": "Windows",
        "source": "launcher"
      }
    },
    {
      "kind": "get_announcement",
      "get_announcement_req": {
        "appcode": "GzD1CpaWgmSq1wew",
        "language": "zh-cn",
        "channel": "1",
        "sub_channel": "1",
        "platform": "Windows",
        "source": "launcher"
      }
    }
  ]
}
```

### Result summary

- HTTP request succeeded.
- Top-level response field: `proxy_rsps`。
- `get_url_config_rsp` only returned:

```json
{
  "payment_url": "https://user.hypergryph.com/payment/arknights/?source_from=launcher"
}
```

- `get_announcement_rsp` returned:
  - `data_version`: empty string in this observation.
  - `tabs`: 2 groups.
  - `公告`: 3 announcement items.
  - `新闻`: 1 announcement item.
  - Item fields observed:
    - `content`
    - `jump_url`
    - `start_ts`
    - `id`
    - `need_token`
    - `pin`
  - Group field observed:
    - `tab_id`

Representative observed items:

```text
公告 / id=172 / need_token=true / pin=0 / jump_url=https://ak.hypergryph.com/news/3044
公告 / id=162 / need_token=true / pin=0 / jump_url=https://ak.hypergryph.com/news/3046
新闻 / id=173 / need_token=true / pin=0 / jump_url=https://ak.hypergryph.com/news/2823
```

### Interpretation

`get_url_config` 没有返回 unread / alert endpoint。`get_announcement` 返回公开 feed 数据，且没有未读、已读、提醒、last-read cursor 或账号绑定状态。`data_version` 可能可用于内容缓存或版本比较，但它不是个性化 unread contract；本次观测为空，也不能作为红点依据。

## Candidate 评估

| Candidate | Source | Can represent official unread / alert? | Privacy/account boundary | Gate result |
| --- | --- | --- | --- | --- |
| `get_announcement_rsp.tabs[].announcements[]` | `batch_proxy get_announcement` | No. Public feed list only. | Public request; no account state sent. | Reject |
| `announcements[].start_ts` | Feed item timestamp | No. Time is display metadata; guessing unread from it would be local pseudo-state. | Public metadata. | Reject |
| `announcements[].id` | Feed item id | No. Stable id can identify item but not per-user read state. | Public metadata. | Reject |
| `announcements[].pin` | Feed item pin marker | No. Pin is presentation ordering/state, not unread. | Public metadata. | Reject |
| `announcements[].need_token` | Official openUrl bridge hint | No. Indicates link opening may need token, not unread/remind state. | Would require official native bridge/token to act on; not used. | Reject |
| HoYo `getAlertAnn` | Starward HoYo `GameNoticeClient` | No for Arknights. HoYo-specific endpoint and UID semantics. | Requires HoYo game biz / region / UID. | Forbidden |
| Local opened-history tracking | Starward could invent it | No. Not official unread state. | Local-only but out of scope. | Forbidden |

## Gate Checklist

| Gate | Result | Evidence |
| --- | --- | --- |
| Official unread / alert endpoint exists | Fail | No such endpoint found in launcher JS or `batch_proxy` response. |
| Official response fields express unread/remind state | Fail | Observed fields are feed display / jump metadata only. |
| Contract distinguishes public feed update from personalized unread state | Fail | No account-bound or official read cursor contract found. |
| No token/Cookie/device secret/real device id/private signature required for research | Pass | None sent. |
| Does not call HoYo `getAlertAnn` / GameNotice red-dot | Pass | Research only; Starward code keeps Arknights out via `CurrentGameId is null`. |
| Does not guess unread from timestamp/id/local history | Pass | No product code written; report explicitly rejects this. |

## Product Decision

- 不新增 Hypergryph announcement red-dot service。
- 不新增 Hypergryph unread / alert model。
- 不把 `get_announcement` 的 `start_ts`、`id`、`pin` 或 `data_version` 当红点状态。
- 不复用 HoYo `GameNoticeClient.IsNoticeAlertAsync`、`getAlertAnn`、HoYo UID 或战绩 UID。
- 不通过本地打开历史伪造官方未读状态。
- 继续保持 `arknights_cn` 未启用 `InGameNoticesWindow`，并在 `CurrentGameId is null` 时不进入 HoYo 公告按钮 / 红点路径。

## 后续 Go 条件

只有未来官方 launcher contract 明确返回以下任一能力时，才重新评估实现：

- 明确的 unread / alert endpoint。
- 明确的 response 字段，如 `unread`、`has_unread`、`remind`、`alert`、`read_state`、`last_read_id`。
- 官方 launcher JS 可证明使用该字段显示公告未读或提醒。

重新评估时必须记录请求字段、响应字段、账号/隐私边界、是否需要 token/Cookie/native bridge，以及失败时的默认行为。未验证前默认行为仍为不显示红点。

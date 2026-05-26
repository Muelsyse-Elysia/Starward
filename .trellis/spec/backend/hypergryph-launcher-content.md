# Hypergryph Launcher Content Feed

> Executable contract for Starward's Arknights CN launcher banner/news feed. This is a public presentation-content API contract, not a package/install/update contract and not a HoYoPlay contract.

## 1. Scope / Trigger

- Trigger: implementing or changing launcher banner, announcement, news, or presentation-content feed for `GameBiz.arknights_cn`.
- Applies to:
  - `src/Starward.Core/Hypergryph/HypergryphClient.cs`
  - Hypergryph launcher content models under `src/Starward.Core/Hypergryph/`
  - UI/service conversion under `src/Starward/Features/GameLauncher/`
- Does not apply to:
  - Hypergryph package metadata, install, repair, update, or predownload flows.
  - HoYoPlay launcher content, HoYo game notices, red-dot state, or in-game notice windows.

## 2. Signatures

Core client methods and capability gate:

```csharp
public static bool HypergryphGameRegistry.HasCapability(GameBiz gameBiz, HypergryphGameCapabilityKind capability);

public Task<HypergryphLauncherContent> HypergryphClient.GetArknightsLauncherContentAsync(CancellationToken cancellationToken = default);
public Task<HypergryphLauncherContent> HypergryphClient.GetLauncherContentAsync(HypergryphGameId gameId, CancellationToken cancellationToken = default);
```

Feature conversion service:

```csharp
internal sealed class HypergryphLauncherContentService
{
    public Task<GameLauncherFeedContent?> GetLauncherContentAsync(GameBiz gameBiz, CancellationToken cancellationToken = default);
}

internal sealed record GameLauncherFeedContent(List<GameBanner> Banners, List<GamePostGroup> PostGroups);
```

## 3. Contracts

Endpoint:

```text
POST https://launcher.hypergryph.com/api/proxy/web/batch_proxy
Content-Type: application/json
```

Request payload for Arknights CN:

```json
{
  "proxy_reqs": [
    {
      "kind": "get_banner",
      "get_banner_req": {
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

Important request constraints:

- `HypergryphGameRegistry.HasCapability(gameBiz, HypergryphGameCapabilityKind.LauncherFeed)` is the support gate before feature service or core client fetches this feed.
- Stage-1 verified `LauncherFeed` support is only `arknights_cn`; other known Hypergryph games remain disabled until their launcher feed contract is verified.
- `channel` and `sub_channel` must be JSON strings (`"1"`), not numbers.
- Do not send account token, cookie, real device ID, private device secret, or HoYoPlay identifiers.
- Do not map `arknights_cn` to a HoYoPlay `GameId` or `LauncherId` to fetch this feed.

Observed response fields:

- Batch response list: `proxy_rsps`.
- Banner response item: `get_banner_rsp`.
- Announcement response item: `get_announcement_rsp`.
- Announcement groups: `tabs` with per-tab `announcements[]`.

Compatibility aliases may be accepted defensively when parsing:

- `proxy_resps` for batch response list.
- `get_banner_resp` / `get_announcement_resp` for item payloads.
- `announcements` / `groups` for group lists.

Displayed response fields:

| Source field | Meaning | Starward display mapping |
| --- | --- | --- |
| `banners[].url` | Banner image URL | `GameBanner.Image.Url` |
| `banners[].jump_url` | Public click URL | `GameBanner.Image.Link` only if `http/https` |
| `tabs[].tabName` / `tabs[].tab_name` | Announcement tab name | `GamePostGroup.Header` |
| `tabs[].announcements[].content` | Announcement title/content, may contain simple HTML | `GamePost.Title` after stripping markup |
| `tabs[].announcements[].jump_url` | Public announcement URL | `GamePost.Link` only if `http/https` |
| `tabs[].announcements[].start_ts` | Unix seconds or milliseconds | Display date only, e.g. `MM/dd` |
| `need_token` | Official launcher login-bridge hint | Do not use in Starward P1 feed |

## 4. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| `HypergryphGameRegistry.HasCapability(gameId.GameBiz, HypergryphGameCapabilityKind.LauncherFeed) == false` | Throw `NotSupportedException` in core client. |
| `HypergryphGameRegistry.HasCapability(gameBiz, HypergryphGameCapabilityKind.LauncherFeed) == false` in feature service | Return `null`; do not call Hypergryph content endpoint. |
| HTTP failure or invalid JSON | Let core client throw; feature service catches, logs non-sensitive `GameBiz`, returns `null`. |
| Missing batch response list | Throw `InvalidDataException` in core client. |
| Empty banner and empty announcements | Feature service returns `null`; UI hides feed. |
| Banner exists but announcements are empty | UI shows banner-only; announcement/post row is collapsed. |
| Missing or non-HTTP(S) image URL | Drop that banner. |
| Missing or non-HTTP(S) jump URL | Do not open that item. |
| `need_token == true` | Ignore token bridge semantics; never request account token/cookie. |
| `CurrentGameId == null` in `GameBannerAndPost` | Only route to Hypergryph service through `CurrentGameBiz`; do not call HoYoPlay content or notice services. |

## 5. Good/Base/Bad Cases

- Good: `arknights_cn` with `CurrentGameId == null` and `LauncherFeed` capability loads `HypergryphLauncherContentService`, displays banners from `get_banner`, and collapses the post area when `tabs` is empty.
- Good: HoYoPlay-backed games keep calling `HoYoPlayService.GetGameContentAsync(CurrentGameId)` and keep existing notice/red-dot behavior.
- Good: known but unverified Hypergryph games return `null` from the feature service and never call the feed endpoint.
- Base: `HypergryphGameId.FromGameBiz(GameBiz.arknights_cn)` supplies app code `GzD1CpaWgmSq1wew`, channel `1`, and sub-channel `1`; serialization converts channel values to strings in the content request.
- Bad: `arknights_cn` is force-mapped to a HoYoPlay launcher ID so `GetGameContentAsync` can be called.
- Bad: Treating `proxy_resps` / `get_banner_resp` as the only field names; the observed public response uses `proxy_rsps` / `get_banner_rsp`.
- Bad: Opening arbitrary URI schemes from `jump_url`; only public `http` and `https` links should be launched.

## 6. Tests Required

When adding tests or manual validation around this contract, assert:

- `arknights_cn` launcher feed path does not invoke `HoYoPlayService.GetGameContentAsync`.
- `HypergryphGameRegistry.HasCapability(GameBiz.arknights_cn, HypergryphGameCapabilityKind.LauncherFeed)` is true, while unverified Hypergryph games return false and do not call the feed endpoint.
- HoYoPlay games still invoke the existing HoYoPlay content path.
- A response with `proxy_rsps` + `get_banner_rsp` parses non-empty banners.
- A response with `get_announcement_rsp.tabs[]` parses announcement groups and posts.
- A banner-only response (`banners[]` non-empty, `tabs[]` empty) makes `ShowBannerAndPost == true` and `HasPostGroups == false`.
- Empty or invalid feed returns `null` from `HypergryphLauncherContentService` and does not throw into the UI.
- Non-HTTP(S) `jump_url` is not opened.
- No token/cookie/device secret appears in request payloads or logs.

## 7. Wrong vs Correct

### Wrong: use HoYoPlay launcher content for Arknights

```csharp
// Wrong: arknights_cn has no HoYoPlay GameId/LauncherId contract.
var content = await _hoYoPlayService.GetGameContentAsync(CurrentGameId!);
```

### Correct: branch by nullable GameId and Hypergryph feed capability

```csharp
if (CurrentGameId is not null)
{
    var content = await _hoYoPlayService.GetGameContentAsync(CurrentGameId);
}
else if (HypergryphGameRegistry.HasCapability(CurrentGameBiz, HypergryphGameCapabilityKind.LauncherFeed))
{
    var content = await _hypergryphLauncherContentService.GetLauncherContentAsync(CurrentGameBiz);
}
```

### Wrong: parse only legacy response names

```csharp
[JsonPropertyName("proxy_resps")]
public List<HypergryphLauncherBatchProxyResponseItem>? ProxyResponses { get; set; }
```

### Correct: support observed field names and compatibility aliases

```csharp
[JsonPropertyName("proxy_rsps")]
public List<HypergryphLauncherBatchProxyResponseItem>? ProxyResponses { get; set; }

[JsonPropertyName("proxy_resps")]
public List<HypergryphLauncherBatchProxyResponseItem>? ProxyResponsesLegacy { get; set; }

public List<HypergryphLauncherBatchProxyResponseItem>? GetProxyResponses()
{
    return ProxyResponses ?? ProxyResponsesLegacy;
}
```

## 8. Scenario: Arknights Independent Announcement Window Gate

> Status as of 2026-05-26: Limited Go for the captured public in-game announcement WebView at `https://ak-webview.hypergryph.com/gameBulletin`. The public official-site news center `https://ak.hypergryph.com/news` remains No-Go as an announcement-window substitute.

### 1. Scope / Trigger

- Trigger: adding a right-side announcement-window entry, embedded WebView, bridge behavior, unread/red-dot behavior, or any Arknights-specific equivalent of HoYo `GameNoticeWindow`.
- This section is separate from the P1 launcher feed above. The feed may show `get_announcement` items and open item `jump_url` externally; that does not prove an independent announcement window contract.
- The only approved embedded entry is the captured public in-game announcement WebView, with a narrow Starward-owned window and no account/token capabilities.

### 2. Signatures

Launcher feed research request for checking whether launcher itself exposes a window home:

```text
POST https://launcher.hypergryph.com/api/proxy/web/batch_proxy
Content-Type: application/json
```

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

### 3. Contracts

Observed public response shape on 2026-05-21:

- `get_url_config_rsp` contained only `payment_url`, e.g. `https://user.hypergryph.com/payment/arknights/?source_from=launcher`.
- `get_announcement_rsp.tabs[].announcements[]` contained single-item feed fields: `content`, `jump_url`, `start_ts`, `id`, `need_token`, and `pin`.
- Observed `jump_url` values were single article URLs such as `https://ak.hypergryph.com/news/3044`.
- Official launcher web JS evidence uses `get_url_config_rsp.payment_url` for the top-up center and opens banner/announcement `jump_url` values through native `openUrl`; no announcement home / center URL was found.

Captured game WebView public entry on 2026-05-26:

```text
GET https://ak-webview.hypergryph.com/gameBulletin
```

Observed public content/API contract:

- The page title is `公告 | 明日方舟 - Arknights`.
- `https://ak-webview.hypergryph.com/` redirects to `/gameBulletin`.
- Ordinary announcement list uses `GET /api/game/bulletinList?target=Android`.
- Detail content uses `GET /api/game/bulletin/{cid}`.
- Web assets are loaded from `https://web.hycdn.cn/arknights/webview/...`.
- Detail images are loaded from `https://web.hycdn.cn/announce/images/...`.
- Ordinary `displayType == 1` announcements render without token/Cookie/device/signature.
- Survey/event display types may request `getToken()` and append token values to jump links; Starward must not implement this.

Required contract before an embedded implementation may proceed:

- A stable official announcement home / announcement center URL from `get_url_config`, official launcher JS usage, captured game WebView traffic, or another official contract.
- Public `http`/`https` URL; no token, Cookie, real device id, device secret, private signature, or account-bound state.
- No token bridge, account bridge, Cookie bridge, device bridge, private signing, or credential capture.
- Minimal WebView bridge is allowed only for `close` and public external `openUrl` handling.
- Concrete allowed host / URL pattern for WebView navigation.
- Browser fallback can open the same official home / center URL.

### 4. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| `get_url_config_rsp` only has `payment_url` | Do not use launcher URL config as proof of a launcher announcement center. |
| `get_announcement_rsp` only has item `jump_url` values | Keep launcher feed external-open behavior; do not use first/current item as window home. |
| Public website page such as `https://ak.hypergryph.com/news` is reachable but not referenced by launcher contract | No-Go; do not treat ordinary website discovery as a launcher announcement-window contract. |
| Captured public game WebView is `https://ak-webview.hypergryph.com/gameBulletin` | Limited Go for a Starward-owned embedded window with strict navigation and no account/token capability. |
| Page requests `close` through `HGSDK.postMessage` | Close the Starward announcement window. |
| Page requests `openUrl` or opens a non-whitelisted public URL | Open only `http/https` externally; block other schemes. |
| Page requests `getToken`, `getPlayerToken`, `getPlayerInfo`, Cookie, device id, device secret, or signature behavior | Do not provide it; token-only survey/event flows may be unavailable. |
| Future official contract returns another home / center URL | Re-run Research Gate C, document allowed hosts/patterns, then update the Hypergryph-specific window if still small. |

### 5. Good/Base/Bad Cases

- Good: `arknights_cn` shows a right-side announcement entry only when launcher feed has post groups, opens `ArknightsAnnouncementWindow`, and loads `https://ak-webview.hypergryph.com/gameBulletin`.
- Good: the WebView script only bridges close/public external-open behavior and explicitly does not service player token/info.
- Good: `GameFeatureConfig.arknights_cn.InGameNoticesWindow` remains `false`.
- Base: single article pages under `https://ak.hypergryph.com/news/{id}` can be public and readable, but they are still item links rather than a window home contract.
- Bad: using the first announcement `jump_url` as the independent window URL.
- Bad: hard-coding `https://ak.hypergryph.com/news` as an announcement center.
- Bad: reusing HoYo `GameNoticeWindow`, `GameNoticeClient`, HoYo announcement URLs, HoYo UID/red-dot logic, or token bridge semantics for Arknights.

### 6. Tests Required

When this gate is re-evaluated or code is added, assert:

- Research report records the exact public request payloads and response fields that prove the home / center URL.
- `arknights_cn` does not call `GameNoticeService.GetGameNoticeUrl`, `GameNoticeClient.GetGameNoticeUrl`, or `GameNoticeClient.IsNoticeAlertAsync`.
- `GameFeatureConfig.InGameNoticesWindow` is not used to express Arknights announcement-window support.
- Banner-only feed does not show a window entry.
- WebView code contains no HoYo `miHoYoGameJSSDK` injection and no token/player/account bridge.
- WebView code may use `AddScriptToExecuteOnDocumentCreatedAsync` only for the minimal `HGSDK.postMessage` close/openUrl bridge and a close-button fallback.
- Navigation remains inside documented official allowed patterns; other `http/https` URLs open externally, and non-`http/https` URLs are blocked.

### 7. Wrong vs Correct

#### Wrong: treat the first feed item as an announcement window home

```csharp
// Wrong: get_announcement returns item links, not a stable home / center contract.
string homeUrl = content.AnnouncementGroups[0].Announcements![0].JumpUrl!;
new HypergryphAnnouncementWindow(homeUrl).Activate();
```

#### Correct: use the captured public game WebView entry with strict boundaries

```csharp
if (CurrentGameBiz.Value is GameBiz.arknights_cn && HasPostGroups)
{
    new ArknightsAnnouncementWindow
    {
        ParentWindowHandle = (nint)this.XamlRoot.ContentIslandEnvironment.AppWindowId.Value
    }.Activate();
}
```

#### Wrong: use HoYo notice capability flags for Arknights

```csharp
private static readonly GameFeatureConfig arknights_cn = new()
{
    InGameNoticesWindow = true,
};
```

#### Correct: keep HoYo notice capability flags out of the Arknights path

```csharp
private static readonly GameFeatureConfig arknights_cn = new()
{
    SupportedPages =
    [
        nameof(GameLauncherPage),
        nameof(GameSettingPage),
        nameof(GachaLogPage),
    ],
};
```

## 9. Scenario: Arknights Announcement Red-Dot / Unread Gate

> Status as of 2026-05-26: No-Go. Do not implement a Hypergryph announcement red-dot or unread reminder until an official launcher contract proves a stable unread / alert state.

### 1. Scope / Trigger

- Trigger: adding a red dot, unread badge, reminder indicator, alert polling service, or any Arknights-specific equivalent of HoYo `GameNoticeClient.IsNoticeAlertAsync`.
- This section is separate from the public launcher feed. `get_announcement` may provide feed items, dates, ids, pin markers, and `need_token`; those fields do not prove unread state.

### 2. Signatures

Current verified public research request for checking the gate:

```text
POST https://launcher.hypergryph.com/api/proxy/web/batch_proxy
Content-Type: application/json
```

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

Forbidden HoYo red-dot signature for Arknights:

```csharp
public Task<bool> GameNoticeClient.IsNoticeAlertAsync(GameBiz biz, long uid, string? lang = null, CancellationToken cancellationToken = default);
```

### 3. Contracts

Observed `get_announcement_rsp.tabs[].announcements[]` fields:

- `content`
- `jump_url`
- `start_ts`
- `id`
- `need_token`
- `pin`
- group-level `tab_id`

Observed launcher JS behavior:

- Renders `get_announcement_rsp.tabs` as public announcement/news feed.
- Sends `openUrl` with `url` and `isNeedToken` when an announcement item is clicked.
- Emits `launcher_notice_jump_event` for click telemetry.
- Does not expose an observed unread / alert response field or endpoint.

Required contract before a future implementation may proceed:

- A stable official unread / alert endpoint or field from `batch_proxy`, official launcher JS usage, or another official launcher contract.
- Clear semantics distinguishing public feed updates from personalized unread state.
- Public/privacy boundary documented: whether token, Cookie, real device id, device secret, private signature, or native bridge is required.
- Failure behavior documented; missing/failed contract must default to no red dot.

### 4. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| Only `get_announcement` public feed fields exist | No-Go; show feed, do not show red dot. |
| Only `start_ts`, `id`, `pin`, `tab_id`, or `data_version` exist | Do not infer unread; these are content/version/presentation metadata. |
| `need_token == true` on an item | Treat as official openUrl token hint only; do not treat as unread/remind. |
| Official JS only records `launcher_notice_jump_event` | Do not use click telemetry as unread contract. |
| HoYo `getAlertAnn` is available for HoYo games | Keep it HoYo-only; do not call it for `arknights_cn`. |
| Future official unread field or endpoint appears | Re-run research, document request/response/privacy boundaries, then add Hypergryph-specific service if still appropriate. |

### 5. Good/Base/Bad Cases

- Good: `arknights_cn` displays P1 feed without any announcement red dot when no official unread contract exists.
- Good: `GameBannerAndPost.UpdateGameNoticeAlertAsync()` returns before HoYo red-dot work when `CurrentGameId is null`.
- Base: a new announcement item may appear in the public feed, but Starward still does not mark it unread without official unread semantics.
- Bad: using `start_ts > last_seen_time` as an official red dot.
- Bad: using first unseen local `id` or local opened-history as official unread state.
- Bad: calling HoYo `GameNoticeClient.IsNoticeAlertAsync`, HoYo `getAlertAnn`, HoYo UID, HoYo registry UID, or game-record UID for Arknights.

### 6. Tests Required

When this gate is re-evaluated or code is added, assert:

- Research report records exact request payloads and response fields that prove unread / alert semantics.
- `arknights_cn` does not call `GameNoticeClient.IsNoticeAlertAsync` or HoYo `getAlertAnn`.
- `GameFeatureConfig.InGameNoticesWindow` is not used to express Arknights red-dot support.
- Missing/invalid Hypergryph unread contract defaults to no red dot.
- Feed-only changes, timestamps, ids, pins, and local click/open history do not create an official red dot.
- No token, Cookie, authorization header, real device id, device secret, or signed private value appears in logs, persistence, or request replay unless the future contract explicitly requires it and the privacy boundary is approved.

### 7. Wrong vs Correct

#### Wrong: infer official unread from feed time

```csharp
// Wrong: start_ts is display metadata, not a personalized unread contract.
IsGameNoticesAlert = announcement.StartTimestamp > lastOpenedTimestamp;
```

#### Wrong: reuse HoYo alert API for Arknights

```csharp
// Wrong: getAlertAnn is HoYo-specific and UID-based.
IsGameNoticesAlert = await _gameNoticeService.IsNoticeAlertAsync(GameBiz.arknights_cn);
```

#### Correct: keep red dot disabled until a Hypergryph contract exists

```csharp
if (CurrentGameId is null)
{
    Button_InGameNotices.Visibility = Visibility.Collapsed;
    return;
}
```

## 10. Scenario: Arknights Cloud Game Boundary

> Status as of 2026-05-26: No-Go. Do not enable Arknights cloud-game support from existing HoYo cloud paths.

### 1. Scope / Trigger

- Trigger: adding Arknights cloud-game launcher UI, cloud process detection, cloud install/download link, cloud WebView, cloud gacha import, or `SupportCloudGame=true`.
- Trigger: changing `CloudGameService`, `CloudGameButton`, `CloudGameGachaWindow`, `GameLauncherPage.CheckCloudGame()`, or `GameFeatureConfig.arknights_cn`.
- This scenario is about cloud-game support only. It does not change the existing Hypergryph launcher banner/feed contract.

### 2. Repository Evidence

Current cloud support is HoYo-specific:

```text
CloudGameService.GetCloudGameProcess(GameId)
CloudGameButton.CurrentGameId
GameFeatureConfig.SupportCloudGame
CloudGameGachaWindow
```

Recognized current cloud-game identities:

```text
hk4e_cn     -> Genshin Impact Cloud Game
hk4e_global -> Genshin Impact Cloud
nap_cn      -> Zenless Zone Zero Cloud
```

Current install/download URLs:

```text
https://ys.mihoyo.com/cloud/#/download
https://cloudgenshin.hoyoverse.com/
https://zzz.mihoyo.com/cloud-feat/
```

Current gacha cloud WebView URLs are HoYo pages only:

```text
https://ys.mihoyo.com/cloud/
https://sr.mihoyo.com/cloud/
```

`arknights_cn` has no HoYo `GameId`, does not set `SupportCloudGame`, and `GachaLogPage` explicitly collapses the cloud-game gacha menu item for Arknights.

External search as of 2026-05-26 did not identify a Hypergryph-owned Arknights CN cloud-game endpoint, download page, Windows client identity, process name, registry install key, or WebView gacha URL contract suitable for Starward integration.

### 3. Contracts

- Keep `GameFeatureConfig.arknights_cn.SupportCloudGame = false` until an official Hypergryph cloud-game contract is verified.
- Do not map Arknights to HoYo `GameId` or HoYo cloud-game process, registry, URL, or WebView paths.
- Do not expose `CloudGameButton` for GameBiz-only games unless the control is redesigned around a provider-specific non-HoYo identity.
- Do not use third-party cloud-gaming sites as an official integration contract.
- Do not capture, persist, or log Arknights account tokens, cookies, WebView headers, launcher secrets, or device identifiers for cloud login.
- Future support requires an official Hypergryph entry/download endpoint, launch/client identity, login boundary, privacy review, and a capability gate independent of launcher feed support.

### 4. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| `arknights_cn` selected in launcher | Hide cloud-game button. |
| `CurrentGameId` is null | Do not call `CloudGameService.GetCloudGameProcess(GameId)`. |
| HoYo cloud code exists | Keep it HoYo-only; do not generalize by game name or server suffix. |
| Third-party Arknights cloud page exists | Treat as unsupported; do not embed or automate. |
| Future official Hypergryph cloud contract appears | Split a separate implementation task with privacy and login review. |

### 5. Good/Base/Bad Cases

- Good: `arknights_cn` launcher page has no cloud-game button and gacha page has no cloud-game import option.
- Good: HoYo cloud-game support remains available for the already supported HoYo games.
- Bad: setting `SupportCloudGame=true` for Arknights while `CloudGameButton.CurrentGameId` remains HoYo `GameId` based.
- Bad: opening `ys.mihoyo.com/cloud`, `sr.mihoyo.com/cloud`, or a third-party cloud gaming page for Arknights.
- Bad: using WebView automation to capture Arknights cloud login cookies or headers.

### 6. Tests Required

Only after future code is added, assert:

- `arknights_cn` does not show `CloudGameButton` unless a Hypergryph cloud capability is explicitly verified.
- Arknights does not call `CloudGameService.GetCloudGameProcess(GameId)`.
- Arknights gacha page keeps cloud-game import hidden.
- Existing HoYo cloud-game install, process detection, and WebView gacha flows are unchanged.
- Security review confirms no token, cookie, WebView header, launcher secret, or device identifier is logged or persisted.

### 7. Wrong vs Correct

#### Wrong

```csharp
private static readonly GameFeatureConfig arknights_cn = new()
{
    SupportCloudGame = true,
};
```

#### Correct

```csharp
private static readonly GameFeatureConfig arknights_cn = new()
{
    // No official Hypergryph cloud-game contract is verified.
};
```

## 11. Scenario: Arknights Public Visual Assets Provider Boundary

> Status as of 2026-05-26: Deferred / Limited-Go. `get_main_bg_image` is a verified public visual-assets source, but Starward should not wire it into runtime backgrounds until a GameBiz-based provider path is implemented.

### 1. Scope / Trigger

- Trigger: adding Arknights dynamic launcher backgrounds, selector thumbnails, cached public artwork, visual asset prefetch, or any Hypergryph equivalent of HoYoPlay background switching.
- This scenario is adjacent to the P1 launcher feed because it uses the same public `batch_proxy` endpoint, but it must not reuse HoYoPlay `GameId` assumptions.
- Static bundled Arknights assets remain the authoritative fallback:
  - `Assets/Image/bg_arknights.png`
  - `Assets/Image/icon_arknights.jpg`
  - `Assets/Image/thumbnail_arknights.jpg`

### 2. Signatures

Current verified public request:

```text
POST https://launcher.hypergryph.com/api/proxy/web/batch_proxy
Content-Type: application/json
```

```json
{
  "proxy_reqs": [
    {
      "kind": "get_main_bg_image",
      "get_main_bg_image_req": {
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

Future Starward API shape, if implemented, should be GameBiz-based:

```csharp
public Task<HypergryphLauncherVisualAssets?> GetLauncherVisualAssetsAsync(GameBiz gameBiz, CancellationToken cancellationToken = default);
```

Do not require a HoYoPlay `GameId` for Arknights visual assets.

### 3. Contracts

Observed public response fields:

- Batch response list: `proxy_rsps`.
- Visual asset response item: `get_main_bg_image_rsp`.
- Main image payload: `main_bg_image`.
- Public image URL: `main_bg_image.url`, observed under `https://hg-utils-public.hycdn.cn/...`.
- Integrity metadata: `main_bg_image.md5`.
- Optional video field: `main_bg_image.video_url`, observed empty in the verified payload.
- `data_version` may be empty and must not be treated as an unread or cache-validity contract by itself.

Required implementation boundaries:

- Use only public `http` / `https` URLs returned by the official launcher endpoint.
- Do not send account token, cookie, real device ID, private device secret, HoYoPlay identifiers, or local launcher-derived private values.
- Do not parse encrypted/private local launcher blobs as a runtime dependency.
- Treat public visual assets as optional enhancement; network failure, invalid JSON, empty URL, checksum mismatch, or unsupported game must fall back to bundled static assets.
- Keep HoYoPlay background switching and HoYoPlay background cache paths unchanged for HoYoPlay-backed games.
- Arknights support must be capability-gated separately from `LauncherFeed`; feed support does not automatically imply dynamic visual-assets support.

### 4. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| `CurrentGameId == null` and `CurrentGameBiz == GameBiz.arknights_cn` | Use GameBiz-based fallback or future Hypergryph visual-assets service; never force a HoYoPlay `GameId`. |
| Public `get_main_bg_image` returns a valid `http/https` image URL | Future provider may cache and display it as an optional background enhancement. |
| URL is missing, non-HTTP(S), request fails, JSON is invalid, or checksum validation fails | Log non-sensitive context and use `bg_arknights.png` fallback. |
| `video_url` is present | Treat as unsupported until a separate media playback/cache contract is designed. |
| HoYoPlay game is selected | Preserve existing HoYoPlay background path and cache behavior. |
| Local private launcher asset exists | Do not depend on it; bundled assets remain the local fallback. |

### 5. Good/Base/Bad Cases

- Good: `arknights_cn` renders selector icon, selector thumbnail, and app background from bundled assets when the network is unavailable.
- Good: future dynamic background code fetches `get_main_bg_image` through a Hypergryph GameBiz provider and falls back quietly on failure.
- Good: HoYoPlay games continue using `BackgroundService.GetCachedBackgroundFile(GameId)` and related HoYoPlay background switching.
- Base: current implementation keeps `GameLauncherPage.InitializeBackgameImageSwitcherAsync()` HoYoPlay-only because `CurrentGameId is null` for Arknights.
- Bad: mapping `arknights_cn` to a fake HoYoPlay `GameId` so background switching can run.
- Bad: removing `bg_arknights.png`, `icon_arknights.jpg`, or `thumbnail_arknights.jpg` after adding a network provider.
- Bad: treating `get_banner` images as selector thumbnails without a documented UI contract and fallback behavior.

### 6. Tests Required

When future runtime code is added, assert:

- `arknights_cn` dynamic visual asset fetch does not call HoYoPlay background or content services.
- `CurrentGameId == null` does not prevent static Arknights fallback assets from rendering.
- Missing/invalid `get_main_bg_image` data falls back to `bg_arknights.png`.
- Non-HTTP(S) visual asset URLs are rejected.
- HoYoPlay background switching and cached background paths are unchanged for HoYoPlay games.
- No token, cookie, device secret, real device id, HoYoPlay launcher id, or private local blob path appears in request payloads, logs, or persistence.

### 7. Wrong vs Correct

#### Wrong: force Arknights through HoYoPlay background switching

```csharp
// Wrong: Arknights has no HoYoPlay GameId contract.
await _backgroundService.UpdateBackgroundAsync(CurrentGameId!);
```

#### Correct: keep fallback assets available for GameBiz-only games

```csharp
if (CurrentGameId is null)
{
    BackgroundImageSource = new BitmapImage(BackgroundService.GetFallbackBackgroundImageUri(CurrentGameBiz));
    return;
}
```

#### Wrong: remove static fallback after adding a network provider

```csharp
// Wrong: network artwork is optional and may fail.
private const string ArknightsFallbackBackgroundImage = "";
```

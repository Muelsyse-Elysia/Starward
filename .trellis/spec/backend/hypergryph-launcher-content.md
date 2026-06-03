# Hypergryph Launcher Content Feed

> Executable contract for Starward's verified Hypergryph/Gryphline launcher banner/news feed. This is a public presentation-content API contract, not a package/install/update contract and not a HoYoPlay contract.

## 1. Scope / Trigger

- Trigger: implementing or changing launcher banner, announcement, news, or presentation-content feed for `GameBiz.arknights_cn`, `GameBiz.endfield_cn`, or `GameBiz.endfield_global`.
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
public Task<HypergryphLauncherContent> HypergryphClient.GetLauncherContentAsync(HypergryphGameId gameId, string? language, CancellationToken cancellationToken = default);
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
POST https://launcher.gryphline.com/api/proxy/web/batch_proxy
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

- `HypergryphGameRegistry.HasCapability(gameBiz, HypergryphGameCapabilityKind.LauncherFeed)` is the support gate before the core client fetches this feed. The feature service may map a presentation-only alias to a verified source game before this gate, but the alias itself must not gain `LauncherFeed` capability.
- Verified `LauncherFeed` support is currently `arknights_cn`, `endfield_cn`, and `endfield_global`. Other known Hypergryph games remain disabled until their launcher feed contract is verified.
- `arknights_bilibili` launcher-card UI reuses the `arknights_cn` launcher feed source. `endfield_bilibili` launcher-card UI reuses the `endfield_cn` launcher feed source. This is a UI presentation fallback only; it does not prove a Bilibili-specific feed contract and must not enable package metadata/install/update/repair/predownload.
- `endfield_cn` uses host `launcher.hypergryph.com`, app code `6LL0KJuqHBVz33WK`, channel/sub-channel `1/1`, launcher app code `abYeZZ16BPluCFyT`, and language `zh-cn`.
- `endfield_global` uses host `launcher.gryphline.com`, app code `zePXHT2t4L2tKR4m`, channel/sub-channel `6/6`, launcher app code `TiaytKBUIEdoEwRT`, launcher sub-channel `6`, and the filtered Gryphline language. Simplified Chinese UI maps to `zh-tw` because the verified `zh-cn` launcher feed links point at `/en-us/` while `zh-tw` returns matching localized links.
- `channel` and `sub_channel` must be JSON strings (`"1"`), not numbers.
- Do not send account token, cookie, real device ID, private device secret, or HoYoPlay identifiers.
- Do not map Hypergryph/Gryphline games to a HoYoPlay `GameId` or `LauncherId` to fetch this feed.
- Launcher feed identity proves only presentation content. For `endfield_global`, it must not bypass `PackageMetadata=false`; package install/update/uninstall/repair/predownload still require verified package metadata with version, package URLs, sizes, and checksums.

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
| `banners[].jump_url` | Public click URL | `GameBanner.Image.Link` only if it passes the shared public-content navigation filter |
| `tabs[].tabName` / `tabs[].tab_name` | Announcement tab name | `GamePostGroup.Header` |
| `tabs[].announcements[].content` | Announcement title/content, may contain simple HTML | `GamePost.Title` after stripping markup |
| `tabs[].announcements[].jump_url` | Public announcement URL | `GamePost.Link` only if it passes the shared public-content navigation filter |
| `tabs[].announcements[].start_ts` | Unix seconds or milliseconds | Display date only, e.g. `MM/dd` |
| `need_token` | Official launcher login-bridge hint | Do not use in Starward P1 feed |

Shared public-content navigation filter:

- Accept only absolute `http` / `https` article or official content-page URLs.
- Reject store, executable package, standalone launcher, and source-control download links before they reach `GameBanner.Image.Link`, `GamePost.Link`, or the Arknights announcement WebView external-open path.
- `GameBannerAndPost` must re-check non-HoYoPlay banner clicks with this filter before `Launcher.LaunchUriAsync(...)`; conversion-time filtering is not the only boundary.
- Rejected examples include Google Play / Apple App Store links, GitHub release/raw/object links, Gryphline/Hypergryph launcher API hosts, `game-download-link`, `/game/latest`, `/launcher/latest`, `get_latest_launcher`, `GRYPHLINK_v`, `GryphlineLauncher_v`, `HypergryphLauncher_v`, and direct installer/package/archive paths such as `.apk`, `.xapk`, `.exe`, `.msi`, `.msix`, `.appx`, `.dmg`, `.pkg`, `.zip`, `.7z`, `.rar`, `.tar`, `.gz`, and `.xz`.
- This filter is for public navigation only. It must not be reused as package metadata proof, and passing the filter never enables install/update/repair/predownload.

## 4. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| `HypergryphGameRegistry.HasCapability(gameId.GameBiz, HypergryphGameCapabilityKind.LauncherFeed) == false` | Throw `NotSupportedException` in core client. |
| `gameBiz` is `arknights_bilibili` or `endfield_bilibili` in feature service | Fetch launcher-card content through the corresponding CN source (`arknights_cn` / `endfield_cn`) while leaving the Bilibili `LauncherFeed` capability false. |
| `HypergryphGameRegistry.HasCapability(gameBiz, HypergryphGameCapabilityKind.LauncherFeed) == false` in feature service after source mapping | Fall back only to independently verified `OfficialNewsFeed`; otherwise return `null` and do not call launcher content endpoint. |
| HTTP failure or invalid JSON | Let core client throw; feature service catches, logs non-sensitive `GameBiz`, returns `null`. |
| Missing batch response list | Throw `InvalidDataException` in core client. |
| Empty banner and empty announcements | Feature service returns `null`; UI hides feed. |
| Banner exists but announcements are empty | UI shows banner-only; announcement/post row is collapsed. |
| Missing or non-HTTP(S) image URL | Drop that banner. |
| Missing, non-HTTP(S), or blocked store/download/package jump URL | Do not open that item. Banner images may remain visible with an empty click link; posts with blocked links are dropped. |
| `need_token == true` | Ignore token bridge semantics; never request account token/cookie. |
| `CurrentGameId == null` in `GameBannerAndPost` | Only route to Hypergryph service through `CurrentGameBiz`; do not call HoYoPlay content or notice services. |

## 5. Good/Base/Bad Cases

- Good: `arknights_cn` with `CurrentGameId == null` and `LauncherFeed` capability loads `HypergryphLauncherContentService`, displays banners from `get_banner`, and collapses the post area when `tabs` is empty.
- Good: `arknights_bilibili` and `endfield_bilibili` display the same launcher card feed as their CN source through `HypergryphLauncherContentService`, without marking either Bilibili game as `LauncherFeed` capable.
- Good: `endfield_cn` uses the Hypergryph launcher `batch_proxy` feed for banners/posts while package metadata/install stays governed only by the separate `get_latest` package contract.
- Good: `endfield_global` uses the Gryphline launcher `batch_proxy` feed for banners/posts while package metadata/install/update remain disabled because `get_latest` still returns no executable package metadata.
- Good: HoYoPlay-backed games keep calling `HoYoPlayService.GetGameContentAsync(CurrentGameId)` and keep existing notice/red-dot behavior.
- Good: known but unverified Hypergryph games return `null` from the feature service and never call the feed endpoint.
- Good: a banner with a valid public image but a Google Play, GitHub release, launcher-installer, or direct package `jump_url` stays visible without a clickable link; an announcement item with that kind of `jump_url` is not added to posts.
- Base: `HypergryphGameId.FromGameBiz(...)` supplies verified app code, channel, sub-channel, launcher host, and launcher app code for `arknights_cn`, `endfield_cn`, and `endfield_global`; serialization converts channel values to strings in the content request.
- Bad: `arknights_cn` is force-mapped to a HoYoPlay launcher ID so `GetGameContentAsync` can be called.
- Bad: Treating `proxy_resps` / `get_banner_resp` as the only field names; the observed public response uses `proxy_rsps` / `get_banner_rsp`.
- Bad: Opening arbitrary URI schemes or store/download/package URLs from `jump_url`; only links accepted by the shared public-content navigation filter should be launched.

## 6. Tests Required

When adding tests or manual validation around this contract, assert:

- `arknights_cn` launcher feed path does not invoke `HoYoPlayService.GetGameContentAsync`.
- `HypergryphGameRegistry.HasCapability(GameBiz.arknights_cn, HypergryphGameCapabilityKind.LauncherFeed)` is true, while unverified Hypergryph games return false and do not call the feed endpoint.
- `arknights_bilibili` and `endfield_bilibili` feature-service feed calls request the corresponding CN launcher feed source and return non-empty card content, while their own `LauncherFeed` capability remains false.
- `HypergryphGameRegistry.HasCapability(GameBiz.endfield_cn, HypergryphGameCapabilityKind.LauncherFeed)` is true and requests `launcher.hypergryph.com` with `zh-cn`.
- `HypergryphGameRegistry.HasCapability(GameBiz.endfield_global, HypergryphGameCapabilityKind.LauncherFeed)` is true and requests `launcher.gryphline.com`; `zh-cn` UI culture maps to `zh-tw` for launcher feed links.
- `endfield_global` package metadata/install stays false even though `LauncherFeed` is true.
- HoYoPlay games still invoke the existing HoYoPlay content path.
- A response with `proxy_rsps` + `get_banner_rsp` parses non-empty banners.
- A response with `get_announcement_rsp.tabs[]` parses announcement groups and posts.
- A banner-only response (`banners[]` non-empty, `tabs[]` empty) makes `ShowBannerAndPost == true` and `HasPostGroups == false`.
- Empty or invalid feed returns `null` from `HypergryphLauncherContentService` and does not throw into the UI.
- Non-HTTP(S), store, GitHub release/raw/object, standalone launcher, `game-download-link`, `/game/latest`, `/launcher/latest`, and direct package `jump_url` values are not opened or surfaced as clickable post links.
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

## Scenario: Endfield Global Public Official News Feed

> Status as of 2026-05-30: Limited-Go for `endfield_global` public official-site bulletin/news/event presentation feed only. Runtime launcher card content now prefers the separately verified Gryphline launcher `batch_proxy` feed. This official-site CMS feed remains presentation evidence only, not a package/install/update contract and not an announcement-window or unread/red-dot contract.

### 1. Scope / Trigger

- Trigger: adding or changing banner/post content for `GameBiz.endfield_global`.
- Trigger: adding or changing `HypergryphGameCapabilityKind.OfficialNewsFeed`, `GryphlineOfficialNews`, or `HypergryphClient.GetEndfieldOfficialNewsAsync(...)`.
- This scenario is separate from the verified Gryphline `LauncherFeed`. `endfield_global` has a verified launcher-feed identity, but it still has no verified package metadata/install contract.

### 2. Contract

Verified public endpoint:

```text
GET https://web-news.gryphline.com/api/bulletin
    ?lang={language}
    &code=arknights_endfield_official
    &page=1
    &pageSize=12
    &tabs[]=notices
    &tabs[]=news
    &tabs[]=events
```

Important request constraints:

- Use repeated `tabs[]` query parameters; plain `tabs=notices` returned `400` during verification.
- Do not send account token, Cookie, authorization header, device id, device secret, launcher WebChannel state, HoYoPlay identifiers, or local launcher-derived values.
- `zh-cn` UI culture must map to `zh-tw` for this Gryphline CMS feed because the verified `zh-cn` CMS list currently returns `code=0` with an empty `list`, while `zh-tw`, `en-us`, `ja-jp`, `ko-kr`, `fr-fr`, and `de-de` return public content. If the selected non-English language returns an empty list, fall back to `en-us`.
- Detail links must use the actual CMS language that produced the items, e.g. `https://endfield.gryphline.com/zh-tw/news/{cid}` or `https://endfield.gryphline.com/en-us/news/{cid}`.

Displayed response fields:

| Source field | Meaning | Starward display mapping |
| --- | --- | --- |
| `data.list[].cid` | Public article id | `GameBanner.Id`, `GamePost.Id`, and detail URL suffix |
| `data.list[].tab` | Public tab/category | `events` -> activity, `news` -> information, otherwise announcement |
| `data.list[].title` | Article title | `GamePost.Title` after stripping markup |
| `data.list[].displayTime` | Unix seconds | Display date only, e.g. `MM/dd` |
| `data.list[].cover` | Public cover image URL | Banner image only when `http/https` |
| `data.list[].brief` | Article summary | Not displayed by the current launcher feed card |

### 3. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| `OfficialNewsFeed == false` | Do not call `web-news.gryphline.com`. |
| `GameBiz != endfield_global` | Do not call this official-news path. |
| HTTP failure, non-zero `code`, invalid JSON, or missing `data.list` | Core client throws; feature service catches, logs non-sensitive `GameBiz`, returns `null`. |
| Selected language returns an empty list and selected language is not `en-us` | Retry once with `en-us`. |
| Article has no `cid`, no `title`, or generated detail URL is not public `http/https` | Drop that article. |
| Article has non-HTTP(S) `cover` | Drop it from banners but keep it as a post if the title/detail URL are valid. |
| `AnnouncementWindow`, `AnnouncementRedDot`, `Repair`, `Predownload`, or package install checks run for `endfield_global` | Keep them disabled unless a separate verified contract exists. |

### 4. Good/Base/Bad Cases

- Good: `endfield_global` with `CurrentGameId == null` and `LauncherFeed=true` displays public Gryphline launcher feed banners/posts without HoYoPlay content calls.
- Good: direct official-news client calls can still parse public CMS news/events/notices for evidence and future fallback decisions.
- Good: `endfield_global` has a verified `HypergryphGameId` for launcher feed only; package metadata/install, repair, predownload, announcement-window, and red-dot remain disabled.
- Good: Chinese Simplified UI requests the supported `zh-tw` CMS feed and generates `zh-tw` detail links; an empty localized feed falls back to `en-us`.
- Good: `GameBannerAndPost.UpdateGameNoticeAlertAsync()` still hides the announcement-window button because `AnnouncementWindow=false`.
- Bad: enabling package metadata/install/update for `endfield_global` from this CMS contract or from the separate launcher-feed contract.
- Bad: using `web-news.gryphline.com` as package/install/update, repair, predownload, or red-dot evidence.
- Bad: generating `https://endfield.gryphline.com/zh-cn/news/{cid}` links for Global Endfield articles while the verified site redirects incorrectly and the CMS has no `zh-cn` content.

### 5. Tests Required

- `HypergryphGameRegistry.HasCapability(GameBiz.endfield_global, OfficialNewsFeed)` and `LauncherFeed` are true for compatibility, while `LauncherVisualAssets`, package metadata/install, repair, predownload, announcement window, and red-dot remain false.
- `HypergryphClient.GetEndfieldOfficialNewsAsync(...)` requests `web-news.gryphline.com/api/bulletin` with `code=arknights_endfield_official` and repeated `tabs[]` parameters.
- `zh-cn` input maps to `zh-tw`; an empty `zh-tw` response falls back to `en-us`; returned detail links use the resolved language.
- `HypergryphLauncherContentService.GetLauncherContentAsync(GameBiz.endfield_global)` uses the verified Gryphline launcher feed when `LauncherFeed=true`; official CMS conversion must not imply package support.
- Other known Hypergryph entries with neither `LauncherFeed` nor `OfficialNewsFeed` return `null` without HTTP.

## Scenario: Endfield CN Public Official News Feed

> Status as of 2026-06-02: Limited-Go for `endfield_cn` public official-site bulletin/news/event presentation feed only. Runtime launcher card content now prefers the separately verified Hypergryph launcher `batch_proxy` feed. This official-site CMS feed remains presentation evidence only, not a package/install/update contract and not an announcement-window, unread/red-dot, or account contract.

### 1. Scope / Trigger

- Trigger: adding or changing banner/post content for `GameBiz.endfield_cn`.
- Trigger: adding or changing `HypergryphGameCapabilityKind.OfficialNewsFeed`, `GryphlineOfficialNews.SiteBaseUrl`, or `HypergryphClient.GetEndfieldOfficialNewsAsync(GameBiz.endfield_cn, ...)`.
- This scenario is separate from `LauncherFeed`, `LauncherVisualAssets`, the verified `get_latest` package metadata/install contract, and the separate Endfield game-internal announcement-window contract. `endfield_cn` has verified launcher identity for package metadata/install, launcher feed, and launcher visual assets, but official-site CMS presentation still does not expand repair, predownload, account, red-dot, launcher visual-assets, or game-internal announcement-window support.
- `https://endfield.hypergryph.com/zh-cn/news` is an official website/news page and may be used only as public presentation/news content, not as the game-internal announcement window behind the megaphone button.
- `https://ef-webview.hypergryph.com/gameBulletin` and related public Endfield bulletin candidates returned 404 or no public announcement-window home during 2026-06-02 checks. Do not use that route.

### 2. Contract

Verified public endpoint:

```text
GET https://web-news.hypergryph.com/api/bulletin
    ?lang=zh-cn
    &code=endfield_web
    &page=1
    &pageSize=12
    &tabs[]=notices
    &tabs[]=news
    &tabs[]=events
```

Important request constraints:

- Use repeated `tabs[]` query parameters.
- Do not send account token, Cookie, authorization header, device id, device secret, launcher WebChannel state, HoYoPlay identifiers, or local launcher-derived values.
- Use fixed `lang=zh-cn`; do not map to `zh-tw`, and do not fall back to the Gryphline/global CMS.
- Detail links must use the CN official site base URL and CMS language: `https://endfield.hypergryph.com/zh-cn/news/{cid}`.

Displayed response fields match the Endfield Global CMS contract: `cid`, `tab`, `title`, `displayTime`, `cover`, and `brief`.

### 3. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| `OfficialNewsFeed == false` | Feature service returns `null`; do not call `web-news.hypergryph.com`. |
| `GameBiz != endfield_cn` | Do not call the CN Hypergryph CMS official-news path. |
| HTTP failure, non-zero `code`, invalid JSON, or missing `data.list` | Core client throws; feature service catches, logs non-sensitive `GameBiz`, returns `null`. |
| Article has no `cid`, no `title`, or generated detail URL is not public `http/https` | Drop that article. |
| Article has non-HTTP(S) `cover` | Drop it from banners but keep it as a post if the title/detail URL are valid. |
| `AnnouncementWindow` behavior is inferred from this public CMS feed | No-Go; announcement-window support must come only from the separate game-internal WebView contract, not from `web-news.hypergryph.com` or official website pages. |
| `AnnouncementRedDot`, `Repair`, or `Predownload` checks run for `endfield_cn` | Keep them disabled unless a separate verified contract exists. |

### 4. Good/Base/Bad Cases

- Good: `endfield_cn` with `LauncherFeed=true` displays public Hypergryph launcher feed banners/posts without HoYoPlay content calls.
- Good: direct official-news client calls can still parse public CN CMS news/events/notices for evidence and future fallback decisions.
- Good: `endfield_cn` keeps package metadata/install enabled only through the separate `get_latest` package contract while launcher feed remains presentation-only.
- Good: detail links use `https://endfield.hypergryph.com/zh-cn/news/{cid}` for public website/news navigation only.
- Good: `endfield_cn` and `endfield_bilibili` may show the megaphone announcement-window entry only through the separate game-internal `gate_bulletin` contract; this public CMS feed must not be used as that entry.
- Bad: enabling additional package/repair/predownload behavior for `endfield_cn` from this CMS contract or from the separate launcher-feed contract.
- Bad: wiring `https://endfield.hypergryph.com/zh-cn/news`, `web-news.hypergryph.com`, or launcher-feed item links to the game-internal announcement window.
- Bad: falling back from CN Endfield official news to `web-news.gryphline.com` or generating `https://endfield.gryphline.com/...` links for CN articles.

### 5. Tests Required

- `HypergryphGameRegistry.HasCapability(GameBiz.endfield_cn, OfficialNewsFeed)`, `LauncherFeed`, and `LauncherVisualAssets` are true, while repair, predownload, and red-dot remain false.
- Official-site CMS tests must not require or justify `AnnouncementWindow`; Endfield announcement-window capability is governed by the separate `gate_bulletin` contract.
- `HypergryphClient.GetEndfieldOfficialNewsAsync(GameBiz.endfield_cn, ...)` requests `web-news.hypergryph.com/api/bulletin` with `lang=zh-cn`, `code=endfield_web`, and repeated `tabs[]` parameters.
- Returned CN official news has `SiteBaseUrl == "https://endfield.hypergryph.com"`.
- `HypergryphLauncherContentService.GetLauncherContentAsync(GameBiz.endfield_cn)` uses the verified Hypergryph launcher feed when `LauncherFeed=true`; official CMS conversion must not imply additional package support.
- CN Endfield official-news failures return `null` content rather than falling back to Gryphline/global CMS.

## Scenario: Endfield CN/B Game-Internal Announcement Window

> Status as of 2026-06-02: Limited-Go for `endfield_cn` and `endfield_bilibili` game-internal announcement-window entry. Evidence comes from captured Endfield game WebView traffic, not from the public official website news center or launcher feed.

### 1. Scope / Trigger

- Trigger: enabling or changing `HypergryphGameCapabilityKind.AnnouncementWindow` for `GameBiz.endfield_cn` or `GameBiz.endfield_bilibili`.
- Trigger: changing `ArknightsAnnouncementWindow` Endfield URL construction, WebView allow-list, or credential capture behavior.
- `endfield_global` remains disabled until a separate Gryphline/global game-internal announcement contract and token flow are verified.
- This contract is separate from Endfield gacha record persistence. It may reuse the existing short-lived Endfield credential parsing/exchange helpers only to obtain a transient U8 token for the current announcement WebView load.
- The megaphone flow must not open the standalone gacha credential window for Endfield. It should use a hidden credential WebView inside `ArknightsAnnouncementWindow` to silently reuse the current Hypergryph account-center WebView2 session when available; if no usable login state appears quickly, reveal the same credential WebView inside the announcement window for interactive login instead of opening a second window.

### 2. Contract

Captured game WebView entry from `zmd.har` on 2026-06-02:

```text
GET https://ef-webview.hypergryph.com/page/gate_bulletin
    ?platform=Windows
    &u8_token=<redacted>
    &channel=1
    &lang=zh-cn
    &subChannel=1
```

Observed WebView backend routes:

```text
GET https://game-hub.hypergryph.com/bulletin/v2/aggregate
    ?lang=zh-cn
    &platform=Windows
    &channel=1
    &subChannel=1
    &type=1
    &code=<redacted>
    &hideDetail=1

GET https://game-hub.hypergryph.com/bulletin/detail/{id}
    ?lang=zh-cn
    &code=<redacted>
```

Channel mapping:

| GameBiz | `channel` | `subChannel` |
| --- | --- | --- |
| `endfield_cn` | `1` | `1` |
| `endfield_bilibili` | `2` | `2` |

### 3. Security / Validation Matrix

| Condition | Behavior |
| --- | --- |
| `GameBiz` is `endfield_cn` or `endfield_bilibili` | Show the Hypergryph megaphone announcement entry and construct `gate_bulletin` only after capturing Endfield credentials. |
| `GameBiz` is `endfield_global` | Keep `AnnouncementWindow=false`; do not use Hypergryph CN/B U8 flow or `ef-webview` for global. |
| Hidden credential WebView sees `binding_list?token=...&appCode=endfield` | Capture the OAuth token in memory, exchange it for U8 credentials, then continue to `gate_bulletin`. |
| Hidden credential WebView sees an Endfield login-token message | Exchange login token to OAuth token, then exchange OAuth token for U8 credentials. |
| Hidden credential WebView has no usable account-center login state within the short silent timeout | Reveal the same credential WebView inside `ArknightsAnnouncementWindow` for account-center login; do not open `ArknightsGachaCredentialWindow`. |
| Interactive same-window credential capture times out or fails | Close/fail the announcement window visibly; do not navigate to a partial `gate_bulletin` URL and do not persist any token. |
| U8 token, loginToken, OAuth token, Cookie, `code`, or full sensitive URL is available | Keep it in memory for the current navigation only; do not persist, export, or log it. |
| Endfield WebView navigates internally | Allow only `https://ef-webview.hypergryph.com/page/gate_bulletin`, `https://ef-webview.hypergryph.com/analytics/collect`, and `https://game-hub.hypergryph.com/bulletin/...`. |
| Endfield WebView attempts public external navigation | Open externally only after the shared public-content navigation filter accepts the URL. |
| Public website/news URL such as `https://endfield.hypergryph.com/zh-cn/news` is reachable | Do not use it as the game-internal announcement-window home. |
| Candidate route `https://ef-webview.hypergryph.com/gameBulletin` is proposed | No-Go; this route returned 404 / no valid public Endfield announcement-window home in 2026-06-02 checks. |

### 4. Tests Required

- `HypergryphGameRegistry.HasCapability(GameBiz.endfield_cn, AnnouncementWindow)` and `endfield_bilibili` are true; `endfield_global` remains false.
- `ArknightsAnnouncementWindow` maps Arknights CN/B to `https://ak-webview.hypergryph.com/gameBulletin?target=Windows` and Endfield CN/B to `https://ef-webview.hypergryph.com/page/gate_bulletin`.
- Endfield gate URL includes `platform=Windows`, transient `u8_token`, verified `channel`, fixed `lang=zh-cn`, and verified `subChannel`.
- Endfield U8 token capture uses the hidden `credentialWebView` inside `ArknightsAnnouncementWindow`, not `new ArknightsGachaCredentialWindow(...)`, so the megaphone entry stays a single announcement-window flow. Tests should assert the silent timeout path reveals that same WebView rather than launching a second window.
- Endfield U8 token capture reuses the existing `ArknightsGachaCredentialWindow` static account-center URL, login-token script, record-token parser, and `binding_list` OAuth-token parser instead of duplicating token URL rules.
- WebView internal allow-list contains the verified `ef-webview` gate path and `game-hub.hypergryph.com/bulletin/` routes, but does not treat `endfield.hypergryph.com` website pages as internal announcement navigation.
- Contract tests forbid `EndfieldNewsCenterUri` and `ef-webview.hypergryph.com/gameBulletin` as announcement-window implementation details.

## Scenario: Arknights Global Public Official News Feed

> Status as of 2026-05-30: Limited-Go for `arknights_global` public official-site news presentation feed only. This is not the Hypergryph launcher `batch_proxy` feed, not a package/install/update contract, and not an announcement-window or unread/red-dot contract.

### 1. Scope / Trigger

- Trigger: adding or changing banner/post content for `GameBiz.arknights_global`.
- Trigger: adding or changing `HypergryphGameCapabilityKind.OfficialNewsFeed`, `YostarOfficialNews`, or `HypergryphClient.GetArknightsGlobalOfficialNewsAsync(...)`.
- This scenario is separate from `LauncherFeed`. `arknights_global` still has no verified `HypergryphGameId` / `LauncherIdentity`, and `HypergryphClient.GetLauncherContentAsync(HypergryphGameId)` must continue to reject it.

### 2. Contract

Verified public endpoint:

```text
GET https://www.arknights.global/api/resource/news/list
    ?index=1
    &size=12
    &type=latest
```

Supporting official-site evidence:

```text
GET https://www.arknights.global/api/resource/news/type
```

Observed news type values include `LATEST/latest`, `event`, and `contest`. The website route for article details is `https://arknights.global/news/{id}`, and the frontend detail chunk calls `resource/news/detail`.

Important request constraints:

- Do not send account token, Cookie, authorization header, device id, device secret, launcher WebChannel state, HoYoPlay identifiers, or local launcher-derived values.
- Do not use `https://www.arknights.global/api/resource/game-download-link?index=1&size=999` or its Google Play Games PC `WinLink` as a Starward package/download source.
- Detail links must be public `http`/`https`; use the official row `link` only when public, otherwise generate `https://arknights.global/news/{id}`.

Displayed response fields:

| Source field | Meaning | Starward display mapping |
| --- | --- | --- |
| `data.rows[].id` | Public article id | `GameBanner.Id`, `GamePost.Id`, and generated detail URL suffix |
| `data.rows[].type` | Public category | `event` / `contest` -> activity, `news` -> information, otherwise announcement |
| `data.rows[].title` | Article title | `GamePost.Title` after stripping markup |
| `data.rows[].publishTime` | Unix milliseconds | Display date only, e.g. `MM/dd` |
| `data.rows[].bigImage` | Preferred public cover image URL | Banner image only when `http/https` |
| `data.rows[].smallImage` | Fallback public cover image URL | Banner image fallback only when `http/https` |
| `data.rows[].link` | Optional public detail URL | `GameBanner.Image.Link` / `GamePost.Link` only when `http/https`; otherwise generate official detail link |
| `data.rows[].content` | Article body / summary HTML | Not displayed by the current launcher feed card |

### 3. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| `OfficialNewsFeed == false` | Feature service returns `null`; do not call `www.arknights.global/api/resource/news/list`. |
| `GameBiz != arknights_global` | Feature service returns `null` for this Yostar official-news path. |
| HTTP failure, non-zero `code`, invalid JSON, or missing `data.rows` | Core client throws; feature service catches, logs non-sensitive `GameBiz`, returns `null`. |
| Article has no positive `id`, no `title`, or generated detail URL is not public `http/https` | Drop that article. |
| Article has non-HTTP(S) `bigImage` and `smallImage` | Drop it from banners but keep it as a post if the title/detail URL are valid. |
| `PackageMetadata`, package install/update, `LauncherFeed`, `AnnouncementWindow`, `AnnouncementRedDot`, `Repair`, or `Predownload` checks run for `arknights_global` | Keep them disabled unless a separate verified contract exists. |

### 4. Good/Base/Bad Cases

- Good: `arknights_global` with `CurrentGameId == null` and `OfficialNewsFeed=true` displays public official-site news as launcher banners/posts without HoYoPlay content calls.
- Good: `arknights_global` still returns `null` from `HypergryphGameId.FromGameBiz(...)` and still rejects `HypergryphClient.GetLauncherContentAsync(...)`.
- Good: rows with no public image still appear as posts when their title and detail URL are valid.
- Good: the official-site `game-download-link` response remains package-provider No-Go even though the official-site news feed is displayable.
- Bad: enabling `LauncherFeed` for `arknights_global` from this official-site news API.
- Bad: using `www.arknights.global/api/resource/news/list` as package/install/update, repair, predownload, announcement-window, or red-dot evidence.
- Bad: using the Google Play Games PC store URL returned by `game-download-link` as a Starward download action.

### 5. Tests Required

- `HypergryphGameRegistry.HasCapability(GameBiz.arknights_global, OfficialNewsFeed)` is true, while package metadata/install, `LauncherFeed`, visual assets, repair, predownload, announcement window, and red-dot remain false.
- `HypergryphClient.GetArknightsGlobalOfficialNewsAsync(...)` requests `www.arknights.global/api/resource/news/list` with `index=1`, `size=12`, and `type=latest`.
- `HypergryphLauncherContentService.GetLauncherContentAsync(GameBiz.arknights_global)` converts public Yostar official-site rows into `GameLauncherFeedContent`.
- Detail links are public official article links under `https://arknights.global/news/{id}` when the row link is missing or non-public.
- Other known Hypergryph entries with neither `LauncherFeed` nor `OfficialNewsFeed` return `null` without HTTP.

## 8. Scenario: Arknights Independent Announcement Window Gate

> Status as of 2026-05-26: Limited Go for the captured public in-game announcement WebView at `https://ak-webview.hypergryph.com/gameBulletin` for `arknights_cn` and `arknights_bilibili`. The public official-site news center `https://ak.hypergryph.com/news` remains No-Go as an announcement-window substitute.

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
- Recheck on 2026-05-26 verified `GET /api/game/bulletinList?target=Windows` also returns the public list, while `target=PC` returns an empty list.
- Recheck on 2026-05-26 verified adding `channel=bilibili` or `sub_channel=2` to the public list request still returns the same public Arknights announcement list. This supports Bilibili Arknights using the same public announcement window, but it does not prove Bilibili launcher feed or unread/red-dot support.
- Starward PC loads `https://ak-webview.hypergryph.com/gameBulletin?target=Windows` for `arknights_cn` and `arknights_bilibili`. Do not append `channel` / `sub_channel` to the WebView URL unless the official page script starts reading those keys or a new captured contract proves channel-specific behavior.
- Detail content uses `GET /api/game/bulletin/{cid}`.
- Web assets are loaded from `https://web.hycdn.cn/arknights/webview/...`.
- Detail images are loaded from `https://web.hycdn.cn/announce/images/...`.
- Ordinary `displayType == 1` announcements render without token/Cookie/device/signature.
- Survey/event display types may request `getToken()` and append token values to jump links; Starward must not implement this.

Required contract before an embedded implementation may proceed:

- A stable official announcement home / announcement center URL from `get_url_config`, official launcher JS usage, captured game WebView traffic, or another official contract.
- Public `http`/`https` URL; no token, Cookie, real device id, device secret, private signature, or account-bound state.
- No token bridge, account bridge, Cookie bridge, device bridge, private signing, or credential capture.
- Minimal WebView bridge is allowed only for `close` and public external `openUrl` handling after the shared public-content navigation filter accepts the target URL.
- Concrete allowed host / URL pattern for WebView navigation.
- Browser fallback can open the same official home / center URL.

### 4. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| `get_url_config_rsp` only has `payment_url` | Do not use launcher URL config as proof of a launcher announcement center. |
| `get_announcement_rsp` only has item `jump_url` values | Keep launcher feed external-open behavior; do not use first/current item as window home. |
| Public website page such as `https://ak.hypergryph.com/news` is reachable but not referenced by launcher contract | No-Go; do not treat ordinary website discovery as a launcher announcement-window contract. |
| Captured public game WebView is `https://ak-webview.hypergryph.com/gameBulletin` and `target=Windows` is publicly readable | Limited Go for a Starward-owned embedded PC window with strict navigation and no account/token capability. |
| `arknights_bilibili` has no usable launcher feed but the shared public game WebView list is readable | Enable only a standalone launcher-page announcement entry; keep `LauncherFeed`, red-dot, account, repair, and predownload disabled. |
| Page requests `close` through `HGSDK.postMessage` | Close the Starward announcement window. |
| Page requests `openUrl` or opens a non-whitelisted public URL | Open externally only after the shared public-content navigation filter accepts it; block non-HTTP(S), store, GitHub release/raw/object, standalone launcher, and direct package URLs. |
| Page requests `getToken`, `getPlayerToken`, `getPlayerInfo`, Cookie, device id, device secret, or signature behavior | Do not provide it; token-only survey/event flows may be unavailable. |
| Future official contract returns another home / center URL | Re-run Research Gate C, document allowed hosts/patterns, then update the Hypergryph-specific window if still small. |

### 5. Good/Base/Bad Cases

- Good: `arknights_cn` has `HypergryphGameCapabilityKind.AnnouncementWindow`, shows the existing feed-side announcement entry when launcher feed has post groups, opens `ArknightsAnnouncementWindow(CurrentGameBiz)`, and loads `https://ak-webview.hypergryph.com/gameBulletin?target=Windows`.
- Good: `arknights_bilibili` has `AnnouncementWindow=true` but `LauncherFeed=false`, so it exposes the standalone launcher side-bar announcement entry and does not call the launcher feed endpoint.
- Good: `arknights_bilibili` uses the same public `target=Windows` announcement window only; it does not add fake channel parameters that the current official page script does not read.
- Good: the WebView script only bridges close/public external-open behavior and explicitly does not service player token/info.
- Good: WebView navigation, new-window requests, and `HGSDK.postMessage({ type: "openUrl" })` all route through the same public-content navigation filter used by launcher feed links before calling `Launcher.LaunchUriAsync`.
- Good: `GameFeatureConfig.arknights_cn.InGameNoticesWindow` remains `false`.
- Good: `arknights_global` and `endfield_global` keep `AnnouncementWindow=false`; `endfield_cn` and `endfield_bilibili` use only their own captured game-internal `gate_bulletin` route and must not substitute the public official news page for the Arknights `ak-webview` route.
- Base: single article pages under `https://ak.hypergryph.com/news/{id}` can be public and readable, but they are still item links rather than a window home contract.
- Bad: using the first announcement `jump_url` as the independent window URL.
- Bad: hard-coding `https://ak.hypergryph.com/news` as an announcement center.
- Bad: reusing HoYo `GameNoticeWindow`, `GameNoticeClient`, HoYo announcement URLs, HoYo UID/red-dot logic, or token bridge semantics for Arknights.

### 6. Tests Required

When this gate is re-evaluated or code is added, assert:

- Research report records the exact public request payloads and response fields that prove the home / center URL.
- `arknights_cn` does not call `GameNoticeService.GetGameNoticeUrl`, `GameNoticeClient.GetGameNoticeUrl`, or `GameNoticeClient.IsNoticeAlertAsync`.
- `HypergryphGameRegistry.HasCapability(GameBiz.arknights_cn, HypergryphGameCapabilityKind.AnnouncementWindow)`, `arknights_bilibili`, `endfield_cn`, and `endfield_bilibili` are true; `arknights_global` and `endfield_global` remain false.
- `GameFeatureConfig.InGameNoticesWindow` is not used to express Arknights announcement-window support.
- `GameLauncherSettingDialog` shows the generic announcement visibility toggle when either HoYoPlay `InGameNoticesWindow` or Hypergryph `AnnouncementWindow` is supported, but the red-dot disable toggle stays HoYoPlay-only until `AnnouncementRedDot` is separately verified.
- Banner-only feed does not show a window entry.
- Bilibili Arknights can show the standalone launcher side-bar announcement entry even when launcher feed is disabled or empty.
- WebView code contains no HoYo `miHoYoGameJSSDK` injection and no token/player/account bridge.
- WebView code may use `AddScriptToExecuteOnDocumentCreatedAsync` only for the minimal `HGSDK.postMessage` close/openUrl bridge and a close-button fallback.
- Navigation remains inside documented official allowed patterns; external open attempts are filtered through the shared public-content navigation filter before `Launcher.LaunchUriAsync`, and non-`http/https`, store, source-control download, standalone launcher, and direct package URLs are blocked.

### 7. Wrong vs Correct

#### Wrong: treat the first feed item as an announcement window home

```csharp
// Wrong: get_announcement returns item links, not a stable home / center contract.
string homeUrl = content.AnnouncementGroups[0].Announcements![0].JumpUrl!;
new HypergryphAnnouncementWindow(homeUrl).Activate();
```

#### Correct: use the captured public game WebView entry with strict boundaries

```csharp
if (HypergryphGameRegistry.HasCapability(CurrentGameBiz, HypergryphGameCapabilityKind.AnnouncementWindow) && HasPostGroups)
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

## 9. Scenario: Skland Public Community Entry Boundary

> Status as of 2026-05-28: Limited Go for public Web entry and anonymous game/cate configuration only. Skland battle-record, daily-note, attendance, player binding/info, account info, SelfQuery-like, and signed feed APIs remain No-Go for Starward backend integration without a separate account/auth security design.

### 1. Scope / Trigger

- Trigger: adding a Skland/森空岛 entry, community WebView, community link, game/cate config lookup, content feed, bulletin feed, recommendation feed, attendance/sign-in, player binding/info, account info, or any Skland-backed equivalent of launcher feed, game record, daily note, SelfQuery, or cloud/account features.
- This section is separate from the Hypergryph launcher `batch_proxy` feed and the captured in-game announcement WebView. Skland public community pages can be opened as Web pages, but the signed backend content APIs are not an announcement/feed capability for Starward.

### 2. Signatures

Public Web entry candidates:

```text
GET/HEAD https://www.skland.com/game/arknights
GET/HEAD https://www.skland.com/game/endfield
GET/HEAD https://www.skland.com/article?id={id}
GET/HEAD https://www.skland.com/post?id={id}
```

Anonymous configuration endpoint:

```text
GET https://zonai.skland.com/web/v1/game
```

Signed or account-bound endpoints that must not be called directly as public backend contracts:

```text
GET https://zonai.skland.com/web/v1/bulletins/list?gameId=1&cateId=14
GET https://zonai.skland.com/web/v1/rec/index?pageSize=5&gameId=1
GET https://zonai.skland.com/web/v1/feed/index?pageSize=5&gameId=1
GET https://zonai.skland.com/web/v1/auth/refresh
GET https://zonai.skland.com/api/v1/game/player/binding
GET https://zonai.skland.com/api/v1/game/player/info?uid={uid}
GET https://zonai.skland.com/api/v1/game/attendance?gameId={gameId}&uid={uid}
GET https://web-api.skland.com/account/info/hg
```

### 3. Contracts

- `https://www.skland.com/game/arknights` is a public Web page and can be opened in a browser/WebView as a community entry for CN/Bilibili Arknights.
- `https://www.skland.com/game/endfield` is a public Web page and can be opened in a browser/WebView as a community entry for CN/Bilibili Endfield.
- `https://zonai.skland.com/web/v1/game` can be read anonymously for game/cate/quick-access configuration. As of 2026-05-26 it returns entries including `gameId=1` 明日方舟 and `gameId=3` 明日方舟：终末地.
- The anonymous game config can justify future Web/community entry labels or links, but it does not prove launcher package, launcher feed, announcement-window, battle-record, daily-note, SelfQuery, attendance, account, or gacha capabilities.
- Starward's launcher side-bar community entry is external-browser navigation only. Current supported mappings are `arknights_cn` / `arknights_bilibili` -> `https://www.skland.com/game/arknights`, and `endfield_cn` / `endfield_bilibili` -> `https://www.skland.com/game/endfield`.
- Do not show the CN Skland entry for `arknights_global` or `endfield_global` without a separate official global community/page contract.
- Direct anonymous calls to Skland bulletin/recommendation/feed endpoints return `401` / `{"code":10000,"message":"请求异常"}` without the official frontend signing context.
- Skland signed Web requests use frontend-managed fields such as `timestamp`, `sign`, `did`, `platform`, and `vname`, with a temporary token from `/web/v1/auth/refresh`. Starward must not emulate this device/signing flow for public launcher/community content.
- Skland player/account endpoints return login-required responses (`code=10002 用户未登录` or `401 Unauthorized`) without account state. They require a separate explicit account-auth feature, consent, persistence, redaction, and security design before implementation.
- Do not reuse HoYo account, `GameRecordRole`, daily-note, SelfQuery, or notice-red-dot flows for Skland endpoints.
- 2026-05-28 account research rechecked public/community/config, signed feed, `/web/v1/auth/refresh`, player binding/info, attendance, and account-info candidates. Only public page navigation and anonymous `web/v1/game` remain Limited-Go; account-state features are No-Go.
- `/web/v1/auth/refresh` may return a temporary token anonymously. Treat the token as frontend signing material: do not persist it, log it, or use it to emulate Skland Web/App signing.

### 4. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| Public Skland page returns `200 text/html` | May open as an external browser/WebView page if the feature is explicitly a community Web entry. |
| `web/v1/game` returns anonymous game/cate config | May record as public configuration evidence; do not treat it as executable provider or account capability. |
| Content feed endpoint returns `401 code=10000` without signing headers | Do not integrate it as a backend feed; keep capability disabled. |
| `/web/v1/auth/refresh` returns a temporary token | Do not replay, persist, log, or emulate the official frontend signing/device flow. |
| Player/account/attendance endpoint returns login-required response (`code=10002` or HTTP 401) | Do not enable account-bound Starward features without a separate security design. |
| Endfield appears in Skland game config | Treat as community/Web entry evidence only; do not enable Endfield package/`LauncherFeed`/account capabilities. |

### 5. Good/Base/Bad Cases

- Good: the launcher side-bar community button opens `https://www.skland.com/game/arknights` or `https://www.skland.com/game/endfield` as a public Web entry without capturing tokens or signing requests.
- Good: research records `web/v1/game` game ids and cates as public metadata while keeping provider capabilities closed.
- Good: `arknights_global` and `endfield_global` hide the CN Skland button until a global public community/page contract is proven.
- Base: the current Arknights announcement button continues to use the captured `https://ak-webview.hypergryph.com/gameBulletin` window, not Skland signed content APIs.
- Bad: calling `web/v1/feed/index` from Starward by copying the official web client's `sign`, `did`, token, or device script behavior.
- Bad: enabling battle record, daily note, attendance/sign-in, SelfQuery, or account display from `zonai.skland.com/api/v1/game/player/...` without explicit authenticated-product design.
- Bad: using Skland `gameId=3` as proof of Endfield package, launcher feed, or account capability.

### 6. Tests Required

Only after future code is added, assert:

- Public community entries only navigate to documented `http/https` pages and do not inject account/token bridges.
- Any Skland service that reads `web/v1/game` treats the result as display/config metadata only.
- Capability tests keep package/`LauncherFeed`/repair/predownload/announcement/account pages disabled unless a separate verified provider contract exists.
- Security review checks no Skland token, Cookie, `sign`, `did`, account header, device secret, or player/account payload is logged or persisted.

### 7. Wrong vs Correct

#### Wrong: replay signed Skland content APIs as a backend feed

```csharp
// Wrong: Skland content APIs require frontend signing/device context.
HttpRequestMessage request = new(HttpMethod.Get, "https://zonai.skland.com/web/v1/feed/index?pageSize=5&gameId=1");
request.Headers.Add("sign", copiedSign);
request.Headers.Add("did", copiedDeviceId);
```

#### Correct: keep Skland community support as public Web navigation

```csharp
Process.Start(new ProcessStartInfo
{
    FileName = "https://www.skland.com/game/arknights",
    UseShellExecute = true,
});
```

### 8. Account Research Update (2026-05-28)

HoYo account-state parity was mapped against Skland candidates:

| HoYo baseline capability | Skland candidate | Current decision |
| --- | --- | --- |
| Battle record / role list | `/api/v1/game/player/binding`, `/api/v1/game/player/info` | No-Go; login required and account privacy sensitive. |
| Daily note / stamina | No anonymous public equivalent proven; likely player/account endpoint family | No-Go. |
| Attendance / sign-in | `/api/v1/game/attendance` | No-Go; login required and may mutate account state. |
| Community feed / bulletin / recommendation | `/web/v1/bulletins/list`, `/web/v1/rec/index`, `/web/v1/feed/index` | No-Go as backend service; signed frontend content. |
| Public community page | `https://www.skland.com/game/arknights`, `https://www.skland.com/game/endfield` | Limited-Go for external navigation only. |
| SelfQuery-like account query | No public contract found | No-Go. |
| Account info / switch | `https://web-api.skland.com/account/info/hg` | No-Go; authenticated account API. |

Do not create Skland account UI, background polling, role picker, daily-note button, attendance/sign-in button, SelfQuery entry, account switcher, or feed service from these endpoints. A future authenticated Skland feature must be a separate Trellis task with explicit user consent, token storage/redaction, logout/revoke, no sensitive logging, failure behavior, and per-channel scope.

## 10. Scenario: Public Official Website / Download Entry Boundary

> Status as of 2026-05-26: Limited Go for external-browser official website and official download/launcher entries. These links are public navigation only and do not prove package, launcher feed, announcement-window, account, repair, or predownload capabilities.

### 1. Scope / Trigger

- Trigger: adding a public official website button, product homepage link, official download button, official launcher-download link, or website-derived launch/sidebar entry for Arknights or Endfield.
- This section is separate from Hypergryph package metadata, launcher feed, announcement WebView, Skland community, and account-bound features.

### 2. Signatures

Verified public website entries:

```text
GET/HEAD https://ak.hypergryph.com/
GET/HEAD https://www.arknights.global/
GET/HEAD https://endfield.hypergryph.com/
GET/HEAD https://endfield.gryphline.com/
```

Verified public external launcher/download research entries:

```text
GET https://www.arknights.global/api/resource/game-download-link?index=1&size=999
GET https://launcher.hypergryph.com/launcher/latest/TKIVNurE23LREGRw?source=official
GET https://launcher.gryphline.com/launcher/latest/CNKz1UJ80EQAzkPn?source=official
```

### 3. Contracts

- Starward's launcher side-bar official website entry is external-browser navigation only via public `http/https` URLs.
- Current supported mappings are:
  - `arknights_cn` / `arknights_bilibili` -> `https://ak.hypergryph.com/`
  - `arknights_global` -> `https://www.arknights.global/`
  - `endfield_cn` / `endfield_bilibili` -> `https://endfield.hypergryph.com/`
  - `endfield_global` -> `https://endfield.gryphline.com/`
- Bilibili Arknights has a verified package channel identity, but no separately verified Bilibili-hosted PC official website entry in current research. Use the shared Arknights official website for the product website button; keep channel-specific behavior in package/provider capability gates.
- Starward does not expose a launcher side-bar official download entry for Hypergryph entries unless that entry starts a Starward-managed package flow. External store pages and standalone launcher installers are research evidence or website content, not a Starward download action.
- A launcher-page primary "Install Game" affordance for a GameBiz without Starward package capability must surface the unsupported-provider message or local configuration flow. It must not redirect to a store or launcher installer, because the primary button is reserved for Starward-managed launch/install actions.
- Current external launcher/download URLs are not mapped to Starward launcher buttons:
  - `arknights_global` -> Google Play Games PC store URL returned by `https://www.arknights.global/api/resource/game-download-link?index=1&size=999`
  - `endfield_cn` -> `https://launcher.hypergryph.com/launcher/latest/TKIVNurE23LREGRw?source=official`
  - `endfield_global` -> `https://launcher.gryphline.com/launcher/latest/CNKz1UJ80EQAzkPn?source=official`
- Do not expose the `arknights_global` Google Play Games PC `WinLink` as Starward official download navigation. It is an Android package store page, not a Starward-readable Windows package source, and the launcher primary button must not redirect there.
- Do not show the official download entry for `arknights_bilibili` while Starward has a verified package/install contract for that channel and no separate Bilibili official launcher-download page.
- Do not show the official download entry for `endfield_bilibili` until a Bilibili Endfield PC launcher/download contract is verified.
- Do not treat official website availability as proof of Windows package metadata, `LauncherFeed`, account APIs, repair, predownload, announcement red-dot, or executable local identity.
- Do not treat official launcher-download availability as proof of Starward package metadata, package install/update, `LauncherFeed`, account APIs, repair, predownload, announcement red-dot, or executable local identity. Starward package execution still requires provider metadata with version, package URLs, sizes, and checksums.
- Do not scrape official websites for install URLs unless a separate external-package-provider task verifies version, packages, sizes, and checksums.

### 4. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| Public official website returns `200 text/html` | May open as an external browser page. |
| Public website has download or marketing links | Treat as navigation only; do not convert to package/install capability without provider metadata. |
| Public official download/store/launcher URL exists | Keep it out of the Starward download button unless it is backed by package metadata; do not route it to Starward package/install/update/repair flows. |
| Global Arknights `WinLink` points to Google Play Games PC | Keep Starward download entry hidden and show unsupported-provider messaging for the primary button. |
| Bilibili-specific page is not proven | Use shared product official website, not ordinary Bilibili video/search pages. |
| Global official website exists | May expose website button for global entry, while package/account capabilities remain disabled. Do not enable `LauncherFeed` from website existence alone. |
| Official launcher installer exists for Endfield but no package metadata endpoint is proven | Keep package install disabled and keep the Starward download entry hidden for that GameBiz. |
| CN Endfield has verified `api/game/get_latest` Windows package metadata | Use the Starward-managed package install/update flow for `endfield_cn`; keep separate launcher installer/download links hidden. |

### 5. Good/Base/Bad Cases

- Good: `arknights_global` exposes `https://www.arknights.global/` as a public website entry while keeping package/`LauncherFeed`/account capabilities disabled.
- Good: `arknights_global` keeps the Starward download entry hidden while the official site currently exposes only a Google Play Games PC store URL.
- Good: Endfield CN/global expose their official product websites.
- Good: Endfield CN uses the verified package metadata path for Starward install/update while keeping standalone launcher installers out of the side-bar download entry.
- Good: Endfield global keeps official launcher installers out of the Starward download entry while Starward package install/update remains disabled.
- Good: Bilibili Arknights opens the shared official Arknights website while package install remains gated by its verified `channel=2/sub_channel=2` endpoint.
- Bad: enabling Endfield package install because `endfield.gryphline.com` has a PC product page.
- Bad: routing an Endfield launcher installer URL into Starward's package install/update task pipeline.
- Bad: using a Bilibili video, search, or game-center listing as a channel-specific official website contract.

### 6. Tests Required

Only after code is added, assert:

- Public website entries only call `Launcher.LaunchUriAsync` with documented `http/https` URLs.
- Website entries do not call Hypergryph package or launcher-feed APIs, Skland signed APIs, HoYo notice APIs, package install/update flows, repair flows, or account APIs.
- `arknights_global` and `endfield_global` can show public website links while package/account capabilities remain false; `endfield_global` launcher feed, if shown, must come only from the verified Gryphline `batch_proxy` contract.
- `endfield_cn` package install/update starts only from the verified provider metadata path, not from `launcher/latest`, `get_latest_launcher`, or `/s/...` installer/downloader links.
- `arknights_global` primary install/download action does not open Google Play Games PC and does not start a Starward package task while no Windows package endpoint is verified.

## 11. Scenario: Arknights Announcement Red-Dot / Unread Gate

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
- `GameLauncherSettingDialog` must not show the HoYo red-dot disable toggle for Hypergryph announcement-window-only support; public announcement visibility is separate from unread/alert support.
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

## 12. Scenario: Arknights Cloud Game Boundary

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
- `GachaLogPage.OpenCloudGameWindow()` must use an explicit cloud-gacha allowlist before opening `CloudGameGachaWindow`; hiding `MenuFlyoutItem_CloudGame` is not enough because generated commands can still be invoked. Current allowed cloud-gacha targets are only `hk4e_cn`, `hk4e_global`, and `hkrpg_cn`, matching the HoYo WebView URLs that `CloudGameGachaWindow` can load.
- Do not use third-party cloud-gaming sites as an official integration contract.
- Do not capture, persist, or log Arknights account tokens, cookies, WebView headers, launcher secrets, or device identifiers for cloud login.
- Future support requires an official Hypergryph entry/download endpoint, launch/client identity, login boundary, privacy review, and a capability gate independent of launcher feed support.

### 4. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| `arknights_cn` selected in launcher | Hide cloud-game button. |
| `CurrentGameId` is null | Do not call `CloudGameService.GetCloudGameProcess(GameId)`. |
| Cloud-game gacha command is invoked for Arknights, Endfield, ZZZ, Bilibili Star Rail, or an unsupported HoYo target | Return before opening `CloudGameGachaWindow`. |
| HoYo cloud code exists | Keep it HoYo-only; do not generalize by game name or server suffix. |
| Third-party Arknights cloud page exists | Treat as unsupported; do not embed or automate. |
| Future official Hypergryph cloud contract appears | Split a separate implementation task with privacy and login review. |

### 5. Good/Base/Bad Cases

- Good: `arknights_cn` launcher page has no cloud-game button and gacha page has no cloud-game import option.
- Good: `GachaLogPage.OpenCloudGameWindow()` re-checks the explicit cloud-gacha allowlist before constructing `CloudGameGachaWindow`, so hidden menu items cannot be used as the only guard.
- Good: HoYo cloud-game support remains available for the already supported HoYo games.
- Bad: setting `SupportCloudGame=true` for Arknights while `CloudGameButton.CurrentGameId` remains HoYo `GameId` based.
- Bad: opening `ys.mihoyo.com/cloud`, `sr.mihoyo.com/cloud`, or a third-party cloud gaming page for Arknights.
- Bad: relying only on `MenuFlyoutItem_CloudGame.Visibility = Collapsed` while the generated command can still open the HoYo cloud WebView.
- Bad: using WebView automation to capture Arknights cloud login cookies or headers.

### 6. Tests Required

Only after future code is added, assert:

- `arknights_cn` does not show `CloudGameButton` unless a Hypergryph cloud capability is explicitly verified.
- Arknights does not call `CloudGameService.GetCloudGameProcess(GameId)`.
- Arknights gacha page keeps cloud-game import hidden.
- `GachaLogPage.OpenCloudGameWindow()` checks `IsCloudGameGachaSupported(CurrentGameBiz)` before opening `CloudGameGachaWindow`, and the helper allowlist does not include Hypergryph games.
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

## 13. Scenario: Hypergryph Public Visual Assets Provider Boundary

> Status as of 2026-06-02: Limited-Go for `arknights_cn`, `endfield_cn`, and `endfield_bilibili` runtime dynamic main backgrounds through GameBiz-based launcher providers, Limited-Go for `arknights_global` official-site version presentation backgrounds through a public Yostar website provider, and Limited-Go for `endfield_cn` / compatibility-only hidden `endfield_global` official-site media preview backgrounds through public Endfield website providers. `endfield_global` is hidden from selector/auto-search and does not currently enable launcher visual assets. Other Hypergryph channels still use static fallback until independently verified. CN Endfield package metadata/install remains a separate capability and does not imply any other visual-assets provider.

### 1. Scope / Trigger

- Trigger: adding Arknights dynamic launcher backgrounds, official-site version artwork/video backgrounds, selector thumbnails, cached public artwork, visual asset prefetch, or any Hypergryph/Yostar equivalent of HoYoPlay background switching.
- This scenario includes two separate provider families:
  - `arknights_cn` launcher visual assets from the public Hypergryph `batch_proxy` launcher endpoint.
  - `endfield_cn` launcher visual assets from the public Hypergryph `batch_proxy` launcher endpoint.
  - `endfield_bilibili` launcher visual assets from the public Hypergryph `batch_proxy` launcher endpoint with the verified Endfield appcode and channel/sub-channel `2/2`.
  - `arknights_global` official-site visual assets from the public Yostar `resource/version` website endpoint.
  - `endfield_cn` official-site media visual assets from the public Hypergryph Endfield `info_video` website endpoint.
  - `endfield_global` official-site media visual assets from the public Gryphline Endfield `info_video` website endpoint.
- These providers must not reuse HoYoPlay `GameId` assumptions, and the Yostar/Gryphline official-site providers must not imply a Hypergryph/Gryphline `LauncherIdentity` or launcher visual-assets support.
- Static bundled Arknights assets remain the authoritative fallback:
  - `Assets/Image/bg_arknights.png`
  - `Assets/Image/icon_arknights.jpg`
  - `Assets/Image/thumbnail_arknights.jpg`
- Static bundled Endfield assets are allowed as local UI fallbacks when sourced from public official website artwork and checked into the app bundle:
  - `Assets/Image/bg_endfield.jpg`
  - `Assets/Image/icon_endfield.jpg`
  - `Assets/Image/thumbnail_endfield.jpg`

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

Current verified Yostar official-site request:

```text
GET https://www.arknights.global/api/resource/version
```

Current verified Gryphline official-site media request:

```text
GET https://endfield.gryphline.com/api/content/info_video
    ?lang={language}
    &page=1
    &pageSize=10
```

Current verified CN Endfield official-site media request:

```text
GET https://endfield.hypergryph.com/api/content/info_video
    ?lang=zh-cn
    &page=1
    &pageSize=10
```

Runtime Starward API shape is GameBiz-based:

```csharp
public Task<HypergryphLauncherVisualAssets> GetLauncherVisualAssetsAsync(GameBiz gameBiz, CancellationToken cancellationToken = default);
public Task<HypergryphLauncherVisualAssets> GetLauncherVisualAssetsAsync(GameBiz gameBiz, string? language, CancellationToken cancellationToken = default);
public Task<YostarOfficialVersion> GetArknightsGlobalOfficialVersionAsync(CancellationToken cancellationToken = default);
public Task<GryphlineOfficialVideos> GetEndfieldOfficialVideosAsync(string? language = null, CancellationToken cancellationToken = default);
public Task<GryphlineOfficialVideos> GetEndfieldOfficialVideosAsync(GameBiz gameBiz, string? language = null, CancellationToken cancellationToken = default);
public Task<List<GameBackground>> GetGameBackgroundsAsync(GameBiz gameBiz, CancellationToken cancellationToken = default);
public Task<GameBackground?> GetSuggestedGameBackgroundAsync(GameBiz gameBiz, CancellationToken cancellationToken = default);
```

Do not require a HoYoPlay `GameId` for Arknights/Endfield visual assets. Gate launcher dynamic assets with `HypergryphGameCapabilityKind.LauncherVisualAssets`, and gate Yostar/Gryphline official-site assets with `HypergryphGameCapabilityKind.OfficialVisualAssets`.

### 3. Contracts

Observed public response fields:

- Batch response list: `proxy_rsps`.
- Visual asset response item: `get_main_bg_image_rsp`.
- Main image payload: `main_bg_image`.
- Public image URL: `main_bg_image.url`, observed under `https://hg-utils-public.hycdn.cn/...`.
- Integrity metadata: `main_bg_image.md5`.
- Optional video field: `main_bg_image.video_url`, observed empty in the verified payload.
- `data_version` may be empty and must not be treated as an unread or cache-validity contract by itself.

Observed Yostar `resource/version` fields:

| Source field | Meaning | Starward display mapping |
| --- | --- | --- |
| `data.image` | Public desktop version poster | Poster `GameBackground.Background.Url` when `http/https` |
| `data.video` | Public version video | Video `GameBackground.Video.Url` only when `data.videoImage` is also public |
| `data.videoImage` | Public video preview/poster image | Video `GameBackground.Background.Url` for preview/accent only; do not map to `Theme` overlay |
| `data.versionName` | Public version title | Stable background id segment after removing invalid file-name characters and commas |
| `data.imageM` | Mobile-oriented poster | Ignore for desktop background switching |
| `data.avatars[]` | Public character presentation images | Parse defensively, but do not use as backgrounds unless a future UI contract is designed |

Observed Gryphline `info_video` fields:

| Source field | Meaning | Starward display mapping |
| --- | --- | --- |
| `data.list[].cid` | Public media id | Stable background id segment |
| `data.list[].status` | Public media state | Skip only when present and not `1` |
| `data.list[].content.cover.url` | Public media cover image | Video `GameBackground.Background.Url` preview/accent when `http/https` |
| `data.list[].content.preview.url` | Public mp4 preview video | Video `GameBackground.Video.Url` when `http/https` |
| `data.list[].content.video` | Public embedded/YouTube video URL | Not used for background playback |
| `data.list[].content.title` / `name` | Public media title | Parsed defensively; not currently displayed by the background switcher |
| `data.list[].content.preview.size` / `cover.size` | Public media byte sizes | Parsed defensively; not package metadata or checksum evidence |

Required implementation boundaries:

- Use only public `http` / `https` URLs returned by the official launcher endpoint.
- Do not send account token, cookie, real device ID, private device secret, HoYoPlay identifiers, or local launcher-derived private values.
- Do not parse encrypted/private local launcher blobs as a runtime dependency.
- Treat public visual assets as optional enhancement; network failure, invalid JSON, empty URL, checksum mismatch, or unsupported game must fall back to bundled static assets.
- Dynamic visual asset URLs may keep query strings or fragments only for the HTTP request. Cache file names, saved background selection keys, copy/save lookup paths, and diagnostics must derive the file name from the URL path with `UrlFileName.GetFromUrlPath(...)`.
- Keep HoYoPlay background switching and HoYoPlay background cache paths unchanged for HoYoPlay-backed games.
- Arknights/Endfield support must be capability-gated separately from `LauncherFeed`; feed support does not automatically imply dynamic visual-assets support. Current runtime support sets `LauncherVisualAssets=true` only for `arknights_cn`, `endfield_cn`, and `endfield_bilibili`, and `OfficialVisualAssets=true` only for `arknights_global`, `endfield_cn`, and compatibility-only hidden `endfield_global`.
- `arknights_global` official-site visual assets are presentation-only. They do not prove `LauncherVisualAssets`, `LauncherFeed`, `LauncherIdentity`, package metadata/install/update, repair, predownload, announcement-window, red-dot, account, or launcher dynamic provider support.
- `arknights_global` official-site assets have no MD5/checksum contract. Do not use the `hypergryph-main-bg:*` id/checksum path for them; use a separate `yostar-official-version:*` id derived from `versionName` plus `UrlFileName.GetFromUrlPath(...)`.
- Yostar `videoImage` is a preview/poster image, not a Starward `Theme` overlay. A Yostar video background must not draw `videoImage` over every video frame.
- Endfield official-site media assets are presentation-only. They do not prove `LauncherFeed`, `LauncherIdentity`, package metadata/install/update, repair, predownload, announcement-window, red-dot, account, or launcher dynamic provider support. Endfield `LauncherVisualAssets` support comes only from the separately verified launcher `get_main_bg_image` contract.
- Endfield official-site media assets have no MD5/checksum contract. Do not use the `hypergryph-main-bg:*` id/checksum path for them; use a separate `gryphline-official-video:*` id derived from resolved language, `cid`, and `UrlFileName.GetFromUrlPath(...)`.
- Gryphline media `cover.url` is a preview/accent image and must not be mapped to `Theme`. Gryphline media `content.video` may be an embedded YouTube URL and must not be used as a local playable background; use only the public `preview.url` mp4.
- Endfield bundled artwork remains the static fallback. Public official website images may be used as checked-in app assets or optional `OfficialVisualAssets`, but they do not prove Endfield launcher feed, announcement window, account, repair, predownload, red-dot, or any additional launcher visual-assets provider capability. Bilibili launcher visual assets are enabled only by the separately verified `channel/sub_channel=2/2` `get_main_bg_image` contract. CN Endfield package metadata/install is a separate provider capability and must not be treated as visual-assets proof; likewise, CN Endfield official-site visual assets do not expand package, repair, or predownload support.

### 4. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| `CurrentGameId == null` and `CurrentGameBiz == GameBiz.arknights_cn` | Use the GameBiz-based Hypergryph visual-assets service plus bundled fallback; never force a HoYoPlay `GameId`. |
| Public `get_main_bg_image` returns a valid `http/https` image URL and MD5 | Cache, checksum, and display it as an optional background enhancement. |
| Public visual asset URL contains query string or fragment | Preserve the full URL for download, but strip query/fragment from background cache file name, saved selection matching, and copy/save lookup paths. |
| URL is missing, non-HTTP(S), MD5 is missing/invalid, request fails, JSON is invalid, download fails, or checksum validation fails | Log non-sensitive `GameBiz` context and use `bg_arknights.png` fallback. |
| `video_url` is present | Treat as unsupported until a separate media playback/cache contract is designed. |
| `CurrentGameBiz == GameBiz.arknights_global` and `OfficialVisualAssets=true` | Request only `www.arknights.global/api/resource/version`; do not call Hypergryph `batch_proxy`, HoYoPlay backgrounds, package APIs, or store/download URLs. |
| Yostar `image` is public `http/https` | Add a poster background with a `yostar-official-version-poster:*` id. |
| Yostar `video` and `videoImage` are both public `http/https` | Add a video background with `video` as the playable URL and `videoImage` as preview/accent background; leave `Theme` null unless a future overlay contract exists. |
| Yostar `video` exists but `videoImage` is missing or non-public | Do not create the video background; keep any valid poster background. |
| Yostar `imageM` or `avatars[]` exist | Ignore for current desktop background switching. |
| Yostar `resource/version` fails, returns non-zero `code`, invalid JSON, non-public URLs, or no usable image/video | Log non-sensitive `GameBiz` context and use bundled/custom fallback. |
| `CurrentGameBiz == GameBiz.endfield_cn` and `LauncherVisualAssets=true` | Request `launcher.hypergryph.com/api/proxy/web/batch_proxy` `get_main_bg_image` with verified Endfield CN launcher identity, channel/sub-channel `1/1`, fixed `zh-cn` language, public `http/https` URL, and valid MD5. |
| `CurrentGameBiz == GameBiz.endfield_bilibili` and `LauncherVisualAssets=true` | Request `launcher.hypergryph.com/api/proxy/web/batch_proxy` `get_main_bg_image` with verified Endfield appcode, channel/sub-channel `2/2`, fixed `zh-cn` language, public `http/https` URL, and valid MD5. |
| `CurrentGameBiz == GameBiz.endfield_global` | Do not enable `LauncherVisualAssets` in the current scope; keep constants and compatibility-only official-site paths but hide Global from selector and Hypergryph auto-search. |
| `CurrentGameBiz == GameBiz.endfield_global` and `OfficialVisualAssets=true` | Also request `endfield.gryphline.com/api/content/info_video` for presentation media previews; do not call package APIs, HoYoPlay backgrounds, store/download URLs, GRYPHLINK installer URLs, or Android package URLs. |
| `CurrentGameBiz == GameBiz.endfield_cn` and `OfficialVisualAssets=true` | Also request `endfield.hypergryph.com/api/content/info_video?lang=zh-cn` for presentation media previews; do not call HoYoPlay backgrounds, store/download URLs, GRYPHLINK installer URLs, Android package URLs, or package APIs. |
| Gryphline media item has public `cover.url` and public `preview.url` | Add a video background with `preview.url` as playable URL and `cover.url` as preview/accent background; leave `Theme` null. |
| Gryphline media item has non-public `cover.url`, non-public/missing `preview.url`, empty `cid`, or `status` present and not `1` | Drop that media item from background switching. |
| Gryphline `info_video` selected language returns an empty list and selected language is not `en-us` | Retry once with `en-us`. |
| Gryphline `info_video` fails, returns non-zero `code`, invalid JSON, non-public URLs, or no usable items | Log non-sensitive `GameBiz` context and use bundled/custom fallback. |
| HoYoPlay game is selected | Preserve existing HoYoPlay background path and cache behavior. |
| Local private launcher asset exists | Do not depend on it; bundled assets remain the local fallback. |
| Endfield static bundled assets exist | Use them for selector icon/thumbnail, app background fallback, and empty-state artwork. Keep `LauncherVisualAssets`/account capabilities disabled unless separately verified; package and launcher-feed capability follow only their own provider specs. |

### 5. Good/Base/Bad Cases

- Good: `arknights_cn` renders selector icon, selector thumbnail, and app background from bundled assets when the network is unavailable.
- Good: selectable Endfield entries render selector icon, selector thumbnail, app background fallback, and empty-state artwork from bundled Endfield assets; `endfield_cn` uses its verified launcher main background plus official-site media preview backgrounds, `endfield_bilibili` uses its verified launcher main background, and hidden `endfield_global` keeps only compatibility official-site media preview paths.
- Good: `arknights_cn` dynamic background code fetches `get_main_bg_image` through a Hypergryph GameBiz provider, caches the image under the existing derived background cache, verifies MD5, and falls back quietly on failure.
- Good: `arknights_global` dynamic background code fetches `resource/version` through the Yostar official-site provider, creates optional video/poster backgrounds from public URLs, and falls back quietly on failure.
- Good: `arknights_global` video backgrounds use `videoImage` as preview/accent art without drawing it as a `Theme` overlay over the running video.
- Good: `endfield_cn` dynamic background code fetches `get_main_bg_image` through the Hypergryph launcher provider with fixed `zh-cn`, verifies MD5, and then also fetches `info_video` through the CN Endfield official-site provider for optional video backgrounds from public `cover.url` + `preview.url`.
- Good: `endfield_bilibili` dynamic background code fetches `get_main_bg_image` through the Hypergryph launcher provider with fixed `zh-cn`, channel/sub-channel `2/2`, verifies MD5, and does not call official-site media providers.
- Good: `endfield_global` remains hidden from selector/auto-search and does not call launcher visual-assets APIs; any existing direct compatibility path may still use the public Gryphline `info_video` official-site media provider.
- Good: Endfield video backgrounds use `cover.url` as preview/accent art without drawing it as a `Theme` overlay over the running video.
- Good: a dynamic background URL such as `main-bg.png?auth_key=...#fragment` downloads with the full URL but is cached, matched, copied, and saved as `main-bg.png`.
- Good: HoYoPlay games continue using `BackgroundService.GetCachedBackgroundFile(GameId)` and related HoYoPlay background switching.
- Good: `GameLauncherPage.InitializeBackgameImageSwitcherAsync()` uses GameBiz-based backgrounds when `CurrentGameId is null`, so `arknights_cn` is not blocked by the HoYoPlay-only branch.
- Bad: mapping `arknights_cn` to a fake HoYoPlay `GameId` so background switching can run.
- Bad: using `Path.GetFileName(background.Background.Url)` on a signed visual-asset URL, producing a cache lookup that includes `?auth_key` or `#fragment`.
- Bad: removing `bg_arknights.png`, `icon_arknights.jpg`, or `thumbnail_arknights.jpg` after adding a network provider.
- Bad: treating Endfield public website artwork, launcher feed support, or package metadata as proof of any launcher visual-assets endpoint beyond the separately verified `endfield_cn` / `endfield_bilibili` `get_main_bg_image` contracts.
- Bad: using Gryphline `info_video`, GRYPHLINK installer URLs, or `game/latest` Android APK redirects as package/install/update, repair, predownload, red-dot, announcement-window, or account evidence.
- Bad: treating `get_banner` images as selector thumbnails without a documented UI contract and fallback behavior.
- Bad: enabling `LauncherVisualAssets` or creating a `HypergryphGameId` for `arknights_global` because the Yostar official site exposes `resource/version`.
- Bad: using Yostar `resource/version` as package/install/update, repair, predownload, red-dot, announcement-window, or account evidence.
- Bad: mapping Yostar `videoImage` to `GameBackground.Theme` so the preview image covers the actual video.
- Bad: mapping Gryphline `cover.url` to `GameBackground.Theme` so the preview image covers the actual video.

### 6. Tests Required

For the current runtime code, assert:

- `arknights_cn` dynamic visual asset fetch does not call HoYoPlay background or content services.
- `arknights_global` official visual asset fetch calls only `www.arknights.global/api/resource/version`, remains `LauncherVisualAssets=false`, and does not call Hypergryph launcher `batch_proxy`, HoYoPlay background/content services, package APIs, or store/download URLs.
- `endfield_cn` launcher visual asset fetch calls `launcher.hypergryph.com/api/proxy/web/batch_proxy` `get_main_bg_image`, uses `LauncherVisualAssets=true`, channel/sub-channel `1/1`, fixed `zh-cn`, validates MD5, and does not call HoYoPlay background/content services, GRYPHLINK installer URLs, Android package URLs, or store/download URLs.
- `endfield_bilibili` launcher visual asset fetch calls `launcher.hypergryph.com/api/proxy/web/batch_proxy` `get_main_bg_image`, uses `LauncherVisualAssets=true`, channel/sub-channel `2/2`, fixed `zh-cn`, validates MD5, and does not call HoYoPlay background/content services, package/feed/repair/predownload APIs, GRYPHLINK installer URLs, Android package URLs, or store/download URLs.
- `endfield_global` remains `LauncherVisualAssets=false` and is hidden from selector/auto-search; compatibility-only official-site media paths remain separate.
- Endfield official visual asset fetches still call only their public `info_video` website endpoints for media-preview backgrounds and remain separate from package/install/update capabilities.
- `CurrentGameId == null` does not prevent static Arknights fallback assets from rendering.
- Known Endfield entries render the bundled `bg_endfield.jpg`, `icon_endfield.jpg`, and `thumbnail_endfield.jpg` fallbacks without calling HoYoPlay background/content services; `endfield_cn` / `endfield_bilibili` may call only their verified launcher visual-assets APIs, and hidden `endfield_global` must not appear in selector/auto-search.
- Missing/invalid `get_main_bg_image` data falls back to `bg_arknights.png`.
- Non-HTTP(S) visual asset URLs are rejected.
- Signed visual asset URL query/fragment values do not appear in background cache file names, saved selection matching, or copy/save lookup paths.
- HoYoPlay background switching and cached background paths are unchanged for HoYoPlay games.
- Yostar official-site video backgrounds leave `Theme` null and still use `videoImage` as preview/accent art.
- Gryphline official-site video backgrounds leave `Theme` null and still use `cover.url` as preview/accent art.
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


### 8. Runtime Implementation Notes (2026-05-30)

- `HypergryphGameCapability` has `LauncherVisualAssets`; `HypergryphGameRegistry.HasCapability(..., LauncherVisualAssets)` still requires a verified launcher identity and is currently true only for `arknights_cn`, `endfield_cn`, and `endfield_bilibili`.
- `HypergryphGameCapability` has `OfficialVisualAssets`; `HypergryphGameRegistry.HasCapability(..., OfficialVisualAssets)` does not require launcher identity and is currently true only for `arknights_global`, `endfield_cn`, and `endfield_global`.
- `HypergryphClient.GetLauncherVisualAssetsAsync(GameBiz, string? language = null, ...)` sends only the public `batch_proxy` `get_main_bg_image` request with appcode/channel/sub_channel/language/platform/source. Endfield CN uses channel/sub-channel `1/1`; Endfield Bilibili uses channel/sub-channel `2/2`; both use fixed `zh-cn` through the Hypergryph launcher host. It does not send token, Cookie, device secret, real device id, HoYoPlay identifiers, or local launcher private values.
- `HypergryphClient.GetArknightsGlobalOfficialVersionAsync()` sends only `GET https://www.arknights.global/api/resource/version`, validates `code == 0`, and returns the public presentation payload.
- `HypergryphClient.GetEndfieldOfficialVideosAsync(GameBiz.endfield_global, ...)` sends only `GET https://endfield.gryphline.com/api/content/info_video?lang={language}&page=1&pageSize=10`, maps `zh-cn` to `zh-tw` plus `es-es` to `es-mx` and `pt-pt` to `pt-br`, falls back once to `en-us` for an empty localized list, validates `code == 0`, and returns the public presentation payload.
- `HypergryphClient.GetEndfieldOfficialVideosAsync(GameBiz.endfield_cn, ...)` sends only `GET https://endfield.hypergryph.com/api/content/info_video?lang=zh-cn&page=1&pageSize=10`, validates `code == 0`, and returns the public presentation payload without global locale fallback.
- `HypergryphClient.GetEndfieldOfficialNewsAsync(GameBiz.endfield_global, ...)` sends only `GET https://web-news.gryphline.com/api/bulletin` with `code=arknights_endfield_official`, maps `zh-cn` to `zh-tw`, falls back once to `en-us` for an empty localized list, validates `code == 0`, and returns `SiteBaseUrl=https://endfield.gryphline.com`.
- `HypergryphClient.GetEndfieldOfficialNewsAsync(GameBiz.endfield_cn, ...)` sends only `GET https://web-news.hypergryph.com/api/bulletin` with fixed `lang=zh-cn` and `code=endfield_web`, validates `code == 0`, returns `SiteBaseUrl=https://endfield.hypergryph.com`, and does not fall back to Gryphline/global CMS.
- `BackgroundService.GetGameBackgroundsAsync(GameBiz)` reads Hypergryph/Yostar/Gryphline visual assets only through capability gates, rejects non-HTTP(S) launcher URLs or invalid MD5 for launcher assets, accepts public no-checksum official-site presentation URLs as optional backgrounds, and appends Starward custom backgrounds if configured.
- `BackgroundService.GetBackgroundFileAsync(GameBackground)` verifies MD5 for `hypergryph-main-bg:*` backgrounds and deletes mismatched cache files before falling back.
- `AppBackground` uses GameBiz-based dynamic background loading when `CurrentGameId is null`; failures use cached/custom/bundled fallback.
- `GameLauncherPage.InitializeBackgameImageSwitcherAsync()` no longer hides permanently for `CurrentGameId is null`; when `arknights_cn` has one dynamic image, it adds the bundled fallback as a local custom-file option so the switcher has a visible two-choice UI without treating the bundled asset as a remote URL.

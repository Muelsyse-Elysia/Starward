# External Package Provider Contracts

> Starward external package providers are official game package/update metadata sources outside HoYoPlay. This spec translates the reusable parts of the marketplace `cf-workers-fullstack` and `nextjs-fullstack` specs into Starward's C#/.NET, WinUI, and named-pipe gRPC reality.

Use this spec before implementing or enabling install, update, repair, predownload, or package-list behavior for Hypergryph/Arknights or any future non-HoYoPlay game provider.

## Imported Source Mapping

| Marketplace source | Starward translation |
| --- | --- |
| `cf-workers-fullstack/big-question/system-constraints.md` | External package systems need explicit invariants: provider identity, version, package uniqueness, deterministic task plans, checksum enforcement, and atomic install/update state transitions. |
| `cf-workers-fullstack/big-question/cross-layer-contract.md` | A package feature is only complete when UI capability, service validation, RPC task planning, cache/display state, and persisted install state agree. |
| `nextjs-fullstack/backend/performance.md` | Use controlled concurrency, retries with bounded backoff, chunked work, and progress reporting for downloads; do not import JavaScript libraries or Redis patterns. |
| `cf-workers-fullstack/backend/storage.md` | Cache metadata only for display and diagnostics. Execution paths must refetch authoritative metadata from the official provider. |
| `cf-workers-fullstack/backend/security.md` and `nextjs-fullstack/backend/logging.md` | Redact tokens, secrets, and signed URL query data from logs. Do not store or log raw credentials. |

Stack-specific runtime guidance from Cloudflare Workers, Hono, Next.js, React, Tailwind, Redis, Drizzle, and TypeScript is not active Starward guidance.

## Scenario: Official External Package Metadata

### 1. Scope / Trigger

- Trigger: code uses a non-HoYoPlay official endpoint or launcher-derived contract to install, update, repair, predownload, or display packages.
- Trigger: code adds a provider-specific game identity, package metadata model, RPC task-planning path, cache entry, or launcher capability gate.
- This spec covers `src/Starward.Core/<Provider>`, `src/Starward/Features/GameLauncher`, `src/Starward/Features/GameInstall`, `src/Starward.RPC/GameInstall`, and related settings/config persistence.

### 2. Signatures

Use existing Starward naming where possible, but keep these semantic boundaries:

```csharp
public readonly record struct GameBiz(string Value);

public sealed class ExternalProviderGameId
{
    public GameBiz GameBiz { get; init; }
    public string Provider { get; init; } = "";
    public string AppCode { get; init; } = "";
    public int Channel { get; init; }
    public int SubChannel { get; init; }
    public string? LauncherAppCode { get; init; }
}

public sealed class ExternalPackageMetadata
{
    public GameBiz GameBiz { get; init; }
    public string Version { get; init; } = "";
    public IReadOnlyList<ExternalPackageFile> Packages { get; init; } = [];
    public string? FileManifestUrl { get; init; }
    public DateTimeOffset FetchedAt { get; init; }
}

public sealed class ExternalPackageFile
{
    public string Name { get; init; } = "";
    public Uri Url { get; init; } = null!;
    public long Size { get; init; }
    public string Md5 { get; init; } = "";
}
```

Equivalent service methods must preserve the same contracts:

```csharp
public Task<ExternalPackageMetadata> GetLatestPackageAsync(GameBiz gameBiz, CancellationToken cancellationToken = default);
public Task<ExternalPackagePlan> PrepareInstallOrUpdateAsync(GameBiz gameBiz, string installPath, CancellationToken cancellationToken = default);
public Task<ExternalRepairPlan> PrepareRepairAsync(GameBiz gameBiz, string installPath, CancellationToken cancellationToken = default);
```

Provider-specific identity types, such as a future `HypergryphGameId`, must stay separate from HoYoPlay `GameId.FromGameBiz(...)`.

### 3. Contracts

- `GameBiz` remains the persisted Starward identity. Do not rename existing persisted values during provider work unless a migration is explicitly part of the task.
- Provider-specific identifiers must include only verified fields from official endpoints, launcher config, or documented launcher behavior.
- Capability gates are authoritative. A UI button, page action, RPC method, or background task must not enable install/update/uninstall/repair/predownload/package-view behavior until the provider contract for that capability is verified.
- Display metadata cache is not execution metadata. Install, update, repair, and predownload planning must refetch latest official metadata immediately before creating or resuming an executable task plan.
- Package execution must use official endpoint-returned URLs only. Do not use mirrors, scraped links, guessed filenames, or copied CDN paths.
- Every split package must have a verified size and MD5 before execution. Missing checksum means the capability is unsupported for that package contract.
- Repair requires a verified file manifest with file-level hashes. A full re-download button is not a repair implementation.
- Predownload requires a verified provider signal for a future or staged package. Do not infer predownload from current package metadata alone.
- Disk-space checks must account for download cache, compressed packages, extraction workspace, and final install footprint where the provider exposes enough size data.
- Download concurrency must use existing Starward global settings and RPC task behavior unless the task explicitly changes those settings.
- Logs may include provider name, `GameBiz`, version, package count, byte counts, task id, elapsed time, and validation failures. Redact tokens, cookies, authorization headers, device secrets, and signed URL query values.
- If an endpoint requires account login, bearer token, device secret, or anti-automation behavior, the package capability is unsupported until a separate auth/security design is approved.

### 4. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| `GameBiz` has no verified provider identity | Keep package-management capabilities disabled |
| Official metadata request fails | Surface a controlled failure; do not execute from stale display cache |
| Metadata omits version, package URL, size, or MD5 | Treat the affected install/update capability as unsupported |
| Package URL is not from the official metadata response | Reject task planning |
| Downloaded package MD5 mismatch | Stop the task, report checksum failure, and do not extract that package |
| Split archive format is unverified | Do not mark install/update capability complete |
| File manifest is missing | Keep repair disabled |
| Predownload package cannot be distinguished from current package | Keep predownload disabled |
| Required endpoint needs token/device secret | Disable capability and avoid logging sensitive request data |
| Metadata cache is present but execution refetch fails | Fail execution planning instead of using cache |

### 5. Good/Base/Bad Cases

- Good: `arknights_cn` package view shows cached official metadata, while install/update refetches the same endpoint before task planning and verifies every split package MD5 after download.
- Good: an unverified channel appears in the selector with launch-only custom executable support while install/update/uninstall/repair/predownload/package view stay disabled.
- Base: HoYoPlay-backed games continue through existing `GameId`, HoYoPlay metadata, and RPC task paths unchanged.
- Bad: enabling repair because install is available, without a verified file manifest and file-level hash contract.
- Bad: storing a successful endpoint response in cache and later using it to execute an install without refetching.
- Bad: logging a full signed CDN URL or request header that contains tokens or device-specific secrets.

### 6. Tests Required

- Metadata parsing tests using captured official payloads; assert required fields, package count, version, sizes, and MD5 values.
- Capability-gating tests; assert unsupported providers cannot call install/update/uninstall/repair/predownload/package-view execution paths.
- Task-planning tests; assert package uniqueness, deterministic order, disk-space calculation, and official URL provenance.
- Checksum tests; assert MD5 mismatch aborts before extraction and reports a user-visible failure.
- Split-archive extraction validation with a real provider package sample before marking install/update complete.
- Repair tests only after a verified file manifest exists; assert changed/missing files are selected and unchanged files are skipped.
- Predownload tests only after a verified future-package signal exists; assert current package metadata is not misclassified as predownload.
- Logging tests or review checks; assert secrets, tokens, cookies, and signed query values are redacted.
- Manual pre-release validation for full-size downloads when package size makes CI impractical.

### 7. Wrong vs Correct

#### Wrong

```csharp
var metadata = await _cache.GetLatestPackageAsync(gameBiz);
await _rpc.StartInstallAsync(metadata.Packages);
```

#### Correct

```csharp
if (!ExternalPackageCapabilities.CanInstall(gameBiz))
{
    throw new NotSupportedException($"Install is not supported for {gameBiz}.");
}

var metadata = await _provider.GetLatestPackageAsync(gameBiz, cancellationToken);
ExternalPackageValidator.RequireExecutableInstallContract(metadata);
await _rpc.StartInstallAsync(BuildInstallPlan(metadata, installPath));
```

#### Wrong

```csharp
logger.LogInformation("Download {Url}", package.Url);
```

#### Correct

```csharp
logger.LogInformation(
    "Download package {Name} for {GameBiz}, size {Size}, md5 {Md5}",
    package.Name,
    metadata.GameBiz,
    package.Size,
    package.Md5);
```

## Constraint Checklist

## Scenario: Hypergryph Latest Package Metadata

### 1. Scope / Trigger

- Trigger: code fetches, parses, displays, or executes Hypergryph Launcher package metadata for `GameBiz.arknights_cn`, `GameBiz.arknights_bilibili`, or `GameBiz.endfield_cn`.
- Trigger: code changes `HypergryphGameId`, `HypergryphClient`, `HypergryphLatestGameInfo`, `HypergryphGamePackage`, or the conversion into Starward `GamePackage` / install task models.
- Trigger: code enables or changes install/update/package-view capability for any Hypergryph game/channel.
- Current verified package scope is CN Arknights PC, Bilibili Arknights PC, and CN Endfield PC package metadata/install only. Launcher presentation feed is separately verified for `arknights_cn`, `endfield_cn`, and `endfield_global`. Global Arknights, global Endfield package metadata/install, Bilibili Endfield, repair, predownload, and Bilibili Arknights launcher feed remain disabled unless separately verified.

### 2. Signatures

Current verified registry and compatibility identity:

```csharp
public sealed record HypergryphGameDescriptor
{
    public required GameBiz GameBiz { get; init; }
    public HypergryphLauncherIdentity? LauncherIdentity { get; init; }
    public HypergryphLocalGameIdentity? LocalIdentity { get; init; }
    public required HypergryphGameCapability Capability { get; init; }
}

public sealed record HypergryphLauncherIdentity
{
    public string LauncherApiBaseUrl { get; init; }
    public required string AppCode { get; init; }
    public required int Channel { get; init; }
    public required int SubChannel { get; init; }
    public string? LauncherAppCode { get; init; }
    public int LauncherSubChannel { get; init; }
}

public sealed record HypergryphGameCapability
{
    public bool PackageMetadata { get; init; }
    public bool PackageInstall { get; init; }
    public bool LauncherFeed { get; init; }
    public bool LauncherVisualAssets { get; init; }
    public bool OfficialNewsFeed { get; init; }
    public bool OfficialVisualAssets { get; init; }
    public bool Repair { get; init; }
    public bool Predownload { get; init; }
    public bool AnnouncementWindow { get; init; }
    public bool AnnouncementRedDot { get; init; }

    public bool Has(HypergryphGameCapabilityKind kind);
}

public enum HypergryphGameCapabilityKind
{
    PackageMetadata,
    PackageInstall,
    LauncherFeed,
    LauncherVisualAssets,
    OfficialNewsFeed,
    OfficialVisualAssets,
    Repair,
    Predownload,
    AnnouncementWindow,
    AnnouncementRedDot,
}

public static class HypergryphGameRegistry
{
    public static HypergryphGameDescriptor? FromGameBiz(GameBiz gameBiz);
    public static bool IsKnown(GameBiz gameBiz);
    public static bool HasCapability(GameBiz gameBiz, HypergryphGameCapabilityKind capability);
}

public sealed class HypergryphGameId
{
    public GameBiz GameBiz { get; init; }
    public string LauncherApiBaseUrl { get; init; } = "";
    public string AppCode { get; init; } = "";
    public int Channel { get; init; }
    public int SubChannel { get; init; }
    public string? LauncherAppCode { get; init; }
    public int LauncherSubChannel { get; init; }

    public static HypergryphGameId? FromGameBiz(GameBiz gameBiz);
    public bool HasVerifiedPackageContract { get; }
    public bool HasVerifiedPackageViewContract { get; }
    public bool HasVerifiedRepairContract { get; }
    public bool HasVerifiedPredownloadContract { get; }
}

public Task<HypergryphLatestGameInfo> HypergryphClient.GetLatestGameAsync(
    HypergryphGameId gameId,
    string? version = null,
    CancellationToken cancellationToken = default);

public Task<HypergryphLatestGameInfo> HypergryphClient.GetLatestArknightsGameAsync(
    string? version = null,
    CancellationToken cancellationToken = default);
```

Verified request shape:

```text
GET https://launcher.hypergryph.com/api/game/get_latest
    ?version={installedVersionOrEmpty}
    &appcode=GzD1CpaWgmSq1wew
    &channel=1
    &sub_channel=1
    &device_id=
    &hg_appcode=abYeZZ16BPluCFyT
    &hg_sub_channel=1
    &is_sdd=true
```

Verified CN Endfield request shape:

```text
GET https://launcher.hypergryph.com/api/game/get_latest
    ?version={installedVersionOrEmpty}
    &appcode=6LL0KJuqHBVz33WK
    &channel=1
    &sub_channel=1
    &device_id=
    &hg_appcode=abYeZZ16BPluCFyT
    &hg_sub_channel=1
    &is_sdd=true
```

Required response fields:

```csharp
public class HypergryphLatestGameInfo
{
    public int Action { get; set; }
    public string Version { get; set; }
    public string? RequestVersion { get; set; }
    public HypergryphGamePackage Package { get; set; }
    public HypergryphGamePatchPackage? Patch { get; set; }
    public int State { get; set; }
    public int LauncherAction { get; set; }
}

public class HypergryphGamePackage
{
    public List<HypergryphGamePackagePack> Packs { get; set; }
    public long TotalSize { get; set; }
    public string? FilePath { get; set; }
    public string? GameFilesMD5 { get; set; }
}

public class HypergryphGamePatchPackage
{
    public string? Url { get; set; }
    public string? MD5 { get; set; }
    public long PackageSize { get; set; }
    public long TotalSize { get; set; }
    public List<HypergryphGamePackagePack> Patches { get; set; }
}

public class HypergryphGamePackagePack
{
    public string Url { get; set; }
    public string MD5 { get; set; }
    public long PackageSize { get; set; }
}
```

### 3. Contracts

- `HypergryphGameRegistry` is the Hypergryph capability truth source. It is an in-code static contract, not JSON, remote config, local settings, or DI-discovered state.
- Registry implementation must use static descriptors plus `GameBiz` switch. Do not introduce a dictionary or public `All` enumeration unless a real caller needs enumeration and a separate task updates this spec.
- Known Hypergryph games may have descriptors with `LauncherIdentity = null`, `LocalIdentity = null`, and all capabilities false. Known does not mean network/package/feed support.
- `HypergryphGameId.FromGameBiz(GameBiz.arknights_cn)` maps to app code `GzD1CpaWgmSq1wew`, channel `1`, sub-channel `1`, launcher app code `abYeZZ16BPluCFyT`, launcher sub-channel `1` by adapting the registry descriptor.
- `HypergryphGameId.FromGameBiz(GameBiz.arknights_bilibili)` maps to app code `GzD1CpaWgmSq1wew`, channel `2`, sub-channel `2`, launcher app code `abYeZZ16BPluCFyT`, launcher sub-channel `1`.
- `HypergryphGameId.FromGameBiz(GameBiz.endfield_cn)` maps to app code `6LL0KJuqHBVz33WK`, channel `1`, sub-channel `1`, launcher app code `abYeZZ16BPluCFyT`, launcher sub-channel `1`.
- `HypergryphGameId.FromGameBiz(GameBiz.endfield_global)` maps to Gryphline launcher feed identity only: host `https://launcher.gryphline.com`, app code `zePXHT2t4L2tKR4m`, channel `6`, sub-channel `6`, launcher app code `TiaytKBUIEdoEwRT`, launcher sub-channel `6`. Because `PackageMetadata=false`, this identity must not be accepted for package install/update/uninstall task planning.
- `HypergryphGameId` stays separate from HoYoPlay `GameId`; do not make `GameId.FromGameBiz(arknights_cn)` return a fake HoYoPlay id to reach install code.
- `HasVerifiedPackageContract`, `HasVerifiedPackageViewContract`, `HasVerifiedRepairContract`, and `HasVerifiedPredownloadContract` are compatibility adapters over `HypergryphGameRegistry.HasCapability(...)`.
- `PackageMetadata` and `PackageInstall` are separate capabilities. `PackageInstall` effective support requires `LauncherIdentity`, `PackageInstall = true`, and `PackageMetadata = true`.
- Package, launcher-feed, repair, predownload, and red-dot capabilities require a verified `LauncherIdentity` because they depend on provider endpoints or launcher contracts.
- `AnnouncementWindow` is capability-gated separately because the current Arknights implementation uses the captured public game WebView contract, not the package/feed provider identity. It still must be true only for GameBiz values with an independently verified announcement-window URL and privacy boundary.
- `HypergryphClient.GetLatestGameAsync(...)` must gate on `PackageMetadata`; install/update/uninstall RPC task planning must gate on `PackageInstall`.
- `HasVerifiedRepairContract` and `HasVerifiedPredownloadContract` stay false until `pkg.file_path` / `game_files_md5` / `patch` semantics are proven enough for file-level repair or future-package planning.
- Package view may display cached latest metadata, but install/update planning must call `GetLatestGameAsync(...)` again immediately before creating executable task files.
- `device_id` must remain empty for the verified direct request unless a future official contract requires a non-sensitive value. Do not copy a user's launcher device id from logs.
- Execution requires non-empty `Version`, positive `Package.TotalSize`, non-empty `Package.Packs`, and every pack must have an official `http`/`https` URL, positive `PackageSize`, and 32-hex-character MD5.
- `HypergryphClient.GetLatestGameAsync(...)` performs this metadata shape validation before package view or task planning conversion.
- Update planning must read local `config.ini` `game_version` when available and pass that value into `GetLatestGameAsync(gameId, version, cancellationToken)`. Install and update-without-local-version flows must call the same official endpoint with an empty `version` query and plan from full `pkg.packs[]`.
- When `GameInstallOperation.Update` has a local version and the official response has valid `patch.patches[]` with `latest.Version > localVersion`, task planning must prefer the patch fragments over full `pkg.packs[]`. The full `pkg.packs[]` metadata remains the latest-package display/fallback source.
- Patch execution requires positive `patch.package_size`, positive `patch.total_size`, non-empty `patch.patches`, and every patch fragment must have an official `http`/`https` URL, positive `package_size`, and 32-hex-character MD5. Malformed selected patch metadata must fail before download planning; do not silently claim incremental support.
- Patch support is official-package-fragment support only. Do not invent custom binary diff logic, guessed patch URLs, or non-official mirrors; use only endpoint-returned patch URLs, sizes, and MD5 values.
- Package URLs must come from the live official response. Do not hard-code observed `ak.hycdn.cn` or `beyond.hycdn.cn` URLs, copy local launcher log URLs, or synthesize split package names.
- CN Endfield package URLs currently include signed query strings. Execution may keep live URLs in the in-memory task plan and user-triggered package-view copy action, but logs must not include full signed package URLs.
- Local download/cache/display file names for signed package URLs must use `UrlFileName.GetFromUrlPath(...)` and be derived from the URL path component only. Query strings and fragments must never be included in `FullPath`, extracted file names, display names, logs, or cleanup paths.
- `Package.TotalSize` is the aggregate install/decompressed footprint returned by Hypergryph; it may be mapped to Starward's existing display/plan fields only where the receiving contract expects an aggregate.
- `Package.FilePath` and `GameFilesMD5` are metadata evidence, not automatic repair enablement. A repair implementation must first prove the manifest schema and file-level checksum behavior.
- If `Patch` is null or not understood, do not enable patch-specific update or predownload behavior.

### 4. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| `HypergryphGameRegistry.IsKnown(...) == false` | Do not enter Hypergryph package/feed paths |
| `HypergryphGameId.FromGameBiz(...)` returns null | Keep Hypergryph package actions disabled; do not fall through to HoYoPlay package APIs for known Hypergryph games |
| `HypergryphGameId.FromGameBiz(...)` returns non-null but `PackageMetadata == false` | Allow only independently verified non-package launcher capabilities; reject package actions before task creation or directory changes |
| `HasCapability(..., PackageMetadata) == false` | Do not call `HypergryphClient.GetLatestGameAsync(...)` |
| `HasCapability(..., PackageInstall) == false` | Throw or surface unsupported before RPC task planning |
| HTTP request fails | Surface metadata failure; do not execute from cache |
| `Version` is null/empty | Reject metadata as invalid |
| `Package` or `Package.Packs` is null/empty | Reject metadata as invalid |
| Any pack URL is empty, not absolute, non-HTTP(S), or not from response | Reject metadata/task planning before download |
| Pack URL contains query string or fragment | Preserve the full URL for download, but strip query/fragment from local cache file name/path |
| Any pack `PackageSize <= 0` | Reject metadata/task planning before download |
| Any pack `MD5` is empty or not 32 hexadecimal characters | Reject metadata/task planning before download |
| `Package.TotalSize <= 0` | Reject metadata/task planning before display/execution |
| Downloaded pack MD5 mismatch | Stop task before extraction and report checksum failure |
| `patch` is null or no local update version is available | Fall back to full `pkg.packs[]` for install/update planning; do not invent patch support |
| `patch` exists but patch URL/size/MD5, `patch.total_size`, or any `patch.patches[]` URL/size/MD5 is malformed | Reject metadata/task planning before download |
| `patch.patches[]` exists but `latest.Version <= localVersion` or versions cannot be parsed | Do not select the patch; fall back to full `pkg.packs[]` |
| Endpoint starts requiring token/device secret/private auth | Disable capability until an auth/security design is approved |

### 5. Good/Base/Bad Cases

- Good: package view fetches `get_latest`, displays version/package count/size, and records that execution still refetches before planning.
- Good: install/update/refetch path validates `Version`, `TotalSize`, every split pack URL, positive size, and 32-hex MD5 before creating `TaskFiles`.
- Good: install converts the live `pkg.packs[]` into Starward package files with URL, size, and MD5, then verifies every split pack before extraction.
- Good: Arknights CN update with local `config.ini` `game_version=73.0.0` requests `get_latest?version=73.0.0` and plans official `patch.patches[]` fragments for the `73.0.0 -> 74.0.0` update instead of the much larger full `pkg.packs[]` set.
- Good: update with no readable local version, no valid patch, or non-newer latest version uses the full official `pkg.packs[]` fallback.
- Good: signed URL `https://.../production.zip.001?auth_key=...` downloads with the signed URL but stores locally as `production.zip.001`.
- Good: `endfield_cn` package view/install/update refetches `get_latest`, validates 46 observed Windows split package entries for the current `1.2.5` sample, and keeps repair/predownload/account capabilities disabled.
- Good: `arknights_global`, `endfield_global`, and `endfield_bilibili` are visible or launch-only while package management remains gated; unsupported actions surface a provider-not-verified message instead of falling through to HoYoPlay config-null behavior.
- Good: `arknights_bilibili` package metadata/install is enabled only through its independently verified `channel=2` / `sub_channel=2` identity.
- Base: HoYoPlay games continue through HoYoPlay client/config/package/branch/Sophon paths unchanged.
- Bad: using current observed CDN URLs from a research note as permanent package URLs.
- Bad: using `Path.GetFileName(package.Url)` on a signed URL, producing a local file name that contains `auth_key` or `?`.
- Bad: enabling repair because `pkg.file_path` exists, without proving manifest schema and file-level hash selection.
- Bad: sending a local official launcher device id copied from logs when the verified request works with `device_id=`.

### 6. Tests Required

- Unit tests or focused parser checks for captured `get_latest` payloads: version, action/state fields, pack count, package size, total size, pack MD5, `file_path`, and `game_files_md5`.
- Capability tests: only `arknights_cn`, `arknights_bilibili`, and `endfield_cn` have verified package/package-view support; repair and predownload are false for all Hypergryph values until proven.
- Registry tests or review checks: unverified package-provider games such as `arknights_global`, `endfield_global`, and `endfield_bilibili` are known but have no effective package/repair/predownload capability. `endfield_global` may have a launcher-feed `HypergryphGameId`, but package task validators must reject it while `PackageMetadata=false`.
- Planning tests: execution path refetches metadata and rejects stale cache-only package plans.
- Incremental update tests: local `config.ini` version is sent as the official `version` query; valid `patch.patches[]` is preferred for update; install/update-without-local-version still uses full `pkg.packs[]`.
- Path-safety tests: signed package URL query/fragment values do not appear in planned package `FullPath`, package-view display names, or any package-planning log template.
- Validation tests: missing version, empty packs, missing MD5, invalid size, malformed patch URL/size/MD5, and unsupported game all fail before RPC task creation.
- Checksum tests: MD5 mismatch stops before extraction.
- Manual validation with a real official split package before marking install/update complete, because payload size may make CI impractical.
- Regression tests or review checks that HoYoPlay `GameId`/launcher paths are not called for Hypergryph games.

### 7. Wrong vs Correct

#### Wrong

```csharp
// Uses a display cache as execution input.
HypergryphLatestGameInfo info = await _cache.GetLatestAsync(GameBiz.arknights_cn);
await StartInstallAsync(HypergryphGamePackageConverter.ToGamePackage(info, gameId));
```

#### Correct

```csharp
if (!HypergryphGameRegistry.HasCapability(GameBiz.arknights_cn, HypergryphGameCapabilityKind.PackageInstall))
{
    throw new NotSupportedException($"Install is not supported for {GameBiz.arknights_cn}.");
}

HypergryphGameId gameId = HypergryphGameId.FromGameBiz(GameBiz.arknights_cn)
    ?? throw new NotSupportedException("Hypergryph metadata is not verified.");

HypergryphLatestGameInfo info = await _hypergryphClient.GetLatestGameAsync(gameId, cancellationToken: cancellationToken);
RequireValidHypergryphPackage(info);
GamePackage package = HypergryphGamePackageConverter.ToGamePackage(info, HypergryphGamePackageConverter.CreateGameId(gameId));
```

#### Wrong

```csharp
string url = "https://ak.hycdn.cn/.../packs/production_073.zip.001";
```

#### Correct

```csharp
foreach (HypergryphGamePackagePack pack in latest.Package.Packs)
{
    AddTaskFile(pack.Url, pack.PackageSize, pack.MD5);
}
```

## Constraint Checklist

Before enabling a package-management capability, document these constraints in the task research or PRD:

- [ ] Provider identity fields and source evidence.
- [ ] Endpoint URL, request parameters, and response fields.
- [ ] Channel/sub-channel matrix and unsupported channels.
- [ ] Version and package uniqueness rule.
- [ ] Package ordering rule for deterministic task plans.
- [ ] Size and checksum enforcement.
- [ ] Split-archive extraction behavior.
- [ ] File manifest and repair hash behavior.
- [ ] Predownload signal, if any.
- [ ] Cache policy and execution refetch point.
- [ ] Secret/token redaction policy.
- [ ] UI capability state and user-facing unsupported copy.

## Scenario: Hypergryph Arknights Hardlink Support

> Status as of 2026-05-26: No-Go. Do not enable `SupportHardLink` for `arknights_cn` until a Hypergryph file-level reuse contract is proven.

### 1. Scope / Trigger

- Trigger: enabling `GameFeatureConfig.arknights_cn.SupportHardLink`.
- Trigger: changing hardlink planning for `HypergryphGamePackageConverter`, `GameInstallService.GetHardLinkPathAsync(...)`, `GamePackageService`, or RPC task files.
- This scenario is separate from package download/install support. Package archives with MD5 are not enough to prove installed-tree hardlink support.

### 2. Repository Evidence

Existing Starward hardlink support is task-file based:

```text
GameFeatureConfig.SupportHardLink
InstallGameDialog.StackPanel_HardLink
GameInstallService.GetHardLinkPathAsync(GameId, installPath)
GamePackageService -> GameInstallFile.HardLinkTarget
GameInstallHelper.HardLinkAsync(...)
```

Current hardlink safety check:

```csharp
if (!await CheckFileMD5Async(task, file.HardLinkTarget, file.Size, file.MD5, cancellationToken))
{
    return false;
}
```

Hypergryph package conversion currently maps split package archives:

```csharp
List<GamePackageFile> packs = latestGameInfo.Package.Packs.Select((x, i) => new GamePackageFile
{
    Url = x.Url,
    MD5 = x.MD5,
    Size = x.PackageSize,
    DecompressedSize = i == 0 ? latestGameInfo.Package.TotalSize : 0,
}).ToList();
```

`pkg.file_path` and `game_files_md5` are metadata evidence only. Repair remains disabled until manifest schema and file-level checksum behavior are proven.

### 3. Contracts

- Keep `GameFeatureConfig.arknights_cn.SupportHardLink = false`.
- Do not reuse HoYo same-game/server hardlink mapping for Hypergryph games.
- Do not infer final installed file paths from Hypergryph split package names.
- Do not hardlink mutable files such as logs, screenshots, hot-update cache, SDK/account data, launcher metadata, or user-local state.
- A future Hypergryph hardlink implementation must first prove final installed relative paths, file sizes, file hashes, update overwrite behavior, repair behavior, and uninstall cleanup behavior.
- A future implementation must include rollback for failed link/verify/extract/update operations and tests that unsupported channels never enter hardlink planning.

### 4. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| `arknights_cn` selected for install/update | Do not show hardlink UI. |
| User globally enables hardlink | Arknights remains disabled through feature config. |
| Hypergryph metadata only provides `pkg.packs[]` | Allow package download validation only; do not hardlink installed files. |
| `pkg.file_path` / `game_files_md5` exists but schema is unproven | Keep repair and hardlink disabled. |
| Future manifest proves file-level hashes | Split implementation task with rollback, exclusions, and tests before enabling. |

### 5. Good/Base/Bad Cases

- Good: Arknights install/update downloads official split packages and verifies package MD5 without hardlinking from another install.
- Good: HoYo games keep existing hardlink behavior where their file/task contracts are already implemented.
- Bad: adding `SupportHardLink = true` to `arknights_cn` because package install works.
- Bad: hardlinking every matching relative path from another Arknights install without an official file manifest and mutable-file exclusions.
- Bad: treating package archive reuse as installed-tree hardlink support.

### 6. Tests Required

Only after future code is added, assert:

- `arknights_cn` does not show hardlink UI unless Hypergryph hardlink capability is explicitly verified.
- Hardlink planning refuses missing hash, missing size, mutable paths, and unsupported channels.
- Source file hash and size are verified before link creation.
- Failed hardlink or failed post-link verification rolls back the target path.
- Existing HoYo hardlink behavior is unchanged.

### 7. Wrong vs Correct

#### Wrong

```csharp
private static readonly GameFeatureConfig arknights_cn = new()
{
    SupportHardLink = true,
};
```

#### Correct

```csharp
private static readonly GameFeatureConfig arknights_cn = new()
{
    // Hypergryph file-level hardlink contract is not verified.
};
```

## Scenario: Hypergryph Non-CN Channels and Endfield Matrix

> Status as of 2026-05-30: Bilibili Arknights package + public announcement-window Limited-Go, CN Endfield package Limited-Go, Endfield CN/Global launcher presentation-feed Limited-Go, Arknights Global and Endfield Global public official-news/visual-assets Limited-Go, global/unverified package provider No-Go, local UI Limited-Go. Keep non-CN Arknights and unverified Endfield GameBiz entries known, but enable only independently verified capabilities. GameBiz-only local pages may be enabled when they do not require official package/account contracts.

### 1. Scope / Trigger

- Trigger: adding or changing `HypergryphGameRegistry` descriptors for `arknights_global`, `arknights_bilibili`, `endfield_cn`, `endfield_global`, or `endfield_bilibili`.
- Trigger: enabling package metadata, package install, launcher feed, repair, predownload, account-bound features, local executable identity, or local-only feature pages for those entries.
- This scenario does not change the verified `arknights_cn` contract.

### 2. Current Matrix

| GameBiz | Registry status | Verified provider identity | Package/content capability | Local UI pages | Decision |
| --- | --- | --- | --- | --- | --- |
| `arknights_cn` | Known | Yes: appcode/channel/sub-channel/launcher identity verified | Package metadata/install and launcher feed enabled | Launcher, settings, screenshots, gacha | Go for verified capabilities only |
| `arknights_global` | Known | No | Public `OfficialNewsFeed` and `OfficialVisualAssets` enabled; package metadata/install, `LauncherFeed`, `LauncherVisualAssets`, repair, predownload, account, announcement-window, and red-dot disabled | Launcher, settings, screenshots, local gacha import/export/statistics | Official news/visual assets Limited-Go / package provider No-Go / local UI Limited-Go |
| `arknights_bilibili` | Known | Yes: appcode plus `channel=2`, `sub_channel=2`, launcher app code verified | Package metadata/install and public announcement window enabled; launcher feed disabled | Launcher, settings, screenshots, local gacha import/export/statistics | Package + announcement Limited-Go / local UI Limited-Go |
| `endfield_cn` | Known | Yes: appcode plus `channel=1`, `sub_channel=1`, launcher app code verified | Package metadata/install, `LauncherFeed`, public `OfficialNewsFeed`, and public `OfficialVisualAssets` enabled; `LauncherVisualAssets`/repair/predownload/account disabled | Launcher, settings, screenshots, local gacha import/export/statistics | Package + launcher feed + official news/visual-assets Limited-Go / local UI Limited-Go |
| `endfield_global` | Known | Yes: Gryphline launcher-feed identity only, package metadata not verified | `LauncherFeed`, public `OfficialNewsFeed`, and public `OfficialVisualAssets` enabled; package metadata/install, `LauncherVisualAssets`, repair, predownload, account, announcement-window, and red-dot disabled | Launcher, settings, screenshots, local gacha import/export/statistics | Launcher feed + official news/visual assets Limited-Go / package provider No-Go / local UI Limited-Go |
| `endfield_bilibili` | Known | No | Disabled | Launcher, settings, screenshots, local gacha import/export/statistics | Provider No-Go / local UI Limited-Go |

Current code shape:

```csharp
private static readonly HypergryphGameDescriptor arknights_global = new()
{
    GameBiz = GameBiz.arknights_global,
    Capability = new()
    {
        OfficialNewsFeed = true,
        OfficialVisualAssets = true,
    },
};

private static readonly HypergryphGameDescriptor endfield_global = new()
{
    GameBiz = GameBiz.endfield_global,
    LauncherIdentity = new()
    {
        LauncherApiBaseUrl = HypergryphClient.GryphlineLauncherApiBaseUrl,
        AppCode = HypergryphClient.GryphlineEndfieldAppCode,
        Channel = 6,
        SubChannel = 6,
        LauncherAppCode = HypergryphClient.GryphlineLauncherAppCode,
        LauncherSubChannel = 6,
    },
    Capability = new()
    {
        LauncherFeed = true,
        OfficialNewsFeed = true,
        OfficialVisualAssets = true,
    },
};

private static readonly HypergryphGameDescriptor endfield_cn = new()
{
    GameBiz = GameBiz.endfield_cn,
    Capability = new()
    {
        PackageMetadata = true,
        PackageInstall = true,
        LauncherFeed = true,
        OfficialNewsFeed = true,
        OfficialVisualAssets = true,
    },
};
```

Entries with `LauncherIdentity = null` must produce `HypergryphGameId.FromGameBiz(...) == null`; package provider capabilities must remain false. A standalone public Web presentation capability such as `OfficialNewsFeed` or `OfficialVisualAssets` may be enabled only when its own public endpoint contract is verified and it does not create a `HypergryphGameId`. Entries with launcher-feed-only identity, such as `endfield_global`, may return a `HypergryphGameId` for `batch_proxy` content, but package task validators must still reject them while `PackageMetadata=false`.

Bilibili Arknights package evidence, verified 2026-05-26:

```text
GET https://launcher.hypergryph.com/api/game/get_latest
    ?version=
    &appcode=GzD1CpaWgmSq1wew
    &channel=2
    &sub_channel=2
    &device_id=
    &hg_appcode=abYeZZ16BPluCFyT
    &hg_sub_channel=1
    &is_sdd=true
```

Response sample proves package metadata/install fields: `version=73.0.0`, `action=1`, `state=0`, `launcher_action=0`, 19 packs, `total_size=43200154960`, `file_path=https://ak.hycdn.cn/GzD1CpaWgmSq1wew/73.0/update/2/2/Windows/73.0.0_nY2KT0DHiqw8AtEt/files`, `game_files_md5=3648b2453a17e9e69fdf74b816591baf`, first pack `production_073-73.0.0-4e297f09ed3-36-bilibili.zip.001`, first pack MD5 `6fe6b1d9ebcd728c69c13735b39ba93b`, first pack size `1073741824`. The last pack central-directory range contains `Arknights.exe` and `Arknights_Data/`, proving local executable name for this package contract.

Bilibili launcher feed evidence, verified 2026-05-26:

```text
POST https://launcher.hypergryph.com/api/proxy/web/batch_proxy
proxy_reqs:
  get_banner_req appcode=GzD1CpaWgmSq1wew channel=2 sub_channel=2 language=zh-cn platform=Windows source=launcher
  get_announcement_req appcode=GzD1CpaWgmSq1wew channel=2 sub_channel=2 language=zh-cn platform=Windows source=launcher
```

Response contains two successful proxy responses but `banners=[]` and `tabs=[]`. This proves the request shape does not fail, but does not prove a usable launcher feed/content capability. Keep `LauncherFeed=false` for `arknights_bilibili`.

Bilibili Arknights announcement-window evidence, verified 2026-05-26:

```text
GET https://ak-webview.hypergryph.com/gameBulletin
GET https://ak-webview.hypergryph.com/api/game/bulletinList?target=Windows
GET https://ak-webview.hypergryph.com/api/game/bulletinList?target=Android&channel=bilibili
GET https://ak-webview.hypergryph.com/api/game/bulletinList?target=Android&sub_channel=2
```

The public WebView loads without token/Cookie/device/signature, and the list endpoints return the same public Arknights announcement list for `target=Windows`, `channel=bilibili`, and `sub_channel=2`. This proves only a public announcement-window entry for Bilibili Arknights. It does not prove Bilibili launcher feed, unread/red-dot, account, survey token bridge, repair, or predownload capability.

Endfield public launcher/download evidence, verified 2026-05-26 and rechecked 2026-05-29:

```text
CN official static site exposes:
https://launcher.hypergryph.com/game/latest/6LL0KJuqHBVz33WK/1/1
https://launcher.hypergryph.com/game/latest/ek6rnk6llxyBPUdX/1/1?source=official
https://launcher.hypergryph.com/launcher/latest/TKIVNurE23LREGRw?source=official
https://launcher.hypergryph.com/launcher/get_latest_launcher?appcode=abYeZZ16BPluCFyT&ta=endfield&channel=1&sub_channel=1

Global official static site exposes:
https://launcher.gryphline.com/game/latest/zePXHT2t4L2tKR4m/6/6?source=official
https://launcher.gryphline.com/launcher/latest/CNKz1UJ80EQAzkPn?source=official
https://launcher.gryphline.com/launcher/get_latest_launcher?appcode=TiaytKBUIEdoEwRT&ta=endfield&channel=6&sub_channel=6
```

Follow-up probes verified the launcher URLs redirect to Windows launcher installers:

```text
CN:     https://launcher-sign.hycdn.cn/TKIVNurE23LREGRw/launcher/0.1.25_LGtnXFdUYIW99pF9/HypergryphLauncher_v0.1.25.232_TKIVNu.exe?auth_key=...
Global: https://launcher.hg-cdn.com/CNKz1UJ80EQAzkPn/launcher/0.1.25_XEErdyl12yTMA12s/GryphlineLauncher_v0.1.25.241_CNKz.exe
Global get_latest_launcher recheck 2026-05-29: https://launcher.hg-cdn.com/TiaytKBUIEdoEwRT/launcher/1.4.0/6/6/3nDnD1Sp3iTQM3dq/GRYPHLINK_v1.4.0.1407_6_6_endfield.exe?...
```

This proves official PC launcher installer entries, not a Starward executable game package contract. The `game/latest/...` website URLs currently redirect to Android APK packages, not Windows PC package metadata:

```text
CN:     https://beyond.hycdn.cn/6LL0KJuqHBVz33WK/1.2/package/1/1/Android/.../endfield-hg-1-1.2.5.apk?auth_key=...
CN old: https://beyond.hycdn.cn/ek6rnk6llxyBPUdX/0.8/package/1/1/Android/.../Beyond_Release_CBT3-Rel-4898146-18_CN_Prod.apk?auth_key=...
Global: https://beyond.hg-cdn.com/zePXHT2t4L2tKR4m/0.8/package/6/6/Android/.../arknightsendfield-gl-8981.apk
Global `game/latest` recheck 2026-05-29: HTTP 302 to the same Android package family under `beyond.hg-cdn.com/.../Android/.../arknightsendfield-gl-8981.apk`
```

CN Endfield package evidence, verified 2026-05-29:

```text
GET https://launcher.hypergryph.com/api/game/get_latest
    ?version=
    &appcode=6LL0KJuqHBVz33WK
    &channel=1
    &sub_channel=1
    &device_id=
    &hg_appcode=abYeZZ16BPluCFyT
    &hg_sub_channel=1
    &is_sdd=true
```

Response sample proves package metadata/install fields: `version=1.2.5`, `action=1`, `state=0`, `launcher_action=0`, `client_version=1.2.5`, 46 Windows split packs under `https://beyond.hycdn.cn/6LL0KJuqHBVz33WK/1.2/update/1/1/Windows/.../packs/`, `total_size=107162178062`, pack-size sum `48574178348`, `file_path=https://beyond.hycdn.cn/6LL0KJuqHBVz33WK/1.2/update/1/1/Windows/1.2.5_mStKKtMSeUpoODur/files`, `game_files_md5=18ba9cd98a55f248db2457c418e1be6d`, first pack `Beyond_Release_v1d2-Rel-cn-6434019-8_prod_obt_official.zip.001`, last pack `Beyond_Release_v1d2-Rel-cn-6434019-8_prod_obt_official.zip.046`, all sampled pack sizes positive, and all pack MD5 values 32 hex characters. A range probe of the first split pack returned ZIP magic `50 4B 03 04`. This is enough to enable `PackageMetadata` and `PackageInstall` only for `endfield_cn`.

Low-frequency probes of unverified Starward-style package metadata endpoints returned `action=100`, empty version, and `pkg=null` for `ek6rnk6llxyBPUdX channel=1/sub_channel=1` on `launcher.hypergryph.com` and `zePXHT2t4L2tKR4m channel=6/sub_channel=6` on `launcher.gryphline.com`. `6LL0KJuqHBVz33WK` on `launcher.gryphline.com` with global `channel=6/sub_channel=6` returned `404`, and the global `zePXHT2t4L2tKR4m` endpoint did not expose Windows package metadata. The 2026-05-30 recheck of `https://launcher.gryphline.com/api/game/get_latest?...appcode=zePXHT2t4L2tKR4m...&channel=6&sub_channel=6&hg_appcode=TiaytKBUIEdoEwRT&hg_sub_channel=6` still returned `action=100`, empty version, and `pkg=null`. Windows Schannel may fail Gryphline TLS revocation checks in local PowerShell/curl probes; retrying with `curl.exe --ssl-no-revoke` proves the launcher redirect but does not change the global package-contract conclusion. Therefore `endfield_global` and `endfield_bilibili` remain package-provider No-Go until their own Windows package metadata contracts with version, packs, sizes, and checksums are proven.

Gryphline global website and GRYPHLINK recheck, verified 2026-05-30:

```text
GET https://endfield.gryphline.com/en-us/news/9574
GET https://d.gryphline.com/
GET https://launcher-web.gryphline.com/
GET https://web-static.hg-cdn.com/launcher/static/main.19d57b.js
```

The official pre-download news says PC pre-downloads are handled through GRYPHLINK and links only to `https://endfield.gryphline.com/` as the official website. The Gryphline Env Doctor page lists public service health-check hosts such as `launcher.gryphline.com`, `game-config.gryphline.com`, and `launcher-web.gryphline.com`, but it does not expose package metadata. `launcher-web.gryphline.com` is a Qt WebChannel launcher shell that loads `main.19d57b.js`; that public JS only calls presentation/config endpoints such as `/api/launcher/config/banner/get_banners`, `/api/launcher/config/get_announcements`, `/api/launcher/config/sidebar/get_sidebars`, and `/api/proxy/web/batch_proxy` for icon/theme data. It contains no `md5` field and no Windows package URL/size/checksum contract. This reinforces the No-Go: GRYPHLINK presence, launcher installer URLs, launcher Web shells, health-check hosts, and official pre-download news are not Starward executable package contracts for `endfield_global`.

Endfield Global official-news evidence, verified 2026-05-30:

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

This anonymous public CMS endpoint returns official Endfield Global presentation items with `cid`, `tab`, `title`, `displayTime`, `cover`, and `brief`. It proves only `OfficialNewsFeed` for launcher banner/post display. It is not the Hypergryph launcher `LauncherFeed`, does not expose package metadata, does not create a provider identity, and does not prove install/update, repair, predownload, announcement-window, unread/red-dot, account, or dynamic visual-assets behavior. `zh-cn` returns an empty CMS list, so Starward maps Simplified Chinese UI to `zh-tw`; if another localized feed returns an empty list, it may fall back once to `en-us`.

Endfield CN official-news evidence, verified 2026-05-30:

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

This anonymous public CMS endpoint returns official CN Endfield presentation items with `cid`, `tab`, `title`, `displayTime`, `cover`, and `brief`; article detail pages are under `https://endfield.hypergryph.com/zh-cn/news/{cid}`. It proves only `OfficialNewsFeed` for launcher banner/post display. It is not the Hypergryph launcher `LauncherFeed`, does not expose package metadata, does not expand the separately verified `get_latest` package contract, and does not prove repair, predownload, announcement-window, unread/red-dot, account, or dynamic launcher-assets behavior.

Endfield Global official visual-assets evidence, verified 2026-05-30:

```text
GET https://endfield.gryphline.com/api/content/info_video
    ?lang={language}
    &page=1
    &pageSize=10
```

This anonymous public official-site media endpoint returns `code=0` with `data.list[]` presentation rows containing `cid`, `status`, `content.cover.url`, `content.preview.url`, `content.video`, public dimensions, sizes, and duration fields. It proves only `OfficialVisualAssets` for optional background presentation: Starward may convert public `cover.url` plus public mp4 `preview.url` into video backgrounds, using `cover.url` only as preview/accent art and leaving `GameBackground.Theme` null. The endpoint has no MD5/checksum contract, no package identity, no app code/channel/sub-channel, and no Windows package URL. It is independent from the separately verified Gryphline launcher feed and must not enable `LauncherVisualAssets`, package metadata/install/update, repair, predownload, announcement-window, unread/red-dot, account, or package provider identity. `zh-cn` maps to `zh-tw`; if a non-English localized media list is empty, Starward may fall back once to `en-us`.

Endfield CN official visual-assets evidence, verified 2026-05-30:

```text
GET https://endfield.hypergryph.com/api/content/info_video
    ?lang=zh-cn
    &page=1
    &pageSize=10
```

This anonymous public official-site media endpoint returns `code=0` with `data.list[]` presentation rows containing `cid`, `status`, `content.cover.url`, `content.preview.url`, `content.video.url`, public dimensions, sizes, and duration fields. It proves only `OfficialVisualAssets` for optional CN Endfield background presentation. It is independent from the separately verified Hypergryph launcher feed, has no MD5/checksum package contract, no file manifest, and no repair/predownload signal. It must not enable `LauncherVisualAssets`, repair, predownload, announcement-window, unread/red-dot, account, or any additional package capability beyond the separately verified `get_latest` package metadata/install contract for `endfield_cn`.

Endfield local executable evidence, verified 2026-05-26:

```text
Public PC troubleshooting and crash evidence refers to Endfield.exe as the Windows game executable.
Intel Community crash data records P1: Endfield.exe with Unity player details.
The GRYPHLINE help center confirms PC users can locate the game's root directory from launcher Game Settings for client-resource fixes, but does not expose package metadata.
```

This is enough to use `Endfield.exe` as executable identity for `endfield_cn` package install/local launch and for `endfield_global` local-only direct launch, process tracking, and Starward-owned screenshot backup folder naming after a user locates an install directory. It is not enough to enable global Endfield package install/update, repair, predownload, account, announcement-window, or Bilibili-specific Endfield identity. Global Endfield launcher-feed support is verified separately through Gryphline `batch_proxy`, not through local executable evidence. Keep `endfield_bilibili` without `LocalIdentity` until a real Bilibili Endfield PC client/install layout is verified.

Arknights Global public evidence, verified 2026-05-26 and rechecked 2026-05-30:

```text
https://arknights.global/
https://www.arknights.global/api/resource/game-download-link?index=1&size=999
https://www.arknights.global/api/resource/version
```

The official global site is Yostar-hosted. Its frontend imports `Footer-1ccd42df.js`, whose request helper calls `/api/{resourcePath}` with `baseURL="/"`. Rechecking the website API showed that `resource/game-download-link` is available only through `/api/resource/game-download-link`, not direct `/resource/game-download-link`.

The current `WinLink` returned by the official site is:

```text
https://play.google.com/pc-store/games/details?id=com.YoStarEN.Arknights&pcampaignid=dev-website-badge-en&sredirect=1
```

The 2026-05-30 API response still contains one row with `AppLink` to Apple App Store, `GoogleLink` to Google Play, and the `WinLink` above. This is a Google Play Games PC store page for the Android package, not Starward-readable Windows launcher package metadata. The `resource/version` endpoint returns official presentation fields such as `image`, `video`, `versionName`, `imageM`, `videoImage`, and `avatars[]`; these prove only the standalone `OfficialVisualAssets` background/display capability. `resource/version` does not expose Windows package URLs, package sizes, MD5 checksums, app code, channel, sub-channel, launcher app code, or a `get_latest` equivalent. This does not prove a Hypergryph/Gryphline/Yostar Windows package contract. Keep `arknights_global` package/provider identity disabled until an official PC package endpoint with version, packs, sizes, and checksums is proven.

Skland community/config evidence, verified 2026-05-26:

```text
GET https://zonai.skland.com/web/v1/game
```

This anonymous endpoint returns public community configuration including `gameId=1` for 明日方舟 and `gameId=3` for 明日方舟：终末地. It can support future public community/Web entry decisions, but it does not expose Starward-readable Windows package metadata, launcher feed payloads, account refresh contracts, file checksums, executable identity, or repair/predownload semantics. Do not use Skland game ids as `HypergryphGameId` provider identity or as proof of package/`LauncherFeed`/account capability.

### 3. Contracts

- Each GameBiz requires independent official evidence for app code, channel, sub-channel, launcher app code, launcher sub-channel, endpoint URL, package payload, checksum behavior, local executable identity, and account/privacy boundary.
- Do not copy the `arknights_cn` identity values to global, Bilibili, or Endfield entries.
- `arknights_bilibili` may reuse the verified Arknights app code and Hypergryph launcher app code only with its separately verified `channel=2` and `sub_channel=2` package endpoint response. It may also use the separately verified public `ak-webview.hypergryph.com/gameBulletin` announcement window. It must not inherit `arknights_cn` launcher feed, repair, predownload, red-dot, survey token bridge, or account capabilities.
- `endfield_cn` may use only the separately verified Endfield app code `6LL0KJuqHBVz33WK` with `channel=1`, `sub_channel=1`, launcher app code `abYeZZ16BPluCFyT`, and launcher sub-channel `1` for package metadata/install and Hypergryph `batch_proxy` launcher feed. It may also use `OfficialNewsFeed` only for public official-site banner/post display from `web-news.hypergryph.com/api/bulletin`, and `OfficialVisualAssets` only for public official-site media preview backgrounds from `endfield.hypergryph.com/api/content/info_video`. These presentation feeds must not expand the package contract. It must not inherit Arknights app codes, `LauncherVisualAssets`, announcement window, repair, predownload, account, token bridge, or red-dot capabilities.
- `arknights_global` may use `OfficialNewsFeed` only for public official-site banner/post display from `www.arknights.global/api/resource/news/list`. `OfficialNewsFeed` is not package provider evidence, is not `LauncherFeed`, does not require or create `LauncherIdentity`, and must keep `HypergryphGameId.FromGameBiz(GameBiz.arknights_global) == null`.
- `arknights_global` may use `OfficialVisualAssets` only for public official-site background presentation from `www.arknights.global/api/resource/version`. `OfficialVisualAssets` is not package provider evidence, is not `LauncherVisualAssets`, does not require or create `LauncherIdentity`, has no MD5/checksum contract, and must keep `HypergryphGameId.FromGameBiz(GameBiz.arknights_global) == null`.
- `endfield_global` may use the separately verified Gryphline launcher-feed identity only for `batch_proxy` presentation content. It may also use `OfficialNewsFeed` only for public official-site banner/post display from `web-news.gryphline.com/api/bulletin`. The official-site CMS feed is not package provider evidence and does not expand the launcher-feed identity into package metadata/install.
- `endfield_global` may use `OfficialVisualAssets` only for public official-site media preview backgrounds from `endfield.gryphline.com/api/content/info_video`. `OfficialVisualAssets` is not package provider evidence, is not `LauncherVisualAssets`, has no MD5/checksum contract, and does not expand the separately verified launcher-feed identity into package metadata/install.
- Do not infer package or `LauncherFeed` support from shared Hypergryph/Gryphline/Yostar branding.
- Do not infer package/`LauncherFeed`/account support from Skland community game ids, cates, or quick accesses.
- Do not infer Bilibili support from CN support or global support from CN support.
- Public website or store presence is not sufficient for Starward package execution. Execution requires provider endpoint payloads with version, package URLs, sizes, and checksums.
- Public local executable evidence may support `LocalIdentity` for user-located/direct-launch behavior only. It must not imply package, feed, account, repair, predownload, or channel support.
- Account-bound capabilities require separate security design and must not reuse Account Center gacha credentials, HoYo cookies, or launcher-private tokens.
- HoYo account switcher behavior must be guarded in both UI controls and `GameAccountService`. Service methods must check `GameFeatureConfig.FromGameBiz(...).SupportGameAccountSwitcher` before reading account rows, reading registry state, saving account blobs, deleting account blobs, or writing registry account values. Known Hypergryph entries keep this capability false until an account/security design is approved.
- HoYo toolbox/game-record behavior must be guarded in both navigation/UI controls and `GameRecordService`. Service methods that receive a `GameBiz` must check `GameFeatureConfig.FromGameBiz(...).SupportedPages.Contains(nameof(GameRecordPage))` before reading or writing `GameRecordRole` / last-selected role state. Service methods that receive a `GameRecordRole` must apply the same check through `role.GameBiz` before using HoYo game-record clients, daily-note clients, cache entries, or game-record database tables. Known Hypergryph entries must reject these direct calls before database, cache, registry, or HoYo API access.
- Local-only pages are allowed for known Hypergryph entries when they use `GameBiz` storage and do not require `LauncherIdentity` or `HypergryphGameId`. Current allowed local pages for unverified non-CN/Endfield entries are `GameLauncherPage`, `GameSettingPage`, `ScreenshotPage`, and `GachaLogPage` only for local JSON import/export/statistics under the Arknights gacha Account Center spec. Online Account Center sync remains verified only for `arknights_cn`.
- The launcher page for entries without verified package provider capability must expose only locate/custom-launch/local-exe launch behavior plus any independently verified presentation feed and unsupported-provider messaging. It must not call package metadata, package install/update/uninstall, repair, predownload, announcement window/red-dot, account, battle record, daily note, SelfQuery, or cloud-game paths unless that exact capability is separately verified.
- Local gacha pages for non-CN Arknights and Endfield must keep online sync hidden or blocked, must use full-`GameBiz` UID/record storage, and must not call Account Center gacha APIs unless that exact `GameBiz` is separately verified.
- Screenshot support for unverified entries must use a Starward-owned backup folder based on a local executable name when verified or otherwise `GameBiz.Value`. It must not guess an in-game screenshot directory without a verified local contract.
- Runtime screenshot capture must also use the verified executable-derived folder name or `GameBiz.Value`; do not use a custom-launch helper process name as the Starward-owned screenshot folder for GameBiz-only Hypergryph entries.

### 4. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| Descriptor has no `LauncherIdentity` | `HypergryphGameId.FromGameBiz(...)` returns null; package/install/`LauncherFeed`/`LauncherVisualAssets`/repair/predownload/red-dot provider capabilities remain false. A standalone public Web capability such as `AnnouncementWindow`, `OfficialNewsFeed`, or `OfficialVisualAssets` may be true only when separately verified. |
| Official page exists but no package endpoint is proven | Keep package/install disabled; do not enable `LauncherFeed` from the page alone. Launcher feed may be enabled only through a separately verified launcher-feed contract. |
| `arknights_global` has verified `OfficialNewsFeed` / `OfficialVisualAssets` but no provider identity | Enable only public official-site banner/post display and official-site background presentation; keep package metadata/install/update, `LauncherFeed`, `LauncherVisualAssets`, repair, predownload, red-dot, account, and announcement-window disabled. |
| A channel shares game family with `arknights_cn` | Do not inherit CN provider identity or capabilities. |
| `endfield_cn` has verified `PackageInstall`, `LauncherFeed`, public `OfficialNewsFeed`, and public `OfficialVisualAssets` but no repair/predownload/launcher-visual-assets contract | Enable only package metadata/install/update plus launcher-feed presentation, public official-site banner/post display, and media preview backgrounds; keep `LauncherVisualAssets`, repair, predownload, red-dot, account, and announcement-window disabled. |
| `endfield_global` has verified Gryphline `LauncherFeed`, `OfficialNewsFeed`, and `OfficialVisualAssets` but no package metadata/install contract | Enable only launcher-feed presentation, public official-site banner/post display, and official-site media preview backgrounds; keep package metadata/install/update, `LauncherVisualAssets`, repair, predownload, red-dot, account, and announcement-window disabled. |
| Future endpoint requires token/device secret/private launcher state | Keep capability disabled until security design is approved. |
| One target GameBiz becomes verified | Enable only the proven capability for that GameBiz; siblings remain disabled. |
| Known unverified target opens local pages | Use `CurrentGameBiz` overloads and capability gates; never require `CurrentGameId`. |
| Known target has verified local executable evidence only | Allow local direct launch/process tracking after user-located install path; keep provider capabilities disabled. |
| `GameAccountService` receives a Hypergryph `GameBiz` | Throw `NotSupportedException` before database or registry reads/writes. |
| `GameRecordService` receives a Hypergryph `GameBiz` or `GameRecordRole.GameBiz` | Throw `NotSupportedException` before HoYo game-record database/cache/client access. |

### 5. Good/Base/Bad Cases

- Good: global Arknights and Bilibili Endfield entries can appear as known selector identities while package/`LauncherFeed`/account features stay disabled.
- Good: `arknights_global` can show public official-site news through `OfficialNewsFeed` and public official-site version visuals through `OfficialVisualAssets` while `HypergryphGameId.FromGameBiz(...)`, package metadata/install/update, `LauncherFeed`, `LauncherVisualAssets`, repair, predownload, account, announcement-window, and red-dot remain disabled.
- Good: `endfield_global` can show Gryphline launcher-feed presentation content, public official news/events/notices through `OfficialNewsFeed`, and public official-site media preview backgrounds through `OfficialVisualAssets` while package metadata/install/update, `LauncherVisualAssets`, repair, predownload, account, announcement-window, and red-dot remain disabled.
- Good: Bilibili Arknights can use its verified `channel=2/sub_channel=2` package metadata/install path and public announcement-window entry while launcher feed, repair, predownload, account, token bridge, and red-dot stay disabled.
- Good: CN Endfield can use its verified `6LL0KJuqHBVz33WK` package metadata/install path, Hypergryph launcher-feed presentation content, public official-site news feed, and public official-site media preview backgrounds while `LauncherVisualAssets`, repair, predownload, account, token bridge, announcement window, and red-dot stay disabled.
- Good: non-CN and Endfield entries can load launcher/settings/screenshots for local install path, custom launch executable, startup arguments, custom background, Starward screenshot backup folder, and local gacha JSON import/export/statistics without online sync.
- Good: `GameAccountService` rejects every Hypergryph `GameBiz` before reading HoYo account rows or touching HoYo registry account keys.
- Good: `GameRecordService` rejects every Hypergryph `GameBiz` and Hypergryph `GameRecordRole.GameBiz` before reading HoYo toolbox role rows, setting last-selected HoYo roles, refreshing daily notes, or calling miHoYo/HoYoLAB game-record APIs.
- Good: `endfield_global` can use `Endfield.exe` for local-only direct launch/process tracking when the user locates an install folder containing that exe, while package/account capabilities remain disabled and launcher feed remains governed only by the separate Gryphline `batch_proxy` contract.
- Good: future `endfield_global` package work proves its own Gryphline package endpoint and only then adds a dedicated provider identity/capability.
- Base: `arknights_cn` keeps its verified package and launcher feed capabilities.
- Bad: setting `LauncherIdentity = arknights_cn.LauncherIdentity` for `arknights_bilibili` instead of the verified `channel=2/sub_channel=2` identity.
- Bad: enabling global or Bilibili Endfield package install because an official public website or PC launcher exists, without Starward-readable package metadata.
- Bad: adding `GameRecordPage`, `SelfQueryPage`, cloud game, announcement window, repair, predownload, package view, launcher visual assets, or online gacha sync to unverified targets because `arknights_global` or `endfield_global` has public official-site presentation content.
- Bad: hiding the account switcher control while leaving `GameAccountService` able to read or write HoYo registry account blobs for Hypergryph `GameBiz` values.
- Bad: hiding `GameRecordPage` or `DailyNoteButton` while leaving `GameRecordService` able to read/write HoYo toolbox role state or call HoYo game-record APIs for Hypergryph `GameBiz` values.

### 6. Tests Required

Only after future code is added, assert:

- `HypergryphGameId.FromGameBiz(...)` returns non-null for `arknights_cn`, `arknights_bilibili`, `endfield_cn`, and launcher-feed-only `endfield_global`, and null for targets without verified launcher identity.
- `HypergryphGameRegistry.HasCapability(...)` returns true for `arknights_bilibili` package metadata/install and announcement-window only, and false for Bilibili feed/repair/predownload/red-dot/account-adjacent capabilities.
- `HypergryphGameRegistry.HasCapability(...)` returns true for `endfield_cn` package metadata/install, `LauncherFeed`, `OfficialNewsFeed`, and `OfficialVisualAssets` only, false for Endfield `LauncherVisualAssets`/repair/predownload/red-dot/announcement-window/account-adjacent capabilities, false for package/repair/predownload on unverified targets, and direct package-management service/RPC paths reject install/update/uninstall for targets without `PackageMetadata`/`PackageInstall`.
- `HypergryphGameRegistry.HasCapability(GameBiz.arknights_global, OfficialNewsFeed)` and `OfficialVisualAssets` return true while `HypergryphGameId.FromGameBiz(GameBiz.arknights_global)` returns null and package metadata/install, `LauncherFeed`, `LauncherVisualAssets`, repair, predownload, announcement-window, and red-dot return false.
- `HypergryphGameRegistry.HasCapability(GameBiz.endfield_global, LauncherFeed)`, `OfficialNewsFeed`, and `OfficialVisualAssets` return true while package metadata/install, `LauncherVisualAssets`, repair, predownload, announcement-window, and red-dot return false; package task validators still reject `HypergryphGameId.FromGameBiz(GameBiz.endfield_global)` while `PackageMetadata=false`.
- `HypergryphClient.GetArknightsGlobalOfficialNewsAsync(...)` sends `index=1`, `size=12`, and `type=latest` to `www.arknights.global/api/resource/news/list`.
- `HypergryphClient.GetArknightsGlobalOfficialVersionAsync(...)` sends only `GET https://www.arknights.global/api/resource/version`, parses public presentation fields, and does not call package, launcher, or store/download endpoints.
- `HypergryphClient.GetEndfieldOfficialNewsAsync(GameBiz.endfield_global, ...)` sends repeated `tabs[]` query parameters to `web-news.gryphline.com/api/bulletin`, maps `zh-cn` to `zh-tw`, falls back once to `en-us` for an empty localized list, and returns the actual CMS language for detail-link generation.
- `HypergryphClient.GetEndfieldOfficialNewsAsync(GameBiz.endfield_cn, ...)` sends repeated `tabs[]` query parameters only to `web-news.hypergryph.com/api/bulletin` with fixed `lang=zh-cn` and `code=endfield_web`, returns `SiteBaseUrl=https://endfield.hypergryph.com`, and does not fall back to Gryphline/global news endpoints.
- `HypergryphClient.GetEndfieldOfficialVideosAsync(GameBiz.endfield_global, ...)` sends only `GET https://endfield.gryphline.com/api/content/info_video?lang={language}&page=1&pageSize=10`, maps `zh-cn` to `zh-tw`, falls back once to `en-us` for an empty localized list, and parses only public presentation fields.
- `HypergryphClient.GetEndfieldOfficialVideosAsync(GameBiz.endfield_cn, ...)` sends only `GET https://endfield.hypergryph.com/api/content/info_video?lang=zh-cn&page=1&pageSize=10`, parses only public presentation fields, and does not fall back to Gryphline/global media endpoints.
- `HypergryphLauncherContentService` converts `arknights_global` official-site rows to banners/posts, generates `https://arknights.global/news/{id}` links when row links are missing or non-public, and returns `null` for other `GameBiz` values without `LauncherFeed` or `OfficialNewsFeed`.
- `BackgroundService.GetGameBackgroundsAsync(GameBiz.arknights_global)` converts public `resource/version` images/video into optional backgrounds behind `OfficialVisualAssets`, keeps `LauncherVisualAssets=false`, and returns no package/provider identity.
- `BackgroundService.GetGameBackgroundsAsync(GameBiz.endfield_cn)` converts public CN official-site `info_video` `cover.url` plus `preview.url` into optional video backgrounds behind `OfficialVisualAssets`, leaves `Theme` null, keeps `LauncherVisualAssets=false`, and treats this as independent from its package metadata/install capability.
- `BackgroundService.GetGameBackgroundsAsync(GameBiz.endfield_global)` converts public `info_video` `cover.url` plus `preview.url` into optional video backgrounds behind `OfficialVisualAssets`, leaves `Theme` null, keeps `LauncherVisualAssets=false`, and returns no package/provider identity.
- `HypergryphLauncherContentService` uses verified `batch_proxy` launcher feed content for `endfield_global` and `endfield_cn` when `LauncherFeed=true`; official CMS conversion remains a separate presentation fallback/evidence path and must not imply package support.
- `HypergryphLauncherContentService` returns `null` for other `GameBiz` values without `LauncherFeed` or `OfficialNewsFeed`.
- `GameFeatureConfig.FromGameBiz(...)` for unverified Hypergryph targets only includes local pages that can run with `CurrentGameId == null`.
- `GameAccountService` direct methods reject every Hypergryph `GameBiz` before database or registry account operations.
- `GameRecordService` direct methods reject every Hypergryph `GameBiz` / `GameRecordRole.GameBiz` before HoYo toolbox database/cache/client operations.
- Screenshot folder resolution for unverified Hypergryph targets produces a Starward-owned folder and does not call HoYoPlay config APIs.
- Adding one verified target does not change sibling capabilities.
- Provider endpoint parser tests use captured official payloads for the exact target GameBiz.
- Security review checks no account token, Cookie, launcher token, device secret, or private signed field is logged or persisted.

### 7. Wrong vs Correct

#### Wrong

```csharp
LauncherIdentity = arknights_cn.LauncherIdentity;
Capability = arknights_cn.Capability;
```

#### Correct

```csharp
private static readonly HypergryphGameDescriptor endfield_global = new()
{
    GameBiz = GameBiz.endfield_global,
    LocalIdentity = new()
    {
        ExecutableName = "Endfield.exe",
        DefaultInstallFolderName = GameBiz.endfield_global,
    },
    Capability = new()
    {
        OfficialNewsFeed = true,
        OfficialVisualAssets = true,
    },
};
```

## Scenario: Hypergryph Local Server Switch Overlay

> Status as of 2026-06-01: Limited-Go for user-configured local payload overlays for CN/Bilibili Hypergryph Windows game roots only. This is not package install/update/repair/predownload support.

### 1. Scope / Trigger

- Trigger: adding or changing `HypergryphServerSwitchService`, its payload-path setting, or launcher/settings UI that overlays server-switch files into an installed game root.
- Applies to app-side local file overlay only. Do not route this through `Starward.RPC.GameInstall`, `GameInstallOperation`, Hypergryph `get_latest`, repair, predownload, or official package planning.

### 2. Signatures

```csharp
internal sealed class HypergryphServerSwitchService
{
    public static bool IsSupported(GameBiz gameBiz);
    public LocalServerSwitchPlan CreatePlan(GameBiz gameBiz, string? gameRootPath, string payloadPath, string? expectedExecutablePath);
    public bool IsExpectedGameRunning(LocalServerSwitchPlan plan);
    public Task<LocalServerSwitchResult> SwitchAsync(LocalServerSwitchPlan plan, CancellationToken cancellationToken = default);
}

internal sealed record LocalServerSwitchPlan
{
    public required GameBiz GameBiz { get; init; }
    public required string GameRootPath { get; init; }
    public required string PayloadPath { get; init; }
    public required IReadOnlyList<LocalOverlayFile> Files { get; init; }
    public required bool SameVolume { get; init; }
}
```

Dedicated app setting:

```csharp
AppConfig.GetHypergryphServerSwitchPayloadPath(GameBiz biz);
AppConfig.SetHypergryphServerSwitchPayloadPath(GameBiz biz, string? value);
// key: hypergryph_server_switch_payload_path_{biz}
```

### 3. Contracts

- Supported targets are currently `arknights_cn`, `arknights_bilibili`, `endfield_cn`, and `endfield_bilibili`. Global variants stay paused for this overlay entry until separately approved.
- Payload directories are user-provided local files. Starward must not vendor Xel `load/**`, game files, or generated proprietary payloads.
- The service must validate before writing: supported `GameBiz`, existing game root, existing non-empty payload directory, source/target path separation, expected executable when known, and relative paths that cannot escape the game root.
- The launcher page must require explicit user confirmation after plan creation and before `SwitchAsync(...)`. The confirmation must say that files are overlaid into the game root and that the payload is not an official package install.
- Running game processes must block the overlay unless a future task adds explicit process-close confirmation. Do not kill processes silently.
- Prefer hard links only when payload and game root are on the same volume; copy fallback must be visible in the result/UI/log.
- Server switching must not set or imply `PackageMetadata`, `PackageInstall`, `Repair`, `Predownload`, or package-view support.

### 4. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| Unsupported `GameBiz` or global variant | Do not show the switch entry; `CreatePlan` throws `NotSupportedException`. |
| Missing game root or payload directory | Surface a controlled error; do not start the game. |
| Payload directory is empty | Reject the plan. |
| Payload is the game root, inside the game root, or contains the game root | Reject the plan. |
| Payload relative path escapes the game root | Reject the plan. |
| Expected executable path is configured but missing or outside the root | Reject the plan. |
| Expected game process is running | Show a warning and do not overlay files. |
| Hardlink fails | Copy to a temp file, replace target, and report copy fallback. |

### 5. Good/Base/Bad Cases

- Good: launcher start for `arknights_bilibili` with a configured payload path builds a `LocalServerSwitchPlan`, shows confirmation, overlays local files, then starts `Arknights.exe`.
- Good: `endfield_bilibili` can expose payload configuration while still using custom launch when no verified local executable/package identity exists.
- Base: package install/update for `arknights_cn`, `arknights_bilibili`, and `endfield_cn` remains governed only by verified `get_latest` metadata.
- Bad: calling `GetLatestGameAsync(...)`, `StartInstallAsync(...)`, repair, predownload, or RPC install helpers from the server-switch service.
- Bad: enabling global package install or global server switching because the user has a local payload folder.

### 6. Tests Required

- Contract tests assert global variants are not supported by `HypergryphServerSwitchService.IsSupported`.
- Contract tests assert the service source does not reference package-management APIs or capability names.
- Contract tests assert payload path settings use the dedicated per-`GameBiz` key.
- Contract tests assert launcher start checks for configured payload, confirms before overlay, and calls switch before direct launch.
- Manual validation with a disposable game-root fixture should cover hardlink/copy behavior before recommending real game roots.

### 7. Wrong vs Correct

#### Wrong

```csharp
if (HypergryphServerSwitchService.IsSupported(gameBiz))
{
    await _gameInstallService.StartUpdateAsync(gameId, installPath, audio);
}
```

#### Correct

```csharp
LocalServerSwitchPlan plan = _switchService.CreatePlan(gameBiz, installPath, payloadPath, expectedExecutablePath);
if (await ConfirmOverlayAsync(plan))
{
    await _switchService.SwitchAsync(plan);
}
```

## Scenario: Hypergryph Arknights Repair Gate

> Status as of 2026-05-26: No-Go. Do not enable Hypergryph / Arknights repair until the official file manifest contract is readable, parsed, and proven at file level.

### 1. Scope / Trigger

- Trigger: enabling `HypergryphGameCapability.Repair`, showing Arknights repair UI, adding a Hypergryph repair service, or routing Arknights through existing repair RPC flows.
- This scenario is stricter than package install. `pkg.packs[]` with MD5 proves split package download integrity, not file-level repair.

### 2. Signatures

Current latest metadata request:

```text
GET https://launcher.hypergryph.com/api/game/get_latest
    ?version={installedVersionOrEmpty}
    &appcode=GzD1CpaWgmSq1wew
    &channel=1
    &sub_channel=1
    &device_id=
    &hg_appcode=abYeZZ16BPluCFyT
    &hg_sub_channel=1
    &is_sdd=true
```

Observed repair-related response fields:

```json
{
  "pkg": {
    "file_path": "https://ak.hycdn.cn/.../files",
    "game_files_md5": "cfe27e067ccd6406973872e17868a138",
    "packs": [
      {
        "url": "https://ak.hycdn.cn/.../packs/production_073-....zip.001",
        "md5": "...",
        "package_size": "1073741824"
      }
    ]
  },
  "patch": null
}
```

Current capability gate:

```csharp
public bool HasVerifiedRepairContract => HypergryphGameRegistry.HasCapability(GameBiz, HypergryphGameCapabilityKind.Repair);
```

### 3. Contracts

Observed fields are only research clues until all repair requirements are proven:

- `pkg.file_path` may identify a file manifest location, but direct public `GET` / `HEAD` probes returned `404 Not Found` in 2026-05-26 and 2026-05-28 research for both `arknights_cn` and `arknights_bilibili`.
- `pkg.game_files_md5` may identify manifest integrity, but the target bytes and algorithm are not proven.
- `pkg.packs[]` identifies split full package downloads and their MD5 checksums; it does not identify individual installed files.
- `patch` was `null` for empty/current/newer-version requests. Old-version requests can return `patch.patches[]` split update archives, but those prove only live update archive integrity, not file-level repair selection.

Required contract before enabling repair:

- Manifest payload is retrievable from an official endpoint without account token, Cookie, real device id, device secret, or private signature.
- Manifest schema is documented: relative path, file size, file hash, optional delete/tombstone rule, version applicability, and encoding/compression if any.
- `game_files_md5` or an equivalent integrity field is tied to exact manifest bytes and hash algorithm.
- Changed-file selection rule is documented: missing files, hash mismatch, extra/deprecated files, and directories.
- Download source mapping is documented for each repairable file or official repair package.
- UI, app service, and RPC gates all use Hypergryph `Repair` capability; no HoYoPlay/Sophon repair path is reused by assumption.

### 4. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| `pkg.file_path` exists but manifest payload cannot be read | Keep repair disabled. |
| `pkg.game_files_md5` exists without proven target bytes/schema | Keep repair disabled. |
| Only `pkg.packs[]` full package metadata is available | Allow install/update only where verified; do not call it repair. |
| `patch` is null or unverified | Do not enable patch repair or differential repair. |
| Official launcher logs show repair state but no public contract | Treat as research clue only. |
| HoYoPlay/Sophon manifest code exists | Keep provider-specific; do not reuse for Arknights without a Hypergryph schema adapter. |
| Future manifest contract is proven | Add a separate implementation task with parser tests and repair planning tests. |

### 5. Good/Base/Bad Cases

- Good: `arknights_cn` can install from verified `pkg.packs[]` while `CanRepairGame(GameBiz.arknights_cn)` remains false.
- Good: `PrepareHypergryphGamePackageAsync(...)` throws `NotSupportedException` for `GameInstallOperation.Repair` until `HasVerifiedRepairContract` is true.
- Base: `pkg.file_path` and `game_files_md5` are preserved as metadata evidence for future research.
- Bad: enabling repair merely because `pkg.file_path` exists.
- Bad: using full split package re-download as a repair button.
- Bad: routing Arknights into HoYoPlay/Sophon `PrepareForInstallOrRepairAsync(...)` or Sophon chunk/patch manifest logic without a provider-specific contract.

### 6. Tests Required

Only after the gate is proven and code is added, assert:

- Manifest download succeeds from the documented official endpoint and verifies against `game_files_md5`.
- Parser tests cover file path, size, hash, delete rules, invalid/missing fields, and unknown schema versions.
- Repair planner selects missing/damaged files and skips unchanged files.
- Planner rejects full-package-only metadata as repair input.
- Capability tests keep repair disabled for unverified Hypergryph games and channels.
- RPC tests prove Arknights repair uses Hypergryph-specific manifest planning rather than HoYoPlay/Sophon assumptions.

### 7. Wrong vs Correct

#### Wrong: enable repair because a manifest-looking URL exists

```csharp
if (!string.IsNullOrWhiteSpace(latest.Package.FilePath))
{
    descriptor.Capability = descriptor.Capability with { Repair = true };
}
```

#### Correct: keep repair disabled until manifest schema is proven

```csharp
if (context.Operation is GameInstallOperation.Repair && !gameId.HasVerifiedRepairContract)
{
    throw new NotSupportedException($"{context.GameId.GameBiz} repair is not supported.");
}
```

#### Wrong: treat reinstall as repair

```csharp
// Wrong: this downloads all split packages, not only missing/damaged files.
context.Operation = GameInstallOperation.Repair;
context.TaskFiles = latest.Package.Packs.Select(ToTaskFile).ToList();
```

#### Correct: require file-level selection before repair exists

```csharp
// Future shape only after manifest contract is proven.
IReadOnlyList<RepairFile> damagedFiles = await _manifestPlanner.SelectDamagedFilesAsync(manifest, installPath);
```

## Scenario: Hypergryph Arknights Predownload Gate

> Status as of 2026-05-26: No-Go. Do not enable Hypergryph / Arknights predownload until an official future/staged package signal is proven.

### 1. Scope / Trigger

- Trigger: enabling `HypergryphGameCapability.Predownload`, showing an Arknights predownload button, adding Hypergryph predownload planning, or routing Arknights through existing HoYoPlay/Sophon predownload flows.
- This scenario is stricter than update. A patch from an older installed version to the current live version is not predownload.

### 2. Signatures

Current latest metadata request:

```text
GET https://launcher.hypergryph.com/api/game/get_latest
    ?version={installedVersionOrEmpty}
    &appcode=GzD1CpaWgmSq1wew
    &channel=1
    &sub_channel=1
    &device_id=
    &hg_appcode=abYeZZ16BPluCFyT
    &hg_sub_channel=1
    &is_sdd=true
```

Current capability gate:

```csharp
public bool HasVerifiedPredownloadContract => HypergryphGameRegistry.HasCapability(GameBiz, HypergryphGameCapabilityKind.Predownload);
```

### 3. Contracts

Observed fields are only update metadata until a future/staged package rule is proven:

- Empty `version` returns current live full package metadata.
- Current live `version` returns `action=0` and no packages.
- Older installed `version` can return `patch`, but that patch targets the current live `version`.
- A request version newer than live did not return future package metadata in 2026-05-26 or 2026-05-28 research; sampled `version=999.0.0` returned `action=0`, `state=1`, and no packs for both CN and Bilibili.
- `pre_patch` was `null` in all sampled states.
- `launcher_action` stayed `0` in all sampled states.
- `pkg.packs[]` identifies the current live full package and must not be reclassified as predownload.
- 2026-05-28 CN/Bilibili old-version patch samples exposed `v2_patch_info_url`, `v2_patch_info_size`, and `v2_patch_info_md5`, but the URL/hash fields were empty/zero and did not prove staged predownload metadata.

Required contract before enabling predownload:

- A future/staged version field distinct from the current live version.
- Official package or patch metadata for that future/staged version, including URLs, sizes, and MD5.
- A deterministic rule that distinguishes current full packages, old-version update patches, and future predownload packages.
- A documented apply/merge rule for staged bytes after the future version becomes live.
- UI, app service, and RPC gates all use Hypergryph `Predownload` capability; HoYoPlay predownload branch/package APIs are not reused.

### 4. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| Empty `version` returns current full package | Allow install/update only where verified; do not call it predownload. |
| Current live `version` returns `action=0` and no packs | Keep predownload disabled. |
| Older installed `version` returns `patch` | Treat as live update metadata, not predownload. |
| Newer request version returns no staged metadata | Keep predownload disabled. |
| `pre_patch` is null | Keep predownload disabled. |
| Only HoYoPlay/Sophon predownload code exists | Keep provider-specific; do not reuse for Arknights. |
| Future staged contract is proven | Add a separate implementation task with parser, planning, and capability tests. |

### 5. Good/Base/Bad Cases

- Good: `arknights_cn` can install/update from verified current metadata while `CanPreDownloadGame(GameBiz.arknights_cn)` remains false.
- Good: old-version `patch` is preserved as update research evidence without enabling a predownload button.
- Base: existing HoYoPlay games keep their current predownload behavior.
- Bad: enabling predownload because `patch` is non-null for an old installed version.
- Bad: treating current live `pkg.packs[]` as predownload bytes.
- Bad: routing Arknights into HoYoPlay/Sophon `PreDownload` models without a Hypergryph staged package contract.

### 6. Tests Required

Only after the gate is proven and code is added, assert:

- Parser tests distinguish current full package, live update patch, and future staged package samples.
- Capability tests keep predownload disabled for unverified Hypergryph games and channels.
- Task-planning tests reject current full package metadata as predownload input.
- RPC tests prove Arknights predownload uses Hypergryph-specific staged package planning rather than HoYoPlay/Sophon assumptions.

### 7. Wrong vs Correct

#### Wrong: enable predownload because update patch exists

```csharp
if (latest.Patch is not null)
{
    descriptor.Capability = descriptor.Capability with { Predownload = true };
}
```

#### Correct: keep predownload disabled until staged package metadata is proven

```csharp
if (context.Operation is GameInstallOperation.Predownload && !gameId.HasVerifiedPredownloadContract)
{
    throw new NotSupportedException($"{context.GameId.GameBiz} predownload is not supported.");
}
```


## Research Update 2026-05-28: Repair / Predownload / Hardlink Gates

- Rechecked `arknights_cn` and `arknights_bilibili` with empty, current (`73.0.0`), old (`72.0.0`), and newer/abnormal (`999.0.0`) `version` parameters.
- `pkg.file_path` remained present for both channels but direct public `HEAD` and `GET` requests returned `404 Not Found`; no manifest payload/schema/hash binding was proven.
- Old-version `patch` metadata exists and contains split live update archive URLs, sizes, and MD5 values, but it targets the current live version and is not repair or predownload proof.
- `pre_patch` stayed null, `launcher_action` stayed `0`, and no future/staged version or package signal was observed.
- Conclusion remains: Hypergryph `Repair`, `Predownload`, and Arknights hardlink support are No-Go for all current channels. Do not create UI or execution paths for these capabilities until a future task proves manifest/staged/file-level contracts.

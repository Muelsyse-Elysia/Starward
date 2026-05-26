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
- Capability gates are authoritative. A UI button, page action, RPC method, or background task must not enable install/update/repair/predownload/package-view behavior until the provider contract for that capability is verified.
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
- Good: an unverified channel appears in the selector with launch-only custom executable support while install/update/repair/predownload/package view stay disabled.
- Base: HoYoPlay-backed games continue through existing `GameId`, HoYoPlay metadata, and RPC task paths unchanged.
- Bad: enabling repair because install is available, without a verified file manifest and file-level hash contract.
- Bad: storing a successful endpoint response in cache and later using it to execute an install without refetching.
- Bad: logging a full signed CDN URL or request header that contains tokens or device-specific secrets.

### 6. Tests Required

- Metadata parsing tests using captured official payloads; assert required fields, package count, version, sizes, and MD5 values.
- Capability-gating tests; assert unsupported providers cannot call install/update/repair/predownload/package-view execution paths.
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

## Scenario: Hypergryph Arknights Latest Package Metadata

### 1. Scope / Trigger

- Trigger: code fetches, parses, displays, or executes Hypergryph Launcher package metadata for `GameBiz.arknights_cn`.
- Trigger: code changes `HypergryphGameId`, `HypergryphClient`, `HypergryphLatestGameInfo`, `HypergryphGamePackage`, or the conversion into Starward `GamePackage` / install task models.
- Trigger: code enables or changes install/update/package-view capability for any Hypergryph game/channel.
- Current verified scope is CN Arknights PC only. Global, Bilibili, Endfield, repair, and predownload remain disabled unless separately verified.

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

Required response fields:

```csharp
public class HypergryphLatestGameInfo
{
    public int Action { get; set; }
    public string Version { get; set; }
    public HypergryphGamePackage Package { get; set; }
    public JsonElement? Patch { get; set; }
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
- `HypergryphGameId` stays separate from HoYoPlay `GameId`; do not make `GameId.FromGameBiz(arknights_cn)` return a fake HoYoPlay id to reach install code.
- `HasVerifiedPackageContract`, `HasVerifiedPackageViewContract`, `HasVerifiedRepairContract`, and `HasVerifiedPredownloadContract` are compatibility adapters over `HypergryphGameRegistry.HasCapability(...)`.
- `PackageMetadata` and `PackageInstall` are separate capabilities. `PackageInstall` effective support requires `LauncherIdentity`, `PackageInstall = true`, and `PackageMetadata = true`.
- `HypergryphClient.GetLatestGameAsync(...)` must gate on `PackageMetadata`; install/update RPC task planning must gate on `PackageInstall`.
- `HasVerifiedRepairContract` and `HasVerifiedPredownloadContract` stay false until `pkg.file_path` / `game_files_md5` / `patch` semantics are proven enough for file-level repair or future-package planning.
- Package view may display cached latest metadata, but install/update planning must call `GetLatestGameAsync(...)` again immediately before creating executable task files.
- `device_id` must remain empty for the verified direct request unless a future official contract requires a non-sensitive value. Do not copy a user's launcher device id from logs.
- Execution requires non-empty `Version`, non-empty `Package.Packs`, and every pack must have official URL, positive `PackageSize`, and non-empty MD5.
- Package URLs must come from the live official response. Do not hard-code observed `ak.hycdn.cn` URLs, copy local launcher log URLs, or synthesize split package names.
- `Package.TotalSize` is the aggregate install/decompressed footprint returned by Hypergryph; it may be mapped to Starward's existing display/plan fields only where the receiving contract expects an aggregate.
- `Package.FilePath` and `GameFilesMD5` are metadata evidence, not automatic repair enablement. A repair implementation must first prove the manifest schema and file-level checksum behavior.
- If `Patch` is null or not understood, do not enable patch-specific update or predownload behavior.

### 4. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| `HypergryphGameRegistry.IsKnown(...) == false` | Do not enter Hypergryph package/feed paths |
| `HypergryphGameId.FromGameBiz(...)` returns null | Keep Hypergryph package actions disabled; do not fall through to HoYoPlay package APIs for known Hypergryph games |
| `HasCapability(..., PackageMetadata) == false` | Do not call `HypergryphClient.GetLatestGameAsync(...)` |
| `HasCapability(..., PackageInstall) == false` | Throw or surface unsupported before RPC task planning |
| HTTP request fails | Surface metadata failure; do not execute from cache |
| `Version` is null/empty | Reject metadata as invalid |
| `Package` or `Package.Packs` is null/empty | Reject metadata as invalid |
| Any pack URL is empty or not from response | Reject task planning |
| Any pack `PackageSize <= 0` | Reject task planning |
| Any pack `MD5` is empty | Reject task planning |
| Downloaded pack MD5 mismatch | Stop task before extraction and report checksum failure |
| `patch` is null/unverified | Keep patch, repair, and predownload flows disabled |
| Endpoint starts requiring token/device secret/private auth | Disable capability until an auth/security design is approved |

### 5. Good/Base/Bad Cases

- Good: package view fetches `get_latest`, displays version/package count/size, and records that execution still refetches before planning.
- Good: install converts the live `pkg.packs[]` into Starward package files with URL, size, and MD5, then verifies every split pack before extraction.
- Good: `arknights_global`, `arknights_bilibili`, and Endfield entries are visible or launch-only while package management remains gated.
- Base: HoYoPlay games continue through HoYoPlay client/config/package/branch/Sophon paths unchanged.
- Bad: using current observed CDN URLs from a research note as permanent package URLs.
- Bad: enabling repair because `pkg.file_path` exists, without proving manifest schema and file-level hash selection.
- Bad: sending a local official launcher device id copied from logs when the verified request works with `device_id=`.

### 6. Tests Required

- Unit tests or focused parser checks for captured `get_latest` payloads: version, action/state fields, pack count, package size, total size, pack MD5, `file_path`, and `game_files_md5`.
- Capability tests: only `arknights_cn` has verified package/package-view support; repair and predownload are false for all Hypergryph values until proven.
- Registry tests or review checks: unverified known games such as `endfield_cn` are known but have no effective package/feed/repair/predownload capability and no compatibility `HypergryphGameId`.
- Planning tests: execution path refetches metadata and rejects stale cache-only package plans.
- Validation tests: missing version, empty packs, missing MD5, invalid size, and unsupported game all fail before RPC task creation.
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

> Status as of 2026-05-26: No-Go. Keep non-CN Arknights and Endfield GameBiz entries known but package/content/account capabilities disabled until each channel has independent provider evidence.

### 1. Scope / Trigger

- Trigger: adding or changing `HypergryphGameRegistry` descriptors for `arknights_global`, `arknights_bilibili`, `endfield_cn`, `endfield_global`, or `endfield_bilibili`.
- Trigger: enabling package metadata, package install, launcher feed, repair, predownload, account-bound features, or local executable identity for those entries.
- This scenario does not change the verified `arknights_cn` contract.

### 2. Current Matrix

| GameBiz | Registry status | Verified provider identity | Package/feed capability | Decision |
| --- | --- | --- | --- | --- |
| `arknights_cn` | Known | Yes: appcode/channel/sub-channel/launcher identity verified | Package metadata/install and launcher feed enabled | Go for verified capabilities only |
| `arknights_global` | Known | No | Disabled | No-Go |
| `arknights_bilibili` | Known | No | Disabled | No-Go |
| `endfield_cn` | Known | No | Disabled | No-Go |
| `endfield_global` | Known | No | Disabled | No-Go |
| `endfield_bilibili` | Known | No | Disabled | No-Go |

Current code shape:

```csharp
private static readonly HypergryphGameDescriptor arknights_global = new()
{
    GameBiz = GameBiz.arknights_global,
    Capability = new(),
};
```

Entries with `LauncherIdentity = null` must produce `HypergryphGameId.FromGameBiz(...) == null` and all provider capabilities must remain false.

### 3. Contracts

- Each GameBiz requires independent official evidence for app code, channel, sub-channel, launcher app code, launcher sub-channel, endpoint URL, package payload, checksum behavior, local executable identity, and account/privacy boundary.
- Do not copy the `arknights_cn` identity values to global, Bilibili, or Endfield entries.
- Do not infer package/feed support from shared Hypergryph/Gryphline branding.
- Do not infer Bilibili support from CN support or global support from CN support.
- Public website or store presence is not sufficient for Starward package execution. Execution requires provider endpoint payloads with version, package URLs, sizes, and checksums.
- Account-bound capabilities require separate security design and must not reuse Account Center gacha credentials, HoYo cookies, or launcher-private tokens.

### 4. Validation & Error Matrix

| Condition | Behavior |
| --- | --- |
| Descriptor has no `LauncherIdentity` | `HypergryphGameId.FromGameBiz(...)` returns null and capabilities remain false. |
| Official page exists but no package endpoint is proven | Keep package/install/feed disabled. |
| A channel shares game family with `arknights_cn` | Do not inherit CN provider identity or capabilities. |
| Future endpoint requires token/device secret/private launcher state | Keep capability disabled until security design is approved. |
| One target GameBiz becomes verified | Split one implementation task for that GameBiz only; siblings remain disabled. |

### 5. Good/Base/Bad Cases

- Good: non-CN and Endfield entries can appear as known selector identities while package/feed/account features stay disabled.
- Good: future `endfield_global` work proves its own Gryphline endpoint and only then adds a dedicated descriptor/capability.
- Base: `arknights_cn` keeps its verified package and launcher feed capabilities.
- Bad: setting `LauncherIdentity = arknights_cn.LauncherIdentity` for `arknights_bilibili`.
- Bad: enabling Endfield package install because an official public website or PC launcher exists, without Starward-readable package metadata.

### 6. Tests Required

Only after future code is added, assert:

- `HypergryphGameId.FromGameBiz(...)` returns null for every unverified target.
- `HypergryphGameRegistry.HasCapability(...)` returns false for package/feed/repair/predownload on unverified targets.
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
    Capability = new(),
};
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

- `pkg.file_path` may identify a file manifest location, but direct public `GET` / `HEAD` probes returned `404 Not Found` in current research.
- `pkg.game_files_md5` may identify manifest integrity, but the target bytes and algorithm are not proven.
- `pkg.packs[]` identifies split full package downloads and their MD5 checksums; it does not identify individual installed files.
- `patch` was `null` in the observed latest metadata response.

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
- A request version newer than live did not return future package metadata in current research.
- `pre_patch` was `null` in all sampled states.
- `launcher_action` stayed `0` in all sampled states.
- `pkg.packs[]` identifies the current live full package and must not be reclassified as predownload.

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

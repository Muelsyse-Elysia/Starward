# Design: Google Play Games and multi-server integration

## Architecture Boundaries

This task must preserve Starward's existing provider separation:

```text
GameLauncher UI
  -> GameLauncherService / AppConfig
  -> HypergryphGameRegistry capability matrix
  -> optional local-launch / local-overlay service
  -> RPC package services only for verified package providers
```

Non-HoYoPlay integration is split into three distinct concepts:

1. **Official package provider**
   - Requires official executable metadata: version, package URLs, sizes, checksums, split/extract semantics.
   - Uses existing package install/update/repair/predownload gates.
   - Not proven for Google Play Games Arknights Global or Endfield Global.

2. **Local launch provider**
   - Requires a local executable or custom launch target.
   - Does not imply package management.
   - Already partially supported by `GameLauncherService.CanDirectLaunchGame`, `AppConfig.GetEnableCustomLaunch`, and setting-dialog custom launch paths.

3. **Local server overlay/switch provider**
   - Copies or hardlinks a known local payload directory into an already-installed game root.
   - Potentially overwrites game files, so it is destructive/high-risk compared with package detection.
   - Must not share package install/update/repair/predownload capability flags.

## Selected MVP

The selected MVP is **safe Google Play Games boundaries + user-provided local server switching**:

- Keep `arknights_global` and `endfield_global` package management disabled.
- Document and optionally surface Google Play Games as unsupported for direct package install.
- Add a dedicated local overlay/server-switch path modeled after Xel Launcher.
- Treat payload directories as user-provided local assets, not official package metadata.
- Require explicit confirmation before overwriting game files or closing/killing processes.
- Do not run Google installers or depend on private Google Play Games internals.

This MVP aligns with the current evidence:

- The Google installer is a Google Play Games bootstrapper, not a game package manifest.
- Local GPG layout appears emulator/container-like and has no stable `Arknights.exe` / `Endfield.exe` found by read-only scan.
- Xel's server switching is a local payload overlay, not proof of official package availability.
- Existing Starward capability gates already prevent unsafe package execution.

## User-Provided Local Server Switching

Add a dedicated local overlay capability. This is not part of package management.

### Proposed model

```csharp
public sealed record HypergryphServerSwitchDescriptor
{
    public required GameBiz SourceGameBiz { get; init; }
    public required GameBiz TargetGameBiz { get; init; }
    public required string ExpectedExecutableName { get; init; }
    public bool AllowSameRootSwitch { get; init; }
}

public sealed record LocalServerSwitchPlan
{
    public required GameBiz TargetGameBiz { get; init; }
    public required string GameRootPath { get; init; }
    public required string PayloadPath { get; init; }
    public required IReadOnlyList<LocalOverlayFile> Files { get; init; }
    public required bool SameVolume { get; init; }
}

public sealed record LocalOverlayFile
{
    public required string RelativePath { get; init; }
    public required string SourcePath { get; init; }
    public required string TargetPath { get; init; }
    public long Size { get; init; }
}
```

### Service boundary

Add a focused service only if the extension is approved, e.g.:

- `HypergryphServerSwitchService`
  - validates source/target/payload/root;
  - builds a dry-run plan;
  - checks running process state;
  - performs hardlink-or-copy with progress;
  - logs relative paths/counts only, not private tokens.

The service must be app-side unless there is a strong need for RPC privilege. Avoid RPC package services because this is not an official package install/update task.

### Capability boundary

Add a new capability kind only for local overlay switching, e.g. `LocalServerSwitch`, or keep an app-local registry separate from `HypergryphGameCapabilityKind` if the capability is user-configured.

Do **not** set any of these from server switching:

- `PackageMetadata`
- `PackageInstall`
- `Repair`
- `Predownload`

### UI flow if extension is approved

1. User chooses a Hypergryph target server variant.
2. Starward detects that another compatible server variant shares the same local game root, or the user explicitly configures one root for multiple variants.
3. Starward requires a payload directory for the target variant.
4. Starward shows a warning:
   - files in the game root may be overwritten;
   - game process must be closed/killed;
   - payload is user-provided/local, not an official Starward package;
   - backup/rollback is the user's responsibility unless Starward implements a backup step.
5. User confirms.
6. Starward builds a plan and overlays files by hardlink or copy.
7. Starward starts the expected game executable.

### Validation rules

- Payload path must exist, be a directory, and contain at least one file.
- Payload path must not be equal to or inside the game root.
- Game root must exist and contain the expected executable for variants with known executable names.
- Each payload file maps to a relative path under game root; reject path traversal.
- If target files exist, require explicit overwrite confirmation.
- If game process is running, require explicit close/kill confirmation.
- Hardlink failure must be reported; fallback copy may proceed only if enabled and visible.

### Rollback considerations

Minimum safe MVP for overlay switching can omit automatic rollback only if the UI clearly states that the operation overwrites files. A safer version should add one of:

- backup target files to a Starward-managed backup directory before overwrite;
- dry-run only in first release;
- require payloads to be generated from known previously-installed variants.

## Google Play Games Integration Shape

Based on current evidence, GPG integration should be informational/local-launch only:

- Detect installed GPG directories or uninstall entries if reliable.
- Show unsupported direct install reason for Arknights Global / Endfield Global.
- Offer custom launch configuration rather than automatic installer execution.
- Do not parse or depend on private GPG container internals.

If future evidence finds a stable official manifest with package URL, size, checksum, and install semantics, that should be a separate provider task that updates `external-package-providers.md` and package contract tests.

## Data Flow

### Safe MVP

```text
GameBiz selected
  -> HypergryphGameRegistry says package install unsupported
  -> GameLauncherPage chooses Locate/Configure Launch state
  -> Setting dialog stores custom launch executable/path/arguments
  -> StartGameAsync(GameBiz) launches local executable/custom target
```

### Optional local overlay

```text
GameBiz selected
  -> Local switch capability check
  -> Payload path + game root validation
  -> Dry-run LocalServerSwitchPlan
  -> User confirms overwrite/process handling
  -> Hardlink/copy payload files
  -> StartGameAsync(GameBiz)
```

## Compatibility

- Existing HoYoPlay behavior must remain unchanged.
- Existing Hypergryph CN/Bilibili/Endfield CN package install support must remain unchanged.
- Existing unsupported global package gates must remain disabled unless a separate official provider contract is proven.
- Existing settings keys for install path and custom launch should be reused where possible; avoid new persisted schema unless needed for payload directories.

## Risk Matrix

| Risk | Mitigation |
| --- | --- |
| Accidentally enabling global package install | Keep package gates unchanged; add/update contract tests. |
| Treating Google installer as game package | PRD/design explicitly forbid it; tests/spec enforce package evidence. |
| Overwriting game root with untrusted payload | Make overlay optional, user-confirmed, and separate from default MVP. |
| Bundling proprietary payload files | Do not vendor Xel `load/**` or game files. |
| Silent hardlink fallback changes disk usage | Report fallback copy and show progress/bytes. |
| GPG internals change | Do not depend on GPG private layout for package management. |

## Open Decision

Whether to implement only safe GPG/custom-launch guidance now, or also implement the higher-risk user-provided local server overlay feature in this task.

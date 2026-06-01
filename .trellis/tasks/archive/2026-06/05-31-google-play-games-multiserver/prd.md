# Google Play Games and multi-server integration

## Goal

Make non-miHoYo / non-HoYoPlay game workflows closer to HoYoPlay where this can be done safely, using the Xel Launcher multi-server switching behavior as evidence and reference, without weakening Starward's existing external package provider contracts.

Primary user-facing targets:

- Arknights Global / Google Play Games should not be treated as a Starward-installable package unless an official executable package manifest exists.
- Installed Hypergryph games should be easier to launch and, where explicitly supported, switch between server variants from one local game root.
- Server switching must be modeled as a separate local-file overlay capability, not as official package install/update/repair/predownload support.

## Confirmed Facts

### Starward current state

- `GameBiz` already models Hypergryph server variants: `arknights_cn`, `arknights_global`, `arknights_bilibili`, `endfield_cn`, `endfield_global`, `endfield_bilibili`.
- `HypergryphGameRegistry` gates package-management capabilities separately from presentation and direct-launch capabilities.
- Current package install support is verified only for:
  - `arknights_cn`
  - `arknights_bilibili`
  - `endfield_cn`
- `arknights_global` has official news/visual assets only and no launcher/package identity.
- `endfield_global` has launcher/presentation identity, but no package metadata/install capability.
- Starward already supports limited non-HoYoPlay direct launch:
  - known local executable name and install path, or
  - custom launch executable/tool for Hypergryph games without a verified local executable.
- Existing contract tests assert unsupported Hypergryph package paths stay disabled.

### Xel Launcher evidence

Source inspected: `https://github.com/lTinchl/Xel-Launcher` cloned to local temp by the research tool.

- Xel describes support for multi-server switching for Arknights and Endfield.
- Xel's server-switching core is in `Helpers/GameLauncher.cs`:
  - maps UI icon names to local payload directories under `load/`:
    - `BiliArknights` -> `load/ArkBilibili`
    - `Arknights` -> `load/ArkOfficial`
    - `BiliEndfield` -> `load/EndBilibili`
    - `GlobalEndfield` -> `load/EndGlobal`
    - `PlayEndfield` -> `load/EndPlay`
    - `Endfield` -> `load/EndOfficial`
  - hardlinks or copies every file from the selected payload directory into the game root.
  - launches `Arknights.exe` or `Endfield.exe` after overlaying files.
  - uses hard links only when payload and game root are on the same volume; otherwise it copies files.
- Xel decides whether switching is needed when multiple server entries share the same root path.
- Xel kills `Arknights` / `Endfield` and some child `PlatformProcess` processes before overlaying payload files.
- Xel's `load/**` payload content is configured as publish content, but the cloned source tree does not include those payload files.
- Xel's download/update feature depends on local project references to `Hi3Helper.Plugin.Arknights` and `Hi3Helper.Plugin.Endfield`; these are not part of the Xel repository source tree inspected here.
- Xel treats `PlayEndfield` as sharing the same Endfield global preset for update/version logic and adds Google Play launch args `-launcher_sub_channel=802 --g_session_token={token}` when a session token is configured.

### Local Google Play Games evidence

- User-provided installer: `C:\Users\Muelsyse\Downloads\Install-Arknights-GooglePlayGames.exe`.
- File version info:
  - `InternalName`: `ProdBrandedInstaller.exe`
  - `OriginalFilename`: `ProdBrandedInstaller.exe`
  - `FileDescription`: `Google Play Games Installer`
  - `Product`: `Google Play Games`
  - `FileVersion` / `ProductVersion`: `26.3.934.0`
- SHA256: `12a96b3d5309c9f0f3971d1eaeeaad61675586c7db6b428ac5ec66b305f7491d`.
- Signing certificate subject: `CN=Google LLC, O=Google LLC, L=Mountain View, S=California, C=US`.
- Signing certificate issuer: `DigiCert Trusted G4 Code Signing RSA4096 SHA384 2021 CA1`.
- Static string scan indicates this is a Google Play Games branded installer/bootstrapper; no stable Arknights game package manifest, package URL, size, or checksum was found from the static scan.
- Current local Google Play Games directories found:
  - `C:\ProgramData\Google\Play Games`
  - `C:\ProgramData\Google\Play Games Services`
  - `%LOCALAPPDATA%\Google\Play Games`
- No `Arknights.exe` / `Endfield.exe` or stable game-specific executable was found in the scanned Google Play Games directories.
- `%LOCALAPPDATA%\Google\Play Games\userdata_*.hdu\avd` suggests an Android/emulator/container-style local layout, not a normal Windows game root.

## Requirements

### Safety and capability boundaries

- Do not enable Starward package install/update/repair/predownload/package-view for `arknights_global` or `endfield_global` from Google Play Games evidence alone.
- Do not treat Google Play, App Store, GitHub releases, APK/XAPK files, standalone launcher installers, or Google Play Games branded installers as Starward executable game package sources.
- Keep server switching separate from package management:
  - package management uses official metadata with package URL, size, checksum, and install semantics;
  - server switching, if implemented, is a local overlay operation over an already-installed Windows game root.
- Any server-switching implementation must be gated independently from existing package capabilities.
- Any operation that overwrites or replaces files in a game directory must require explicit user opt-in and a clear warning.

### Google Play Games integration

- Starward may record Google Play Games investigation results and optionally detect local Google Play Games installation state.
- Starward must not run unknown installer executables automatically.
- If Google Play Games remains an Android container / virtual disk provider with no official Windows package manifest, Starward behavior should be limited to one or more of:
  - explaining that direct Starward install is unsupported;
  - helping the user configure a custom launch target;
  - opening Google Play Games or a safe external page if the user explicitly chooses that route.
- Starward must not claim that GPG-installed Arknights Global / Endfield Global can be managed like a HoYoPlay package unless a stable official package contract is later proven.

### Multi-server switching

- Starward may add a local multi-server switching capability inspired by Xel only if the implementation does not bundle or invent unverified payload files.
- Payload files must be either:
  - derived from a verified official install/update contract; or
  - explicitly user-provided/local, with Starward treating them as user-controlled overlay assets rather than official package metadata.
- A switch operation must validate:
  - target `GameBiz` is a supported Hypergryph switch variant;
  - game root exists;
  - expected game executable exists when that variant has a known executable;
  - payload directory exists and is non-empty;
  - source and target paths are distinct and safe;
  - game process is not running, or the user explicitly approves termination.
- A switch operation must avoid silent fallback:
  - hardlink failure may fall back to copy only if reported to the user/log and still subject to overwrite rules;
  - missing payload/executable/path must surface a controlled error.
- A switch operation must not infer support for repair, predownload, package install, or official package versioning.

## Acceptance Criteria

- [ ] Planning documents identify Google Play Games as not sufficient package-provider evidence for `arknights_global` / `endfield_global`.
- [ ] Existing Hypergryph package capability gates remain disabled for unsupported global package paths.
- [ ] If code is implemented, server switching has a dedicated capability/path and does not reuse package install/update/repair/predownload code.
- [ ] If code is implemented, no Xel payload files or third-party binary assets are vendored into Starward.
- [ ] If code is implemented, user-provided payload paths are validated before any file overlay.
- [ ] If code is implemented, overwrite/process-kill behavior is explicit and test-covered or guarded by clear user interaction.
- [ ] If code is implemented, contract tests continue to pass: `dotnet run --project "D:/github/Starward/src/Starward.ContractTests/Starward.ContractTests.csproj" -c Debug`.
- [ ] If code is implemented, build passes: `dotnet build "D:/github/Starward/src/Starward/Starward.csproj" -c Debug -p:Platform=x64 --no-restore`.
- [ ] `git -C "D:/github/Starward" diff --check` passes before final handoff.

## Out of Scope Unless Separately Approved

- Running `Install-Arknights-GooglePlayGames.exe` automatically.
- Reverse engineering, modifying, or bypassing Google Play Games internals.
- Extracting private tokens, device secrets, bearer tokens, or signed URLs from Google Play Games.
- Bundling Xel Launcher payload directories or proprietary game files in Starward.
- Enabling package install/update/repair/predownload for Arknights Global or Endfield Global without official package metadata and checksums.
- Destructive migration of existing Starward game paths/settings.

## Product Decision

- The requested MVP includes local server switching modeled after Xel Launcher.
- Starward must implement this as a user-configured, user-confirmed local payload overlay over an already-installed game root.
- Starward must not bundle Xel payload files or treat the overlay as official package install/update/repair/predownload support.

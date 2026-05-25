# Hypergryph / Arknights 修复能力 Contract 研究

## 结论

**No-Go：暂不实现 Hypergryph / Arknights 文件修复能力。**

当前官方 `api/game/get_latest` 确实返回了与文件 manifest 有关的线索：

- `pkg.file_path`
- `pkg.game_files_md5`
- `pkg.packs[].url`
- `pkg.packs[].md5`
- `pkg.packs[].package_size`

这些字段足以支撑已验证的完整安装/包体下载校验，但还不足以支撑 Starward 的真实 file-level repair：

- 当前 `pkg.file_path` URL 直接 `GET` / `HEAD` 返回 `404 Not Found`，无法读取 manifest 内容。
- 未证明 `pkg.file_path` 的访问方式、文件格式、压缩/加密方式或需要的请求头。
- 未证明 `game_files_md5` 是 manifest 文件 MD5、解压后文件列表摘要，还是官方 launcher 内部校验值。
- 未取得 file-level entries，因此没有文件相对路径、文件大小、文件 hash、分包来源、替换规则或删除规则。
- 官方 launcher 日志可见 `download_for_repair_game_zip` 状态字段，但没有公开 repair endpoint、manifest schema 或 changed-file selection 规则。
- Starward 现有 RPC repair 是 HoYoPlay/Sophon/HoYo package contract，不得复用到 Arknights。

因此 `HasVerifiedRepairContract` 必须保持 `false`。不得把完整重下、重新安装或下载全部 split package 伪装成 repair。

## 研究边界与安全约束

本次研究只使用公开、低频、无账号态请求和本地静态证据：

- 未发送账号 token。
- 未发送 Cookie。
- 未发送 device secret。
- 未发送真实 device id。
- 未发送私有签名。
- 未修改官方 launcher 文件。
- 未调用生产写接口。
- 未下载完整 19 个分包。

## 已阅读的项目证据

- `.trellis/spec/backend/external-package-providers.md`
  - 明确要求 repair 需要 verified file manifest with file-level hashes。
  - 明确禁止把 full re-download button 当作 repair。
- `.trellis/spec/guides/external-provider-research-guide.md`
  - Repair contract 必须证明 file manifest URL/payload、file-level hashes 和 changed-file selection rule。
- `src/Starward.Core/Hypergryph/HypergryphClient.cs`
  - `GetLatestGameAsync(...)` 使用官方 `get_latest` endpoint。
  - 该请求当前使用空 `device_id=`，不需要真实 device id。
- `src/Starward.Core/Hypergryph/HypergryphGamePackage.cs`
  - 模型保留 `FilePath` 与 `GameFilesMD5`。
  - 当前 converter 只把 split packs 转成既有 `GamePackage`，没有使用 manifest 做 repair。
- `src/Starward.Core/Hypergryph/HypergryphGameId.cs`
  - `HasVerifiedRepairContract` 来源是 `HypergryphGameRegistry.HasCapability(..., Repair)`。
- `src/Starward/Features/GameLauncher/GameLauncherService.cs`
  - `CanRepairGame(...)` 只允许 HoYoPlay 或 Hypergryph registry repair capability。
- `src/Starward/Features/GameLauncher/GameLauncherSettingDialog.xaml.cs`
  - 若 `CanRepairGame(CurrentGameBiz)` 为 false，repair 按钮隐藏并走 unsupported flow。
- `src/Starward.RPC/GameInstall/GamePackageService.cs`
  - Hypergryph branch 在 repair operation 下检查 `HasVerifiedRepairContract`，否则抛 `NotSupportedException`。

## 公开请求 A：latest package metadata

### Endpoint

```text
GET https://launcher.hypergryph.com/api/game/get_latest?version=&appcode=GzD1CpaWgmSq1wew&channel=1&sub_channel=1&device_id=&hg_appcode=abYeZZ16BPluCFyT&hg_sub_channel=1&is_sdd=true
```

### Result summary

- HTTP request succeeded。
- `action`: `1`
- `version`: `73.0.0`
- `pkg.packs`: 19 split packages。
- 每个 split package 有 official URL、MD5、`package_size`。
- `pkg.total_size`: `42924890575`
- `pkg.file_path`: `https://ak.hycdn.cn/GzD1CpaWgmSq1wew/73.0/update/1/1/Windows/73.0.0_nY2KT0DHiqw8AtEt/files`
- `pkg.game_files_md5`: `cfe27e067ccd6406973872e17868a138`
- `patch`: `null`

### Interpretation

`pkg.packs[]` 是完整安装/下载包体 contract。`pkg.file_path` 和 `pkg.game_files_md5` 是潜在 repair manifest 线索，但仅凭 URL 和 MD5 字段不能启用 repair；repair 需要可读取、可解析、可验证的文件级 manifest。

## 公开请求 B：manifest candidate URL

Candidate:

```text
https://ak.hycdn.cn/GzD1CpaWgmSq1wew/73.0/update/1/1/Windows/73.0.0_nY2KT0DHiqw8AtEt/files
```

Probe results:

| Request | Result |
| --- | --- |
| `HEAD {pkg.file_path}` | `404 Not Found` |
| `GET {pkg.file_path}` with small range | `404 Not Found` |
| `GET {pkg.file_path}/` with small range | `404 Not Found` |
| `GET {pkg.file_path}.json` with small range | `404 Not Found` |

### Interpretation

The manifest candidate is not directly readable as a plain public file at the returned URL. It may require official launcher-specific path expansion, suffixing, headers, CDN behavior, compression, encryption, or another native request flow. Without proving that behavior, Starward cannot safely select changed/missing files for repair.

## 本地官方 launcher 证据

Historical local launcher research recorded:

- Native launcher logs expose `download_for_repair_game_zip` inside download state。
- Native strings include `game_files`, `version`, `version_detail`, `config_server_url`, `GetLatestGameResult`, and `ParseLatestGameJson`。
- This confirms the official launcher has some native package/repair flow。

However, this is not enough for Starward:

- No public repair endpoint was recovered。
- No manifest schema was recovered。
- No changed-file selection algorithm was recovered。
- No per-file-to-package mapping was proven。

## Candidate 评估

| Candidate | Source | Can support repair? | Gate result |
| --- | --- | --- | --- |
| `pkg.packs[]` | `get_latest` | No. Split full package downloads, not changed-file manifest. | Reject |
| `pkg.file_path` | `get_latest` | Not yet. Candidate URL exists but direct probes returned 404. | Reject |
| `pkg.game_files_md5` | `get_latest` | Not yet. Target bytes/schema are unproven. | Reject |
| `patch: null` | `get_latest` | No patch/repair payload available. | Reject |
| Official launcher `download_for_repair_game_zip` state | Local launcher log | Evidence official launcher has a mode, not a public contract. | Research clue only |
| Full split package re-download | `pkg.packs[]` | No. Reinstall/full download is not file-level repair. | Forbidden |
| HoYoPlay/Sophon repair | Starward existing RPC | No. Provider-specific HoYo contract. | Forbidden |

## Repair Gate Checklist

| Gate | Result | Evidence |
| --- | --- | --- |
| Official file manifest URL/payload is readable | Fail | `pkg.file_path` direct probes returned 404. |
| File-level entries include path and hash | Fail | No manifest payload recovered. |
| Changed/missing-file selection rule is known | Fail | No schema or launcher algorithm recovered. |
| Replacement/download mapping is known | Fail | `pkg.packs[]` are split archives; no per-file-to-pack mapping proven. |
| Package checksums exist | Pass for install only | `pkg.packs[].md5` verifies downloaded split packages. |
| No token/Cookie/device secret required for research | Pass | None sent; latest metadata works with `device_id=` empty. |
| HoYo repair path is not reused | Pass | Existing Hypergryph repair gate stays false. |

## Product Decision

- 不新增 Hypergryph repair service。
- 不启用 `HypergryphGameCapability.Repair`。
- 不把 `pkg.file_path` 存在本身当作 repair contract。
- 不把 `pkg.game_files_md5` 当作可执行 repair hash，直到其目标 payload 被证明。
- 不把完整重下/重新安装包装成 repair。
- 不复用 HoYoPlay/Sophon repair、patch、chunk manifest 语义。
- 保持 `GameLauncherService.CanRepairGame(GameBiz.arknights_cn) == false`。

## 后续 Go 条件

只有未来研究证明以下全部内容后，才可以拆独立 repair 实现任务：

- `pkg.file_path` 或其他官方 endpoint 可公开、稳定读取 manifest payload。
- manifest schema 被记录：相对路径、文件大小、文件 hash、可选删除规则、版本适用范围。
- manifest integrity 被证明：`game_files_md5` 的目标 bytes 和校验算法明确。
- 可从 manifest 选择缺失/损坏文件，而不是全量重下。
- 可将每个待修复文件映射到官方下载来源或官方 repair package。
- 不需要账号 token、Cookie、device secret、真实 device id 或私有签名。
- UI、service、RPC capability gate 都以 Hypergryph `Repair` capability 为准。

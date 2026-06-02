# Endfield background auto update

## Goal

让终末地（CN / Bilibili）启动器背景图像明日方舟 CN 一样，从官方 Hypergryph launcher `get_main_bg_image` 公共接口自动获取、缓存，并在官方主背景随版本变化时自动更新；终末地 Global 先从选择器和自动搜索入口隐藏，暂缓 launcher 主背景接入。

## User Value

- 用户切换到终末地时能看到官方当前版本主背景，而不是长期停留在静态内置背景或仅依赖官方站视频素材。
- 与明日方舟现有体验一致：官方背景变更后，Starward 自动下载新图并缓存；失败时仍显示本地兜底图。

## Confirmed Facts

- 现有明日方舟 CN 动态背景链路：
  - `HypergryphGameRegistry` 为 `arknights_cn` 启用 `LauncherVisualAssets`。
  - `BackgroundService.GetGameBackgroundsAsync(GameBiz)` 在 `LauncherVisualAssets` 能力门禁后调用 `HypergryphClient.GetLauncherVisualAssetsAsync(...)`。
  - `HypergryphClient.GetLauncherVisualAssetsAsync(...)` 调用 launcher `batch_proxy` 的 `get_main_bg_image`。
  - `BackgroundService.CreateHypergryphMainBackground(...)` 要求 `http/https` URL 与 32 位 MD5。
  - 下载后 `EnsureFileMd5Async(...)` 校验文件，缓存文件名用 `UrlFileName.GetFromUrlPath(...)`。
  - `AppBackground.UpdateGameBizBackgroundAsync(...)` 保存 `AppConfig.bg_{biz}` 与 `game_background_ids_{biz}`，后续用背景 ID 判断是否有新背景。
- 终末地当前已有静态兜底：`Assets/Image/bg_endfield.jpg`。
- 终末地当前已有 `OfficialVisualAssets`：CN / Global 会从官网 `info_video` 取视频预览素材；这是 presentation-only，不能等同 launcher 主背景。
- 注册表现状：`endfield_cn` 与 `endfield_global` 已有 verified `LauncherIdentity` 与 `LauncherFeed`；`endfield_bilibili` 原先没有 launcher identity。
- 公共接口验证结果（不携带账号、Cookie、真实设备 ID 或本地 launcher 私有数据）：
  - `endfield_cn` → `https://launcher.hypergryph.com/api/proxy/web/batch_proxy`，`channel/sub_channel=1/1`，`get_main_bg_image` 返回 `https` URL、32 位 MD5、空 `video_url`。
  - `endfield_bilibili` → `https://launcher.hypergryph.com/api/proxy/web/batch_proxy`，`channel/sub_channel=2/2`，`get_main_bg_image` 返回 `https` URL、32 位 MD5、空 `video_url`。
  - `endfield_global` 先隐藏，暂不作为 launcher 主背景目标；既有 Global 官方站兼容路径不作为本次主目标。

## Requirements

- 为 `GameBiz.endfield_cn` 与 `GameBiz.endfield_bilibili` 启用已验证的 launcher 主背景能力 `LauncherVisualAssets`。
- 复用现有 `GetLauncherVisualAssetsAsync(...)` / `CreateHypergryphMainBackground(...)` / MD5 校验 / 缓存 ID 机制，不新增第二套背景更新实现。
- 先隐藏 `GameBiz.endfield_global`：不在游戏选择器和 Hypergryph 自动搜索候选中展示；保留常量和既有兼容路径，避免已有配置直接失效。
- 保持能力边界：
  - `endfield_bilibili` 只因独立验证的 launcher identity 与 `get_main_bg_image` 接口启用 `LauncherVisualAssets`。
  - 不把任何终末地 GameBiz 映射到 HoYoPlay `GameId` / `LauncherId`。
  - `LauncherVisualAssets` 不扩展 package / repair / predownload / red-dot / account 能力。
- 保持现有兜底：网络失败、无效 JSON、非 HTTP(S) URL、MD5 缺失/无效、校验失败或缓存缺失时仍使用 `bg_endfield.jpg` / 已缓存背景。
- 更新契约测试，覆盖终末地 CN / Bilibili 的 capability 与 request contract，以及 Global 隐藏入口。
- 如现有 Trellis spec 明确写着终末地 launcher visual assets 未启用，需同步更新为已验证状态。

## Acceptance Criteria

- [ ] `HypergryphGameRegistry.HasCapability(GameBiz.endfield_cn, LauncherVisualAssets)` 返回 `true`。
- [ ] `HypergryphGameRegistry.HasCapability(GameBiz.endfield_bilibili, LauncherVisualAssets)` 返回 `true`。
- [ ] `HypergryphGameRegistry.HasCapability(GameBiz.endfield_global, LauncherVisualAssets)` 返回 `false`。
- [ ] `HypergryphClient.GetLauncherVisualAssetsAsync(GameBiz.endfield_cn)` 构造 Hypergryph launcher `batch_proxy/get_main_bg_image` 请求，appcode/channel/sub_channel/language 与现有 registry identity 一致。
- [ ] `HypergryphClient.GetLauncherVisualAssetsAsync(GameBiz.endfield_bilibili)` 构造 Hypergryph launcher `batch_proxy/get_main_bg_image` 请求，appcode 与 CN 一致、channel/sub_channel 为 `2/2`、language 为 `zh-cn`。
- [ ] 终末地背景更新复用现有 `hypergryph-main-bg:{md5}` ID 与 MD5 校验路径；官方主背景 MD5 变化时会选中新背景并更新 `AppConfig.bg_{biz}` / `game_background_ids_{biz}`。
- [ ] `endfield_global` 不出现在 GameSelector 选择入口和 Hypergryph 自动搜索候选中。
- [ ] HoYoPlay 背景逻辑、明日方舟背景逻辑、终末地官网视频素材逻辑不被破坏。
- [ ] 相关契约测试通过。

## Out of Scope

- 不实现 `video_url` 背景播放；当前公开验证结果为空，且现有 spec 要求另行设计媒体播放/cache 合约。
- 不新增 UI 设置项或改动自定义背景交互。
- 不为 `endfield_global` 接入 launcher 主背景；Global 仅保留兼容代码路径并从选择器隐藏。
- 不改 package/install/update/repair/predownload 能力。
- 不下载或打包新的静态资源。

## Open Questions

- 无阻塞问题；接口与代码路径均已通过仓库和公开 API 验证。

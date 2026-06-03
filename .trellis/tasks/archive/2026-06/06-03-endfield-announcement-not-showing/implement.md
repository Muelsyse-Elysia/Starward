# Implement Notes: 终末地公告不显示排查

## 排查结论

- 失败阶段：公告正文 WebView2 初始化阶段。
- 关键日志证据：`C:/Users/Muelsyse/AppData/Local/Starward/log/Starward_260603.log`：
  - 11:03 进程 `Starward.exe (33288)`：`Initialize Arknights announcement WebView2 failed.` / `Arknights announcement WebView2 was not initialized.`。
  - 11:33 与 12:14 进程 `Starward.exe (31284)`（`D:/github/Starward/build/Starward/app-1.0.0/Starward.dll`）仍报同一错误。
  - 13:05、13:06、13:15 进程 `Starward.exe (2308)` 的诊断日志显示：`Arknights announcement WebView2 core stayed null`，`CredentialWebViewInitialized: True`，底层异常 `System.Runtime.InteropServices.COMException (0x8007139F)`。
  - 同一诊断还显示 `RequestedUserDataFolder` 是 `%TEMP%/Starward/ArknightsAnnouncementWebView2/<guid>`，但 `EffectiveUserDataFolder` 和 `ProcessUserDataFolder` 都是 `C:/Users/Muelsyse/AppData/Local/Starward/webview`。
- 已排除为当前主要失败点：日志未显示 `gate_bulletin` 导航失败、U8 token 为空、OAuth/U8 交换失败、内部导航白名单拦截或页面渲染失败。
- 最终根因：Starward 启动时通过 `WEBVIEW2_USER_DATA_FOLDER` 统一设置进程级 WebView2 用户目录；终末地公告窗口又先用默认环境初始化隐藏的 `credentialWebView` 捕获账号中心凭据，再给正文 `webview` 创建带自定义 options/临时 profile 的 `CoreWebView2Environment`。WebView2 环境变量覆盖了传入的临时目录，使正文 WebView 实际接入已由凭据 WebView 使用的同一用户目录，但环境/启动参数不一致，导致 WebView 创建失败并返回 `0x8007139F`。

## 已实施修复/诊断

### 上一轮最小修复

- `src/Starward/Features/GameLauncher/ArknightsAnnouncementWindow.xaml`
  - 正文 `webview` 不再用 `Visibility="Collapsed"` 初始隐藏。
  - 改用 `Opacity="0"` 和 `IsHitTestVisible="False"` 保持可布局但不可见/不可交互。
- `src/Starward/Features/GameLauncher/ArknightsAnnouncementWindow.xaml.cs`
  - 导航成功时调用 `ShowAnnouncementWebView()`。
  - `ShowAnnouncementWebView()` 隐藏 loading/credential WebView，并将正文 `webview` 改为可见可交互。
- `src/Starward.ContractTests/Program.cs`
  - 合同测试禁止公告正文 WebView 初始 `Visibility="Collapsed"`。
  - 合同测试要求导航成功后调用 `ShowAnnouncementWebView()`。

### 本轮诊断改动

- `src/Starward/Features/GameLauncher/ArknightsAnnouncementWindow.xaml.cs`
  - 在正文公告 `webview.EnsureCoreWebView2Async(...)` 前临时订阅 `CoreWebView2Initialized`。
  - 若 `EnsureCoreWebView2Async` 后 `webview.CoreWebView2` 仍为 null，保留底层 `args.Exception` 作为自定义异常 inner exception。
  - 新增非敏感 warning 诊断日志；不记录公告 URL、`gate_bulletin` query、U8 token、OAuth/login token、Cookie、请求头或完整 token URL。

### 本轮最小结构修复

- `src/Starward/Features/GameLauncher/ArknightsAnnouncementWindow.xaml.cs`
  - 删除正文公告 WebView2 的自定义临时用户目录和 `CoreWebView2Environment.CreateWithOptionsAsync(...)`。
  - 正文公告 `webview` 改为 `await webview.EnsureCoreWebView2Async();`，复用 Starward 进程级默认 WebView2 环境，与同窗口内先初始化的 `credentialWebView` 保持一致。
  - 删除不再需要的临时 profile 清理逻辑。
  - 保留初始化失败诊断，但只记录 `GameBiz`、进程级 `WEBVIEW2_USER_DATA_FOLDER`、`credentialWebView.CoreWebView2` 是否已初始化和底层异常。
  - 失败行为仍不变：初始化失败即记录并关闭窗口；不新增 fallback、不重试、不改变导航 URL。
- `src/Starward.ContractTests/Program.cs`
  - 合同测试要求公告正文 WebView 使用无参 `EnsureCoreWebView2Async()`。
  - 合同测试禁止 `Grid_Loaded` 内再次使用 `CreateWithOptionsAsync` 创建自定义 WebView2 环境。

### 右上角关闭行为

- `src/Starward/Features/GameLauncher/ArknightsAnnouncementWindow.xaml.cs`
  - 不新增第二个窗口按钮。
  - 在注入脚本内将页面右上角点击区域转译为宿主 `close` 消息，让游戏内公告页现有右上角 X 能关闭 Starward 公告窗口。
- `src/Starward.ContractTests/Program.cs`
  - 合同测试要求注入脚本包含右上角关闭命中逻辑，并保持范围限制在页面右上角。

## 验证

- `dotnet run --project "src/Starward.ContractTests/Starward.ContractTests.csproj"` passed.
- `dotnet build "src/Starward/Starward.csproj" -p:Platform=x64 --no-restore` passed；有既有 trim/不可达代码 warnings，0 error。
- `git diff --check -- "src/Starward/Features/GameLauncher/ArknightsAnnouncementWindow.xaml.cs" "src/Starward.ContractTests/Program.cs" ".trellis/tasks/06-03-endfield-announcement-not-showing/implement.md"` passed；仅 Git line-ending warning。
- `python ".trellis/scripts/task.py" validate ".trellis/tasks/06-03-endfield-announcement-not-showing"` passed.
- 经主人确认后执行 `powershell -NoProfile -ExecutionPolicy Bypass -File "./build.ps1" -Architecture x64 -Version 1.0.0 -Output "build/Starward"` passed；输出已更新到 `D:/github/Starward/build/Starward`，有既有 trim warnings，0 error。
- 右上角关闭行为改动后再次执行 `dotnet run --project "src/Starward.ContractTests/Starward.ContractTests.csproj"` passed.
- 右上角关闭行为改动后再次执行 `dotnet build "src/Starward/Starward.csproj" -p:Platform=x64 --no-restore` passed；有既有 trim/不可达代码 warnings，0 error。
- 右上角关闭行为改动后再次执行 `git diff --check -- "src/Starward/Features/GameLauncher/ArknightsAnnouncementWindow.xaml.cs" "src/Starward.ContractTests/Program.cs"` passed；仅 Git line-ending warning。
- 经主人确认后再次执行 `powershell -NoProfile -ExecutionPolicy Bypass -File "./build.ps1" -Architecture x64 -Version 1.0.0 -Output "build/Starward"` passed；输出已更新到 `D:/github/Starward/build/Starward`，有既有 trim warnings，0 error。

## 下一步手工验证

- 需要将当前修复构建到 `build/Starward` 后再次点击终末地喇叭入口。
- 预期：不再出现 `COMException (0x8007139F)` / `Arknights announcement WebView2 core stayed null`。
- 若仍失败，查看日志中是否进入下一阶段：`Load Arknights announcement center ... WebErrorStatus`、导航拦截、页面渲染或账号状态问题。

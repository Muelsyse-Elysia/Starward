# Implement Plan: 终末地抽卡接口设计

## Checklist

1. Planning
   - [x] Create Trellis task.
   - [x] Read backend/frontend/shared specs and cross-layer/database guides.
   - [x] Record scope: `endfield_cn` and `endfield_bilibili`; global deferred.
2. Core API
   - [x] Keep Endfield provider mapping limited to Hypergryph CN/Bilibili.
   - [x] Normalize Endfield DTO names and remove unnecessary explanatory comments.
   - [x] Ensure response parsing throws on HTTP/API/empty-data failures.
3. Persistence
   - [x] Add nullable Endfield source fields and `SeqId` uniqueness migration.
   - [x] Update `ArknightsGachaRecord` model, insert/update/merge/equality paths.
   - [x] Keep old Arknights key behavior for records with no `SeqId`.
4. Service and UI
   - [x] Implement Endfield character and weapon pagination, incremental stop by `SeqId`, and record normalization.
   - [x] Gate online sync to Arknights CN plus Endfield CN/Bilibili only.
   - [x] Make Gacha page and credential window dispatch by credential type.
5. Endfield announcement window
   - [x] Enable `AnnouncementWindow` only for `endfield_cn` and `endfield_bilibili`; keep `endfield_global` disabled.
   - [x] Use HAR-verified `https://ef-webview.hypergryph.com/page/gate_bulletin` instead of the public official news page or unverified `ef-webview` `/gameBulletin` route.
   - [x] Reuse short-lived Endfield credential capture to obtain U8 token in memory only, then build `platform=Windows`, `channel`, `lang=zh-cn`, and `subChannel` parameters.
   - [x] Continue automatically from the account-center `binding_list?token=...&appCode=endfield` OAuth token instead of waiting for a gacha record URL.
   - [x] Ignore later Endfield WebView resource requests while OAuth/U8 credential exchange is already in progress to avoid duplicate completion.
   - [x] Use a hidden `credentialWebView` inside `ArknightsAnnouncementWindow` for the megaphone flow instead of opening the standalone credential window.
   - [x] Guard credential WebView2 initialization and reject empty U8 tokens before navigation.
   - [x] Keep Arknights announcement URL and HoYo notice/red-dot paths unchanged.
6. Verification
   - [x] `python .trellis/scripts/task.py validate .trellis/tasks/06-02-endfield-gacha-api-design`
   - [x] `dotnet run --project src/Starward.ContractTests/Starward.ContractTests.csproj`
   - [x] Quick compile check: `dotnet build src/Starward/Starward.csproj -p:Platform=x64 --no-restore`
   - [x] `build.ps1 -Architecture x64 -Version 1.0.0 -Output build\\Starward-buildps1-check`
   - [x] `git diff --check`

## Review Gates

- Re-search `endfield_global` in gacha and announcement files and verify no online sync or announcement branch remains.
- Re-search token names and ensure no persistence/logging of token values.
- Re-search `ArknightsGachaRecord` writes to ensure new columns are included consistently.
- Confirm all new SQL columns have nullable C# properties.
- Confirm Endfield announcement WebView uses only `gate_bulletin` plus `game-hub.hypergryph.com/bulletin/` internal allow-list, never the public website news page.

## Remaining Manual Validation

Live Endfield account sync and live Endfield announcement WebView login/open flow require a real account/session and cannot be proven from current local samples alone.

## Validation Notes

- `dotnet run --project "src/Starward.ContractTests/Starward.ContractTests.csproj"` passed.
- `dotnet build "src/Starward/Starward.csproj" -p:Platform=x64 --no-restore` passed with existing warnings and 0 errors.
- `powershell.exe -NoProfile -ExecutionPolicy Bypass -Command '& { $ErrorActionPreference = "Stop"; New-Item -ItemType Directory -Force -Path "build" | Out-Null; & ".\\build.ps1" -Architecture "x64" -Version "1.0.0" -Output "build\\Starward-buildps1-check" *> "build\\buildps1-check.log"; exit $LASTEXITCODE }'` passed; output exists at `build/Starward-buildps1-check`.
- `git diff --check` passed; Git reported line-ending normalization warnings only.
- `python ".trellis/scripts/task.py" validate ".trellis/tasks/06-02-endfield-gacha-api-design"` passed.
- Token review found no new Endfield token persistence/logging path; Endfield HTTP non-success exceptions avoid raw response bodies; announcement WebView logs do not include U8 token or full sensitive URL.
- Final Trellis check sub-agent passed after the announcement credential-window lifecycle and empty-token guards were added.
- Follow-up screenshot fix: Endfield credential capture now initializes `CoreWebView2` through a checked local variable and closes the temporary Endfield capture window instead of leaving a white `Object reference...` error page.
- Follow-up flow fix: Endfield account-center capture now detects the actual `binding_list` OAuth token request, exchanges it for U8 credentials, and continues to the announcement window automatically.
- Follow-up race guard: Endfield credential capture ignores later resource requests once OAuth/U8 exchange is in progress, preventing duplicate credential completion from the same temporary WebView.
- Follow-up silent announcement flow: Endfield megaphone now uses a hidden `credentialWebView` inside `ArknightsAnnouncementWindow` to reuse existing Hypergryph account-center session state, capture `binding_list` OAuth token or login-token messages in memory, exchange them for U8 credentials, then open `gate_bulletin` without displaying the standalone credential window.

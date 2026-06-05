using Starward.Core;
using Starward.Core.Gacha;
using Starward.Core.Gacha.Genshin;
using Starward.Core.GameNotice;
using Starward.Core.GameRecord;
using Starward.Core.Hypergryph;
using Starward.Core.HoYoPlay;
using Starward.Core.SelfQuery;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.Loader;

var checks = new HypergryphCapabilityContractChecks();
checks.Run();
Console.WriteLine("Hypergryph capability contracts passed.");

internal sealed class HypergryphCapabilityContractChecks
{
    private static bool assemblyResolverInitialized;

    private static readonly GameBiz[] KnownHypergryphGames =
    [
        GameBiz.arknights_cn,
        GameBiz.arknights_global,
        GameBiz.arknights_bilibili,
        GameBiz.endfield_cn,
        GameBiz.endfield_global,
        GameBiz.endfield_bilibili,
    ];

    public void Run()
    {
        AssertKnownGames();
        AssertHoYoPlayIdentityIsolation();
        AssertHoYoPlayGameIdCompatibilityBoundaries();
        AssertVerifiedLauncherIdentities();
        AssertCapabilityMatrix();
        AssertPackageContractAdapters();
        AssertCoreClientGatesUnsupportedMetadata();
        AssertGlobalOfficialPresentationSourcesDoNotEnablePackageManagement();
        AssertCoreClientRejectsInvalidPackageMetadata();
        AssertHypergryphFeatureConfigBoundaries();
        AssertSklandGameBindingBoundaries();
        AssertMainViewNavigationFeatureGate();
        AssertPageBaseNavigationIdentityBoundaries();
        AssertHypergryphSelfQueryBoundaries();
        AssertHypergryphLauncherHoYoOnlyUiBoundaries();
        AssertHypergryphHoYoOnlyServiceDirectCallBoundaries();
        AssertHypergryphGameAccountServiceBoundaries();
        AssertHypergryphGameRecordServiceBoundaries();
        AssertHypergryphGameRecordPageBoundaries();
        AssertHypergryphGameRecordCoreClientBoundaries();
        AssertHypergryphGachaBoundaries();
        AssertHypergryphGachaPersistenceBoundaries();
        AssertHypergryphGachaCoreWebCacheBoundaries();
        AssertGenshinBeyondGachaPageBoundaries();
        AssertArknightsGachaServiceLifetimeBoundary();
        AssertGachaPageManualArknightsSyncGuards();
        AssertHypergryphGachaLocalizationBoundaries();
        AssertHypergryphAnnouncementWindowBoundaries();
        AssertHypergryphLauncherServiceBoundaries();
        AssertHoYoPlayServiceBoundaries();
        AssertHypergryphHoYoPlayDirectCallBoundaries();
        AssertCustomLaunchDoesNotInferGameProcessIdentity();
        AssertRunningGameRegistrationBoundaries();
        AssertUrlProtocolRuntimePackageBoundaries();
        AssertUrlProtocolDocumentationBoundaries();
        AssertHypergryphOfficialWebsiteBoundaries();
        AssertHypergryphExternalDownloadUrlBoundaries();
        AssertHypergryphPrimaryActionBoundaries();
        AssertHypergryphServerSwitchBoundaries();
        AssertHypergryphLauncherResourceBoundaries();
        AssertGameInstallDialogPackageBoundaries();
        AssertGameLauncherSettingDialogPackageBoundaries();
        AssertHypergryphGameSettingBoundaries();
        AssertGameSelectorAutoSearchBoundaries();
        AssertRpcPackageServiceBoundaries();
        AssertRpcPackageServiceRejectsForgedTaskIdentity();
        AssertRpcStartOrContinueRejectsInvalidPackageRequestBeforeTaskRegistration();
        AssertRpcTaskControlRejectsForgedIdentityBeforeTaskLookup();
        AssertRpcInstallHelperPackageDownloadPathsDoNotExposeSignedUrls();
        AssertRpcInstallServiceRejectsUnsupportedHypergryphBeforeDirectoryCreation();
        AssertRpcInstallServiceRejectsForgedTaskIdentityBeforeDirectoryCreation();
        AssertRpcInstallServiceDoesNotTrustPreplannedHypergryphTaskFiles();
        AssertRpcHypergryphPackagePlanningUsesOfficialMetadata();
        AssertRpcHypergryphIncrementalPatchPlanningUsesOfficialMetadata();
        AssertRpcPackagePlanningLogsDoNotExposeSignedPackageUrls();
        AssertAppInstallServiceRejectsForgedRpcTaskIdentity();
        AssertAppInstallServiceRejectsUnsupportedPackageOperations();
        AssertRpcUninstallServiceBoundaries();
        AssertRpcUninstallServiceRejectsForgedTaskIdentityBeforeDirectoryDeletion();
        AssertRpcUninstallControllerRejectsForgedIdentityBeforeTaskCancellation();
        AssertRpcUninstallDoesNotGuessHypergryphScreenshotFolders();
        AssertScreenshotFolderBoundaries();
        AssertHypergryphBackgroundBoundaries();
        AssertHypergryphDisplayServiceDirectCallBoundaries();
        AssertGameSelectorDisplayBoundaries();
    }

    private static void AssertKnownGames()
    {
        foreach (GameBiz gameBiz in KnownHypergryphGames)
        {
            AssertTrue(HypergryphGameRegistry.IsKnown(gameBiz), $"{gameBiz} should be a known Hypergryph game.");
            AssertNotNull(HypergryphGameRegistry.FromGameBiz(gameBiz), $"{gameBiz} descriptor should exist.");
        }

        AssertFalse(HypergryphGameRegistry.IsKnown(GameBiz.hk4e_cn), "HoYoPlay games must not be Hypergryph games.");
        AssertNull(HypergryphGameRegistry.FromGameBiz("unknown_game"), "Unknown games must not have Hypergryph descriptors.");
        AssertTrue(GameBiz.AllGameBizs.Contains(GameBiz.arknights_global), "Arknights global should remain known and available in the built-in GameBiz list.");
        AssertTrue(GameBiz.AllGameBizs.Contains(GameBiz.arknights_bilibili), "Arknights Bilibili should remain in the built-in selectable GameBiz list.");
    }

    private static void AssertVerifiedLauncherIdentities()
    {
        AssertGameId(GameBiz.arknights_cn, HypergryphClient.ArknightsAppCode, 1, 1);
        AssertGameId(GameBiz.arknights_bilibili, HypergryphClient.ArknightsAppCode, 2, 2);
        AssertGameId(GameBiz.endfield_cn, HypergryphClient.EndfieldCnAppCode, 1, 1);
        AssertGameId(
            GameBiz.endfield_global,
            HypergryphClient.GryphlineEndfieldAppCode,
            6,
            6,
            HypergryphClient.GryphlineLauncherAppCode,
            6,
            HypergryphClient.GryphlineLauncherApiBaseUrl);
        AssertGameId(GameBiz.endfield_bilibili, HypergryphClient.EndfieldCnAppCode, 2, 2);

        AssertNull(HypergryphGameId.FromGameBiz(GameBiz.arknights_global), "arknights_global must not have a launcher identity.");
    }

    private static void AssertHoYoPlayIdentityIsolation()
    {
        foreach (GameBiz gameBiz in KnownHypergryphGames)
        {
            AssertNull(GameId.FromGameBiz(gameBiz), $"{gameBiz} must not map to a HoYoPlay GameId.");
            AssertNull(LauncherId.FromGameBiz(gameBiz), $"{gameBiz} must not map to a HoYoPlay LauncherId.");
        }
        AssertNull(LauncherId.FromGameBiz("unknown_cn"), "Unknown _cn GameBiz must not infer a HoYoPlay China launcher id.");
        AssertNull(LauncherId.FromGameBiz("unknown_global"), "Unknown _global GameBiz must not infer a HoYoPlay global launcher id.");
    }

    private static void AssertHoYoPlayGameIdCompatibilityBoundaries()
    {
        foreach (GameBiz gameBiz in KnownHypergryphGames)
        {
            var fakeGameId = new GameId { GameBiz = gameBiz, Id = gameBiz.Value };
            AssertFalse(GameId.IsSupportedHoYoPlayGameId(fakeGameId), $"{gameBiz} fake GameId must not be accepted as HoYoPlay identity.");
            AssertNull(GameId.NormalizeHoYoPlayGameId(fakeGameId), $"{gameBiz} fake GameId must normalize to null.");
            AssertNull(LauncherId.FromGameId(fakeGameId), $"{gameBiz} fake GameId must not map to a HoYoPlay LauncherId.");
        }

        var canonicalGameId = AssertNotNull(GameId.FromGameBiz(GameBiz.hk4e_cn), "hk4e_cn should have canonical HoYoPlay identity.");
        AssertTrue(GameId.IsSupportedHoYoPlayGameId(canonicalGameId), "Canonical HoYoPlay identity should be supported.");
        AssertEqual(canonicalGameId, GameId.NormalizeHoYoPlayGameId(canonicalGameId), "Canonical HoYoPlay identity should normalize to itself.");
        AssertEqual(LauncherId.ChinaOfficial, LauncherId.FromGameId(canonicalGameId), "Canonical HoYoPlay GameId should map to its launcher id.");

        var forgedGameId = new GameId { GameBiz = GameBiz.hk4e_cn, Id = HypergryphClient.ArknightsGameId };
        AssertFalse(GameId.IsSupportedHoYoPlayGameId(forgedGameId), "Forged HoYoPlay identity should not be supported.");
        AssertEqual(canonicalGameId, GameId.NormalizeHoYoPlayGameId(forgedGameId), "Forged HoYoPlay identity should normalize back to canonical GameBiz identity.");
        AssertNull(LauncherId.FromGameId(forgedGameId), "Forged HoYoPlay GameId must not map to a HoYoPlay LauncherId.");

        foreach (string serverId in new[] { "g0mMIvshDb", "uxB4MC7nzC", "bxPTXSET5t", "wkE5P5WsIf" })
        {
            var bh3GlobalServerGameId = new GameId { GameBiz = GameBiz.bh3_global, Id = serverId };
            AssertTrue(GameId.IsSupportedHoYoPlayGameId(bh3GlobalServerGameId), $"BH3 global server GameId {serverId} should stay supported.");
            AssertEqual(bh3GlobalServerGameId, GameId.NormalizeHoYoPlayGameId(bh3GlobalServerGameId), $"BH3 global server GameId {serverId} should normalize to itself.");
            AssertEqual(LauncherId.GlobalOfficial, LauncherId.FromGameId(bh3GlobalServerGameId), $"BH3 global server GameId {serverId} should map to the global HoYoPlay launcher.");
        }
    }

    private static void AssertCapabilityMatrix()
    {
        AssertCapabilities(
            GameBiz.arknights_cn,
            true,
            true,
            true,
            true,
            false,
            false,
            false,
            false,
            true,
            false);
        AssertCapabilities(
            GameBiz.arknights_bilibili,
            true,
            true,
            false,
            false,
            false,
            false,
            false,
            false,
            true,
            false);
        AssertCapabilities(
            GameBiz.endfield_cn,
            true,
            true,
            true,
            true,
            true,
            true,
            false,
            false,
            true,
            false);

        AssertCapabilities(
            GameBiz.arknights_global,
            false,
            false,
            false,
            false,
            true,
            true,
            false,
            false,
            false,
            false);
        AssertCapabilities(
            GameBiz.endfield_global,
            false,
            false,
            true,
            false,
            true,
            true,
            false,
            false,
            false,
            false);
        AssertCapabilities(GameBiz.endfield_bilibili, false, false, false, true, false, false, false, false, true, false);
    }

    private static void AssertPackageContractAdapters()
    {
        AssertPackageAdapter(GameBiz.arknights_cn, true, true, false, false);
        AssertPackageAdapter(GameBiz.arknights_bilibili, true, true, false, false);
        AssertPackageAdapter(GameBiz.endfield_cn, true, true, false, false);
        AssertPackageAdapter(GameBiz.endfield_global, false, false, false, false);
        AssertPackageAdapter(GameBiz.endfield_bilibili, false, false, false, false);

        AssertNull(HypergryphGameId.FromGameBiz(GameBiz.arknights_global), "arknights_global package adapter must be unavailable.");
    }

    private static void AssertCoreClientGatesUnsupportedMetadata()
    {
        var client = new HypergryphClient(new HttpClient(new ThrowIfUsedHttpMessageHandler()));
        var unsupportedGameId = new HypergryphGameId
        {
            GameBiz = GameBiz.arknights_global,
            AppCode = HypergryphClient.ArknightsAppCode,
            Channel = 1,
            SubChannel = 1,
            LauncherAppCode = HypergryphClient.HypergryphLauncherAppCode,
            LauncherSubChannel = 1,
        };

        AssertThrows<NotSupportedException>(
            () => client.GetLatestGameAsync(unsupportedGameId).GetAwaiter().GetResult(),
            "Hypergryph client must reject unsupported metadata before any HTTP request.");
    }

    private static void AssertGlobalOfficialPresentationSourcesDoNotEnablePackageManagement()
    {
        var client = new HypergryphClient(new HttpClient(new ThrowIfUsedHttpMessageHandler()));

        HypergryphGameId endfieldGlobalLauncherIdentity = AssertNotNull(
            HypergryphGameId.FromGameBiz(GameBiz.endfield_global),
            "endfield_global should keep its verified launcher-feed identity.");
        AssertFalse(endfieldGlobalLauncherIdentity.HasVerifiedPackageViewContract, "endfield_global launcher-feed identity must not imply package metadata support.");
        AssertFalse(endfieldGlobalLauncherIdentity.HasVerifiedPackageContract, "endfield_global launcher-feed identity must not imply package install support.");
        AssertFalse(endfieldGlobalLauncherIdentity.HasVerifiedRepairContract, "endfield_global launcher-feed identity must not imply repair support.");
        AssertFalse(endfieldGlobalLauncherIdentity.HasVerifiedPredownloadContract, "endfield_global launcher-feed identity must not imply predownload support.");
        AssertThrows<NotSupportedException>(
            () => client.GetLatestGameAsync(endfieldGlobalLauncherIdentity).GetAwaiter().GetResult(),
            "endfield_global launcher-feed identity must reject package metadata before any HTTP request.");

        AssertNull(HypergryphGameId.FromGameBiz(GameBiz.arknights_global), "arknights_global official-site content must not create a package identity.");

        LoadStarwardAssembly();
        AssertLauncherServicePackageGates(GameBiz.arknights_global, false, false, false, false);
        AssertLauncherServicePackageGates(GameBiz.endfield_global, false, false, false, false);

        string coreSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward.Core", "Hypergryph", "HypergryphClient.cs"));
        string contentServiceSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameLauncher", "HypergryphLauncherContentService.cs"));
        string launcherServiceSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameLauncher", "GameLauncherService.cs"));

        AssertMethodContainsBefore(
            coreSource,
            "public async Task<HypergryphLatestGameInfo> GetLatestGameAsync(HypergryphGameId gameId, string? version = null, CancellationToken cancellationToken = default)",
            "throw new NotSupportedException",
            "if (!HypergryphGameRegistry.HasCapability(gameId.GameBiz, HypergryphGameCapabilityKind.PackageMetadata))",
            "Hypergryph latest package metadata must be gated before HTTP so launcher-feed-only identities cannot fetch packages.");

        foreach (string forbidden in new[] { "GetLatestGameAsync", "StartInstallAsync", "StartUpdateAsync", "PackageMetadata", "PackageInstall" })
        {
            AssertDoesNotContain(
                forbidden,
                contentServiceSource,
                $"Hypergryph launcher/official presentation content must not be upgraded into package management: {forbidden}.");
        }

        foreach (string method in new[]
        {
            "public async Task<YostarOfficialNews> GetArknightsGlobalOfficialNewsAsync(CancellationToken cancellationToken = default)",
            "public async Task<YostarOfficialVersion> GetArknightsGlobalOfficialVersionAsync(CancellationToken cancellationToken = default)",
            "public async Task<GryphlineOfficialNews> GetEndfieldOfficialNewsAsync(GameBiz gameBiz, string? language = null, CancellationToken cancellationToken = default)",
            "public async Task<GryphlineOfficialVideos> GetEndfieldOfficialVideosAsync(GameBiz gameBiz, string? language = null, CancellationToken cancellationToken = default)",
        })
        {
            AssertMethodDoesNotContain(
                coreSource,
                method,
                "GetLatestGameAsync",
                $"{method} must stay presentation-only and must not fetch executable package metadata.");
            AssertMethodDoesNotContain(
                coreSource,
                method,
                "game-download-link",
                $"{method} must not call Arknights Global external download-link APIs as package fallbacks.");
            AssertMethodDoesNotContain(
                coreSource,
                method,
                "play.google.com",
                $"{method} must not embed store URLs as package fallbacks.");
        }

        AssertMethodContains(
            launcherServiceSource,
            "public static bool CanCheckGamePackage(GameBiz gameBiz)",
            "HypergryphGameRegistry.HasCapability(gameBiz, HypergryphGameCapabilityKind.PackageMetadata)",
            "Package-view capability must stay tied to package metadata, not official-site or launcher presentation feeds.");
        AssertMethodContains(
            launcherServiceSource,
            "public static bool CanInstallGamePackage(GameBiz gameBiz)",
            "HypergryphGameRegistry.HasCapability(gameBiz, HypergryphGameCapabilityKind.PackageInstall)",
            "Package install capability must stay tied to verified package install support, not official-site or launcher presentation feeds.");
    }

    private static void AssertCoreClientRejectsInvalidPackageMetadata()
    {
        HypergryphGameId gameId = AssertNotNull(
            HypergryphGameId.FromGameBiz(GameBiz.arknights_cn),
            "arknights_cn should have a verified package identity.");

        foreach (InvalidLatestPackageCase testCase in CreateInvalidLatestPackageCases())
        {
            var handler = new HypergryphLatestGameJsonHandler(testCase.Json);
            var client = new HypergryphClient(new HttpClient(handler));
            AssertThrows<InvalidDataException>(
                () => client.GetLatestGameAsync(gameId).GetAwaiter().GetResult(),
                $"Hypergryph client must reject invalid latest package metadata: {testCase.Name}.");
            AssertEqual(1, handler.RequestCount, $"{testCase.Name} should be rejected after exactly one official metadata response.");
        }
    }

    private static void AssertHypergryphFeatureConfigBoundaries()
    {
        LoadStarwardAssembly();
        Type featureConfigType = AssertNotNull(
            Type.GetType("Starward.Features.GameFeatureConfig, Starward", throwOnError: false),
            "GameFeatureConfig type should be available.");
        MethodInfo fromGameBizMethod = AssertNotNull(
            featureConfigType.GetMethod("FromGameBiz", BindingFlags.Public | BindingFlags.Static),
            "GameFeatureConfig.FromGameBiz should be available.");
        MethodInfo fromGameIdMethod = AssertNotNull(
            featureConfigType.GetMethod("FromGameId", BindingFlags.Public | BindingFlags.Static),
            "GameFeatureConfig.FromGameId should be available.");
        PropertyInfo supportedPagesProperty = AssertNotNull(
            featureConfigType.GetProperty("SupportedPages", BindingFlags.Public | BindingFlags.Instance),
            "GameFeatureConfig.SupportedPages should be available.");

        foreach (GameBiz gameBiz in KnownHypergryphGames)
        {
            object config = AssertNotNull(
                fromGameBizMethod.Invoke(null, [gameBiz]),
                $"{gameBiz} feature config should exist.");
            var supportedPages = AssertNotNull(
                    supportedPagesProperty.GetValue(config) as IEnumerable<string>,
                    $"{gameBiz} supported pages should be readable.")
                .ToHashSet(StringComparer.Ordinal);

            string[] expectedHypergryphPages = gameBiz.Value is GameBiz.arknights_cn or GameBiz.arknights_bilibili or GameBiz.endfield_cn or GameBiz.endfield_bilibili
                ? ["GameLauncherPage", "GameSettingPage", "ScreenshotPage", "GachaLogPage", "SklandPage"]
                : ["GameLauncherPage", "GameSettingPage", "ScreenshotPage", "GachaLogPage"];
            AssertSetEqual(
                expectedHypergryphPages,
                supportedPages,
                $"{gameBiz} should expose only verified local Hypergryph pages.");
            AssertFalse(GetBool(config, "InGameNoticesWindow"), $"{gameBiz} must not use HoYo notice window capability.");
            AssertFalse(GetBool(config, "SupportHardLink"), $"{gameBiz} must not enable HoYo hardlink capability.");
            AssertFalse(GetBool(config, "SupportCloudGame"), $"{gameBiz} must not enable HoYo cloud game capability.");
            AssertFalse(GetBool(config, "SupportGameAccountSwitcher"), $"{gameBiz} must not enable HoYo account switcher.");
            AssertFalse(GetBool(config, "SupportDailyNote"), $"{gameBiz} must not enable HoYo daily note.");

            var fakeGameId = new GameId { GameBiz = gameBiz, Id = gameBiz.Value };
            object fakeGameIdConfig = AssertNotNull(
                fromGameIdMethod.Invoke(null, [fakeGameId]),
                $"{gameBiz} fake GameId feature config should return an empty config, not null.");
            var fakeGameIdSupportedPages = AssertNotNull(
                    supportedPagesProperty.GetValue(fakeGameIdConfig) as IEnumerable<string>,
                    $"{gameBiz} fake GameId supported pages should be readable.")
                .ToHashSet(StringComparer.Ordinal);

            AssertSetEqual([], fakeGameIdSupportedPages, $"{gameBiz} fake GameId must not expose Hypergryph or HoYo feature pages.");
            AssertFalse(GetBool(fakeGameIdConfig, "InGameNoticesWindow"), $"{gameBiz} fake GameId must not use HoYo notice window capability.");
            AssertFalse(GetBool(fakeGameIdConfig, "SupportHardLink"), $"{gameBiz} fake GameId must not enable HoYo hardlink capability.");
            AssertFalse(GetBool(fakeGameIdConfig, "SupportCloudGame"), $"{gameBiz} fake GameId must not enable HoYo cloud game capability.");
            AssertFalse(GetBool(fakeGameIdConfig, "SupportGameAccountSwitcher"), $"{gameBiz} fake GameId must not enable HoYo account switcher.");
            AssertFalse(GetBool(fakeGameIdConfig, "SupportDailyNote"), $"{gameBiz} fake GameId must not enable HoYo daily note.");
        }

        var forgedHoYoPlayGameId = new GameId { GameBiz = GameBiz.hk4e_cn, Id = HypergryphClient.ArknightsGameId };
        object forgedHoYoPlayConfig = AssertNotNull(
            fromGameIdMethod.Invoke(null, [forgedHoYoPlayGameId]),
            "Forged HoYoPlay GameId feature config should return an empty config, not null.");
        var forgedHoYoPlaySupportedPages = AssertNotNull(
                supportedPagesProperty.GetValue(forgedHoYoPlayConfig) as IEnumerable<string>,
                "Forged HoYoPlay GameId supported pages should be readable.")
            .ToHashSet(StringComparer.Ordinal);

        AssertSetEqual([], forgedHoYoPlaySupportedPages, "Forged HoYoPlay GameId must not expose HoYo feature pages.");
        AssertFalse(GetBool(forgedHoYoPlayConfig, "InGameNoticesWindow"), "Forged HoYoPlay GameId must not use HoYo notice window capability.");
        AssertFalse(GetBool(forgedHoYoPlayConfig, "SupportHardLink"), "Forged HoYoPlay GameId must not enable HoYo hardlink capability.");
        AssertFalse(GetBool(forgedHoYoPlayConfig, "SupportCloudGame"), "Forged HoYoPlay GameId must not enable HoYo cloud game capability.");
        AssertFalse(GetBool(forgedHoYoPlayConfig, "SupportGameAccountSwitcher"), "Forged HoYoPlay GameId must not enable HoYo account switcher.");
        AssertFalse(GetBool(forgedHoYoPlayConfig, "SupportDailyNote"), "Forged HoYoPlay GameId must not enable HoYo daily note.");

        GameId canonicalHoYoPlayGameId = AssertNotNull(
            GameId.FromGameBiz(GameBiz.hk4e_cn),
            "Canonical hk4e_cn GameId should exist.");
        object canonicalHoYoPlayConfig = AssertNotNull(
            fromGameIdMethod.Invoke(null, [canonicalHoYoPlayGameId]),
            "Canonical HoYoPlay GameId feature config should exist.");
        AssertTrue(GetBool(canonicalHoYoPlayConfig, "SupportHardLink"), "Canonical HoYoPlay GameId should keep HoYo hardlink support.");
        AssertTrue(GetBool(canonicalHoYoPlayConfig, "SupportCloudGame"), "Canonical HoYoPlay GameId should keep HoYo cloud-game support.");
    }


    private static void AssertSklandGameBindingBoundaries()
    {
        string pageSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "Skland", "SklandPage.xaml.cs"));
        string serviceSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "Skland", "SklandService.cs"));
        string clientSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward.Core", "Skland", "SklandClient.cs"));

        AssertContains(
            "return gameBiz.Value is GameBiz.arknights_cn or GameBiz.arknights_bilibili or GameBiz.endfield_cn or GameBiz.endfield_bilibili;",
            pageSource,
            "Skland page should be available for verified Arknights and Endfield domestic channels only.");
        AssertMethodContains(
            pageSource,
            "private async Task LoginAsync()",
            "_sklandService.CompleteLoginAsync(CurrentGameBiz, scanUrl, progress, _loginCts.Token)",
            "Skland login should pass the active game channel into binding selection.");
        AssertMethodContains(
            serviceSource,
            "private static SklandBindingCharacter PickArknightsBinding(SklandBindingData binding, GameBiz gameBiz)",
            "GameBiz.arknights_cn => \"1\"",
            "Skland official-channel binding should use channelMasterId 1.");
        AssertMethodContains(
            serviceSource,
            "private static SklandBindingCharacter PickArknightsBinding(SklandBindingData binding, GameBiz gameBiz)",
            "GameBiz.arknights_bilibili => \"2\"",
            "Skland Bilibili binding should use channelMasterId 2.");
        AssertMethodContains(
            serviceSource,
            "private static SklandBindingCharacter PickArknightsBinding(SklandBindingData binding, GameBiz gameBiz)",
            "string.Equals(x.ChannelMasterId, channelMasterId, StringComparison.OrdinalIgnoreCase)",
            "Skland binding selection should filter by the active Arknights channel instead of always choosing official bindings.");
        AssertMethodContains(
            serviceSource,
            "private static EndfieldBindingSelection PickEndfieldBinding(SklandBindingData binding, GameBiz gameBiz)",
            "string.Equals(x.AppCode, \"endfield\", StringComparison.OrdinalIgnoreCase)",
            "Endfield Skland binding selection should use the Endfield app binding, not Arknights bindings.");
        AssertMethodContains(
            serviceSource,
            "private static bool IsEndfield(GameBiz gameBiz)",
            "GameBiz.endfield_cn or GameBiz.endfield_bilibili",
            "Endfield Skland MVP should include CN and Bilibili only.");
        AssertContains(
            "GetEndfieldCardAsync",
            clientSource,
            "SklandClient should expose the Endfield card-detail API through the existing signed request path.");
        AssertDoesNotContain(
            "GameBiz.endfield_global",
            pageSource + serviceSource,
            "Endfield Global must not be enabled for Skland MVP.");
    }


    private static void AssertMainViewNavigationFeatureGate()
    {
        string xaml = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "ViewHost", "MainView.xaml"));
        string source = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "ViewHost", "MainView.xaml.cs"));

        foreach (string itemName in new[]
        {
            "NavigationViewItem_Skland",
            "NavigationViewItem_HoyolabToolbox",
            "NavigationViewItem_SelfQuery",
            "NavigationViewItem_GenshinBeyondGacha",
        })
        {
            string navigationItem = GetXamlElement(xaml, $"<NavigationViewItem Name=\"{itemName}\"", ">");
            AssertContains(
                "Visibility=\"Collapsed\"",
                navigationItem,
                $"{itemName} must stay collapsed by default and be enabled only from the per-game feature gate.");
        }

        AssertMethodContainsBefore(
            source,
            "private void InitializeMainView()",
            "CurrentGameFeatureConfig = GameFeatureConfig.FromGameBiz(CurrentGameBiz)",
            "CurrentGameId = NormalizeNavigationGameId(GameSelector.CurrentGameId)",
            "Main navigation must normalize the initial GameId before feature-specific pages receive it.");
        AssertMethodContainsBefore(
            source,
            "private void InitializeMainView()",
            "UpdateNavigationView()",
            "CurrentGameFeatureConfig = GameFeatureConfig.FromGameBiz(CurrentGameBiz)",
            "Main navigation must initialize the per-game feature config before building navigation state.");
        AssertMethodContainsBefore(
            source,
            "private void GameSelector_CurrentGameChanged(object? sender, (GameBiz GameBiz, GameId? GameId, bool DoubleTapped) e)",
            "CurrentGameFeatureConfig = GameFeatureConfig.FromGameBiz(CurrentGameBiz)",
            "CurrentGameId = NormalizeNavigationGameId(e.GameId)",
            "Main navigation must normalize selector GameId changes before feature-specific pages receive them.");
        AssertMethodContainsBefore(
            source,
            "private void GameSelector_CurrentGameChanged(object? sender, (GameBiz GameBiz, GameId? GameId, bool DoubleTapped) e)",
            "UpdateNavigationView()",
            "CurrentGameFeatureConfig = GameFeatureConfig.FromGameBiz(CurrentGameBiz)",
            "Main navigation must refresh the per-game feature config before rebuilding navigation state after game changes.");
        AssertMethodContains(
            source,
            "private void NavigateTo(Type? page, object? param = null, NavigationTransitionInfo? infoOverride = null)",
            "page.Name is not nameof(SettingPage) && !CurrentGameFeatureConfig.SupportedPages.Contains(page.Name)",
            "Main navigation must reject unsupported game feature pages, including messenger-driven HoYo-only navigation.");
        AssertMethodContains(
            source,
            "private void OnMainViewNavigateMessageReceived(object _, MainViewNavigateMessage message)",
            "NavigateTo(message.Page)",
            "Messenger navigation must still route through the central feature gate.");
        AssertMethodContainsBefore(
            source,
            "private void OnBH3GlobalGameServerChanged(object _, BH3GlobalGameServerChangedMessage message)",
            "CurrentGameId = gameId",
            "GameId.IsSupportedHoYoPlayGameId(gameId)",
            "BH3 global server changes must reject invalid server ids before navigation state is mutated.");
        AssertMethodContainsBefore(
            source,
            "private void OnBH3GlobalGameServerChanged(object _, BH3GlobalGameServerChangedMessage message)",
            "NavigateTo(typeof(GameLauncherPage), CurrentGameId",
            "GameId.IsSupportedHoYoPlayGameId(gameId)",
            "BH3 global server changes must reject invalid server ids before navigating.");
        AssertMethodContains(
            source,
            "private static GameId? NormalizeNavigationGameId(GameId? gameId)",
            "return GameId.NormalizeHoYoPlayGameId(gameId);",
            "Main navigation GameId normalization should use the shared HoYoPlay identity helper.");
    }

    private static void AssertPageBaseNavigationIdentityBoundaries()
    {
        string source = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Frameworks", "PageBase.cs"));

        AssertMethodContains(
            source,
            "protected override void OnNavigatedTo(NavigationEventArgs e)",
            "CurrentGameId = GameId.NormalizeHoYoPlayGameId(id);",
            "PageBase must normalize GameId navigation parameters before exposing CurrentGameId to page code.");
        AssertMethodDoesNotContain(
            source,
            "protected override void OnNavigatedTo(NavigationEventArgs e)",
            "CurrentGameId = id;",
            "PageBase must not trust arbitrary navigation GameId values.");
    }

    private static void AssertHypergryphSelfQueryBoundaries()
    {
        string mainViewSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "ViewHost", "MainView.xaml.cs"));
        string selfQueryPageSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "SelfQuery", "SelfQueryPage.xaml.cs"));
        string selfQueryServiceSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "SelfQuery", "SelfQueryService.cs"));

        AssertContains(
            "NavigationViewItem_SelfQuery.Visibility = CurrentGameFeatureConfig.SupportedPages.Contains(nameof(SelfQueryPage)).ToVisibility();",
            mainViewSource,
            "SelfQuery navigation must stay bound to the per-game SupportedPages gate.");
        AssertMethodContains(
            mainViewSource,
            "private void NavigateTo(Type? page, object? param = null, NavigationTransitionInfo? infoOverride = null)",
            "page.Name is not nameof(SettingPage) && !CurrentGameFeatureConfig.SupportedPages.Contains(page.Name)",
            "SelfQuery navigation must route through the central feature gate before the page can initialize HoYo services.");

        AssertContains(
            "CurrentGameBiz.ToGame() == GameBiz.hk4e",
            selfQueryPageSource,
            "SelfQuery page should remain explicitly scoped to supported HoYo game families.");
        AssertContains(
            "CurrentGameBiz.ToGame() == GameBiz.hkrpg",
            selfQueryPageSource,
            "SelfQuery page should remain explicitly scoped to supported HoYo game families.");
        AssertContains(
            "CurrentGameBiz.ToGame() == GameBiz.nap",
            selfQueryPageSource,
            "SelfQuery page should remain explicitly scoped to supported HoYo game families.");
        AssertContains(
            "private bool IsSelfQueryPageSupported => GameFeatureConfig.FromGameBiz(CurrentGameBiz).SupportedPages.Contains(nameof(SelfQueryPage));",
            selfQueryPageSource,
            "SelfQuery page must have a local feature gate instead of relying only on main navigation visibility.");
        AssertMethodContains(
            selfQueryPageSource,
            "private bool EnsureSelfQueryPageSupported(bool navigateBack = false)",
            "if (IsSelfQueryPageSupported)",
            "SelfQuery page support guard must use the local feature gate.");
        AssertMethodContains(
            selfQueryPageSource,
            "private bool EnsureSelfQueryPageSupported(bool navigateBack = false)",
            "WeakReferenceMessenger.Default.Send(new MainViewNavigateMessage(typeof(GameLauncherPage)))",
            "Unsupported direct SelfQueryPage navigation must return to the local launcher page.");
        AssertMethodContainsBefore(
            selfQueryPageSource,
            "protected override void OnNavigatedTo(NavigationEventArgs e)",
            "CurrentGameBiz.Game == GameBiz.hk4e",
            "if (!EnsureSelfQueryPageSupported(navigateBack: true))",
            "SelfQuery page navigation must reject unsupported GameBiz before showing HoYo query families.");
        AssertMethodContainsBefore(
            selfQueryPageSource,
            "protected override async void OnLoaded()",
            "LoadUidList()",
            "if (!EnsureSelfQueryPageSupported(navigateBack: true))",
            "SelfQuery page load must reject unsupported GameBiz before loading HoYo SelfQuery UID state.");
        AssertMethodContainsBefore(
            selfQueryPageSource,
            "private void LoadUidList()",
            "_selfQueryService.GetGenshinUids(CurrentGameBiz)",
            "if (!EnsureSelfQueryPageSupported())",
            "SelfQuery page UID loading must re-check support before reading HoYo SelfQuery data.");
        AssertMethodContainsBefore(
            selfQueryPageSource,
            "private async Task<bool> InputURLAsync()",
            "_selfQueryService.InitializeAsync(textBox.Text, CurrentGameBiz)",
            "if (!EnsureSelfQueryPageSupported())",
            "SelfQuery page URL input must re-check support before initializing HoYo SelfQuery.");
        AssertMethodContainsBefore(
            selfQueryPageSource,
            "private async void Button_UpdateSelfQueryItems_Click(object sender, RoutedEventArgs e)",
            "UpdateGenshinQueryItemsAsync(stats",
            "if (!EnsureSelfQueryPageSupported())",
            "SelfQuery page update button must re-check support before updating HoYo SelfQuery data.");
        AssertMethodContainsBefore(
            selfQueryPageSource,
            "private async Task UpdateAllQueryItemsAsync()",
            "UpdateGenshinQueryItemsAsync(stats",
            "if (!EnsureSelfQueryPageSupported())",
            "SelfQuery page update-all command must re-check support before updating HoYo SelfQuery data.");
        AssertDoesNotContain(
            "GameBiz.arknights",
            selfQueryPageSource,
            "SelfQuery page must not add Hypergryph Arknights branches without a separate official SelfQuery contract.");
        AssertDoesNotContain(
            "GameBiz.endfield",
            selfQueryPageSource,
            "SelfQuery page must not add Endfield branches without a separate official SelfQuery contract.");

        AssertMethodContains(
            selfQueryServiceSource,
            "private static void EnsureSelfQuerySupported(GameBiz gameBiz)",
            "GameFeatureConfig.FromGameBiz(gameBiz).SupportedPages.Contains(nameof(SelfQueryPage))",
            "SelfQuery service must use the per-game SupportedPages gate.");
        AssertMethodContainsBefore(
            selfQueryServiceSource,
            "public async Task<SelfQueryUserInfo> InitializeAsync(string url, GameBiz gameBiz)",
            "_selfQueryClient.InitializeAsync(url, gameBiz)",
            "EnsureSelfQuerySupported(gameBiz)",
            "SelfQuery service must reject unsupported games before calling the HoYo SelfQuery client.");
        AssertMethodContainsBefore(
            selfQueryServiceSource,
            "public List<long> GetGenshinUids(GameBiz gameBiz)",
            "DatabaseService.CreateConnection()",
            "EnsureSelfQueryGame(gameBiz, GameBiz.hk4e)",
            "SelfQuery service must reject unsupported games before reading HoYo SelfQuery UID state.");
        AssertMethodContainsBefore(
            selfQueryServiceSource,
            "public async Task<(long Add, long Sub)> UpdateGenshinQueryItemsAsync(GameBiz gameBiz, GenshinQueryType type",
            "_selfQueryClient.GetGenshinQueryItemsAsync(type, endId, cancellationToken)",
            "EnsureSelfQueryInitialized(gameBiz, GameBiz.hk4e)",
            "SelfQuery service must reject unsupported games before calling HoYo Genshin SelfQuery APIs.");
        AssertMethodContainsBefore(
            selfQueryServiceSource,
            "public async Task<(long Add, long Sub)> UpdateStarRailQueryItemsAsync(GameBiz gameBiz, StarRailQueryType type",
            "_selfQueryClient.GetStarRailQueryItemsAsync(type, endId, 20, null, null, cancellationToken)",
            "EnsureSelfQueryInitialized(gameBiz, GameBiz.hkrpg)",
            "SelfQuery service must reject unsupported games before calling HoYo Star Rail SelfQuery APIs.");
        AssertMethodContainsBefore(
            selfQueryServiceSource,
            "public async Task<(long Add, long Sub)> UpdateZZZQueryItemsAsync(GameBiz gameBiz, ZZZQueryType type",
            "_selfQueryClient.GetZZZQueryItemsAsync(type, endId, 20, null, null, cancellationToken)",
            "EnsureSelfQueryInitialized(gameBiz, GameBiz.nap)",
            "SelfQuery service must reject unsupported games before calling HoYo ZZZ SelfQuery APIs.");

        LoadStarwardAssembly();
        Type serviceType = AssertNotNull(
            Type.GetType("Starward.Features.SelfQuery.SelfQueryService, Starward", throwOnError: false),
            "SelfQueryService type should be available.");
        object service = CreateSelfQueryService(serviceType);
        foreach (GameBiz gameBiz in KnownHypergryphGames)
        {
            AssertThrowsWithMessage(
                () => AwaitReflectedTask(InvokeInstance(
                    service,
                    "InitializeAsync",
                    [typeof(string), typeof(GameBiz)],
                    $"https://webstatic.mihoyo.com/csc-service-center-fe/index.html?game_biz={gameBiz}",
                    gameBiz)),
                "SelfQuery is not supported",
                $"{gameBiz} SelfQuery service initialization must fail before any HoYo SelfQuery client call.");
            AssertThrowsWithMessage(
                () => InvokeInstance(service, "EnsureInitialized", gameBiz),
                "SelfQuery is not supported",
                $"{gameBiz} SelfQuery service state check must fail before reusing HoYo SelfQuery client state.");
            AssertThrowsWithMessage(
                () => InvokeInstance(service, "GetGenshinUids", gameBiz),
                "SelfQuery is not supported",
                $"{gameBiz} must not read HoYo Genshin SelfQuery UID state.");
            AssertThrowsWithMessage(
                () => InvokeInstance(service, "GetStarRailUids", gameBiz),
                "SelfQuery is not supported",
                $"{gameBiz} must not read HoYo Star Rail SelfQuery UID state.");
            AssertThrowsWithMessage(
                () => InvokeInstance(service, "GetZZZUids", gameBiz),
                "SelfQuery is not supported",
                $"{gameBiz} must not read HoYo ZZZ SelfQuery UID state.");
            AssertThrowsWithMessage(
                () => InvokeInstance(service, "GetGenshinQueryItemsNumSum", gameBiz, 1L, GenshinQueryType.Crystal),
                "SelfQuery is not supported",
                $"{gameBiz} must not read HoYo Genshin SelfQuery stats.");
            AssertThrowsWithMessage(
                () => InvokeInstance(service, "GetStarRailQueryItemsNumSum", gameBiz, 1L, StarRailQueryType.Stellar),
                "SelfQuery is not supported",
                $"{gameBiz} must not read HoYo Star Rail SelfQuery stats.");
            AssertThrowsWithMessage(
                () => InvokeInstance(service, "GetZZZQueryItemsNumSum", gameBiz, 1L, ZZZQueryType.Ploychrome),
                "SelfQuery is not supported",
                $"{gameBiz} must not read HoYo ZZZ SelfQuery stats.");
            AssertThrowsWithMessage(
                () => AwaitReflectedTask(InvokeInstance(
                    service,
                    "UpdateGenshinQueryItemsAsync",
                    [typeof(GameBiz), typeof(GenshinQueryType), typeof(IProgress<int>), typeof(bool), typeof(CancellationToken)],
                    gameBiz,
                    GenshinQueryType.Crystal,
                    new Progress<int>(),
                    false,
                    CancellationToken.None)),
                "SelfQuery is not supported",
                $"{gameBiz} must not call HoYo Genshin SelfQuery update APIs.");
            AssertThrowsWithMessage(
                () => AwaitReflectedTask(InvokeInstance(
                    service,
                    "UpdateStarRailQueryItemsAsync",
                    [typeof(GameBiz), typeof(StarRailQueryType), typeof(IProgress<int>), typeof(bool), typeof(CancellationToken)],
                    gameBiz,
                    StarRailQueryType.Stellar,
                    new Progress<int>(),
                    false,
                    CancellationToken.None)),
                "SelfQuery is not supported",
                $"{gameBiz} must not call HoYo Star Rail SelfQuery update APIs.");
            AssertThrowsWithMessage(
                () => AwaitReflectedTask(InvokeInstance(
                    service,
                    "UpdateZZZQueryItemsAsync",
                    [typeof(GameBiz), typeof(ZZZQueryType), typeof(IProgress<int>), typeof(bool), typeof(CancellationToken)],
                    gameBiz,
                    ZZZQueryType.Ploychrome,
                    new Progress<int>(),
                    false,
                    CancellationToken.None)),
                "SelfQuery is not supported",
                $"{gameBiz} must not call HoYo ZZZ SelfQuery update APIs.");

            var client = new SelfQueryClient(new HttpClient(new ThrowIfUsedHttpMessageHandler()));
            AssertThrows<ArgumentException>(
                () => client.InitializeAsync($"https://webstatic.mihoyo.com/csc-service-center-fe/index.html?game_biz={gameBiz}", gameBiz).GetAwaiter().GetResult(),
                $"{gameBiz} SelfQuery initialization must fail before any HoYo SelfQuery HTTP request.");
        }
    }


    private static void AssertHypergryphLauncherHoYoOnlyUiBoundaries()
    {
        string xaml = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameLauncher", "GameLauncherPage.xaml"));
        string source = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameLauncher", "GameLauncherPage.xaml.cs"));

        string cloudGameButton = GetXamlElement(xaml, "<sfc:CloudGameButton", "/>");
        AssertContains(
            "CurrentGameId=\"{x:Bind CurrentHoYoPlayGameId}\"",
            cloudGameButton,
            "Cloud game launcher button must stay bound to the verified current HoYoPlay GameId, not stale or GameBiz-only values.");
        AssertContains(
            "Visibility=\"Collapsed\"",
            cloudGameButton,
            "Cloud game launcher button must remain hidden by default and be enabled only from feature config.");

        string dailyNoteButton = GetXamlElement(xaml, "<sfgd:DailyNoteButton", "/>");
        AssertContains(
            "CurrentGameId=\"{x:Bind CurrentHoYoPlayGameId}\"",
            dailyNoteButton,
            "Daily note launcher button must stay bound to the verified current HoYoPlay GameId, not stale or GameBiz-only values.");
        AssertContains(
            "Visibility=\"{x:Bind CurrentHoYoPlayGameId, Converter={StaticResource ObjectToVisibilityConverter}}\"",
            dailyNoteButton,
            "Daily note launcher button must stay hidden when the selected game has no verified current HoYoPlay GameId.");

        string authLoginButton = GetXamlElement(xaml, "<local:GameAuthLoginButton", "/>");
        AssertContains(
            "CurrentGameId=\"{x:Bind CurrentHoYoPlayGameId}\"",
            authLoginButton,
            "Game auth login button must stay bound to the verified current HoYoPlay GameId, not stale or GameBiz-only values.");
        AssertContains(
            "Visibility=\"{x:Bind CurrentHoYoPlayGameId, Converter={StaticResource ObjectToVisibilityConverter}}\"",
            authLoginButton,
            "Game auth login button must stay hidden when the selected game has no verified current HoYoPlay GameId.");

        AssertContains(
            "CurrentGameId=\"{x:Bind CurrentHoYoPlayGameId}\"",
            GetXamlElement(xaml, "<local:GameBannerAndPost", "/>"),
            "Launcher banner/feed control must receive only the verified current HoYoPlay GameId.");

        AssertMethodContains(
            source,
            "private GameId? CurrentHoYoPlayGameId",
            "CurrentGameId.GameBiz == CurrentGameBiz",
            "Launcher page must reject stale or mismatched GameId values before using HoYoPlay-only paths.");
        AssertMethodContains(
            source,
            "private GameId? CurrentHoYoPlayGameId",
            "GameId.IsSupportedHoYoPlayGameId(CurrentGameId)",
            "Launcher page must accept only verified HoYoPlay GameIds before using HoYoPlay-only paths.");

        AssertMethodContainsBefore(
            source,
            "private void InitializeGameFeature()",
            "Button_CloudGame.Visibility = Microsoft.UI.Xaml.Visibility.Visible",
            "Button_CloudGame.Visibility = Microsoft.UI.Xaml.Visibility.Collapsed",
            "Cloud game visibility must reset to hidden before applying per-game capability gates.");
        AssertMethodContainsBefore(
            source,
            "private void InitializeGameFeature()",
            "Button_CloudGame.Visibility = Microsoft.UI.Xaml.Visibility.Visible",
            "if (feature.SupportCloudGame)",
            "Cloud game visibility must be enabled only through GameFeatureConfig.SupportCloudGame.");
        AssertMethodContainsBefore(
            source,
            "private void InitializeGameFeature()",
            "EnableGameAccountSwitcher = true",
            "EnableGameAccountSwitcher = false",
            "Game account switcher visibility must reset to disabled before applying per-game capability gates.");
        AssertMethodContainsBefore(
            source,
            "private void InitializeGameFeature()",
            "EnableGameAccountSwitcher = true",
            "feature.SupportGameAccountSwitcher && AppConfig.EnableGameAccountSwitcher",
            "Game account switcher visibility must be enabled only through GameFeatureConfig.SupportGameAccountSwitcher.");
        AssertMethodContainsBefore(
            source,
            "private void CheckCloudGame()",
            "CloudGameService.GetCloudGameProcess(currentGameId)",
            "if (currentGameId is null)",
            "Cloud game process detection must return before HoYo-only process lookup when verified GameId is absent.");
        AssertMethodContainsBefore(
            source,
            "private void CheckCloudGame()",
            "CloudGameService.GetCloudGameProcess(currentGameId)",
            "!GameFeatureConfig.FromGameId(currentGameId).SupportCloudGame",
            "Cloud game process detection must be gated by GameFeatureConfig.SupportCloudGame.");

        string cloudGameSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "CloudGame", "CloudGameButton.xaml.cs"));
        AssertMethodContains(
            cloudGameSource,
            "private void ClearCloudGameState()",
            "ExePath = null",
            "Cloud game control must be able to clear stale executable state when the selected game is unsupported.");
        AssertMethodContains(
            cloudGameSource,
            "private void ClearCloudGameState()",
            "RunningProcessInfo = null",
            "Cloud game control must clear stale process display state when the selected game is unsupported.");
        AssertMethodContains(
            cloudGameSource,
            "private bool IsCloudGameSupported",
            "GameId.IsSupportedHoYoPlayGameId(CurrentGameId)",
            "Cloud game control support must require a verified HoYoPlay GameId before reading HoYo cloud state.");
        AssertMethodContains(
            cloudGameSource,
            "private bool IsCloudGameSupported",
            "GameFeatureConfig.FromGameId(CurrentGameId).SupportCloudGame",
            "Cloud game control support must still require the cloud-game feature flag.");
        AssertMethodContainsBefore(
            cloudGameSource,
            "private void Flyout_Opened(object sender, object e)",
            "CurrentGameId?.GameBiz == GameBiz.hk4e_cn",
            "if (!IsCloudGameSupported)",
            "Cloud game flyout must re-check SupportCloudGame before reading HoYo cloud registry state.");
        AssertMethodContainsBefore(
            cloudGameSource,
            "private async Task StartGameAsync()",
            "File.Exists(ExePath)",
            "if (!IsCloudGameSupported)",
            "Cloud game start command must re-check SupportCloudGame instead of relying only on launcher-page visibility.");
        AssertMethodContainsBefore(
            cloudGameSource,
            "private async Task InstallGameAsync()",
            "https://ys.mihoyo.com/cloud/#/download",
            "if (!IsCloudGameSupported)",
            "Cloud game install command must re-check SupportCloudGame before opening HoYo cloud download links.");

        string accountSwitcherSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameAccount", "GameAccountSwitcher.xaml.cs"));
        AssertMethodContains(
            accountSwitcherSource,
            "private void ClearGameAccountState()",
            "CanChangeGameAccount = false",
            "Game account switcher must be able to clear stale HoYo account state when unsupported.");
        AssertMethodContains(
            accountSwitcherSource,
            "private void ClearGameAccountState()",
            "ClearGameAccountSuggestions();",
            "Game account switcher state cleanup must also clear stale UID suggestions.");
        AssertMethodContains(
            accountSwitcherSource,
            "private void ClearGameAccountSuggestions()",
            "AutoSuggestBox_Uid.ItemsSource = null",
            "Game account suggestion cleanup must drop stale UID suggestion rows.");
        AssertMethodContains(
            accountSwitcherSource,
            "private void ClearGameAccountSuggestions()",
            "AutoSuggestBox_Uid.IsSuggestionListOpen = false",
            "Game account suggestion cleanup must close the stale UID suggestion flyout.");
        AssertMethodContains(
            accountSwitcherSource,
            "private void GameAccountSwitcher_Unloaded(object sender, RoutedEventArgs e)",
            "ClearGameAccountState();",
            "Game account switcher unload must clear stale HoYo account state and command enablement consistently.");
        AssertMethodContainsBefore(
            accountSwitcherSource,
            "public void UpdateGameAccount()",
            "_gameAccountService.GetGameAccounts(CurrentGameBiz)",
            "if (!IsGameAccountSwitcherSupported)",
            "Game account switcher loading must re-check SupportGameAccountSwitcher before reading HoYo registry account state.");
        AssertMethodContainsBefore(
            accountSwitcherSource,
            "private void ChangeGameAccount()",
            "_gameAccountService.ChangeGameAccount(SelectGameAccount)",
            "if (!IsGameAccountSwitcherSupported)",
            "Game account switch command must re-check SupportGameAccountSwitcher before writing HoYo registry account state.");
        AssertMethodContainsBefore(
            accountSwitcherSource,
            "private async Task SaveGameAccountAsync()",
            "_gameAccountService.SaveGameAccount(SelectGameAccount)",
            "if (!IsGameAccountSwitcherSupported)",
            "Game account save command must re-check SupportGameAccountSwitcher before persisting HoYo account blobs.");
        AssertMethodContainsBefore(
            accountSwitcherSource,
            "private void DeleteGameAccount()",
            "_gameAccountService.DeleteGameAccount(SelectGameAccount)",
            "if (!IsGameAccountSwitcherSupported)",
            "Game account delete command must re-check SupportGameAccountSwitcher before changing saved HoYo account blobs.");
        AssertMethodContainsBefore(
            accountSwitcherSource,
            "private void AutoSuggestBox_Uid_GotFocus(object sender, RoutedEventArgs e)",
            "_gameAccountService.GetSuggestionUids(CurrentGameBiz)",
            "if (!IsGameAccountSwitcherSupported)",
            "Game account UID suggestions must re-check SupportGameAccountSwitcher before reading HoYo registry account state.");
        AssertMethodContainsBefore(
            accountSwitcherSource,
            "private void AutoSuggestBox_Uid_GotFocus(object sender, RoutedEventArgs e)",
            "return;",
            "ClearGameAccountSuggestions();",
            "Game account UID suggestions must clear stale HoYo UID rows when unsupported.");

        string dailyNoteSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameRecord", "DailyNote", "DailyNoteButton.xaml.cs"));
        AssertMethodContains(
            dailyNoteSource,
            "private void ClearDailyNoteState()",
            "this.Visibility = Visibility.Collapsed",
            "Daily note control must be able to hide itself and clear stale HoYo daily-note state.");
        AssertMethodContains(
            dailyNoteSource,
            "private void ClearDailyNoteState()",
            "ErrorMessage = null",
            "Daily note control must clear stale HoYo daily-note error state when unsupported.");
        AssertMethodContains(
            dailyNoteSource,
            "private bool IsDailyNoteSupported",
            "GameId.IsSupportedHoYoPlayGameId(CurrentGameId)",
            "Daily note control support must require a verified HoYoPlay GameId before reading HoYo game-record state.");
        AssertMethodContains(
            dailyNoteSource,
            "private bool IsDailyNoteSupported",
            "GameFeatureConfig.FromGameId(CurrentGameId).SupportDailyNote",
            "Daily note control support must still require the daily-note feature flag.");
        AssertMethodContainsBefore(
            dailyNoteSource,
            "private void Button_DailyNote_Loaded(object sender, RoutedEventArgs e)",
            "return;",
            "ClearDailyNoteState();",
            "Daily note load must clear stale HoYo state when no HoYoPlay GameId is available.");
        AssertMethodContainsBefore(
            dailyNoteSource,
            "private void Button_DailyNote_Loaded(object sender, RoutedEventArgs e)",
            "RefreshDailyNoteCommand.Execute(false)",
            "if (!IsDailyNoteSupported)",
            "Daily note load must re-check verified HoYoPlay identity and SupportDailyNote before refreshing HoYo game-record state.");
        AssertMethodContainsBefore(
            dailyNoteSource,
            "private void Button_DailyNote_Loaded(object sender, RoutedEventArgs e)",
            "return;",
            "ClearDailyNoteState();",
            "Daily note load must clear stale HoYo state when SupportDailyNote is false.");
        AssertMethodContains(
            dailyNoteSource,
            "private void Button_DailyNote_Unloaded(object sender, RoutedEventArgs e)",
            "ClearDailyNoteState();",
            "Daily note unload must clear stale HoYo daily-note state.");
        AssertMethodContainsBefore(
            dailyNoteSource,
            "private async Task RefreshDailyNoteAsync(bool? forceUpdate)",
            "_gameRecordService.GetLastSelectGameRecordRoleOrTheFirstOne(gameBiz)",
            "if (!IsDailyNoteSupported)",
            "Daily note refresh command must re-check verified HoYoPlay identity and SupportDailyNote before reading HoYo game-record roles.");
        AssertMethodContainsBefore(
            dailyNoteSource,
            "private async Task RefreshDailyNoteAsync(bool? forceUpdate)",
            "return;",
            "ClearDailyNoteState();",
            "Daily note refresh must clear stale HoYo state when called without a HoYoPlay GameId or daily-note support.");

        string authLoginSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameLauncher", "GameAuthLoginButton.xaml.cs"));
        string authLoginServiceSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameLauncher", "GameAuthLoginService.cs"));
        AssertMethodContains(
            authLoginSource,
            "private void ClearGameAuthLoginState()",
            "HyperionAid = null",
            "Auth-login control must clear stale HoYo Hyperion aid state when unsupported.");
        AssertMethodContains(
            authLoginSource,
            "private void ClearGameAuthLoginState()",
            "this.Visibility = Visibility.Collapsed",
            "Auth-login control must hide itself when unsupported instead of relying only on parent visibility.");
        AssertMethodContains(
            authLoginSource,
            "private bool IsGameAuthLoginSupported",
            "GameId.IsSupportedHoYoPlayGameId(CurrentGameId)",
            "Auth-login control support must require a verified HoYoPlay GameId before reading HoYo account state.");
        AssertMethodContains(
            authLoginSource,
            "private bool IsGameAuthLoginSupported",
            "GameFeatureConfig.FromGameId(CurrentGameId).SupportGameAccountSwitcher",
            "Auth-login control support must still require the account-switcher feature flag.");
        AssertMethodContainsBefore(
            authLoginSource,
            "private async Task InitializeGameAuthLoginAsync()",
            "return;",
            "ClearGameAuthLoginState();",
            "Auth-login initialization must clear stale HoYo auth state when no supported CN HoYoPlay GameId is available.");
        AssertMethodContainsBefore(
            authLoginSource,
            "private async Task InitializeGameAuthLoginAsync()",
            "_gameAuthLoginService.GetHyperionAidAsync(currentGameId!)",
            "if (!IsGameAuthLoginSupported)",
            "Game auth-login command must re-check verified HoYoPlay identity and account capability before using HoYo auth-ticket services.");
        AssertMethodContainsBefore(
            authLoginServiceSource,
            "public async Task<long?> GetHyperionAidAsync(GameId gameId, CancellationToken cancellationToken = default)",
            "return await EnsureHyperionAidAsync(gameId, cancellationToken);",
            "if (!IsGameAuthLoginSupported(gameId))",
            "Game auth-login service must reject unsupported games before verifying HoYo stoken state.");
        AssertMethodContainsBefore(
            authLoginServiceSource,
            "private async Task VerifyStokenAsync(GameId gameId, CancellationToken cancellationToken = default)",
            "AppConfig.GetService<GameRecordService>().UpdateDeviceFpAsync(gameId.GameBiz",
            "if (string.IsNullOrWhiteSpace(AppConfig.stoken) || string.IsNullOrWhiteSpace(AppConfig.mid))",
            "Auth-login stoken verification must carry the supported HoYo GameBiz into device-fingerprint refresh.");
        AssertMethodContainsBefore(
            authLoginSource,
            "private async Task InitializeGameAuthLoginAsync()",
            "return;",
            "ClearGameAuthLoginState();",
            "Auth-login initialization must clear stale HoYo auth state when credentials are absent.");
        AssertMethodContainsBefore(
            authLoginServiceSource,
            "public async Task<string?> CreateAuthTicketByGameBiz(GameId gameId)",
            "EnsureHyperionAidAsync(gameId, cancellationToken)",
            "if (!IsGameAuthLoginSupported(gameId))",
            "Game auth-login service must reject unsupported games before using HoYo auth-ticket account state.");
        AssertMethodContains(
            authLoginServiceSource,
            "private static bool IsGameAuthLoginSupported(GameId gameId)",
            "GameId.IsSupportedHoYoPlayGameId(gameId)",
            "Game auth-login service support must reject forged or non-HoYoPlay GameIds before any HoYo auth-ticket account state.");
    }

    private static void AssertHypergryphHoYoOnlyServiceDirectCallBoundaries()
    {
        LoadStarwardAssembly();

        Type authLoginServiceType = AssertNotNull(
            Type.GetType("Starward.Features.GameLauncher.GameAuthLoginService, Starward", throwOnError: false),
            "GameAuthLoginService type should be available.");
        object authLoginService = CreateGameAuthLoginService(authLoginServiceType);
        var gameNoticeClient = new GameNoticeClient(new HttpClient(new ThrowIfUsedHttpMessageHandler()));

        Type noticeServiceType = AssertNotNull(
            Type.GetType("Starward.Features.GameLauncher.GameNoticeService, Starward", throwOnError: false),
            "GameNoticeService type should be available.");
        object noticeService = CreateGameNoticeService(noticeServiceType);

        Type cloudGameServiceType = AssertNotNull(
            Type.GetType("Starward.Features.CloudGame.CloudGameService, Starward", throwOnError: false),
            "CloudGameService type should be available.");
        MethodInfo getCloudGameProcessMethod = AssertNotNull(
            cloudGameServiceType.GetMethod("GetCloudGameProcess", BindingFlags.Public | BindingFlags.Static),
            "CloudGameService.GetCloudGameProcess should be available.");
        string cloudGameServiceSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "CloudGame", "CloudGameService.cs"));
        AssertMethodContainsBefore(
            cloudGameServiceSource,
            "public static Process? GetCloudGameProcess(GameId gameId)",
            "string? exeName = gameId.GameBiz.Value switch",
            "if (!GameId.IsSupportedHoYoPlayGameId(gameId))",
            "Cloud-game process service must reject forged or non-HoYoPlay GameIds before mapping HoYo process names.");

        foreach (GameBiz gameBiz in KnownHypergryphGames)
        {
            var fakeGameId = new GameId { GameBiz = gameBiz, Id = gameBiz.Value };
            AssertNull(
                InvokeReflectedTaskResult<long?>(authLoginService, "GetHyperionAidAsync", [typeof(GameId), typeof(CancellationToken)], fakeGameId, CancellationToken.None),
                $"{gameBiz} auth-login aid service must return null before HoYo stoken verification HTTP.");
            AssertNull(
                InvokeReflectedTaskResult<string?>(authLoginService, "CreateAuthTicketByGameBiz", fakeGameId),
                $"{gameBiz} auth-ticket service must return null before HoYo account/auth HTTP.");
            AssertEqual(
                "",
                InvokeString(noticeService, "GetGameNoticeUrl", gameBiz),
                $"{gameBiz} HoYo notice URL service must return empty before reading HoYo UID state.");
            AssertFalse(
                InvokeReflectedTaskResult<bool>(noticeService, "IsNoticeAlertAsync", gameBiz, CancellationToken.None),
                $"{gameBiz} HoYo notice red-dot service must return false before HoYo notice HTTP.");
            AssertThrows<NotSupportedException>(
                () => GameNoticeClient.GetGameNoticeUrl(gameBiz, 100000000, "zh-cn"),
                $"{gameBiz} core HoYo notice URL builder must reject unsupported GameBiz.");
            AssertThrows<NotSupportedException>(
                () => gameNoticeClient.IsNoticeAlertAsync(gameBiz, 100000000, "zh-cn", CancellationToken.None).GetAwaiter().GetResult(),
                $"{gameBiz} core HoYo notice red-dot client must reject before HTTP.");
            AssertNull(
                getCloudGameProcessMethod.Invoke(null, [fakeGameId]),
                $"{gameBiz} cloud-game process lookup must not infer a HoYo cloud process.");
        }
    }

    private static void AssertHypergryphGameAccountServiceBoundaries()
    {
        LoadStarwardAssembly();
        Type serviceType = AssertNotNull(
            Type.GetType("Starward.Features.GameAccount.GameAccountService, Starward", throwOnError: false),
            "GameAccountService type should be available.");
        Type accountType = AssertNotNull(
            Type.GetType("Starward.Features.GameAccount.GameAccount, Starward", throwOnError: false),
            "GameAccount type should be available.");
        object service = CreateGameAccountService(serviceType);

        string source = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameAccount", "GameAccountService.cs"));
        AssertMethodContainsBefore(
            source,
            "public GameAccount? GetGameAccountFromRegistry(GameBiz biz)",
            "biz.GetGameRegistryKey()",
            "EnsureGameAccountSwitcherSupported(biz)",
            "Game account registry reads must reject unsupported GameBiz before resolving HoYo registry keys.");
        AssertMethodContainsBefore(
            source,
            "public List<GameAccount> GetGameAccounts(GameBiz biz)",
            "GetGameAccountsFromDatabase(biz)",
            "EnsureGameAccountSwitcherSupported(biz)",
            "Game account list loading must reject unsupported GameBiz before database or registry account reads.");
        AssertMethodContainsBefore(
            source,
            "public void ChangeGameAccount(GameAccount account)",
            "Registry.SetValue(key, keyName, account.Value)",
            "EnsureGameAccountSwitcherSupported(account.GameBiz)",
            "Game account switching must reject unsupported GameBiz before writing HoYo registry account blobs.");

        foreach (GameBiz gameBiz in KnownHypergryphGames)
        {
            AssertThrowsWithMessage(
                () => InvokeInstance(service, "GetGameAccountFromRegistry", gameBiz),
                "not supported",
                $"{gameBiz} must not read HoYo account registry state through GameAccountService.");
            AssertThrowsWithMessage(
                () => InvokeInstance(service, "GetGameAccounts", gameBiz),
                "not supported",
                $"{gameBiz} must not read HoYo account database/registry state through GameAccountService.");
            AssertThrowsWithMessage(
                () => AssertObjectList(InvokeInstance(service, "GetGameAccountsFromDatabase", gameBiz), "Game account database query should return an enumerable."),
                "not supported",
                $"{gameBiz} must not enumerate HoYo account database state through GameAccountService.");
            AssertThrowsWithMessage(
                () => InvokeInstance(service, "GetSuggestionUids", gameBiz),
                "not supported",
                $"{gameBiz} must not read HoYo account UID suggestions through GameAccountService.");

            object account = CreateGameAccount(accountType, gameBiz);
            AssertThrowsWithMessage(
                () => InvokeInstance(service, "SaveGameAccount", account),
                "not supported",
                $"{gameBiz} must not persist unsupported HoYo account blobs through GameAccountService.");
            AssertThrowsWithMessage(
                () => InvokeInstance(service, "DeleteGameAccount", account),
                "not supported",
                $"{gameBiz} must not delete unsupported HoYo account blobs through GameAccountService.");
            AssertThrowsWithMessage(
                () => InvokeInstance(service, "ChangeGameAccount", account),
                "not supported",
                $"{gameBiz} must not write HoYo account registry state through GameAccountService.");
        }
    }

    private static void AssertHypergryphGameRecordServiceBoundaries()
    {
        LoadStarwardAssembly();
        Type serviceType = AssertNotNull(
            Type.GetType("Starward.Features.GameRecord.GameRecordService, Starward", throwOnError: false),
            "GameRecordService type should be available.");
        object service = CreateGameRecordService(serviceType);

        string source = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameRecord", "GameRecordService.cs"));
        AssertContains(
            "SupportedPages.Contains(nameof(GameRecordPage))",
            source,
            "Game record service support must follow the same GameRecordPage capability gate as main navigation.");
        AssertMethodContainsBefore(
            source,
            "public async Task UpdateDeviceFpAsync(GameBiz gameBiz, bool forceUpdate = false, CancellationToken cancellationToken = default)",
            "if (IsHoyolab)",
            "EnsureGameRecordSupported(gameBiz)",
            "Device fingerprint refresh must reject unsupported GameBiz before touching HoYo device state.");
        AssertMethodContainsBefore(
            source,
            "public async Task<GameRecordUser> AddRecordUserAsync(GameBiz gameBiz, string cookie, CancellationToken cancellationToken = default)",
            "_gameRecordClient.GetGameRecordUserAsync(cookie, cancellationToken)",
            "EnsureGameRecordSupported(gameBiz)",
            "Game record user refresh must reject unsupported GameBiz before HoYo account HTTP calls.");
        AssertMethodContainsBefore(
            source,
            "public List<GameRecordUser> GetRecordUsers(GameBiz gameBiz)",
            "DatabaseService.CreateConnection()",
            "EnsureGameRecordSupported(gameBiz)",
            "Game record user loading must reject unsupported GameBiz before database reads.");
        AssertMethodContainsBefore(
            source,
            "public async Task<List<GameRecordRole>> AddGameRolesAsync(GameBiz gameBiz, string cookie, CancellationToken cancellationToken = default)",
            "_gameRecordClient.GetAllGameRolesAsync(cookie, cancellationToken)",
            "EnsureGameRecordSupported(gameBiz)",
            "Game record role refresh must reject unsupported GameBiz before HoYo role HTTP calls.");
        AssertMethodContainsBefore(
            source,
            "public async Task RefreshAllGameRolesInfoAsync(GameBiz gameBiz)",
            "GetRecordUsers(gameBiz)",
            "EnsureGameRecordSupported(gameBiz)",
            "Bulk game-record role refresh must reject unsupported GameBiz before reading HoYo account cookies.");
        AssertMethodContainsBefore(
            source,
            "public List<GameRecordRole> GetGameRoles(GameBiz gameBiz)",
            "DatabaseService.CreateConnection()",
            "EnsureGameRecordSupported(gameBiz)",
            "Game record role loading must reject unsupported GameBiz before database reads.");
        AssertMethodContainsBefore(
            source,
            "public void SetLastSelectGameRecordRole(GameBiz gameBiz, GameRecordRole role)",
            "DatabaseService.CreateConnection()",
            "EnsureGameRecordSupported(gameBiz)",
            "Game record role selection must reject unsupported GameBiz before setting writes.");
        AssertMethodContainsBefore(
            source,
            "public async Task<ZZZGachaRecordData> GetZZZGachaRecordAsync(GameRecordRole role",
            "_gameRecordClient.GetZZZGachaRecordAsync(role, gachaType, endId, language, cancellationToken)",
            "EnsureGameRecordSupported(role)",
            "ZZZ game-record gacha sync must reject unsupported roles before HoYo API calls.");
        AssertMethodContainsBefore(
            source,
            "public async Task<BH3DailyNote> GetBH3DailyNoteAsync(GameRecordRole role",
            "_memoryCache.TryGetValue(key, out BH3DailyNote? note)",
            "EnsureGameRecordSupported(role)",
            "Daily note service methods must reject unsupported roles before cache or HoYo API access.");

        MethodInfo[] roleMethods = serviceType
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(method => method.GetParameters().FirstOrDefault()?.ParameterType == typeof(GameRecordRole))
            .OrderBy(method => method.Name, StringComparer.Ordinal)
            .ToArray();
        AssertTrue(roleMethods.Length > 20, "GameRecordService role-bound public methods should be covered by this contract.");

        foreach (GameBiz gameBiz in KnownHypergryphGames)
        {
            GameRecordRole role = CreateGameRecordRole(gameBiz);
            AssertThrowsWithMessage(
                () => AwaitReflectedTask(InvokeInstance(service, "UpdateDeviceFpAsync", [typeof(GameBiz), typeof(bool), typeof(CancellationToken)], gameBiz, false, CancellationToken.None)),
                "not supported",
                $"{gameBiz} must not refresh HoYo device fingerprint through GameRecordService.");
            AssertThrowsWithMessage(
                () => AwaitReflectedTask(InvokeInstance(service, "AddRecordUserAsync", [typeof(GameBiz), typeof(string), typeof(CancellationToken)], gameBiz, "unsupported=1", CancellationToken.None)),
                "not supported",
                $"{gameBiz} must not refresh HoYo account user state through GameRecordService.");
            AssertThrowsWithMessage(
                () => InvokeInstance(service, "GetRecordUsers", gameBiz),
                "not supported",
                $"{gameBiz} must not read HoYo account user state through GameRecordService.");
            AssertThrowsWithMessage(
                () => AwaitReflectedTask(InvokeInstance(service, "AddGameRolesAsync", [typeof(GameBiz), typeof(string), typeof(CancellationToken)], gameBiz, "unsupported=1", CancellationToken.None)),
                "not supported",
                $"{gameBiz} must not refresh HoYo account roles through GameRecordService.");
            AssertThrowsWithMessage(
                () => AwaitReflectedTask(InvokeInstance(service, "RefreshAllGameRolesInfoAsync", [typeof(GameBiz)], gameBiz)),
                "not supported",
                $"{gameBiz} must not bulk-refresh HoYo account roles through GameRecordService.");
            AssertThrowsWithMessage(
                () => InvokeInstance(service, "GetGameRoles", gameBiz),
                "not supported",
                $"{gameBiz} must not read HoYo game-record roles through GameRecordService.");
            AssertThrowsWithMessage(
                () => InvokeInstance(service, "GetLastSelectGameRecordRoleOrTheFirstOne", gameBiz),
                "not supported",
                $"{gameBiz} must not read HoYo last-selected game-record role state.");
            AssertThrowsWithMessage(
                () => InvokeInstance(service, "SetLastSelectGameRecordRole", gameBiz, role),
                "not supported",
                $"{gameBiz} must not write HoYo last-selected game-record role state.");
            AssertThrowsWithMessage(
                () => InvokeInstance(service, "GetLastSelectGachaSyncRoleOrTheFirstOne", gameBiz),
                "not supported",
                $"{gameBiz} must not read HoYo gacha-sync role state.");
            AssertThrowsWithMessage(
                () => InvokeInstance(service, "SetLastSelectGachaSyncRole", gameBiz, role),
                "not supported",
                $"{gameBiz} must not write HoYo gacha-sync role state.");

            foreach (MethodInfo method in roleMethods)
            {
                object?[] args = CreateUnsupportedGameRecordRoleArguments(method, role);
                AssertThrowsWithMessage(
                    () => InvokeMaybeAwait(method, service, args),
                    "not supported",
                    $"{gameBiz} must not call HoYo game-record service method {method.Name} with an unsupported role.");
            }
        }
    }

    private static void AssertHypergryphGameRecordPageBoundaries()
    {
        string xamlSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameRecord", "GameRecordPage.xaml"));
        string pageSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameRecord", "GameRecordPage.xaml.cs"));
        string loginSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameRecord", "LoginPage.xaml.cs"));
        string bbsWebBridgeSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameRecord", "BBSWebBridge.xaml.cs"));
        string battleChronicleWindowSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameRecord", "BattleChronicleWindow.xaml.cs"));

        string updateDeviceInfoItem = GetXamlElement(xamlSource, "<NavigationViewItem x:Name=\"NavigationViewItem_UpdateDeviceInfo\"", ">");
        AssertContains(
            "Visibility=\"Collapsed\"",
            updateDeviceInfoItem,
            "GameRecordPage device fingerprint entry must stay collapsed by default and be enabled only after page support is verified.");

        AssertContains(
            "private bool IsGameRecordPageSupported => GameFeatureConfig.FromGameBiz(CurrentGameBiz).SupportedPages.Contains(nameof(GameRecordPage));",
            pageSource,
            "GameRecordPage must have a local feature gate instead of relying only on main navigation visibility.");
        AssertMethodContains(
            pageSource,
            "private bool EnsureGameRecordPageSupported(bool navigateBack = false)",
            "if (IsGameRecordPageSupported)",
            "GameRecordPage support guard must use the local feature gate.");
        AssertMethodContains(
            pageSource,
            "private bool EnsureGameRecordPageSupported(bool navigateBack = false)",
            "WeakReferenceMessenger.Default.Send(new MainViewNavigateMessage(typeof(GameLauncherPage)))",
            "Unsupported direct GameRecordPage navigation must return to the local launcher page.");
        AssertMethodContainsBefore(
            pageSource,
            "protected override void OnNavigatedTo(NavigationEventArgs e)",
            "_gameRecordService.IsHoyolab = CurrentGameBiz.IsGlobalServer()",
            "if (!EnsureGameRecordPageSupported(navigateBack: true))",
            "GameRecordPage navigation must reject unsupported GameBiz before selecting HoYoLAB/Hyperion service state.");
        AssertMethodContainsBefore(
            pageSource,
            "protected override void OnNavigatedTo(NavigationEventArgs e)",
            "NavigationViewItem_UpdateDeviceInfo.Visibility = Visibility.Visible",
            "if (!EnsureGameRecordPageSupported(navigateBack: true))",
            "GameRecordPage must reject unsupported GameBiz before showing HoYo device fingerprint UI.");
        AssertMethodContains(
            pageSource,
            "protected override void OnNavigatedTo(NavigationEventArgs e)",
            "NavigationViewItem_UpdateDeviceInfo.Visibility = Visibility.Collapsed;",
            "GameRecordPage must keep the HoYo device fingerprint entry hidden for global or unsupported states.");
        AssertMethodContains(
            pageSource,
            "protected override void OnNavigatedTo(NavigationEventArgs e)",
            "NavigationViewItem_UpdateDeviceInfo.Visibility = Visibility.Visible;",
            "GameRecordPage must explicitly show the device fingerprint entry only after supported non-global navigation.");
        AssertMethodContainsBefore(
            pageSource,
            "protected override async void OnLoaded()",
            "NavigateTo(typeof(BlankPage))",
            "if (!EnsureGameRecordPageSupported(navigateBack: true))",
            "GameRecordPage load must reject unsupported GameBiz before initializing HoYo toolbox content.");
        AssertMethodContainsBefore(
            pageSource,
            "private void LoadGameRoles(GameRecordRole? role = null)",
            "_gameRecordService.GetLastSelectGameRecordRoleOrTheFirstOne(CurrentGameBiz)",
            "if (!EnsureGameRecordPageSupported())",
            "GameRecordPage role loading must re-check GameRecordPage support before reading HoYo role state.");
        AssertMethodContainsBefore(
            pageSource,
            "private void WebLogin()",
            "NavigateTo(typeof(LoginPage), CurrentGameBiz)",
            "if (!EnsureGameRecordPageSupported())",
            "GameRecordPage web login command must re-check support before opening the HoYo account login WebView.");
        AssertMethodContainsBefore(
            pageSource,
            "private async Task RefreshGameRoleInfoAsync()",
            "_gameRecordService.RefreshAllGameRolesInfoAsync(CurrentGameBiz)",
            "if (!EnsureGameRecordPageSupported())",
            "GameRecordPage refresh command must re-check support before refreshing HoYo account roles.");
        AssertMethodContainsBefore(
            pageSource,
            "private async Task InputCookieAsync()",
            "_gameRecordService.AddRecordUserAsync(CurrentGameBiz, cookie)",
            "if (!EnsureGameRecordPageSupported())",
            "GameRecordPage cookie input must re-check support before adding HoYo account cookies.");
        AssertMethodContainsBefore(
            pageSource,
            "private void ShowBattleChronicleWindow()",
            "new BattleChronicleWindow",
            "if (!EnsureGameRecordPageSupported())",
            "GameRecordPage battle chronicle command must re-check support before opening a HoYo record window.");
        AssertMethodContainsBefore(
            pageSource,
            "private void ShowBattleChronicleWindow()",
            "new BattleChronicleWindow",
            "if (CurrentRole is null)",
            "GameRecordPage battle chronicle command must require a selected role before opening a HoYo record window.");
        AssertMethodContainsBefore(
            pageSource,
            "private async Task UpdateDeviceInfoAsync(bool forceUpdate = false)",
            "_gameRecordService.UpdateDeviceFpAsync(CurrentGameBiz, forceUpdate)",
            "if (!EnsureGameRecordPageSupported())",
            "GameRecordPage device fingerprint command must re-check support before touching HoYo device state.");

        AssertMethodContains(
            loginSource,
            "private bool IsGameRecordPageSupported",
            "GameFeatureConfig.FromGameBiz(CurrentGameBiz).SupportedPages.Contains(nameof(GameRecordPage))",
            "LoginPage must have its own GameRecordPage support gate.");
        AssertMethodContainsBefore(
            loginSource,
            "protected override async void OnLoaded()",
            "InitializeCoreWebView()",
            "if (!IsGameRecordPageSupported)",
            "LoginPage must reject unsupported GameBiz before loading HoYo login URLs.");
        AssertMethodContainsBefore(
            loginSource,
            "private async void Button_Finish_Click(object sender, RoutedEventArgs e)",
            "_gameRecordService.AddRecordUserAsync(CurrentGameBiz, cookieString)",
            "if (!IsGameRecordPageSupported)",
            "LoginPage finish command must reject unsupported GameBiz before storing HoYo cookies.");

        AssertContains(
            "private bool IsGameRecordBridgeSupported => GameFeatureConfig.FromGameBiz(CurrentGameBiz).SupportedPages.Contains(nameof(GameRecordPage));",
            bbsWebBridgeSource,
            "BBSWebBridge must have its own GameRecordPage support gate.");
        AssertMethodContainsBefore(
            bbsWebBridgeSource,
            "partial void OnGameRecordRoleChanged(GameRecordRole value)",
            "CurrentGameBiz.IsGlobalServer()",
            "if (!IsGameRecordBridgeSupported)",
            "BBSWebBridge role changes must reject unsupported GameBiz before selecting HoYo record clients.");
        AssertMethodContainsBefore(
            bbsWebBridgeSource,
            "private async Task InitializeWebViewAsync()",
            "CurrentGameBiz.IsGlobalServer()",
            "if (!IsGameRecordBridgeSupported)",
            "BBSWebBridge must reject unsupported GameBiz before initializing the HoYo record WebView.");
        AssertMethodContainsBefore(
            bbsWebBridgeSource,
            "public async Task LoadPageAsync(bool force = false)",
            "InitializeWebViewAsync()",
            "if (!IsGameRecordBridgeSupported)",
            "BBSWebBridge must reject unsupported GameBiz before loading HoYo record pages.");

        AssertContains(
            "public GameBiz CurrentRoleGameBiz => new(CurrentRole?.GameBiz);",
            battleChronicleWindowSource,
            "BattleChronicleWindow must expose a null-safe GameBiz for XAML binding.");
        AssertContains(
            "GameFeatureConfig.FromGameBiz(CurrentRoleGameBiz).SupportedPages.Contains(nameof(GameRecordPage))",
            battleChronicleWindowSource,
            "BattleChronicleWindow must have its own GameRecordPage support gate based on the injected role.");
        AssertMethodContains(
            battleChronicleWindowSource,
            "private bool EnsureGameRecordWindowSupported()",
            "Close();",
            "BattleChronicleWindow must close instead of keeping an unsupported HoYo record WebView shell alive.");
        AssertMethodContainsBefore(
            battleChronicleWindowSource,
            "private void RootGrid_Loaded(object sender, RoutedEventArgs e)",
            "bbsWebBridge.LoadPageAsync()",
            "if (!EnsureGameRecordWindowSupported())",
            "BattleChronicleWindow direct instantiation must reject unsupported roles before loading HoYo record pages.");
    }

    private static void AssertHypergryphGameRecordCoreClientBoundaries()
    {
        var hyperionClient = new HyperionClient(new HttpClient(new ThrowIfUsedHttpMessageHandler()));
        var hoyolabClient = new HoyolabClient(new HttpClient(new ThrowIfUsedHttpMessageHandler()));

        string baseClientSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward.Core", "GameRecord", "GameRecordClient.cs"));
        string hyperionSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward.Core", "GameRecord", "HyperionClient.cs"));
        string hoyolabSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward.Core", "GameRecord", "HoyolabClient.cs"));
        AssertContains(
            "protected static void EnsureHoYoGameRecordSupported(GameBiz gameBiz)",
            baseClientSource,
            "Core HoYo game-record clients should expose a shared explicit GameBiz allowlist.");
        AssertContains(
            "throw new NotSupportedException($\"Game record is not supported for {gameBiz}.\")",
            baseClientSource,
            "Core HoYo game-record clients must reject unsupported GameBiz with a controlled error.");
        AssertMethodContainsBefore(
            hyperionSource,
            "public override async Task<List<GameRecordRole>> GetGameRolesAsync(string cookie, GameBiz gameBiz",
            "string url = $\"https://passport-api.mihoyo.com/binding/api/getUserGameRolesByCookieToken?game_biz={gameBiz}\";",
            "EnsureHoYoGameRecordSupported(gameBiz)",
            "Hyperion role lookup must reject unsupported GameBiz before building HoYo account URLs.");
        AssertMethodContainsBefore(
            hoyolabSource,
            "public override async Task<List<GameRecordRole>> GetGameRolesAsync(string cookie, GameBiz gameBiz",
            "string url = $\"https://api-account-os.hoyolab.com/binding/api/getUserGameRolesByCookieToken?game_biz={gameBiz}\";",
            "EnsureHoYoGameRecordSupported(gameBiz)",
            "Hoyolab role lookup must reject unsupported GameBiz before building HoYo account URLs.");

        MethodInfo[] hyperionRoleMethods = hyperionClient.GetType()
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(method => method.GetParameters().FirstOrDefault()?.ParameterType == typeof(GameRecordRole))
            .OrderBy(method => method.Name, StringComparer.Ordinal)
            .ToArray();
        MethodInfo[] hoyolabRoleMethods = hoyolabClient.GetType()
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(method => method.GetParameters().FirstOrDefault()?.ParameterType == typeof(GameRecordRole))
            .OrderBy(method => method.Name, StringComparer.Ordinal)
            .ToArray();
        AssertTrue(hyperionRoleMethods.Length > 20, "HyperionClient role-bound public methods should be covered by this contract.");
        AssertTrue(hoyolabRoleMethods.Length > 20, "HoyolabClient role-bound public methods should be covered by this contract.");

        foreach (GameBiz gameBiz in KnownHypergryphGames)
        {
            GameRecordRole role = CreateGameRecordRole(gameBiz);
            AssertThrows<NotSupportedException>(
                () => hyperionClient.GetGameRolesAsync("ltoken=contract;", gameBiz, CancellationToken.None).GetAwaiter().GetResult(),
                $"{gameBiz} must not call Hyperion role lookup HTTP.");
            AssertThrows<NotSupportedException>(
                () => hoyolabClient.GetGameRolesAsync("ltoken=contract;", gameBiz, CancellationToken.None).GetAwaiter().GetResult(),
                $"{gameBiz} must not call Hoyolab role lookup HTTP.");
            AssertThrows<NotSupportedException>(
                () => hyperionClient.UpdateGameRoleHeadIconAsync(role, CancellationToken.None).GetAwaiter().GetResult(),
                $"{gameBiz} must not call Hyperion role icon HTTP.");
            AssertThrows<NotSupportedException>(
                () => hoyolabClient.UpdateGameRoleHeadIconAsync(role, CancellationToken.None).GetAwaiter().GetResult(),
                $"{gameBiz} must not call Hoyolab role icon HTTP.");

            foreach (MethodInfo method in hyperionRoleMethods)
            {
                object?[] args = CreateUnsupportedGameRecordRoleArguments(method, role);
                AssertThrowsWithMessage(
                    () => InvokeMaybeAwait(method, hyperionClient, args),
                    "not supported",
                    $"{gameBiz} must not call Hyperion method {method.Name} with an unsupported role.");
            }
            foreach (MethodInfo method in hoyolabRoleMethods)
            {
                object?[] args = CreateUnsupportedGameRecordRoleArguments(method, role);
                AssertThrowsWithMessage(
                    () => InvokeMaybeAwait(method, hoyolabClient, args),
                    "not supported",
                    $"{gameBiz} must not call Hoyolab method {method.Name} with an unsupported role.");
            }
        }
    }


    private static void AssertHypergryphGachaBoundaries()
    {
        LoadStarwardAssembly();
        string coreClientSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward.Core", "Gacha", "Arknights", "ArknightsGachaClient.cs"));
        Type arknightsGachaServiceType = AssertNotNull(
            Type.GetType("Starward.Features.Gacha.ArknightsGachaService, Starward", throwOnError: false),
            "ArknightsGachaService type should be available.");

        foreach (GameBiz gameBiz in KnownHypergryphGames)
        {
            AssertTrue(
                InvokeBool(arknightsGachaServiceType, "IsSupportedGameBiz", gameBiz),
                $"{gameBiz} should allow local Hypergryph gacha import/export/statistics.");
        }

        AssertTrue(
            InvokeBool(arknightsGachaServiceType, "SupportsAccountCenterSync", GameBiz.arknights_cn),
            "arknights_cn should keep verified Account Center online sync.");
        foreach (GameBiz gameBiz in KnownHypergryphGames.Where(x => x != GameBiz.arknights_cn))
        {
            AssertFalse(
                InvokeBool(arknightsGachaServiceType, "SupportsAccountCenterSync", gameBiz),
                $"{gameBiz} must not enable Account Center online sync without a verified contract.");
        }
        GameBiz[] onlineSyncGameBizes =
        [
            GameBiz.arknights_cn,
            GameBiz.endfield_cn,
            GameBiz.endfield_bilibili,
        ];
        foreach (GameBiz gameBiz in new[] { GameBiz.endfield_cn, GameBiz.endfield_bilibili })
        {
            AssertTrue(
                InvokeBool(arknightsGachaServiceType, "SupportsEndfieldGachaSync", gameBiz),
                $"{gameBiz} should enable verified Endfield online gacha sync.");
        }
        foreach (GameBiz gameBiz in KnownHypergryphGames.Where(x => x.Value is not (GameBiz.endfield_cn or GameBiz.endfield_bilibili)))
        {
            AssertFalse(
                InvokeBool(arknightsGachaServiceType, "SupportsEndfieldGachaSync", gameBiz),
                $"{gameBiz} must not enable Endfield online gacha sync without a verified contract.");
        }
        foreach (GameBiz gameBiz in KnownHypergryphGames)
        {
            bool expected = onlineSyncGameBizes.Contains(gameBiz);
            AssertEqual(
                expected,
                InvokeBool(arknightsGachaServiceType, "SupportsOnlineSync", gameBiz),
                $"{gameBiz} online gacha sync gate mismatch.");
        }

        object arknightsGachaService = CreateArknightsGachaService(arknightsGachaServiceType);
        MethodInfo syncMethod = AssertNotNull(
            arknightsGachaServiceType.GetMethod("GetGachaLogByAccountCenterAsync", BindingFlags.Public | BindingFlags.Instance),
            "ArknightsGachaService.GetGachaLogByAccountCenterAsync should be available.");
        foreach (GameBiz gameBiz in KnownHypergryphGames.Where(x => x != GameBiz.arknights_cn))
        {
            object credentials = CreateArknightsCredentials(gameBiz);
            AssertThrows<NotSupportedException>(
                () => AwaitReflectedTask(syncMethod.Invoke(arknightsGachaService, [credentials, true, null, CancellationToken.None])),
                $"{gameBiz} Account Center sync should be rejected at the app service boundary before HTTP.");
        }
        MethodInfo endfieldSyncMethod = AssertNotNull(
            arknightsGachaServiceType.GetMethod("GetEndfieldGachaLogAsync", BindingFlags.Public | BindingFlags.Instance),
            "ArknightsGachaService.GetEndfieldGachaLogAsync should be available.");
        object globalEndfieldCredentials = CreateEndfieldCredentials(GameBiz.endfield_global);
        AssertThrows<NotSupportedException>(
            () => AwaitReflectedTask(endfieldSyncMethod.Invoke(arknightsGachaService, [globalEndfieldCredentials, true, null, CancellationToken.None])),
            "endfield_global online gacha sync should stay disabled while Global is deferred.");

        AssertMethodDoesNotContain(
            coreClientSource,
            "private async Task<T> ReadEndfieldDataAsync<T>(HttpResponseMessage response, JsonTypeInfo<T> valueJsonTypeInfo, string apiName, CancellationToken cancellationToken)",
            "ReadAsStringAsync",
            "Endfield HTTP failure exceptions must not include raw response bodies because they may echo transient token values into logs.");
        AssertMethodContains(
            coreClientSource,
            "public async Task<EndfieldGachaCredentials> GetEndfieldGachaCredentialsFromLoginTokenAsync(GameBiz gameBiz, string loginToken, long? preferredUid = null, CancellationToken cancellationToken = default)",
            "return await GetEndfieldGachaCredentialsFromOAuthTokenAsync(gameBiz, auth.Token, preferredUid, cancellationToken)",
            "Endfield login-token flow must delegate OAuth token handling to the shared short-lived OAuth-token path.");
        AssertMethodContains(
            coreClientSource,
            "public async Task<EndfieldGachaCredentials> GetEndfieldGachaCredentialsFromOAuthTokenAsync(GameBiz gameBiz, string oauthToken, long? preferredUid = null, CancellationToken cancellationToken = default)",
            "SendEndfieldGetAsync(bindingUrl, \"Endfield binding list\", cancellationToken)",
            "Endfield binding-list GET includes an OAuth token in the query string and must wrap request failures before logging can see the raw URL.");
        AssertMethodContains(
            coreClientSource,
            "private async Task<T> GetEndfieldRecordAsync<T>(string url, JsonTypeInfo<T> valueJsonTypeInfo, CancellationToken cancellationToken)",
            "SendEndfieldGetAsync(url, \"Endfield gacha API\", cancellationToken)",
            "Endfield record GET includes a U8 token in the query string and must wrap request failures before logging can see the raw URL.");
        AssertMethodContains(
            coreClientSource,
            "private async Task<HttpResponseMessage> SendEndfieldGetAsync(string url, string apiName, CancellationToken cancellationToken)",
            "throw new HttpRequestException($\"{apiName} request failed.\", null, ex.StatusCode);",
            "Endfield token-bearing GET failures must not preserve the original exception as an inner exception because it can include the full URL.");
    }


    private static void AssertHypergryphGachaCoreWebCacheBoundaries()
    {
        foreach (GameBiz gameBiz in KnownHypergryphGames)
        {
            AssertThrows<ArgumentOutOfRangeException>(
                () => GachaLogClient.GetGachaUrlFromWebCache(gameBiz, "C:/StarwardContractTests/Unsupported"),
                $"{gameBiz} must not enter HoYo gacha WebCache URL extraction.");
            AssertThrows<ArgumentOutOfRangeException>(
                () => GachaLogClient.GetGachaCacheFilePath(gameBiz, "C:/StarwardContractTests/Unsupported"),
                $"{gameBiz} must not resolve HoYo gacha WebCache paths.");
            AssertThrows<ArgumentOutOfRangeException>(
                () => GenshinBeyondGachaClient.GetGachaUrlFromWebCache(gameBiz, "C:/StarwardContractTests/Unsupported"),
                $"{gameBiz} must not enter Genshin Beyond gacha WebCache URL extraction.");
            AssertThrows<ArgumentOutOfRangeException>(
                () => GenshinBeyondGachaClient.GetGachaCacheFilePath(gameBiz, "C:/StarwardContractTests/Unsupported"),
                $"{gameBiz} must not resolve Genshin Beyond gacha WebCache paths.");
        }
    }


    private static void AssertHypergryphGachaPersistenceBoundaries()
    {
        string databaseSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "Database", "DatabaseService.cs"));

        AssertContains(
            "ALTER TABLE ArknightsGachaRecord ADD COLUMN GachaPoolId TEXT;",
            databaseSource,
            "Endfield gacha migration must add nullable pool id storage.");
        AssertContains(
            "ALTER TABLE ArknightsGachaRecord ADD COLUMN ItemId TEXT;",
            databaseSource,
            "Endfield gacha migration must add nullable item id storage.");
        AssertContains(
            "ALTER TABLE ArknightsGachaRecord ADD COLUMN ItemType TEXT;",
            databaseSource,
            "Endfield gacha migration must add nullable item type storage.");
        AssertContains(
            "ALTER TABLE ArknightsGachaRecord ADD COLUMN SeqId TEXT;",
            databaseSource,
            "Endfield gacha migration must add nullable seq id storage.");
        AssertContains(
            "CREATE UNIQUE INDEX IF NOT EXISTS UX_ArknightsGachaRecord_GameBiz_Uid_Category_Pool_SeqId ON ArknightsGachaRecord (GameBiz, Uid, COALESCE(CategoryId, ''), COALESCE(GachaPoolId, ''), SeqId) WHERE SeqId IS NOT NULL AND SeqId <> '';",
            databaseSource,
            "Endfield seq id identity must treat missing category/pool ids as a single value so SQLite NULL uniqueness cannot allow duplicate source records.");
    }


    private static void AssertGenshinBeyondGachaPageBoundaries()
    {
        string source = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "Gacha", "GenshinBeyondGachaPage.xaml.cs"));

        AssertContains(
            "private bool IsGenshinBeyondGachaPageSupported => GameFeatureConfig.FromGameBiz(CurrentGameBiz).SupportedPages.Contains(nameof(GenshinBeyondGachaPage));",
            source,
            "GenshinBeyondGachaPage must have a local feature gate instead of relying only on main navigation visibility.");
        AssertMethodContains(
            source,
            "private bool EnsureGenshinBeyondGachaPageSupported(bool navigateBack = false)",
            "if (IsGenshinBeyondGachaPageSupported)",
            "GenshinBeyondGachaPage support guard must use the local feature gate.");
        AssertMethodContains(
            source,
            "private bool EnsureGenshinBeyondGachaPageSupported(bool navigateBack = false)",
            "WeakReferenceMessenger.Default.Send(new MainViewNavigateMessage(typeof(GameLauncherPage)))",
            "Unsupported direct GenshinBeyondGachaPage navigation must return to the local launcher page.");
        AssertMethodContains(
            source,
            "private void ClearUnsupportedGenshinBeyondGachaState()",
            "UidList = [];",
            "Unsupported GenshinBeyondGachaPage navigation must clear stale UID state.");
        AssertMethodContains(
            source,
            "private void ClearUnsupportedGenshinBeyondGachaState()",
            "GachaItemStats = null;",
            "Unsupported GenshinBeyondGachaPage navigation must clear stale HoYo gacha statistics.");
        AssertMethodContainsBefore(
            source,
            "protected override void OnNavigatedTo(NavigationEventArgs e)",
            "EnsureGenshinBeyondGachaPageSupported(navigateBack: true)",
            "base.OnNavigatedTo(e)",
            "GenshinBeyondGachaPage navigation must hydrate CurrentGameBiz before checking the local feature gate.");
        AssertMethodContainsBefore(
            source,
            "protected override async void OnLoaded()",
            "Initialize()",
            "if (!EnsureGenshinBeyondGachaPageSupported(navigateBack: true))",
            "GenshinBeyondGachaPage load must reject unsupported GameBiz before loading HoYo gacha state.");
        AssertMethodContainsBefore(
            source,
            "private void Initialize()",
            "_gachaLogService.GetUids()",
            "if (!EnsureGenshinBeyondGachaPageSupported())",
            "GenshinBeyondGachaPage initialization must re-check support before reading HoYo UID state.");
        AssertMethodContainsBefore(
            source,
            "private async Task UpdateGachaInfoAsync()",
            "_gachaLogService.UpdateGachaInfoAsync()",
            "if (!EnsureGenshinBeyondGachaPageSupported())",
            "GenshinBeyondGachaPage info refresh must re-check support before calling HoYo gacha services.");
        AssertMethodContainsBefore(
            source,
            "private async Task UpdateGachaLogAsync(string? param = null)",
            "GameLauncherService.GetGameInstallPath(CurrentGameBiz)",
            "if (!EnsureGenshinBeyondGachaPageSupported(navigateBack: true))",
            "GenshinBeyondGachaPage update must reject unsupported GameBiz before resolving the selected game's install path.");
        AssertMethodContainsBefore(
            source,
            "private async Task UpdateGachaLogInternalAsync(string url, bool all = false)",
            "_gachaLogService.GetUidFromGachaLogUrl(url)",
            "if (!EnsureGenshinBeyondGachaPageSupported(navigateBack: true))",
            "GenshinBeyondGachaPage URL import must reject unsupported GameBiz before parsing HoYo gacha URLs.");
        AssertMethodContainsBefore(
            source,
            "private async Task InputUrlAsync()",
            "new ContentDialog",
            "if (!EnsureGenshinBeyondGachaPageSupported(navigateBack: true))",
            "GenshinBeyondGachaPage manual URL input must reject unsupported GameBiz before showing the HoYo URL dialog.");
        AssertMethodContainsBefore(
            source,
            "private async Task CopyUrlAsync()",
            "_gachaLogService.GetGachaLogUrlByUid",
            "if (!EnsureGenshinBeyondGachaPageSupported())",
            "GenshinBeyondGachaPage copy URL must reject unsupported GameBiz before reading HoYo authkey URL cache.");
        AssertMethodContainsBefore(
            source,
            "private async Task DeleteGachaCacheFileAsync()",
            "GameLauncherService.GetGameInstallPath(CurrentGameBiz)",
            "if (!EnsureGenshinBeyondGachaPageSupported(navigateBack: true))",
            "GenshinBeyondGachaPage cache cleanup must reject unsupported GameBiz before resolving the selected game's install path.");
        AssertMethodContainsBefore(
            source,
            "private bool IsGachaCacheFileExists()",
            "GameLauncherService.GetGameInstallPath(CurrentGameBiz)",
            "if (!EnsureGenshinBeyondGachaPageSupported())",
            "GenshinBeyondGachaPage cache checks must reject unsupported GameBiz before resolving the selected game's install path.");
        AssertMethodContainsBefore(
            source,
            "partial void OnSelectUidChanged(long? value)",
            "AppConfig.SetLastUidInGachaLogPage(\"hk4eugc\", value ?? 0)",
            "if (!isClearingUnsupportedGenshinBeyondGachaState)",
            "GenshinBeyondGachaPage unsupported cleanup must not persist a temporary null UID over the user's last selection.");
    }


    private static void AssertArknightsGachaServiceLifetimeBoundary()
    {
        string serviceProviderSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "AppConfig.ServiceProvider.cs"));
        AssertContains(
            "sc.AddTransient<ArknightsGachaService>();",
            serviceProviderSource,
            "Arknights gacha service must be transient because it carries the active GameBiz for the current page/dialog.");
        AssertDoesNotContain(
            "sc.AddSingleton<ArknightsGachaService>();",
            serviceProviderSource,
            "Arknights gacha service must not be singleton while it has mutable active GameBiz state.");
    }


    private static void AssertGachaPageManualArknightsSyncGuards()
    {
        string xaml = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "Gacha", "GachaLogPage.xaml"));
        string source = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "Gacha", "GachaLogPage.xaml.cs"));
        string credentialWindowSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "Gacha", "ArknightsGachaCredentialWindow.xaml.cs"));
        string cloudGameGachaWindowSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "Gacha", "CloudGameGachaWindow.xaml.cs"));
        string emptyMessageTextBlock = GetXamlElement(xaml, "Name=\"TextBlock_EmptyMessage\"", "/>");
        AssertContains(
            "Text=\"{x:Bind EmptyMessage}\"",
            emptyMessageTextBlock,
            "Gacha empty state must bind to a page message so local-only Hypergryph pages can explain import-only history.");
        AssertContains(
            "TextWrapping=\"WrapWholeWords\"",
            emptyMessageTextBlock,
            "Gacha local-only Hypergryph empty state must wrap long localized text.");
        AssertContains(
            "TextAlignment=\"Center\"",
            emptyMessageTextBlock,
            "Gacha local-only Hypergryph empty state should keep wrapped text visually centered.");
        AssertContains(
            "x:Name=\"MenuFlyoutItem_UpdateSavedUrl\"",
            xaml,
            "HoYo saved-URL update menu must be named so Hypergryph pages can hide it explicitly.");
        AssertContains(
            "x:Name=\"MenuFlyoutItem_UpdateAll\"",
            xaml,
            "HoYo all-URL update menu must be named so Hypergryph pages can hide it explicitly.");
        string[] collapsedByDefaultElements =
        [
            GetXamlElement(xaml, "<SplitButton x:Name=\"SplitButton_UpdateGachaLog\"", ">"),
            GetXamlElement(xaml, "<MenuFlyoutItem x:Name=\"MenuFlyoutItem_UpdateSavedUrl\"", "/>"),
            GetXamlElement(xaml, "<MenuFlyoutItem x:Name=\"MenuFlyoutItem_UpdateAll\"", "/>"),
            GetXamlElement(xaml, "<MenuFlyoutItem x:Name=\"MenuFlyoutItem_InputUrl\"", "/>"),
            GetXamlElement(xaml, "<Button x:Name=\"Button_CopyUrl\"", ">"),
            GetXamlElement(xaml, "<TextBlock x:Name=\"TextBlock_AuthkeyTimeout\"", "/>"),
            GetXamlElement(xaml, "<Button x:Name=\"Button_ClearGachaCache\"", ">"),
            GetXamlElement(xaml, "<StackPanel x:Name=\"StackPanel_GachaLanguage\"", ">"),
            GetXamlElement(xaml, "<Grid x:Name=\"Grid_GachaLanguage\"", ">"),
            GetXamlElement(xaml, "<Button x:Name=\"Button_UIGF4\"", "/>"),
        ];
        foreach (string element in collapsedByDefaultElements)
        {
            AssertContains(
                "Visibility=\"Collapsed\"",
                element,
                "HoYo gacha URL/cache/language affordances must be collapsed by default until navigation enables a supported HoYo page.");
        }
        string cloudGameMenuItem = GetXamlElement(xaml, "<MenuFlyoutItem x:Name=\"MenuFlyoutItem_CloudGame\"", "/>");
        AssertContains(
            "Visibility=\"Collapsed\"",
            cloudGameMenuItem,
            "HoYo cloud-game gacha menu must be collapsed by default until the explicit supported-game allowlist enables it.");
        AssertMethodContainsBefore(
            source,
            "protected override void OnNavigatedTo(NavigationEventArgs e)",
            "EnableGenshinGachaItemStats = true;",
            "ResetGachaPageState();",
            "Gacha page navigation must reset stale provider UI before enabling the selected game's stats.");
        AssertMethodContains(
            source,
            "protected override void OnNavigatedTo(NavigationEventArgs e)",
            "EmptyMessage = Lang.GachaLogPage_NoGachaRecords;",
            "Gacha page navigation must reset to the generic no-records fallback before provider-specific empty states.");
        string[] resetSnippets =
        [
            "EnableGenshinGachaItemStats = false;",
            "EnableStarRailGachaItemStats = false;",
            "EnableZZZGachaItemStats = false;",
            "EnableArknightsGachaItemStats = false;",
            "IsZZZGachaStatsCardVisible = false;",
            "GachaItemStats = null;",
            "DisplayGachaTypeStatsCollection = [];",
            "SplitButton_UpdateGachaLog.Visibility = Visibility.Visible;",
            "MenuFlyoutItem_UpdateSavedUrl.Visibility = Visibility.Visible;",
            "MenuFlyoutItem_UpdateAll.Visibility = Visibility.Visible;",
            "MenuFlyoutItem_SyncFromMiyoushe.Visibility = Visibility.Collapsed;",
            "MenuFlyoutItem_SyncFromHoYoLAB.Visibility = Visibility.Collapsed;",
            "MenuFlyoutItem_SyncFromArknightsWeb.Visibility = Visibility.Collapsed;",
            "MenuFlyoutItem_SyncFromArknights.Visibility = Visibility.Collapsed;",
            "MenuFlyoutItem_InputUrl.Visibility = Visibility.Visible;",
            "Button_CopyUrl.Visibility = Visibility.Visible;",
            "Button_UIGF4.Visibility = Visibility.Visible;",
            "StackPanel_GachaLanguage.Visibility = Visibility.Visible;",
            "Grid_GachaLanguage.Visibility = Visibility.Visible;",
        ];
        foreach (string snippet in resetSnippets)
        {
            AssertMethodContains(
                source,
                "private void ResetGachaPageState()",
                snippet,
                $"Gacha page navigation reset must restore baseline state: {snippet}");
        }
        AssertMethodContainsBefore(
            source,
            "private void ResetGachaPageState()",
            "SelectUid = null;",
            "isResettingGachaPageState = true;",
            "Gacha page navigation reset must clear stale UID while the persistence guard is active.");
        AssertMethodContainsBefore(
            source,
            "private void ResetGachaPageState()",
            "isResettingGachaPageState = false;",
            "SelectUid = null;",
            "Gacha page navigation reset must release the persistence guard after clearing stale UID state.");
        AssertMethodContainsBefore(
            source,
            "partial void OnSelectUidChanged(long? value)",
            "AppConfig.SetLastUidInGachaLogPage",
            "if (isResettingGachaPageState)",
            "Gacha page navigation reset must not persist a temporary null UID over the user's last selection.");
        AssertMethodContainsBefore(
            source,
            "private async Task UpdateGachaLogAsync(string? param = null)",
            "await SyncFromArknightsWebAsync(param)",
            "EnsureHypergryphGachaSyncSupported",
            "Default Hypergryph update should verify online gacha support before opening the WebView sync flow.");
        AssertMethodContainsBefore(
            source,
            "private async Task UpdateGachaLogAsync(string? param = null)",
            "GetGachaLogUrlFromWebCache",
            "await SyncFromArknightsWebAsync(param)",
            "Arknights update should return through Account Center sync before any HoYo WebCache URL extraction.");
        AssertMethodContainsBefore(
            source,
            "private async Task SyncFromArknightsAsync(string? param = null)",
            "InputHypergryphGachaCredentialsAsync",
            "EnsureHypergryphGachaSyncSupported",
            "Manual Hypergryph token sync should reject unsupported GameBiz before showing the token input dialog.");
        AssertMethodContainsBefore(
            source,
            "private async Task SyncFromArknightsWebAsync(string? param = null)",
            "CaptureHypergryphGachaCredentialsFromWebAsync",
            "EnsureHypergryphGachaSyncSupported",
            "Hypergryph WebView sync should reject unsupported GameBiz before opening Account Center.");
        AssertMethodContainsBefore(
            source,
            "private async Task SyncFromMiyousheAsync(string? param = null)",
            "WeakReferenceMessenger.Default.Send(new MainViewNavigateMessage(typeof(GameRecordPage)))",
            "if (CurrentGameBiz.Game != GameBiz.nap)",
            "HoYo toolbox navigation from the gacha page must stay inside the ZZZ Miyoushe sync path, not Hypergryph gacha pages.");
        AssertMethodDoesNotContain(
            source,
            "private async Task SyncFromArknightsAsync(string? param = null)",
            "MainViewNavigateMessage(typeof(GameRecordPage))",
            "Hypergryph manual gacha sync must not navigate to the HoYo toolbox.");
        AssertMethodDoesNotContain(
            source,
            "private async Task SyncFromArknightsWebAsync(string? param = null)",
            "MainViewNavigateMessage(typeof(GameRecordPage))",
            "Hypergryph WebView gacha sync must not navigate to the HoYo toolbox.");
        AssertMethodContainsBefore(
            source,
            "protected override async void OnLoaded()",
            "UpdateGachaLogInternalAsync(m.Url)",
            "EnsureHoYoGachaLogUrlFlowSupported(showWarning: false)",
            "Cross-window gacha URL messages must not enter the HoYo URL sync flow on Hypergryph pages.");
        AssertMethodContainsBefore(
            source,
            "private async Task InputUrlAsync()",
            "new ContentDialog",
            "EnsureHoYoGachaLogUrlFlowSupported",
            "Manual URL input should reject Hypergryph pages before showing the HoYo URL dialog.");
        AssertMethodContainsBefore(
            source,
            "protected override void OnNavigatedTo(NavigationEventArgs e)",
            "Button_CopyUrl.Visibility = Visibility.Collapsed",
            "MenuFlyoutItem_InputUrl.Visibility = Visibility.Collapsed",
            "Hypergryph gacha pages must hide HoYo authkey URL affordances together.");
        AssertMethodContains(
            source,
            "protected override void OnNavigatedTo(NavigationEventArgs e)",
            "MenuFlyoutItem_UpdateSavedUrl.Visibility = Visibility.Collapsed",
            "Hypergryph gacha pages must hide the HoYo saved-URL update menu.");
        AssertMethodContains(
            source,
            "protected override void OnNavigatedTo(NavigationEventArgs e)",
            "MenuFlyoutItem_UpdateAll.Visibility = Visibility.Collapsed",
            "Hypergryph gacha pages must hide the HoYo all-URL update menu and use provider-specific sync entries instead.");
        AssertMethodContains(
            source,
            "protected override void OnNavigatedTo(NavigationEventArgs e)",
            "Button_UIGF4.Visibility = Visibility.Collapsed",
            "Hypergryph gacha pages must hide the HoYo-only UIGF v4.0 import/export window.");
        AssertMethodContains(
            source,
            "protected override void OnNavigatedTo(NavigationEventArgs e)",
            "StackPanel_GachaLanguage.Visibility = Visibility.Collapsed",
            "Hypergryph gacha pages must hide HoYo-style gacha language conversion controls.");
        AssertMethodContains(
            source,
            "protected override void OnNavigatedTo(NavigationEventArgs e)",
            "Grid_GachaLanguage.Visibility = Visibility.Collapsed",
            "Hypergryph gacha pages must hide HoYo-style gacha language conversion inputs.");
        AssertMethodContainsBefore(
            source,
            "protected override void OnNavigatedTo(NavigationEventArgs e)",
            "SplitButton_UpdateGachaLog.Visibility = Visibility.Collapsed",
            "ArknightsGachaService.SupportsOnlineSync(CurrentGameBiz)",
            "Hypergryph local-only gacha pages must hide the primary online update button when online sync is not verified.");
        AssertMethodContainsBefore(
            source,
            "protected override void OnNavigatedTo(NavigationEventArgs e)",
            "SplitButton_UpdateGachaLog.Visibility = Visibility.Collapsed",
            "EmptyMessage = Lang.GachaLogPage_ArknightsOnlineSyncNotVerified",
            "Hypergryph local-only gacha pages should explain that online sync is unavailable and local import is the supported path.");
        AssertMethodContainsBefore(
            source,
            "private async Task CopyUrlAsync()",
            "GetGachaLogUrlByUid",
            "EnsureHoYoGachaLogUrlFlowSupported",
            "Copy URL should reject Hypergryph pages before reading HoYo authkey URL cache.");
        AssertMethodContainsBefore(
            source,
            "private async Task ChangeGachaItemNameAsync()",
            "_gachaLogService.ChangeGachaItemNameAsync",
            "EnsureGachaLanguageConversionSupported",
            "Gacha language conversion should reject Hypergryph pages before running the HoYo-style conversion path.");
        AssertMethodContainsBefore(
            source,
            "private async Task DeleteGachaCacheFileAsync()",
            "GameLauncherService.GetGameInstallPath(CurrentGameBiz)",
            "ArknightsGachaService.IsSupportedGameBiz(CurrentGameBiz)",
            "Gacha cache cleanup should reject Hypergryph pages before resolving a HoYo install path.");
        AssertMethodContainsBefore(
            source,
            "private bool IsGachaCacheFileExists()",
            "GameLauncherService.GetGameInstallPath(CurrentGameBiz)",
            "ArknightsGachaService.IsSupportedGameBiz(CurrentGameBiz)",
            "Gacha cache checks should reject Hypergryph pages before resolving a HoYo install path.");
        AssertMethodContainsBefore(
            source,
            "private void OpenUIGF4Window()",
            "new UIGF4GachaWindow().Activate()",
            "EnsureUIGF4GachaSupported",
            "UIGF v4.0 command should reject Hypergryph pages before opening the HoYo-only archive window.");
        AssertMethodContains(
            source,
            "protected override void OnNavigatedTo(NavigationEventArgs e)",
            "MenuFlyoutItem_CloudGame.Visibility = IsCloudGameGachaSupported(CurrentGameBiz) ? Visibility.Visible : Visibility.Collapsed;",
            "Cloud-game gacha menu visibility must use the explicit supported-game allowlist.");
        AssertMethodContainsBefore(
            source,
            "private void OpenCloudGameWindow()",
            "new CloudGameGachaWindow { GameBiz = CurrentGameBiz }.Activate()",
            "if (!IsCloudGameGachaSupported(CurrentGameBiz))",
            "Cloud-game gacha command must reject Hypergryph and unsupported HoYo pages before opening the HoYo cloud WebView.");
        AssertMethodContains(
            source,
            "private static bool IsCloudGameGachaSupported(GameBiz gameBiz)",
            "gameBiz.Value is GameBiz.hk4e_cn or GameBiz.hk4e_global or GameBiz.hkrpg_cn",
            "Cloud-game gacha support must be an explicit allowlist and must not include Hypergryph games by family.");
        AssertMethodContainsBefore(
            cloudGameGachaWindowSource,
            "private void RootGrid_Loaded(object sender, RoutedEventArgs e)",
            "webview.Source = new Uri",
            "if (!IsCloudGameGachaSupported(GameBiz))",
            "Cloud-game gacha window must reject unsupported direct instantiation before loading HoYo cloud pages.");
        AssertMethodContainsBefore(
            cloudGameGachaWindowSource,
            "private async void Button_Click(object sender, RoutedEventArgs e)",
            "webview.EnsureCoreWebView2Async()",
            "if (!IsCloudGameGachaSupported(GameBiz))",
            "Cloud-game gacha window must reject unsupported direct instantiation before reading HoYo cloud WebView content.");
        AssertMethodContains(
            cloudGameGachaWindowSource,
            "private static string? GetMatchUrl(GameBiz gameBiz, string html)",
            "gameBiz.Value switch",
            "Cloud-game gacha URL matching must use the explicit GameBiz allowlist instead of broad game-family matching.");
        AssertMethodContains(
            cloudGameGachaWindowSource,
            "private static string? GetMatchUrl(GameBiz gameBiz, string html)",
            "GameBiz.hk4e_cn or GameBiz.hk4e_global => SPAN_WEB_PREFIX_YS_CN",
            "Cloud-game gacha URL matching must allow only verified Genshin cloud channels.");
        AssertMethodContains(
            cloudGameGachaWindowSource,
            "private static string? GetMatchUrl(GameBiz gameBiz, string html)",
            "GameBiz.hkrpg_cn => SPAN_WEB_PREFIX_SR_CN",
            "Cloud-game gacha URL matching must allow only verified Star Rail cloud channels.");
        AssertMethodContains(
            cloudGameGachaWindowSource,
            "private static bool IsCloudGameGachaSupported(GameBiz gameBiz)",
            "gameBiz.Value is GameBiz.hk4e_cn or GameBiz.hk4e_global or GameBiz.hkrpg_cn",
            "Cloud-game gacha window support must be an explicit allowlist and must not include Hypergryph games by family.");

        AssertMethodContainsBefore(
            credentialWindowSource,
            "private async void RootGrid_Loaded(object sender, RoutedEventArgs e)",
            "coreWebView2.WebResourceRequested += CoreWebView2_WebResourceRequested",
            "if (!ArknightsGachaService.SupportsOnlineSync(GameBiz))",
            "Arknights credential WebView must reject unsupported GameBiz before registering request capture.");
        AssertMethodContainsBefore(
            credentialWindowSource,
            "private async void RootGrid_Loaded(object sender, RoutedEventArgs e)",
            "coreWebView2.Navigate(GetInitialUrl(GameBiz))",
            "if (!ArknightsGachaService.SupportsOnlineSync(GameBiz))",
            "Hypergryph credential WebView must reject unsupported GameBiz before navigating to a provider page.");
        AssertMethodContains(
            credentialWindowSource,
            "private async Task<CoreWebView2> InitializeCoreWebView2Async()",
            "webview.CoreWebView2\r\n            ?? throw new InvalidOperationException",
            "Hypergryph credential WebView must fail clearly if WebView2 initialization leaves CoreWebView2 null.");
        AssertMethodContainsBefore(
            credentialWindowSource,
            "private static bool TryGetCredentials(CoreWebView2WebResourceRequestedEventArgs args, GameBiz gameBiz, out ArknightsGachaCredentials credentials)",
            "Uri.TryCreate(args.Request.Uri",
            "if (!ArknightsGachaService.SupportsAccountCenterSync(gameBiz))",
            "Arknights credential parsing must reject unsupported GameBiz even if a request event is delivered.");
        AssertMethodContainsBefore(
            credentialWindowSource,
            "private static bool TryGetCredentials(CoreWebView2WebResourceRequestedEventArgs args, GameBiz gameBiz, out ArknightsGachaCredentials credentials)",
            "credentials = new ArknightsGachaCredentials",
            "if (!ArknightsGachaService.SupportsAccountCenterSync(gameBiz))",
            "Arknights credential parsing must reject unsupported GameBiz before creating transient credentials.");
        AssertMethodContains(
            credentialWindowSource,
            "private static bool TryGetCredentials(CoreWebView2WebResourceRequestedEventArgs args, GameBiz gameBiz, out ArknightsGachaCredentials credentials)",
            "GameBiz = gameBiz",
            "Captured Arknights credentials must preserve the active GameBiz instead of defaulting to arknights_cn.");
        AssertMethodContainsBefore(
            credentialWindowSource,
            "internal static bool TryGetEndfieldCredentials(CoreWebView2WebResourceRequestedEventArgs args, GameBiz gameBiz, out EndfieldGachaCredentials credentials)",
            "Uri.TryCreate(args.Request.Uri",
            "if (!ArknightsGachaService.SupportsEndfieldGachaSync(gameBiz))",
            "Endfield credential parsing must reject unsupported GameBiz before reading request URLs.");
        AssertMethodContainsBefore(
            credentialWindowSource,
            "private async void CoreWebView2_WebResourceRequested(CoreWebView2 sender, CoreWebView2WebResourceRequestedEventArgs args)",
            "TryGetEndfieldCredentials(args, GameBiz, out var endfieldCredentials)",
            "ArknightsGachaService.SupportsEndfieldGachaSync(GameBiz) && isEndfieldCredentialCapturing",
            "Endfield credential capture must ignore later resource requests while the OAuth/U8 exchange is already in progress.");
        AssertMethodContainsBefore(
            credentialWindowSource,
            "private async void CoreWebView2_WebResourceRequested(CoreWebView2 sender, CoreWebView2WebResourceRequestedEventArgs args)",
            "await CompleteEndfieldOAuthCredentialCaptureAsync(sender, oauthToken)",
            "TryGetEndfieldOAuthToken(args, GameBiz, out string oauthToken)",
            "Endfield credential WebView must continue from the account-center binding-list OAuth token instead of waiting for a record URL.");
        AssertMethodContainsBefore(
            credentialWindowSource,
            "private async Task CompleteEndfieldOAuthCredentialCaptureAsync(CoreWebView2 sender, string oauthToken)",
            "CompleteEndfieldCredentialCapture(sender, credentials)",
            "GetEndfieldGachaCredentialsFromOAuthTokenAsync(GameBiz, oauthToken, preferredUid)",
            "Endfield account-center OAuth token capture must exchange the token for short-lived U8 credentials before completing.");
        AssertMethodContainsBefore(
            credentialWindowSource,
            "internal static bool TryGetEndfieldOAuthToken(CoreWebView2WebResourceRequestedEventArgs args, GameBiz gameBiz, out string oauthToken)",
            "Uri.TryCreate(args.Request.Uri",
            "if (!ArknightsGachaService.SupportsEndfieldGachaSync(gameBiz))",
            "Endfield OAuth-token parsing must reject unsupported GameBiz before reading token-bearing request URLs.");
        AssertMethodContains(
            credentialWindowSource,
            "internal static bool TryGetEndfieldOAuthToken(CoreWebView2WebResourceRequestedEventArgs args, GameBiz gameBiz, out string oauthToken)",
            "IsEndfieldBindingListApi(uri)",
            "Endfield OAuth-token parsing must only inspect the account binding-list endpoint.");
        AssertMethodContains(
            credentialWindowSource,
            "internal static bool TryGetEndfieldOAuthToken(CoreWebView2WebResourceRequestedEventArgs args, GameBiz gameBiz, out string oauthToken)",
            "query[\"appCode\"]",
            "Endfield OAuth-token parsing must require the endfield appCode query before using the token.");
        AssertMethodContains(
            credentialWindowSource,
            "internal static string GetInitialUrl(GameBiz gameBiz)",
            "GameBiz.endfield_cn or GameBiz.endfield_bilibili => EndfieldCnAccountUrl",
            "Endfield credential WebView should only map CN/Bilibili to the Hypergryph account page.");
        AssertMethodDoesNotContain(
            credentialWindowSource,
            "internal static string GetInitialUrl(GameBiz gameBiz)",
            "GameBiz.endfield_global",
            "Endfield global must not get an online gacha credential WebView URL while Global sync is deferred.");
    }

    private static void AssertHypergryphGachaLocalizationBoundaries()
    {
        string pageSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "Gacha", "GachaLogPage.xaml.cs"));
        string credentialWindowSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "Gacha", "ArknightsGachaCredentialWindow.xaml.cs"));
        string importServiceSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "Gacha", "ArknightsGachaService.Import.cs"));
        string designerSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward.Language", "Lang.Designer.cs"));
        string[] pageResourceNames =
        [
            "GachaLogPage_HoYoGachaUrlFlowNotSupported",
            "GachaLogPage_ArknightsOnlineSyncNotVerified",
            "GachaLogPage_GachaLanguageConversionNotSupported",
            "GachaLogPage_UIGF4NotSupportedUseJsonImportExport",
            "GachaLogPage_ArknightsExportModeOfficial",
            "GachaLogPage_ArknightsExportModeDerived",
            "GachaLogPage_SelectArknightsExportMode",
            "GachaLogPage_SelectArknightsExportModeDescription",
            "GachaLogPage_ArknightsImportSourceOfficial",
            "GachaLogPage_ArknightsImportSourceXiaoheihe",
            "GachaLogPage_SelectArknightsImportSource",
            "GachaLogPage_SelectArknightsImportSourceDescription",
            "GachaLogPage_ArknightsImportMissingUid",
            "GachaLogPage_ConfirmImportUid",
            "GachaLogPage_ConfirmImportArknightsToCurrentUid",
        ];
        string[] credentialWindowResourceNames =
        [
            "ArknightsGachaCredentialWindow_OnlineSyncNotVerified",
        ];
        string[] importServiceResourceNames =
        [
            "GachaLogPage_ArknightsImportSourceOfficial",
            "GachaLogPage_ArknightsImportSourceXiaoheihe",
            "ArknightsGachaService_OfficialImportRequiresObjectWithList",
            "ArknightsGachaService_ImportContainsListAndData",
            "ArknightsGachaService_OfficialImportRequiresList",
            "ArknightsGachaService_InfoUidMismatch",
            "ArknightsGachaService_ImportContainsMultipleUid",
            "ArknightsGachaService_ImportMissingUid",
            "ArknightsGachaService_XiaoheiheImportRequiresObject",
            "ArknightsGachaService_XiaoheiheImportRejectsList",
            "ArknightsGachaService_XiaoheiheImportRejectsAliasFields",
            "ArknightsGachaService_XiaoheiheDataRequiresObject",
            "ArknightsGachaService_XiaoheiheImportRejectsMixedDataAndRootGroups",
            "ArknightsGachaService_ImportMetadataSourceMismatch",
            "ArknightsGachaService_WarningInvalidIsNewSavedNull",
            "ArknightsGachaService_WarningOfficialRecordSkippedWithIndex",
            "ArknightsGachaService_WarningSkippedInvalidTimestampGroup",
            "ArknightsGachaService_WarningXiaoheiheGroupHasMoreThanTenCharacters",
            "ArknightsGachaService_SkipReasonMissingCharName",
            "ArknightsGachaService_SkipReasonMissingOrInvalidRarity",
            "ArknightsGachaService_SkipReasonMissingOrInvalidGachaTs",
            "ArknightsGachaService_SkipReasonMissingOrInvalidPos",
            "ArknightsGachaService_SkipReasonNonObjectGroup",
            "ArknightsGachaService_SkipReasonMissingPoolNameGroup",
            "ArknightsGachaService_SkipReasonMissingCharacterArrayGroup",
            "ArknightsGachaService_SkipReasonEmptyCharacterArrayGroup",
            "ArknightsGachaService_SkipReasonInvalidCharacterRecord",
            "ArknightsGachaService_SkipReasonMissingCharNameRecord",
            "ArknightsGachaService_SkipReasonInvalidRarityRecord",
            "ArknightsGachaService_NoImportableRecords",
            "ArknightsGachaService_ImportSummarySource",
            "ArknightsGachaService_ImportSummarySkippedGroups",
            "ArknightsGachaService_ImportSummarySkippedRecords",
            "ArknightsGachaService_ImportSummaryParsedRecords",
            "ArknightsGachaService_ImportSummaryImportedOrMergedRecords",
            "ArknightsGachaService_ImportSummaryFileDuplicates",
            "ArknightsGachaService_ImportSummaryConflictsKeptExisting",
            "ArknightsGachaService_ImportSummaryInferredCategories",
            "ArknightsGachaService_ImportSummaryCategoryMismatchWarnings",
            "ArknightsGachaService_ImportSummaryOfficialTimestampUpgrades",
            "ArknightsGachaService_ImportSummaryOfficialCategoryOverrides",
            "ArknightsGachaService_ImportSummaryWarnings",
            "ArknightsGachaService_ImportSummaryWarningItem",
            "ArknightsGachaService_ImportSummaryPartSeparator",
            "ArknightsGachaService_ImportSummaryWarningSeparator",
        ];
        string[] resourceNames = [.. pageResourceNames, .. credentialWindowResourceNames, .. importServiceResourceNames];

        foreach (string resourceName in pageResourceNames)
        {
            AssertContains($"Lang.{resourceName}", pageSource, $"Hypergryph gacha UI should use localized resource {resourceName}.");
        }
        foreach (string resourceName in credentialWindowResourceNames)
        {
            AssertContains($"Lang.{resourceName}", credentialWindowSource, $"Arknights credential window should use localized resource {resourceName}.");
        }
        foreach (string resourceName in importServiceResourceNames)
        {
            AssertContains($"Lang.{resourceName}", importServiceSource, $"Arknights gacha import service should use localized resource {resourceName}.");
        }
        foreach (string resourceName in resourceNames)
        {
            AssertContains($"public static string {resourceName}", designerSource, $"Lang.Designer.cs should expose {resourceName}.");
        }

        foreach (string resourceFileName in new[] { "Lang.resx", "Lang.zh-CN.resx", "Lang.zh-TW.resx" })
        {
            string source = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward.Language", resourceFileName));
            foreach (string resourceName in resourceNames)
            {
                AssertContains(
                    $"<data name=\"{resourceName}\"",
                    source,
                    $"{resourceFileName} must localize Hypergryph gacha resource {resourceName}.");
            }
        }

        string[] forbiddenHardcodedText =
        [
            "当前游戏暂未验证官方在线同步接口",
            "当前游戏不支持通过 HoYo 风格的 URL",
            "当前游戏暂不支持切换抽卡记录语言",
            "当前游戏不支持 UIGF v4.0",
            "导入文件缺少 UID",
            "确认导入 UID",
            "导入文件中存在缺少 UID",
            "请选择明日方舟寻访记录导出模式",
            "明日方舟导出模式",
            "请选择明日方舟寻访记录 JSON 的来源",
            "明日方舟导入来源",
            "Official - 仅官方字段",
            "Derived - 官方字段",
            "Starward / 官方格式",
            "小黑盒格式",
            "必须是 JSON object",
            "必须包含 list 数组",
            "同时包含 list 和 data",
            "记录 UID 不一致",
            "包含多个 UID",
            "不接受 list 字段",
            "不支持 records 或 gacha",
            "不能同时包含 data 和根级时间戳分组",
            "metadata 显示来源",
            "isNew 无法解析",
            "跳过非法时间戳分组",
            "跳过缺少卡池名分组",
            "跳过缺少干员数组分组",
            "跳过空干员数组分组",
            "跳过无效干员记录",
            "没有可导入记录",
            "来源：",
            "提示：",
        ];
        string[] localizedSources = [pageSource, credentialWindowSource, importServiceSource];

        foreach (string text in forbiddenHardcodedText)
        {
            foreach (string source in localizedSources)
            {
                AssertDoesNotContain(text, source, $"Hypergryph gacha text should be localized instead of hard-coded: {text}.");
            }
        }
    }

    private static void AssertHypergryphAnnouncementWindowBoundaries()
    {
        string launcherPageSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameLauncher", "GameLauncherPage.xaml.cs"));
        string bannerSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameLauncher", "GameBannerAndPost.xaml.cs"));
        string settingsSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameLauncher", "GameLauncherSettingDialog.xaml.cs"));
        string noticeServiceSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameLauncher", "GameNoticeService.cs"));
        string noticeClientSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward.Core", "GameNotice", "GameNoticeClient.cs"));
        string gameNoticeWindowSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameLauncher", "GameNoticeWindow.xaml.cs"));
        string windowSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameLauncher", "ArknightsAnnouncementWindow.xaml.cs"));
        string windowXamlSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameLauncher", "ArknightsAnnouncementWindow.xaml"));

        AssertMethodContainsBefore(
            bannerSource,
            "private async Task UpdateGameNoticeAlertAsync()",
            "_gameNoticeService.IsNoticeAlertAsync",
            "if (gameId is null)",
            "Hypergryph announcement support must return before HoYo notice red-dot polling.");
        AssertMethodDoesNotContain(
            bannerSource,
            "private async void OnGameAnnouncementSettingChanged(object _, GameAnnouncementSettingChangedMessage message)",
            "ShowBannerAndPost = true",
            "Re-enabling launcher feed must not show stale banners before fresh content has loaded.");
        AssertMethodContainsBefore(
            bannerSource,
            "private async void OnGameAnnouncementSettingChanged(object _, GameAnnouncementSettingChangedMessage message)",
            "ClearGameContentState();",
            "else",
            "Disabling launcher feed must clear stale banners, posts, and notice state instead of only hiding the control.");
        AssertMethodContainsBefore(
            bannerSource,
            "private async Task UpdateGameContentAsync()",
            "if (gameId is not null)",
            "ClearGameContentState();",
            "Launcher feed should clear stale banners and notice state when banner/post support is disabled.");
        AssertMethodContainsBefore(
            bannerSource,
            "private async Task UpdateGameContentAsync()",
            "GameLauncherFeedContent? content = await _hypergryphLauncherContentService.GetLauncherContentAsync(CurrentGameBiz);",
            "else",
            "Hypergryph feed lookup must run only through the capability-gated content service when GameId is absent.");
        AssertMethodContainsBefore(
            bannerSource,
            "private async Task UpdateGameContentAsync()",
            "PostGroups = content.PostGroups;",
            "ClearGameContentState();",
            "Launcher feed should clear stale banners and notice state when no content is available.");
        AssertMethodContainsBefore(
            bannerSource,
            "private async Task UpdateGameContentAsync()",
            "_logger.LogError",
            "ClearGameContentState();",
            "Launcher feed should clear stale banners and notice state after content load failures.");
        AssertMethodContains(
            bannerSource,
            "private void ClearGameContentState()",
            "Button_InGameNotices.Visibility = Visibility.Collapsed",
            "Clearing launcher feed state must hide any stale notice/announcement button.");
        AssertMethodContains(
            bannerSource,
            "private void ClearGameContentState()",
            "IsGameNoticesAlert = false",
            "Clearing launcher feed state must clear stale notice red-dot state.");
        AssertMethodContainsBefore(
            bannerSource,
            "private void GameBannerAndPost_Unloaded(object sender, RoutedEventArgs e)",
            "ClearGameContentState();",
            "_bannerTimer.Tick -= _bannerTimer_Tick;",
            "Launcher feed unload should clear stale cross-game banner, post, and notice state.");
        AssertMethodContainsBefore(
            bannerSource,
            "private void OpenGameNoticeWindow()",
            "new GameNoticeWindow",
            "if (gameId is null)",
            "Hypergryph announcement support must not reuse the HoYo notice window.");
        AssertMethodContainsBefore(
            bannerSource,
            "private void OpenGameNoticeWindow()",
            "new GameNoticeWindow",
            "if (!GameFeatureConfig.FromGameId(gameId).InGameNoticesWindow)",
            "Feed-side HoYo notice command must re-check InGameNoticesWindow before constructing the HoYo notice window.");
        AssertMethodContains(
            bannerSource,
            "private GameId? CurrentHoYoPlayGameId",
            "CurrentGameId.GameBiz == CurrentGameBiz",
            "Launcher feed controls must reject stale or mismatched GameId values before using HoYoPlay paths.");
        AssertMethodContains(
            bannerSource,
            "private GameId? CurrentHoYoPlayGameId",
            "GameId.IsSupportedHoYoPlayGameId(CurrentGameId)",
            "Launcher feed controls must accept only verified HoYoPlay GameIds before using HoYoPlay paths.");
        AssertMethodContainsBefore(
            bannerSource,
            "private async void Image_Banner_Tapped(object sender, TappedRoutedEventArgs e)",
            "Launcher.LaunchUriAsync(uri)",
            "CurrentHoYoPlayGameId is not null && uri.Scheme is (\"http\" or \"https\")",
            "HoYoPlay launcher banner clicks must keep the existing http/https-only external navigation boundary.");
        AssertMethodContainsBefore(
            bannerSource,
            "private async void Image_Banner_Tapped(object sender, TappedRoutedEventArgs e)",
            "Launcher.LaunchUriAsync(uri)",
            "HypergryphLauncherContentService.IsAllowedPublicNavigationUri(uri)",
            "Non-HoYoPlay launcher banner clicks must pass the shared public-content navigation filter before opening external URLs.");
        AssertMethodContainsBefore(
            launcherPageSource,
            "private void OpenHypergryphAnnouncementWindow()",
            "new ArknightsAnnouncementWindow(CurrentGameBiz)",
            "HypergryphGameRegistry.HasCapability(CurrentGameBiz, HypergryphGameCapabilityKind.AnnouncementWindow)",
            "Standalone Hypergryph announcement entry must check AnnouncementWindow capability before constructing the Arknights window.");
        AssertMethodContains(
            launcherPageSource,
            "private void InitializeGameFeature()",
            "CurrentHoYoPlayGameId is null",
            "Standalone Hypergryph announcement entry should be available from the launcher page for non-HoYoPlay games.");
        AssertMethodDoesNotContain(
            launcherPageSource,
            "private void InitializeGameFeature()",
            "HypergryphGameRegistry.HasCapability(CurrentGameBiz, HypergryphGameCapabilityKind.LauncherFeed)",
            "Standalone Hypergryph announcement entry must not depend on launcher feed support.");
        AssertMethodContainsBefore(
            bannerSource,
            "private void OpenGameNoticeWindow()",
            "new ArknightsAnnouncementWindow(CurrentGameBiz)",
            "HypergryphGameRegistry.HasCapability(CurrentGameBiz, HypergryphGameCapabilityKind.AnnouncementWindow) && HasPostGroups",
            "Feed-side Hypergryph announcement entry must check AnnouncementWindow capability and loaded post groups before constructing the Arknights window.");
        AssertMethodContainsBefore(
            settingsSource,
            "private async void GameLauncherSettingDialog_Loaded(object sender, RoutedEventArgs e)",
            "GameNoticeRedHotSettingVisibility = hasHoYoPlayNoticeWindow ? Visibility.Visible : Visibility.Collapsed;",
            "bool hasHoYoPlayNoticeWindow = GameFeatureConfig.FromGameBiz(CurrentGameBiz).InGameNoticesWindow;",
            "The HoYo notice red-dot toggle must remain gated by HoYo notice support, not Hypergryph announcement support.");
        AssertMethodContainsBefore(
            gameNoticeWindowSource,
            "private async Task InitializeWebViewAsync()",
            "_gameNoticeService.GetGameNoticeUrl(CurrentGameBiz)",
            "if (!GameFeatureConfig.FromGameBiz(CurrentGameBiz).InGameNoticesWindow)",
            "HoYo notice window must re-check InGameNoticesWindow before reading HoYo notice URLs.");
        AssertMethodContainsBefore(
            noticeServiceSource,
            "public string GetGameNoticeUrl(GameBiz biz)",
            "GetLastUid(biz)",
            "if (!GameFeatureConfig.FromGameBiz(biz).InGameNoticesWindow)",
            "HoYo notice URL service must reject unsupported games before reading HoYo UID state.");
        AssertMethodContainsBefore(
            noticeServiceSource,
            "public async Task<bool> IsNoticeAlertAsync(GameBiz gameBiz, CancellationToken cancellationToken = default)",
            "GetLastUid(gameBiz)",
            "if (!GameFeatureConfig.FromGameBiz(gameBiz).InGameNoticesWindow)",
            "HoYo notice red-dot service must reject unsupported games before reading HoYo UID state.");
        AssertMethodContainsBefore(
            noticeClientSource,
            "public static string GetGameNoticeUrl(GameBiz biz, long uid, string? lang = null)",
            "lang = LanguageUtil.FilterLanguage(lang);",
            "EnsureHoYoGameNoticeSupported(biz);",
            "Core HoYo notice URL builder must reject unsupported GameBiz before building HoYo notice URLs.");
        AssertMethodContainsBefore(
            noticeClientSource,
            "public async Task<bool> IsNoticeAlertAsync(GameBiz biz, long uid, string? lang = null, CancellationToken cancellationToken = default)",
            "lang = LanguageUtil.FilterLanguage(lang);",
            "EnsureHoYoGameNoticeSupported(biz);",
            "Core HoYo notice red-dot client must reject unsupported GameBiz before building HoYo notice URLs.");
        AssertContains(
            "GameBiz.nap_cn or GameBiz.nap_bilibili",
            noticeClientSource,
            "ZZZ Bilibili notice red-dot support must stay mapped to the ZZZ CN notice endpoint, not another HoYo game branch.");
        AssertContains(
            "getToken",
            windowSource,
            "Arknights announcement WebView should explicitly handle unsupported token bridge requests.");
        AssertMethodContainsBefore(
            windowSource,
            "private async void CoreWebView2_NavigationStarting(CoreWebView2 sender, CoreWebView2NavigationStartingEventArgs args)",
            "await LaunchExternalUriIfAllowedAsync(uri);",
            "args.Cancel = true;",
            "Arknights announcement WebView must cancel external navigation before optional system-browser launch.");
        AssertMethodDoesNotContain(
            windowSource,
            "private async void CoreWebView2_NavigationStarting(CoreWebView2 sender, CoreWebView2NavigationStartingEventArgs args)",
            "Launcher.LaunchUriAsync",
            "Arknights announcement WebView navigation interception must not directly open unfiltered external URLs.");
        AssertMethodDoesNotContain(
            windowSource,
            "private async void CoreWebView2_NewWindowRequested(CoreWebView2 sender, CoreWebView2NewWindowRequestedEventArgs args)",
            "Launcher.LaunchUriAsync",
            "Arknights announcement WebView new-window handling must not directly open unfiltered external URLs.");
        AssertMethodDoesNotContain(
            windowSource,
            "private async void CoreWebView2_WebMessageReceived(CoreWebView2 sender, CoreWebView2WebMessageReceivedEventArgs args)",
            "Launcher.LaunchUriAsync",
            "Arknights announcement WebView bridge messages must not directly open unfiltered external URLs.");
        AssertMethodContainsBefore(
            windowSource,
            "private static async Task LaunchExternalUriIfAllowedAsync(Uri uri)",
            "Launcher.LaunchUriAsync(uri)",
            "HypergryphLauncherContentService.IsAllowedPublicNavigationUri(uri)",
            "Arknights announcement WebView external launches must pass the shared public-content navigation filter.");
        AssertMethodDoesNotContain(
            windowSource,
            "private const string ArknightsBridgeScript",
            "miHoYoGameJSSDK",
            "Arknights announcement WebView must not inject a HoYo notice bridge.");
        AssertMethodContains(
            windowSource,
            "private const string ArknightsBridgeScript",
            "isTopRightCloseClick",
            "Hypergryph announcement WebView must translate the in-page top-right close button into a host window close request.");
        AssertMethodContains(
            windowSource,
            "private const string ArknightsBridgeScript",
            "window.innerWidth - edge",
            "Hypergryph announcement WebView close hit-test must stay scoped to the page top-right corner.");
        AssertMethodContains(
            windowSource,
            "private async Task<Uri> GetAnnouncementCenterUriAsync()",
            "GameBiz.arknights_cn or GameBiz.arknights_bilibili => ArknightsWindowsAnnouncementCenterUri",
            "Arknights announcement window must map CN and Bilibili Arknights values to the embedded WebView home.");
        AssertMethodContains(
            windowSource,
            "private async Task<Uri> GetAnnouncementCenterUriAsync()",
            "GameBiz.endfield_cn or GameBiz.endfield_bilibili => await CreateEndfieldAnnouncementCenterUriAsync()",
            "Endfield CN/B announcement window must use the verified game-internal gate_bulletin WebView path.");
        AssertMethodDoesNotContain(
            windowSource,
            "private async Task<Uri> GetAnnouncementCenterUriAsync()",
            "GameBiz.endfield_global",
            "Endfield global announcement window must stay disabled until a separate official contract is verified.");
        AssertContains(
            "https://ef-webview.hypergryph.com/page/gate_bulletin",
            windowSource,
            "Endfield announcement window must use the HAR-verified gate_bulletin WebView home.");
        AssertMethodContainsBefore(
            windowSource,
            "private async Task<Uri> CreateEndfieldAnnouncementCenterUriAsync()",
            "query[\"u8_token\"] = credentials.U8Token",
            "EndfieldGachaCredentials credentials = await CaptureEndfieldCredentialsAsync();",
            "Endfield announcement window must capture a short-lived U8 token before building the gate_bulletin URL.");
        AssertMethodContainsBefore(
            windowSource,
            "private async Task<Uri> CreateEndfieldAnnouncementCenterUriAsync()",
            "query[\"u8_token\"] = credentials.U8Token",
            "string.IsNullOrWhiteSpace(credentials.U8Token)",
            "Endfield announcement window must reject empty U8 tokens before navigating to gate_bulletin.");
        AssertMethodContains(
            windowSource,
            "private async Task<Uri> CreateEndfieldAnnouncementCenterUriAsync()",
            "query[\"platform\"] = \"Windows\"",
            "Endfield announcement gate URL must include the Windows platform parameter.");
        AssertMethodContains(
            windowSource,
            "private async Task<Uri> CreateEndfieldAnnouncementCenterUriAsync()",
            "query[\"channel\"] = identity.Channel.ToString",
            "Endfield announcement gate URL must use the verified Hypergryph channel identity.");
        AssertMethodContains(
            windowSource,
            "private async Task<Uri> CreateEndfieldAnnouncementCenterUriAsync()",
            "query[\"subChannel\"] = identity.SubChannel.ToString",
            "Endfield announcement gate URL must use the verified Hypergryph sub-channel identity.");
        AssertContains(
            "x:Name=\"credentialWebView\"",
            windowXamlSource,
            "Endfield announcement window must host a silent credential WebView inside the announcement window instead of opening a second visible window.");
        AssertContains(
            "Name=\"webview\"",
            windowXamlSource,
            "Hypergryph announcement window must keep the announcement WebView declared in XAML.");
        AssertMethodDoesNotContain(
            windowXamlSource,
            "<WebView2 Name=\"webview\"",
            "Visibility=\"Collapsed\"",
            "Announcement WebView must not start collapsed because WebView2 can leave CoreWebView2 null when initialized from a collapsed element.");
        AssertMethodContains(
            windowSource,
            "private async void Grid_Loaded(object sender, RoutedEventArgs e)",
            "await webview.EnsureCoreWebView2Async();",
            "Announcement WebView must use the process-level WebView2 environment so it stays compatible with the in-window credential WebView initialized first.");
        AssertMethodDoesNotContain(
            windowSource,
            "private async void Grid_Loaded(object sender, RoutedEventArgs e)",
            "CreateWithOptionsAsync",
            "Announcement WebView must not create a custom WebView2 environment after the credential WebView has initialized with the process WebView2 user data folder.");
        AssertMethodContains(
            windowSource,
            "private void CoreWebView2_NavigationCompleted(CoreWebView2 sender, CoreWebView2NavigationCompletedEventArgs args)",
            "ShowAnnouncementWebView();",
            "Announcement WebView should become visible only after navigation succeeds.");
        AssertContains(
            "Opacity=\"0\"",
            windowXamlSource,
            "Endfield announcement credential WebView must stay hidden while the announcement window shows its normal loading state.");
        AssertMethodDoesNotContain(
            windowSource,
            "private async Task<EndfieldGachaCredentials> CaptureEndfieldCredentialsAsync()",
            "new ArknightsGachaCredentialWindow",
            "Endfield announcement window must not open a separate credential window for the megaphone flow.");
        AssertMethodContains(
            windowSource,
            "private async Task<EndfieldGachaCredentials> CaptureEndfieldCredentialsAsync()",
            "credentialWebView.EnsureCoreWebView2Async()",
            "Endfield announcement window must use the hidden credential WebView for silent account-center capture.");
        AssertMethodContains(
            windowSource,
            "private async Task<EndfieldGachaCredentials> CaptureEndfieldCredentialsAsync()",
            "ArknightsGachaCredentialWindow.GetEndfieldLoginCaptureScript(_gameBiz)",
            "Endfield announcement silent capture must reuse the existing login-token capture script.");
        AssertMethodContains(
            windowSource,
            "private async Task<EndfieldGachaCredentials> CaptureEndfieldCredentialsAsync()",
            "coreWebView2.Navigate(ArknightsGachaCredentialWindow.GetInitialUrl(_gameBiz))",
            "Endfield announcement silent capture must navigate to the verified account-center URL.");
        AssertMethodContains(
            windowSource,
            "private async Task<EndfieldGachaCredentials> CaptureEndfieldCredentialsAsync()",
            "Task.Delay(EndfieldSilentCredentialCaptureTimeout)",
            "Endfield announcement credential capture must first try a short silent account-center capture.");
        AssertMethodContainsBefore(
            windowSource,
            "private async Task<EndfieldGachaCredentials> CaptureEndfieldCredentialsAsync()",
            "Task.Delay(EndfieldInteractiveCredentialCaptureTimeout)",
            "ShowEndfieldCredentialWebView();",
            "Endfield announcement capture must reveal the same in-window credential WebView when silent capture has no usable login state.");
        AssertMethodContains(
            windowSource,
            "private void ShowEndfieldCredentialWebView()",
            "credentialWebView.IsHitTestVisible = true",
            "Endfield announcement same-window fallback must make the account-center WebView interactive.");
        AssertMethodContains(
            windowSource,
            "private void HideEndfieldCredentialWebView()",
            "credentialWebView.IsHitTestVisible = false",
            "Endfield announcement credential WebView must return to hidden mode after capture finishes.");
        AssertMethodContainsBefore(
            windowSource,
            "private async void CredentialWebView_WebResourceRequested(CoreWebView2 sender, CoreWebView2WebResourceRequestedEventArgs args)",
            "ArknightsGachaCredentialWindow.TryGetEndfieldCredentials(args, _gameBiz, out EndfieldGachaCredentials endfieldCredentials)",
            "if (_isEndfieldCredentialCapturing)",
            "Endfield announcement silent capture must ignore later resource requests while credential exchange is in progress.");
        AssertMethodContainsBefore(
            windowSource,
            "private async void CredentialWebView_WebResourceRequested(CoreWebView2 sender, CoreWebView2WebResourceRequestedEventArgs args)",
            "await CompleteEndfieldOAuthCredentialCaptureAsync(oauthToken)",
            "ArknightsGachaCredentialWindow.TryGetEndfieldOAuthToken(args, _gameBiz, out string oauthToken)",
            "Endfield announcement silent capture must continue from the account-center binding-list OAuth token.");
        AssertMethodContainsBefore(
            windowSource,
            "private async Task CompleteEndfieldOAuthCredentialCaptureAsync(string oauthToken)",
            "CompleteEndfieldCredentialCapture(credentials)",
            "GetEndfieldGachaCredentialsFromOAuthTokenAsync(_gameBiz, oauthToken, preferredUid)",
            "Endfield announcement silent capture must exchange OAuth token for a short-lived U8 token before opening gate_bulletin.");
        AssertMethodContains(
            windowSource,
            "private static bool IsAllowedInternalUri(Uri uri)",
            "ef-webview.hypergryph.com",
            "Endfield announcement WebView must allow the verified ef-webview host internally.");
        AssertMethodContains(
            windowSource,
            "private static bool IsAllowedInternalUri(Uri uri)",
            "uri.AbsolutePath is \"/page/gate_bulletin\" or \"/analytics/collect\"",
            "Endfield announcement WebView must keep ef-webview internal navigation limited to the verified gate page and analytics path.");
        AssertMethodContains(
            windowSource,
            "private static bool IsAllowedInternalUri(Uri uri)",
            "game-hub.hypergryph.com",
            "Endfield announcement WebView must allow the game-hub bulletin API host used by the gate page.");
        AssertMethodContains(
            windowSource,
            "private static bool IsAllowedInternalUri(Uri uri)",
            "uri.AbsolutePath.StartsWith(\"/bulletin/\"",
            "Endfield announcement WebView must keep game-hub internal navigation limited to bulletin routes.");
        AssertDoesNotContain(
            "EndfieldNewsCenterUri",
            windowSource,
            "Endfield official website news center must not be wired to the game-internal announcement window.");
        AssertMethodDoesNotContain(
            windowSource,
            "private static bool IsAllowedInternalUri(Uri uri)",
            "endfield.hypergryph.com",
            "Endfield official website pages must not be treated as internal game announcement WebView navigation.");
        AssertDoesNotContain(
            "ef-webview.hypergryph.com/gameBulletin",
            windowSource,
            "Endfield announcement window must not use the unverified ef-webview gameBulletin route.");
        AssertMethodContains(
            windowSource,
            "private async Task<Uri> GetAnnouncementCenterUriAsync()",
            "_ => throw new NotSupportedException",
            "Arknights announcement window must reject unsupported Hypergryph GameBiz values instead of falling back to a public website or store page.");

        LoadStarwardAssembly();
        Type contentServiceType = AssertNotNull(
            Type.GetType("Starward.Features.GameLauncher.HypergryphLauncherContentService, Starward", throwOnError: false),
            "HypergryphLauncherContentService type should be available.");
        AssertPublicContentNavigationFilter(contentServiceType);
    }

    private static void AssertHypergryphLauncherServiceBoundaries()
    {
        LoadStarwardAssembly();
        Type launcherServiceType = AssertNotNull(
            Type.GetType("Starward.Features.GameLauncher.GameLauncherService, Starward", throwOnError: false),
            "GameLauncherService type should be available.");
        string launcherSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameLauncher", "GameLauncherService.cs"));

        foreach (GameBiz gameBiz in KnownHypergryphGames)
        {
            AssertFalse(InvokeBool(launcherServiceType, "IsHoYoPlayGame", gameBiz), $"{gameBiz} must not be a HoYoPlay game.");
            AssertTrue(InvokeBool(launcherServiceType, "IsHypergryphGame", gameBiz), $"{gameBiz} should be a Hypergryph game.");
        }

        AssertLauncherServicePackageGates(GameBiz.arknights_cn, true, true, false, false);
        AssertLauncherServicePackageGates(GameBiz.arknights_bilibili, true, true, false, false);
        AssertLauncherServicePackageGates(GameBiz.endfield_cn, true, true, false, false);
        AssertLauncherServicePackageGates(GameBiz.arknights_global, false, false, false, false);
        AssertLauncherServicePackageGates(GameBiz.endfield_global, false, false, false, false);
        AssertLauncherServicePackageGates(GameBiz.endfield_bilibili, false, false, false, false);

        AssertEqual("Arknights.exe", InvokeNullableString(launcherServiceType, "GetGameExeName", GameBiz.arknights_cn), "arknights_cn local exe mismatch.");
        AssertNull(InvokeNullableString(launcherServiceType, "GetGameExeName", GameBiz.arknights_global), "arknights_global must not infer a local exe name.");
        AssertEqual("Arknights.exe", InvokeNullableString(launcherServiceType, "GetGameExeName", GameBiz.arknights_bilibili), "arknights_bilibili local exe mismatch.");
        AssertEqual("Endfield.exe", InvokeNullableString(launcherServiceType, "GetGameExeName", GameBiz.endfield_cn), "endfield_cn local exe mismatch.");
        AssertEqual("Endfield.exe", InvokeNullableString(launcherServiceType, "GetGameExeName", GameBiz.endfield_global), "endfield_global local exe mismatch.");
        AssertNull(InvokeNullableString(launcherServiceType, "GetGameExeName", GameBiz.endfield_bilibili), "endfield_bilibili must not infer a local exe name.");

        AssertMethodContainsBefore(
            launcherSource,
            "public static string? GetGameInstallPath(GameId gameId)",
            "return GetGameInstallPath(gameId.GameBiz);",
            "EnsureHoYoPlayGame(gameId)",
            "HoYoPlay GameId install-path overload must reject non-HoYoPlay GameBiz before using GameId state.");
        AssertMethodContainsBefore(
            launcherSource,
            "public static string? GetGameInstallPath(GameId gameId, out bool storageRemoved)",
            "return GetGameInstallPath(gameId.GameBiz, out storageRemoved);",
            "EnsureHoYoPlayGame(gameId)",
            "HoYoPlay GameId install-path overload with removable-state must reject non-HoYoPlay GameBiz before using GameId state.");
        AssertMethodContainsBefore(
            launcherSource,
            "public static string? ChangeGameInstallPath(GameId gameId, string? path)",
            "return ChangeGameInstallPath(gameId.GameBiz, path);",
            "EnsureHoYoPlayGame(gameId)",
            "HoYoPlay GameId install-path writer must reject non-HoYoPlay GameBiz before writing GameBiz path settings.");
        AssertMethodContainsBefore(
            launcherSource,
            "public async Task<Version?> GetLocalGameVersionAsync(GameId gameId, string? installPath = null)",
            "GetLocalGameVersionAsync(gameId.GameBiz, installPath)",
            "EnsureHoYoPlayGame(gameId)",
            "HoYoPlay GameId local-version overload must reject non-HoYoPlay GameBiz before using GameId state.");
        AssertMethodContainsBefore(
            launcherSource,
            "public async Task<(Version? Latest, Version? Predownload)> GetLatestGameVersionAsync(GameId gameId)",
            "_hoYoPlayService.GetGameConfigAsync(gameId)",
            "EnsureHoYoPlayGame(gameId)",
            "HoYoPlay GameId package-version overload must reject non-HoYoPlay GameBiz before HoYoPlay metadata APIs.");
        AssertMethodContainsBefore(
            launcherSource,
            "public async Task<string> GetGameExeNameAsync(GameId gameId)",
            "_hoYoPlayService.GetGameConfigAsync(gameId)",
            "EnsureHoYoPlayGame(gameId)",
            "HoYoPlay GameId exe-name overload must reject non-HoYoPlay GameBiz before HoYoPlay config APIs.");
        AssertMethodContainsBefore(
            launcherSource,
            "public async Task<bool> IsGameExeExistsAsync(GameId gameId, string? installPath = null)",
            "GetGameInstallPath(gameId)",
            "EnsureHoYoPlayGame(gameId)",
            "HoYoPlay GameId exe-exists overload must reject non-HoYoPlay GameBiz before path/config lookup.");
        AssertMethodContainsBefore(
            launcherSource,
            "public async Task<Process?> GetGameProcessAsync(GameId gameId)",
            "GetGameExeNameAsync(gameId)",
            "EnsureHoYoPlayGame(gameId)",
            "HoYoPlay GameId process overload must reject non-HoYoPlay GameBiz before process identity lookup.");
        AssertMethodContainsBefore(
            launcherSource,
            "public async Task<Process?> StartGameAsync(GameId gameId, string? installPath = null)",
            "GetGameProcessAsync(gameId)",
            "EnsureHoYoPlayGame(gameId)",
            "HoYoPlay GameId start overload must reject non-HoYoPlay GameBiz before launch/auth-ticket work.");
        AssertMethodContainsBefore(
            launcherSource,
            "public static string? GetThirdPartyToolPath(GameId gameId)",
            "return GetThirdPartyToolPath(gameId.GameBiz);",
            "EnsureHoYoPlayGame(gameId)",
            "HoYoPlay GameId third-party path reader must reject non-HoYoPlay GameBiz before reading path settings.");
        AssertMethodContainsBefore(
            launcherSource,
            "public static string? SetThirdPartyToolPath(GameId gameId, string? path)",
            "return SetThirdPartyToolPath(gameId.GameBiz, path);",
            "EnsureHoYoPlayGame(gameId)",
            "HoYoPlay GameId third-party path writer must reject non-HoYoPlay GameBiz before writing path settings.");

        AssertTrue(InvokeBool(launcherServiceType, "ShouldConfigureCustomLaunch", GameBiz.arknights_global), "arknights_global should use custom-launch setup instead of package install.");
        AssertFalse(InvokeBool(launcherServiceType, "ShouldConfigureCustomLaunch", GameBiz.endfield_global), "endfield_global should use verified local exe locate flow.");
        AssertTrue(InvokeBool(launcherServiceType, "ShouldConfigureCustomLaunch", GameBiz.endfield_bilibili), "endfield_bilibili should use custom-launch setup instead of inferred local exe.");
        AssertMethodContains(
            launcherSource,
            "public static string? GetSelectableGameInstallPath(GameBiz gameBiz)",
            "if (IsHoYoPlayGame(gameBiz) || CanInstallGamePackage(gameBiz))",
            "Selector-visible local paths should accept package-managed games without re-validating local executable identity.");
        AssertMethodContains(
            launcherSource,
            "public static string? GetSelectableGameInstallPath(GameBiz gameBiz)",
            "HypergryphGameRegistry.FromGameBiz(gameBiz)?.LocalIdentity?.ExecutableName",
            "Selector-visible non-package Hypergryph paths must use only verified local executable identities.");
        AssertMethodContains(
            launcherSource,
            "public static string? GetSelectableGameInstallPath(GameBiz gameBiz)",
            "File.Exists(Path.Join(installPath, exeName))",
            "Selector-visible non-package Hypergryph paths must verify the executable before accepting a saved install directory.");
        string arknightsGlobalUnsupportedMessage = AssertNotNull(
            InvokeNullableString(launcherServiceType, "GetUnsupportedGameFeatureMessage", GameBiz.arknights_global),
            "arknights_global should show a package-unsupported launcher message.");
        string endfieldGlobalUnsupportedMessage = AssertNotNull(
            InvokeNullableString(launcherServiceType, "GetUnsupportedGameFeatureMessage", GameBiz.endfield_global),
            "endfield_global should show a package-unsupported launcher message.");
        string arknightsCnUnsupportedMessage = AssertNotNull(
            InvokeNullableString(launcherServiceType, "GetUnsupportedGameFeatureMessage", GameBiz.arknights_cn),
            "arknights_cn should still have a message for unsupported package-adjacent actions.");
        string arknightsBilibiliUnsupportedMessage = AssertNotNull(
            InvokeNullableString(launcherServiceType, "GetUnsupportedGameFeatureMessage", GameBiz.arknights_bilibili),
            "arknights_bilibili should still have a message for unsupported package-adjacent actions.");
        string endfieldCnUnsupportedMessage = AssertNotNull(
            InvokeNullableString(launcherServiceType, "GetUnsupportedGameFeatureMessage", GameBiz.endfield_cn),
            "endfield_cn should still have a message for unsupported package-adjacent actions.");
        AssertFalse(
            arknightsGlobalUnsupportedMessage == endfieldGlobalUnsupportedMessage,
            "arknights_global should use the Arknights-specific unsupported-package message.");
        AssertFalse(
            arknightsCnUnsupportedMessage == arknightsGlobalUnsupportedMessage,
            "Package-capable Arknights channels must not use the local-only Arknights unsupported-package message.");
        AssertFalse(
            arknightsCnUnsupportedMessage == endfieldGlobalUnsupportedMessage,
            "Package-capable channels must not use the generic unverified-provider message.");
        AssertEqual(
            arknightsCnUnsupportedMessage,
            arknightsBilibiliUnsupportedMessage,
            "Package-capable Arknights channels should use the same advanced unsupported-feature message.");
        AssertEqual(
            arknightsCnUnsupportedMessage,
            endfieldCnUnsupportedMessage,
            "Package-capable Hypergryph channels should use the advanced unsupported-feature message.");
        AssertMethodContains(
            launcherSource,
            "private static void EnsureHoYoPlayGame(GameId gameId)",
            "GameId.IsSupportedHoYoPlayGameId(gameId)",
            "Launcher service GameId overloads must use the shared supported HoYoPlay GameId guard.");
        AssertMethodContains(
            launcherSource,
            "public static string? GetUnsupportedGameFeatureMessage(GameBiz gameBiz)",
            "if (!CanInstallGamePackage(gameBiz))",
            "Arknights unsupported-package UX should use its game-specific message only for channels without verified package install.");
        AssertMethodContains(
            launcherSource,
            "public static string? GetUnsupportedGameFeatureMessage(GameBiz gameBiz)",
            "Lang.GameLauncher_HypergryphUnsupportedFeatures",
            "Non-Arknights Hypergryph unsupported-package UX should use the generic provider message.");
        AssertMethodContains(
            launcherSource,
            "public static string? GetUnsupportedGameFeatureMessage(GameBiz gameBiz)",
            "Lang.GameLauncher_HypergryphAdvancedUnsupportedFeatures",
            "Package-capable Hypergryph channels should use a message that only denies unverified advanced package features.");

        MethodInfo[] hypergryphStartGameOverloads = launcherServiceType
            .GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Where(x => x.Name == "StartGameAsync")
            .Where(x => x.GetParameters().FirstOrDefault()?.ParameterType == typeof(GameBiz))
            .ToArray();
        AssertEqual(1, hypergryphStartGameOverloads.Length, "Hypergryph GameBiz start should expose one direct-launch overload.");
        ParameterInfo[] parameters = hypergryphStartGameOverloads[0].GetParameters();
        AssertEqual(1, parameters.Length, "Hypergryph GameBiz start must not accept a protocol-supplied install path.");
        AssertEqual(typeof(GameBiz), parameters[0].ParameterType, "Hypergryph GameBiz start should be keyed only by GameBiz.");

        AssertMethodContainsBefore(
            launcherSource,
            "public static string? GetThirdPartyToolPath(GameBiz gameBiz)",
            "AppConfig.GetCustomLaunchExecutablePath(gameBiz)",
            "IsHypergryphGame(gameBiz)",
            "Hypergryph custom launch path reads must use the GameBiz custom-launch executable setting.");
        AssertMethodContainsBefore(
            launcherSource,
            "public static string? SetThirdPartyToolPath(GameBiz gameBiz, string? path)",
            "AppConfig.SetCustomLaunchExecutablePath(gameBiz, relativePath)",
            "IsHypergryphGame(gameBiz)",
            "Hypergryph custom launch path writes must use the GameBiz custom-launch executable setting.");
        AssertMethodContainsBefore(
            launcherSource,
            "public static string? SetThirdPartyToolPath(GameBiz gameBiz, string? path)",
            "AppConfig.SetCustomLaunchExecutablePath(gameBiz, null)",
            "IsHypergryphGame(gameBiz)",
            "Hypergryph missing custom launch paths must clear the GameBiz custom-launch executable setting.");
    }

    private static void AssertHypergryphOfficialWebsiteBoundaries()
    {
        LoadStarwardAssembly();
        Type launcherPageType = AssertNotNull(
            Type.GetType("Starward.Features.GameLauncher.GameLauncherPage, Starward", throwOnError: false),
            "GameLauncherPage type should be available.");

        var arknightsGlobalUri = InvokeNullableUri(launcherPageType, "GetOfficialWebsiteUri", GameBiz.arknights_global);
        AssertEqual("https://www.arknights.global/", arknightsGlobalUri?.AbsoluteUri, "arknights_global website should be the public official site.");
        AssertUriDoesNotPointToStore(arknightsGlobalUri, "arknights_global public website must not be a store/download redirect.");
        AssertNull(InvokeNullableUri(launcherPageType, "GetSklandCommunityUri", GameBiz.arknights_global), "arknights_global must not expose CN Skland community links.");

        foreach (GameBiz gameBiz in KnownHypergryphGames)
        {
            AssertUriDoesNotPointToStore(InvokeNullableUri(launcherPageType, "GetOfficialWebsiteUri", gameBiz), $"{gameBiz} official website must not be a store/download redirect.");
            AssertUriDoesNotPointToStore(InvokeNullableUri(launcherPageType, "GetSklandCommunityUri", gameBiz), $"{gameBiz} community link must not be a store/download redirect.");
        }

        string launcherPageSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameLauncher", "GameLauncherPage.xaml.cs"));
        AssertMethodContains(
            launcherPageSource,
            "private async Task OpenOfficialWebsiteAsync()",
            "Launcher.LaunchUriAsync(uri)",
            "Official website entry should remain a public external-navigation action.");
        AssertMethodDoesNotContain(
            launcherPageSource,
            "private async Task OpenOfficialWebsiteAsync()",
            "StartInstallAsync",
            "Official website entry must not start package installation.");
        AssertMethodDoesNotContain(
            launcherPageSource,
            "private async Task OpenOfficialWebsiteAsync()",
            "GetLatestGameAsync",
            "Official website entry must not fetch package metadata.");
        AssertMethodContains(
            launcherPageSource,
            "private async Task OpenSklandCommunityAsync()",
            "Launcher.LaunchUriAsync(uri)",
            "Skland community entry should remain a public external-navigation action.");
        AssertMethodDoesNotContain(
            launcherPageSource,
            "private async Task OpenSklandCommunityAsync()",
            "StartInstallAsync",
            "Skland community entry must not start package installation.");
        AssertMethodDoesNotContain(
            launcherPageSource,
            "private async Task OpenSklandCommunityAsync()",
            "zonai.skland.com",
            "Skland community entry must not call signed or account-bound Skland APIs.");
    }

    private static void AssertHypergryphExternalDownloadUrlBoundaries()
    {
        string repoRoot = GetRepoRoot();
        string[] productSourceRoots =
        [
            Path.Join(repoRoot, "src", "Starward"),
            Path.Join(repoRoot, "src", "Starward.Core"),
            Path.Join(repoRoot, "src", "Starward.RPC"),
        ];

        string[] forbiddenDownloadFallbacks =
        [
            "www.arknights.global/api/resource/game-download-link",
            "play.google.com/pc-store/games/details?id=com.YoStarEN.Arknights",
            "launcher-web.gryphline.com",
            "game-config.gryphline.com",
            "https://d.gryphline.com",
            "GRYPHLINK_v",
            "GryphlineLauncher_v",
            "HypergryphLauncher_v",
            "launcher.gryphline.com/game/latest/",
            "launcher.gryphline.com/launcher/latest/",
            "launcher.gryphline.com/launcher/get_latest_launcher",
            "launcher.hypergryph.com/game/latest/",
            "launcher.hypergryph.com/launcher/latest/",
            "launcher.hypergryph.com/launcher/get_latest_launcher",
        ];

        foreach (string file in EnumerateProductTextFiles(productSourceRoots))
        {
            string source = File.ReadAllText(file);
            source = RemoveAllowedHypergryphNavigationBlocklistSource(repoRoot, file, source);
            foreach (string forbidden in forbiddenDownloadFallbacks)
            {
                AssertDoesNotContain(
                    forbidden,
                    source,
                    $"Product code must not hard-code external store, direct binary, or standalone launcher URLs as package-management fallbacks. File: {Path.GetRelativePath(repoRoot, file)}");
            }
        }
    }

    private static string RemoveAllowedHypergryphNavigationBlocklistSource(string repoRoot, string file, string source)
    {
        string relativePath = Path.GetRelativePath(repoRoot, file).Replace('\\', '/');
        if (relativePath != "src/Starward/Features/GameLauncher/HypergryphLauncherContentService.cs")
        {
            return source;
        }

        source = RemoveMethodSource(source, "private static bool IsBlockedNavigationHost(string host)");
        source = RemoveMethodSource(source, "private static bool IsBlockedNavigationPath(string pathAndQuery)");
        return source;
    }

    private static string RemoveMethodSource(string source, string methodSignature)
    {
        int methodStart = source.IndexOf(methodSignature, StringComparison.Ordinal);
        if (methodStart < 0)
        {
            return source;
        }

        int methodEnd = GetMethodEnd(source, methodStart + methodSignature.Length);
        return source.Remove(methodStart, methodEnd - methodStart);
    }


    private static void AssertHypergryphPrimaryActionBoundaries()
    {
        string source = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameLauncher", "GameLauncherPage.xaml.cs"));

        AssertMethodDoesNotContain(
            source,
            "private async Task ClickStartGameButtonAsync()",
            "LaunchUriAsync",
            "The launcher primary action must not open external website, store, or launcher-installer URLs.");
        AssertMethodDoesNotContain(
            source,
            "private async Task ClickStartGameButtonAsync()",
            "OpenOfficialWebsite",
            "The launcher primary action must not reuse the external official-website command.");
        AssertMethodDoesNotContain(
            source,
            "private async Task ClickStartGameButtonAsync()",
            "GetOfficialWebsiteUri",
            "The launcher primary action must not resolve public website/download URLs.");

        AssertMethodContains(
            source,
            "private async void CheckGameVersion()",
            "ClearGameVersionState();",
            "Launcher version checks must clear stale version and predownload UI state before recalculating a game.");
        AssertMethodContainsBefore(
            source,
            "private async void CheckGameVersion()",
            "GameInstallPath = GameLauncherService.GetGameInstallPath(CurrentGameBiz);",
            "ClearGameVersionState();",
            "Launcher version checks must reset stale state before reading the current game install path.");
        AssertMethodContains(
            source,
            "private void ClearGameVersionState()",
            "localGameVersion = null;",
            "Clearing launcher version state must drop stale local version values.");
        AssertMethodContains(
            source,
            "private void ClearGameVersionState()",
            "latestGameVersion = null;",
            "Clearing launcher version state must drop stale latest version values.");
        AssertMethodContains(
            source,
            "private void ClearGameVersionState()",
            "predownloadGameVersion = null;",
            "Clearing launcher version state must drop stale predownload version values.");
        AssertMethodContains(
            source,
            "private void ClearGameVersionState()",
            "IsPredownloadButtonEnabled = false;",
            "Clearing launcher version state must hide stale predownload UI.");
        AssertMethodContains(
            source,
            "private void ClearGameVersionState()",
            "IsPredownloadFinished = false;",
            "Clearing launcher version state must reset stale predownload completion state.");
        AssertMethodContains(
            source,
            "private void ClearGameVersionState()",
            "IsInstallPathRemovableTipEnabled = false;",
            "Clearing launcher version state must reset stale removable-storage warnings.");

        AssertMethodContains(
            source,
            "private async void CheckGameVersion()",
            "GameState = GameLauncherService.CanInstallGamePackage(CurrentGameBiz)",
            "No-install-path GameBiz-only launcher state must choose install only behind the package capability gate.");
        AssertMethodContains(
            source,
            "private async void CheckGameVersion()",
            "GameState = GameLauncherService.ShouldConfigureCustomLaunch(CurrentGameBiz) ? GameState.ConfigureLaunch : GameState.LocateGame;",
            "Unsupported GameBiz-only launcher state must fall back to local configuration or locate flow, not external download navigation.");
        AssertMethodContainsBefore(
            source,
            "private async Task ClickStartGameButtonAsync()",
            "ShowGameLauncherSettingDialogAsync(GameLauncherSettingDialogPage.StartupArguments)",
            "case GameState.ConfigureLaunch:",
            "GameBiz-only custom-launch setup should open the startup arguments page directly from the primary action.");
        AssertMethodContainsBefore(
            source,
            "private async Task LocateGameAsync()",
            "ShowGameLauncherSettingDialogAsync(GameLauncherSettingDialogPage.StartupArguments)",
            "GameLauncherService.ShouldConfigureCustomLaunch(CurrentGameBiz)",
            "Locate flow for custom-launch-only games should redirect to startup configuration instead of external download navigation.");
        AssertMethodContains(
            source,
            "private async Task ShowGameLauncherSettingDialogAsync(GameLauncherSettingDialogPage initialPage)",
            "CurrentGameId = CurrentHoYoPlayGameId,",
            "Launcher settings dialog must receive only the verified current HoYoPlay GameId.");
        AssertMethodContainsBefore(
            source,
            "private async Task InstallGameAsync()",
            "new InstallGameDialog",
            "!GameLauncherService.CanInstallGamePackage(CurrentGameBiz)",
            "Primary install action must reject unsupported package capability before showing the install dialog.");
        AssertMethodContainsBefore(
            source,
            "private async Task ResumeDownloadAsync()",
            "StartInstallAsync",
            "!GameLauncherService.CanInstallGamePackage(CurrentGameBiz)",
            "Primary resume action must reject unsupported package capability before starting a package task.");
        AssertMethodContainsBefore(
            source,
            "private async Task UpdateGameAsync()",
            "StartUpdateAsync",
            "!GameLauncherService.CanInstallGamePackage(CurrentGameBiz)",
            "Primary update action must reject unsupported package capability before starting a package task.");
        AssertMethodContainsBefore(
            source,
            "private void UpdateGameInstallTask()",
            "_dispatchTimer.Start();",
            "_gameInstallTask ??= GetCurrentGameInstallTask();",
            "Launcher package task display must use the capability-gated current-task helper before showing install progress.");
        AssertMethodContains(
            source,
            "private GameInstallContext? GetCurrentGameInstallTask()",
            "CanAcceptGameInstallTask(task) ? task : null",
            "Launcher current-task lookup must discard package tasks rejected by UI capability gates.");
        AssertMethodContains(
            source,
            "private bool CanAcceptGameInstallTask(GameInstallContext? task)",
            "GameInstallOperation.Predownload => GameLauncherService.CanPreDownloadGame(CurrentGameBiz)",
            "Launcher package task display must accept predownload tasks only when predownload capability is verified.");
        AssertMethodContains(
            source,
            "private bool CanAcceptGameInstallTask(GameInstallContext? task)",
            "GameInstallOperation.Repair => GameLauncherService.CanRepairGame(CurrentGameBiz)",
            "Launcher package task display must accept repair tasks only when repair capability is verified.");
        AssertMethodContains(
            source,
            "private bool CanAcceptGameInstallTask(GameInstallContext? task)",
            "GameInstallOperation.Install or GameInstallOperation.Update => GameLauncherService.CanInstallGamePackage(CurrentGameBiz)",
            "Launcher package task display must accept install/update tasks only when package install capability is verified.");
        AssertMethodContainsBefore(
            source,
            "private void OnGameInstallTaskStarted(object _, GameInstallTaskStartedMessage message)",
            "IsSameGameId(message.InstallTask.GameId, currentGameId)",
            "if (!CanAcceptGameInstallTask(message.InstallTask))",
            "Launcher task-start messages must reject unsupported package operations before matching or showing task progress.");

        AssertMethodDoesNotContain(
            source,
            "private async Task InstallGameAsync()",
            "LaunchUriAsync",
            "Unsupported install action must not fall back to external store or launcher-installer navigation.");
        AssertMethodDoesNotContain(
            source,
            "private async Task ResumeDownloadAsync()",
            "LaunchUriAsync",
            "Unsupported resume action must not fall back to external store or launcher-installer navigation.");
        AssertMethodDoesNotContain(
            source,
            "private async Task UpdateGameAsync()",
            "LaunchUriAsync",
            "Unsupported update action must not fall back to external store or launcher-installer navigation.");
    }

    private static void AssertHypergryphServerSwitchBoundaries()
    {
        string appConfigSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "AppConfig.Setting.cs"));
        string serviceSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameLauncher", "HypergryphServerSwitchService.cs"));
        string pageSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameLauncher", "GameLauncherPage.xaml.cs"));
        string pageXaml = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameLauncher", "GameLauncherPage.xaml"));
        string settingDialogSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameLauncher", "GameLauncherSettingDialog.xaml.cs"));
        string settingDialogXaml = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameLauncher", "GameLauncherSettingDialog.xaml"));

        AssertContains(
            "hypergryph_server_switch_payload_path_{biz}",
            appConfigSource,
            "Server-switch payload paths must use a dedicated per-GameBiz local setting key.");
        AssertContains(
            "sc.AddSingleton<HypergryphServerSwitchService>();",
            File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "AppConfig.ServiceProvider.cs")),
            "Hypergryph local server switching should be an app-side service, not an RPC package task.");
        AssertMethodContains(
            serviceSource,
            "public static bool IsSupported(GameBiz gameBiz)",
            "GameBiz.arknights_cn or",
            "Server switching should stay focused on verified CN/Bilibili variants while global support is paused.");
        AssertMethodDoesNotContain(
            serviceSource,
            "public static bool IsSupported(GameBiz gameBiz)",
            "GameBiz.arknights_global",
            "Paused global variants must not expose the local server-switching entry.");
        AssertMethodDoesNotContain(
            serviceSource,
            "public static bool IsSupported(GameBiz gameBiz)",
            "GameBiz.endfield_global",
            "Paused global variants must not expose the local server-switching entry.");

        foreach (string forbidden in new[] { "StartInstallAsync", "StartUpdateAsync", "StartRepairAsync", "StartPredownloadAsync", "GetLatestGameAsync", "GameInstallOperation", "PackageInstall", "PackageMetadata" })
        {
            AssertDoesNotContain(
                forbidden,
                serviceSource,
                $"Local server switching must not reuse or imply package management: {forbidden}.");
        }
        AssertMethodContains(
            serviceSource,
            "public LocalServerSwitchPlan CreatePlan(GameBiz gameBiz, string? gameRootPath, string payloadPath, string? expectedExecutablePath)",
            "IsSameOrSubPath(gameRoot, payloadRoot)",
            "Server-switch planning must reject payload directories inside the game root before overlaying files.");
        AssertMethodContains(
            serviceSource,
            "public LocalServerSwitchPlan CreatePlan(GameBiz gameBiz, string? gameRootPath, string payloadPath, string? expectedExecutablePath)",
            "Directory.EnumerateFiles(payloadRoot, \"*\", SearchOption.AllDirectories)",
            "Server-switch planning must build a dry-run file plan from a local payload directory.");
        AssertMethodContains(
            serviceSource,
            "public async Task<LocalServerSwitchResult> SwitchAsync(LocalServerSwitchPlan plan, CancellationToken cancellationToken = default)",
            "LinkOrCopyFile(file.SourcePath, file.TargetPath, plan.SameVolume)",
            "Server switching must execute only from a previously validated local switch plan.");
        AssertMethodContains(
            serviceSource,
            "private static bool LinkOrCopyFile(string sourcePath, string targetPath, bool preferHardLink)",
            "CreateHardLink(tempPath, sourcePath, 0)",
            "Server switching should prefer hardlinks when the payload and game root are on the same volume.");
        AssertMethodContains(
            serviceSource,
            "private static bool LinkOrCopyFile(string sourcePath, string targetPath, bool preferHardLink)",
            "File.Copy(sourcePath, tempPath, true)",
            "Server switching must make copy fallback explicit instead of silently skipping files.");

        AssertMethodContains(
            pageSource,
            "private async Task<bool> TrySwitchHypergryphServerAsync()",
            "AppConfig.GetHypergryphServerSwitchPayloadPath(CurrentGameBiz)",
            "Launcher start should opt into local server switching only when a payload path is configured for the selected GameBiz.");
        AssertMethodContainsBefore(
            pageSource,
            "private async Task<bool> TrySwitchHypergryphServerAsync()",
            "_hypergryphServerSwitchService.SwitchAsync(plan)",
            "dialog.ShowAsync()",
            "Launcher start must show a user confirmation before overlaying server-switch payload files.");
        AssertMethodContainsBefore(
            pageSource,
            "private async Task StartGameAsync()",
            "_gameLauncherService.StartGameAsync(CurrentGameBiz)",
            "TrySwitchHypergryphServerAsync()",
            "Hypergryph direct launch should perform the optional local server switch before starting the game executable.");
        AssertContains(
            "Command=\"{x:Bind OpenHypergryphServerSwitchSettingCommand}\"",
            pageXaml,
            "Launcher page should expose a first-glance entry for configuring local server-switch payloads.");
        AssertMethodContains(
            pageSource,
            "private async Task OpenHypergryphServerSwitchSettingAsync()",
            "ShowGameLauncherSettingDialogAsync(GameLauncherSettingDialogPage.StartupArguments)",
            "Server-switch side entry should route to the existing startup/settings surface instead of executing payload files.");
        AssertContains(
            "Command=\"{x:Bind ChangeServerSwitchPayloadPathCommand}\"",
            settingDialogXaml,
            "Settings must expose an explicit local payload directory picker for server switching.");
        AssertMethodContains(
            settingDialogSource,
            "partial void OnServerSwitchPayloadPathChanged(string? value)",
            "AppConfig.SetHypergryphServerSwitchPayloadPath(CurrentGameBiz, value)",
            "Settings must persist server-switch payload paths in the dedicated GameBiz-scoped setting.");
    }

    private static void AssertHypergryphLauncherResourceBoundaries()
    {
        string startButtonSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameLauncher", "StartGameButton.xaml.cs"));
        AssertMethodContains(
            startButtonSource,
            "public string StartGameButtonText => GameState switch",
            "GameState.LocateGame => Lang.InstallGameDialog_LocateGame",
            "Unsupported GameBiz-only primary action should present locate-game text, not download text.");
        AssertMethodContains(
            startButtonSource,
            "public string StartGameButtonText => GameState switch",
            "GameState.ConfigureLaunch => Lang.StartGameButton_ConfigureLaunch",
            "Custom-launch-only primary action should present configure-launch text, not install/download text.");

        string[] resourceNames =
        [
            "StartGameButton_ConfigureLaunch",
            "GameLauncher_ArknightsUnsupportedFeatures",
            "GameLauncher_HypergryphUnsupportedFeatures",
            "GameLauncher_HypergryphAdvancedUnsupportedFeatures",
        ];

        foreach (string resourceFileName in new[] { "Lang.resx", "Lang.zh-CN.resx", "Lang.zh-TW.resx" })
        {
            string source = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward.Language", resourceFileName));
            foreach (string resourceName in resourceNames)
            {
                AssertContains(
                    $"<data name=\"{resourceName}\"",
                    source,
                    $"{resourceFileName} must localize the Hypergryph launcher boundary resource {resourceName}.");
            }
        }

        AssertResourceDoesNotContainAny(
            "Lang.resx",
            "StartGameButton_ConfigureLaunch",
            ["download", "install", "update"],
            "English configure-launch text must not imply package download, install, or update support.");
        AssertResourceDoesNotContainAny(
            "Lang.zh-CN.resx",
            "StartGameButton_ConfigureLaunch",
            ["下载", "安装", "更新"],
            "Simplified Chinese configure-launch text must not imply package download, install, or update support.");
        AssertResourceDoesNotContainAny(
            "Lang.zh-TW.resx",
            "StartGameButton_ConfigureLaunch",
            ["下載", "安裝", "更新"],
            "Traditional Chinese configure-launch text must not imply package download, install, or update support.");

        AssertResourceContainsAll(
            "Lang.resx",
            "GameLauncher_ArknightsUnsupportedFeatures",
            ["Downloading", "updating", "pre-download", "repair", "not available"],
            "English Arknights unsupported-feature message must clearly deny package-management capabilities.");
        AssertResourceContainsAll(
            "Lang.zh-CN.resx",
            "GameLauncher_ArknightsUnsupportedFeatures",
            ["暂不支持下载", "更新", "预下载", "修复", "游戏包体信息"],
            "Simplified Chinese Arknights unsupported-feature message must clearly deny package-management capabilities.");
        AssertResourceContainsAll(
            "Lang.zh-TW.resx",
            "GameLauncher_ArknightsUnsupportedFeatures",
            ["暫不支援下載", "更新", "預下載", "修復", "遊戲包體資訊"],
            "Traditional Chinese Arknights unsupported-feature message must clearly deny package-management capabilities.");

        AssertResourceContainsAll(
            "Lang.resx",
            "GameLauncher_HypergryphUnsupportedFeatures",
            ["not been verified", "built-in installation", "updates", "official website", "custom launcher executable"],
            "English generic Hypergryph unsupported-feature message must explain why install/update is disabled.");
        AssertResourceContainsAll(
            "Lang.zh-CN.resx",
            "GameLauncher_HypergryphUnsupportedFeatures",
            ["尚未验证", "内置安装", "更新", "官网入口", "自定义启动程序"],
            "Simplified Chinese generic Hypergryph unsupported-feature message must explain why install/update is disabled.");
        AssertResourceContainsAll(
            "Lang.zh-TW.resx",
            "GameLauncher_HypergryphUnsupportedFeatures",
            ["尚未驗證", "內建安裝", "更新", "官網入口", "自訂啟動程式"],
            "Traditional Chinese generic Hypergryph unsupported-feature message must explain why install/update is disabled.");

        AssertResourceContainsAll(
            "Lang.resx",
            "GameLauncher_HypergryphAdvancedUnsupportedFeatures",
            ["installation", "updates", "supported", "Repair", "pre-download", "not available", "not been verified"],
            "English advanced Hypergryph unsupported-feature message must distinguish supported install/update from unsupported repair/predownload.");
        AssertResourceDoesNotContainAny(
            "Lang.resx",
            "GameLauncher_HypergryphAdvancedUnsupportedFeatures",
            ["installation or updates"],
            "English advanced Hypergryph unsupported-feature message must not imply install/update are unverified.");
        AssertResourceContainsAll(
            "Lang.zh-CN.resx",
            "GameLauncher_HypergryphAdvancedUnsupportedFeatures",
            ["已支持", "内置安装", "更新", "修复", "预下载", "暂不支持", "尚未验证"],
            "Simplified Chinese advanced Hypergryph unsupported-feature message must distinguish supported install/update from unsupported repair/predownload.");
        AssertResourceDoesNotContainAny(
            "Lang.zh-CN.resx",
            "GameLauncher_HypergryphAdvancedUnsupportedFeatures",
            ["尚未验证可用于 Starward 内置安装或更新"],
            "Simplified Chinese advanced Hypergryph unsupported-feature message must not imply install/update are unverified.");
        AssertResourceContainsAll(
            "Lang.zh-TW.resx",
            "GameLauncher_HypergryphAdvancedUnsupportedFeatures",
            ["已支援", "內建安裝", "更新", "修復", "預下載", "暫不支援", "尚未驗證"],
            "Traditional Chinese advanced Hypergryph unsupported-feature message must distinguish supported install/update from unsupported repair/predownload.");
        AssertResourceDoesNotContainAny(
            "Lang.zh-TW.resx",
            "GameLauncher_HypergryphAdvancedUnsupportedFeatures",
            ["尚未驗證可用於 Starward 內建安裝或更新"],
            "Traditional Chinese advanced Hypergryph unsupported-feature message must not imply install/update are unverified.");
    }

    private static void AssertGameInstallDialogPackageBoundaries()
    {
        string installDialogSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameInstall", "InstallGameDialog.xaml.cs"));
        string installDialogXamlSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameInstall", "InstallGameDialog.xaml"));
        string predownloadDialogSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameInstall", "PreDownloadDialog.xaml.cs"));
        string packageServiceSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameInstall", "GamePackageService.cs"));
        string hardLinkPanel = GetXamlElement(installDialogXamlSource, "<StackPanel x:Name=\"StackPanel_HardLink\"", "</StackPanel>");

        AssertMethodContainsBefore(
            installDialogSource,
            "private void InstallGameDialog_Loaded(object sender, RoutedEventArgs e)",
            "_ = GetGamePackageAsync()",
            "if (!GameLauncherService.CanInstallGamePackage(GameBiz))",
            "Install dialog must reject unsupported package capability before loading package metadata.");
        AssertMethodContainsBefore(
            installDialogSource,
            "private async Task GetGamePackageAsync()",
            "_hoYoPlayService.GetGamePackageAsync(gameId)",
            "if (!GameLauncherService.CanInstallGamePackage(GameBiz))",
            "Install dialog metadata loading must reject unsupported package capability before HoYoPlay package APIs.");
        AssertMethodContainsBefore(
            installDialogSource,
            "private async Task GetGamePackageAsync()",
            "GameFeatureConfig.FromGameId(gameId).SupportHardLink",
            "GameId? gameId = CurrentHoYoPlayGameId;",
            "Install dialog hardlink UI must stay behind the verified HoYoPlay GameId bridge, not the Hypergryph package branch.");
        AssertMethodContains(
            installDialogSource,
            "private GameId? CurrentHoYoPlayGameId",
            "CurrentGameId.GameBiz == CurrentGameBiz",
            "Install dialog must reject stale or mismatched GameId values before using HoYoPlay package APIs.");
        AssertMethodContains(
            installDialogSource,
            "private GameId? CurrentHoYoPlayGameId",
            "GameId.IsSupportedHoYoPlayGameId(CurrentGameId)",
            "Install dialog must accept only verified HoYoPlay GameIds before using HoYoPlay package APIs.");
        AssertContains(
            "Visibility=\"Collapsed\"",
            hardLinkPanel,
            "Install dialog hardlink support affordance must remain hidden by default.");
        AssertMethodContainsBefore(
            installDialogSource,
            "private async Task StartInstallationAsync()",
            "_gameInstallService.StartInstallAsync",
            "if (!GameLauncherService.CanInstallGamePackage(GameBiz))",
            "Install dialog start command must reject unsupported package capability before starting package tasks.");
        AssertMethodContainsBefore(
            predownloadDialogSource,
            "private void PreDownloadDialog_Loaded(object sender, RoutedEventArgs e)",
            "_ = GetGamePackageAsync()",
            "if (!CanPreDownloadCurrentGame())",
            "Predownload dialog must reject unsupported or unverified GameId values before loading package metadata.");
        AssertMethodContainsBefore(
            predownloadDialogSource,
            "private async Task GetGamePackageAsync()",
            "_hoYoPlayService.GetGamePackageAsync(CurrentGameId)",
            "if (!CanPreDownloadCurrentGame())",
            "Predownload dialog metadata loading must reject unsupported or unverified GameId values before HoYoPlay package APIs.");
        AssertMethodContainsBefore(
            predownloadDialogSource,
            "private async Task StartPredownloadAsync()",
            "_gameInstallService.StartPredownloadAsync",
            "if (!CanPreDownloadCurrentGame())",
            "Predownload dialog start command must reject missing, unsupported, or unverified GameId before starting package tasks.");
        AssertMethodContains(
            predownloadDialogSource,
            "private bool CanPreDownloadCurrentGame()",
            "GameId.IsSupportedHoYoPlayGameId(CurrentGameId)",
            "Predownload dialog must accept only verified HoYoPlay GameIds before using HoYoPlay predownload APIs.");
        AssertMethodContainsBefore(
            packageServiceSource,
            "public async Task<bool> CheckPreDownloadFinishedAsync(GameId gameId, string? installPath = null)",
            "_hoYoPlayService.GetGamePackageAsync(gameId)",
            "if (!GameLauncherService.CanPreDownloadGame(gameId.GameBiz))",
            "Predownload status checks must reject unsupported games before HoYoPlay package APIs.");
        AssertMethodContainsBefore(
            packageServiceSource,
            "public async Task<bool> CheckPreDownloadFinishedAsync(GameId gameId, string? installPath = null)",
            "_hoYoPlayService.GetGamePackageAsync(gameId)",
            "EnsureSupportedHoYoPlayGameId(gameId);",
            "Predownload status checks must reject forged HoYoPlay GameIds before HoYoPlay package APIs.");
        AssertMethodContains(
            packageServiceSource,
            "private static void EnsureSupportedHoYoPlayGameId(GameId gameId)",
            "GameId.IsSupportedHoYoPlayGameId(gameId)",
            "Game package service must use the shared supported HoYoPlay GameId guard.");
    }

    private static void AssertGameLauncherSettingDialogPackageBoundaries()
    {
        string source = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameLauncher", "GameLauncherSettingDialog.xaml.cs"));
        string xamlSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameLauncher", "GameLauncherSettingDialog.xaml"));
        LoadStarwardAssembly();

        string packageNavigationItem = GetXamlElement(xamlSource, "<NavigationViewItem x:Name=\"NavigationViewItem_GamePackages\"", "/>");
        if (!packageNavigationItem.Contains("Visibility=\"Collapsed\"", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Settings package view navigation item must be collapsed by default before package capability is checked.");
        }

        AssertMethodContainsBefore(
            source,
            "private async void GameLauncherSettingDialog_Loaded(object sender, RoutedEventArgs e)",
            "NavigationViewItem_GamePackages.Visibility = Visibility.Visible",
            "GameLauncherService.CanCheckGamePackage(CurrentGameBiz)",
            "Settings package view must stay hidden unless package metadata is verified.");
        AssertMethodContainsBefore(
            source,
            "private async void GameLauncherSettingDialog_Loaded(object sender, RoutedEventArgs e)",
            "ClearGamePackageState();",
            "NavigationViewItem_GamePackages.Visibility = Visibility.Collapsed;",
            "Settings package view must clear stale package metadata when package metadata is unavailable.");
        AssertMethodContainsBefore(
            source,
            "private async Task InitializeGamePackagesAsync()",
            "if (!GameLauncherService.CanCheckGamePackage(CurrentGameBiz))",
            "ClearGamePackageState();",
            "Settings package view must clear stale package metadata before capability-gated package loading.");
        AssertMethodContainsBefore(
            source,
            "private async Task InitializeGamePackagesAsync()",
            "_hoyoPlayService.GetGamePackageAsync(gameId)",
            "if (HypergryphGameId.FromGameBiz(CurrentGameBiz) is HypergryphGameId hypergryphGameId)",
            "Settings package view must route verified Hypergryph package metadata before any HoYoPlay package API.");
        AssertMethodContainsBefore(
            source,
            "private async Task InitializeGamePackagesAsync()",
            "GameId? gameId = CurrentHoYoPlayGameId;",
            "if (HypergryphGameId.FromGameBiz(CurrentGameBiz) is HypergryphGameId hypergryphGameId)",
            "Settings package view must not block verified Hypergryph package metadata just because there is no HoYoPlay GameId.");
        AssertMethodContainsBefore(
            source,
            "private async Task InitializeGamePackagesAsync()",
            "_hoyoPlayService.GetGamePackageAsync(gameId)",
            "if (gameId is null)",
            "Settings package view must not call HoYoPlay package APIs when a verified matching GameId is absent.");
        AssertMethodContainsBefore(
            source,
            "private async Task InitializeBasicInfoAsync()",
            "UninstallEnabled = Visibility.Visible",
            "GameLauncherService.CanInstallGamePackage(CurrentGameBiz)",
            "Settings uninstall affordance must be visible only for verified package install/uninstall capability.");
        AssertMethodContainsBefore(
            source,
            "private void ShowUninstallGameWarning()",
            "Grid_UninstallWarning.Visibility = Visibility.Visible",
            "!GameLauncherService.CanInstallGamePackage(CurrentGameBiz)",
            "Settings uninstall confirmation must reject unsupported package capability before exposing destructive confirmation UI.");
        AssertMethodContainsBefore(
            source,
            "private async Task UninstallGameAsync()",
            "_gameInstallService.StartUninstallAsync(CurrentGameBiz, InstallPath)",
            "!GameLauncherService.CanInstallGamePackage(CurrentGameBiz)",
            "Settings uninstall command must reject unsupported package capability before starting uninstall.");
        AssertMethodContainsBefore(
            source,
            "private void CheckCanRepairGame()",
            "Button_RepairGame.Visibility = Visibility.Visible",
            "!GameLauncherService.CanRepairGame(CurrentGameBiz)",
            "Settings repair affordance must stay hidden unless repair capability is verified.");
        AssertMethodContainsBefore(
            source,
            "private async Task RepairGameInternalAsync()",
            "_gameInstallService.StartRepairAsync",
            "if (gameId is null || !GameLauncherService.CanRepairGame(CurrentGameBiz))",
            "Settings repair action must reject GameBiz-only, mismatched, or unsupported repair before starting a HoYoPlay repair task.");
        AssertMethodContains(
            source,
            "private GameId? CurrentHoYoPlayGameId",
            "CurrentGameId.GameBiz == CurrentGameBiz",
            "Settings dialog must reject stale or mismatched GameId values before using HoYoPlay paths.");
        AssertMethodContains(
            source,
            "private GameId? CurrentHoYoPlayGameId",
            "GameId.IsSupportedHoYoPlayGameId(CurrentGameId)",
            "Settings dialog must accept only verified HoYoPlay GameIds before using HoYoPlay paths.");
        AssertMethodContainsBefore(
            source,
            "private void InitializeStartArgument()",
            "EnableThirdPartyTool = true",
            "InitialPage is GameLauncherSettingDialogPage.StartupArguments && GameLauncherService.ShouldConfigureCustomLaunch(CurrentGameBiz)",
            "Opening custom-launch-only game settings from the primary action must enable the custom launch control.");
        AssertMethodContains(
            source,
            "private bool CanLocateGameInstallFolder => !GameLauncherService.ShouldConfigureCustomLaunch(CurrentGameBiz);",
            "ShouldConfigureCustomLaunch(CurrentGameBiz)",
            "Custom-launch-only games should not expose normal install-folder location controls.");
        AssertMethodContainsBefore(
            source,
            "partial void OnEnableThirdPartyToolChanged(bool value)",
            "AppConfig.SetEnableCustomLaunch(CurrentGameBiz, value)",
            "GameLauncherService.IsHypergryphGame(CurrentGameBiz)",
            "Hypergryph custom launch toggle must write the GameBiz custom-launch setting, not HoYo third-party-tool config.");
        AssertMethodContainsBefore(
            source,
            "partial void OnThirdPartyToolPathChanged(string? value)",
            "GameLauncherService.SetThirdPartyToolPath(CurrentGameBiz, value)",
            "try",
            "Custom launch executable selection must go through the shared path normalizer.");
        AssertMethodDoesNotContain(
            source,
            "private async Task InitializeGamePackagesAsync()",
            "Launcher.LaunchUriAsync",
            "Settings package view must not fall back to external store or launcher-installer navigation.");
        AssertMethodDoesNotContain(
            source,
            "private async Task UninstallGameAsync()",
            "Directory.Delete",
            "Settings uninstall action must delegate to the guarded app/RPC uninstall services instead of deleting directly.");
        AssertMethodDoesNotContain(
            source,
            "private List<PackageGroup> GetGameResourcePackageGroups(GamePackageVersion gameResource)",
            "Path.GetFileName(item.Url)",
            "Package-view display names must not include signed URL query strings.");
        AssertMethodDoesNotContain(
            source,
            "private async Task InitializeGamePackagesAsync()",
            "Path.GetFileName(sdk.ChannelSDKPackage.Url)",
            "Channel SDK package-view display names must not include signed URL query strings.");
        AssertMethodContains(
            source,
            "private List<PackageGroup> GetGameResourcePackageGroups(GamePackageVersion gameResource)",
            "UrlFileName.GetFromUrlPath(item.Url)",
            "Package-view display names should use the shared URL path filename helper.");
        AssertMethodContains(
            source,
            "private async Task InitializeGamePackagesAsync()",
            "UrlFileName.GetFromUrlPath(sdk.ChannelSDKPackage.Url)",
            "Channel SDK package-view display names should use the shared URL path filename helper.");
        AssertMethodContains(
            source,
            "private void ClearGamePackageState()",
            "LatestPackageGroups = null!",
            "Clearing settings package state must drop stale latest package rows.");
        AssertMethodContains(
            source,
            "private void ClearGamePackageState()",
            "PreInstallPackageGroups = null!",
            "Clearing settings package state must drop stale preinstall package rows.");
        AssertMethodContains(
            source,
            "private void ClearGamePackageState()",
            "IsPreInstallPackageVisible = false",
            "Clearing settings package state must hide stale preinstall package UI.");
        AssertContains(
            "public bool IsPreInstallPackageVisible { get; set => SetProperty(ref field, value); }",
            source,
            "Settings package preinstall visibility must not default to visible before capability-gated package loading.");
        AssertEqual(
            "production.zip.001",
            UrlFileName.GetFromUrlPath("https://example.invalid/production.zip.001?auth_key=secret#fragment"),
            "Package-view display name should strip signed URL query strings.");
    }

    private static void AssertHypergryphGameSettingBoundaries()
    {
        string xamlSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameSetting", "GameSettingPage.xaml"));
        string pageSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameSetting", "GameSettingPage.xaml.cs"));
        string hdrDialogSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameSetting", "GenshinHDRLuminanceSettingDialog.xaml.cs"));
        string serviceSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameSetting", "GameSettingService.cs"));
        string emptyStateTextBlock = GetXamlElement(xamlSource, "Name=\"TextBlock_GameNotInstalled\"", "/>");

        AssertContains(
            "Text=\"{x:Bind GameNotInstalledMessage, Mode=OneWay}\"",
            emptyStateTextBlock,
            "Game settings empty state must bind to a page message so unsupported Hypergryph channels can explain unavailable package features.");
        AssertContains(
            "TextWrapping=\"WrapWholeWords\"",
            emptyStateTextBlock,
            "Game settings unsupported-provider empty state must wrap long localized text.");
        AssertContains(
            "TextAlignment=\"Center\"",
            emptyStateTextBlock,
            "Game settings unsupported-provider empty state should keep wrapped text visually centered.");
        AssertDoesNotContain(
            "Text=\"{x:Bind lang:Lang.GameSettingPage_GameNotInstalled}\"",
            emptyStateTextBlock,
            "Game settings empty state must not hard-code the generic not-installed text.");
        AssertMethodContains(
            pageSource,
            "public string GameNotInstalledMessage",
            "Lang.GameSettingPage_GameNotInstalled",
            "Game settings empty state message must keep the generic not-installed fallback.");
        AssertMethodContainsBefore(
            pageSource,
            "private async Task InitializeGameSettingAsync()",
            "GetLocalGameVersionAsync(CurrentGameBiz)",
            "ResetGameSettingState();",
            "Game settings initialization must clear stale HoYo/Hypergryph UI state before loading the selected game.");
        string[] resetSnippets =
        [
            "ClearDisplayInformation();",
            "StackPanel_Emoji.Visibility = Visibility.Collapsed;",
            "StackPanel_StarRailFPS.Visibility = Visibility.Collapsed;",
            "StackPanel_HypergryphFPS.Visibility = Visibility.Collapsed;",
            "StackPanel_GenshinHDR.Visibility = Visibility.Collapsed;",
            "IsBaseSettingEnable = false;",
            "IsResolutionSettingEnable = false;",
            "IsLanguageSettingEnable = false;",
            "IsGraphicsSettingEnable = false;",
            "StartArgument = null;",
            "EnableFullScreen = false;",
            "UsePopupWindow = false;",
            "EnableCustomResolution = false;",
            "ResolutionWidth = 0;",
            "ResolutionHeight = 0;",
            "LanguageIndex = 0;",
            "StarRailFpsIndex = 0;",
            "HypergryphFpsIndex = 0;",
            "EnableGenshinHDR = false;",
            "HDRNotSupported = false;",
            "HDRNotEnabled = false;",
            "ComboBox_Resolution.SelectedIndex = -1;",
        ];
        foreach (string snippet in resetSnippets)
        {
            AssertMethodContains(
                pageSource,
                "private void ResetGameSettingState()",
                snippet,
                $"Game settings reset must restore baseline state: {snippet}");
        }
        AssertMethodContainsBefore(
            pageSource,
            "private async Task InitializeGameSettingAsync()",
            "ResetGameSettingState();",
            "isLoadingGameSettingState = true;",
            "Game settings initialization must enable the persistence guard before clearing bound state.");
        AssertMethodContainsBefore(
            pageSource,
            "private async Task InitializeGameSettingAsync()",
            "IsApplyButtonEnable = false;",
            "isLoadingGameSettingState = false;",
            "Game settings initialization must release the persistence guard before leaving the load path.");
        AssertMethodContainsBefore(
            pageSource,
            "public string? StartArgument",
            "AppConfig.SetStartArgument(CurrentGameBiz, value)",
            "if (!isLoadingGameSettingState)",
            "Game settings reset and config load must not persist a temporary start-argument value.");
        AssertMethodContainsBefore(
            pageSource,
            "public bool UsePopupWindow",
            "IsApplyButtonEnable = true;",
            "if (!isLoadingGameSettingState)",
            "Game settings reset and config load must not mark Hypergryph base settings dirty.");
        AssertMethodContainsBefore(
            pageSource,
            "public int ResolutionWidth",
            "IsApplyButtonEnable = true;",
            "if (!isLoadingGameSettingState)",
            "Game settings reset and config load must not mark HoYo resolution settings dirty.");
        AssertMethodContainsBefore(
            pageSource,
            "public int LanguageIndex",
            "IsApplyButtonEnable = true;",
            "if (!isLoadingGameSettingState)",
            "Game settings reset and config load must not mark HoYo voice settings dirty.");

        AssertMethodContains(
            pageSource,
            "private async Task InitializeGameSettingAsync()",
            "bool isHoYoPlayGame = GameLauncherService.IsHoYoPlayGame(CurrentGameBiz);",
            "GameBiz-only settings must classify HoYoPlay separately before evaluating provider-specific launch/package signals.");
        AssertMethodContains(
            pageSource,
            "private async Task InitializeGameSettingAsync()",
            "bool hasPackageManagedLocalVersion = isHoYoPlayGame || GameLauncherService.CanInstallGamePackage(CurrentGameBiz);",
            "GameBiz-only settings must not treat config.ini as an installed-game signal unless package management is verified.");
        AssertMethodContains(
            pageSource,
            "private async Task InitializeGameSettingAsync()",
            "bool hasLocalLaunchTarget = !isHoYoPlayGame && GameLauncherService.CanDirectLaunchGame(CurrentGameBiz);",
            "GameBiz-only settings must treat a verified local launch target as installed even when config.ini is absent.");
        AssertMethodContainsBefore(
            pageSource,
            "private async Task InitializeGameSettingAsync()",
            "!hasThirdPartyTool && !hasLocalLaunchTarget",
            "localVersion is null || !hasPackageManagedLocalVersion",
            "GameBiz-only settings must reject weak config.ini-only signals before exposing base settings for unverified local-only providers.");
        AssertMethodContainsBefore(
            pageSource,
            "private async Task InitializeGameSettingAsync()",
            "GameLauncherService.GetUnsupportedGameFeatureMessage(CurrentGameBiz)",
            "ResetGameSettingState();",
            "Game settings empty state must reset to the generic fallback before applying provider-specific unsupported text.");
        AssertMethodContainsBefore(
            pageSource,
            "private async Task InitializeGameSettingAsync()",
            "StackPanel_Emoji.Visibility = Visibility.Visible",
            "GameLauncherService.GetUnsupportedGameFeatureMessage(CurrentGameBiz) ?? Lang.GameSettingPage_GameNotInstalled",
            "GameBiz-only settings empty state should explain unsupported Hypergryph package features before falling back to generic not-installed text.");
        AssertMethodContainsBefore(
            pageSource,
            "private async Task InitializeGameSettingAsync()",
            "StackPanel_Emoji.Visibility = Visibility.Visible",
            "!hasLocalLaunchTarget",
            "GameBiz-only settings must not show the not-installed empty state when direct launch is available.");
        AssertMethodContains(
            pageSource,
            "protected override void OnNavigatedTo(NavigationEventArgs e)",
            "GameBiz.endfield => new BitmapImage(new Uri(\"ms-appx:///Assets/Image/icon_endfield.jpg\"))",
            "Endfield settings empty state should use the bundled Endfield icon rather than a blank image.");
        AssertMethodContains(
            pageSource,
            "private async Task InitializeGameSettingAsync()",
            "IsResolutionSettingEnable = GameSettingService.IsResolutionSettingSupported(CurrentGameBiz);",
            "Game settings page must delegate provider-specific resolution support to the service boundary.");
        AssertMethodContains(
            serviceSource,
            "public static bool IsResolutionSettingSupported(GameBiz biz)",
            "IsHypergryphOfficialGameSettingSupported(biz)",
            "Hypergryph official game settings should be enabled only through the dedicated service support gate.");
        AssertMethodContains(
            serviceSource,
            "private static bool IsHypergryphOfficialGameSettingSupported(GameBiz biz)",
            "return biz.Value is GameBiz.arknights_cn or GameBiz.endfield_cn;",
            "Only Arknights CN and Endfield CN may use the verified Hypergryph game-setting registry path for now.");
        AssertMethodDoesNotContain(
            serviceSource,
            "private static bool IsHypergryphOfficialGameSettingSupported(GameBiz biz)",
            "bilibili",
            "Bilibili Hypergryph game settings must remain disabled until their registry paths are verified.");
        AssertContains(
            @"HKEY_CURRENT_USER\Software\Hypergryph\Arknights",
            serviceSource,
            "Arknights CN game settings must use the verified Hypergryph Unity PlayerPrefs registry path.");
        AssertContains(
            @"HKEY_CURRENT_USER\Software\Hypergryph\Endfield",
            serviceSource,
            "Endfield CN game settings must use the verified Hypergryph Unity PlayerPrefs registry path.");
        AssertMethodContainsBefore(
            pageSource,
            "private async Task InitializeGameSettingAsync()",
            "GameSettingService.GetGameResolutionSetting(CurrentGameBiz)",
            "if (IsResolutionSettingEnable)",
            "Game settings must not read resolution registry values unless the service support gate enabled them.");
        AssertMethodContainsBefore(
            pageSource,
            "private async Task InitializeGameSettingAsync()",
            "GameSettingService.GetGameVoiceLanguageSetting(CurrentGameBiz)",
            "if (IsLanguageSettingEnable)",
            "Hypergryph game settings must not read HoYo voice-language registry values.");
        AssertMethodContainsBefore(
            pageSource,
            "private void ApplySetting()",
            "GameSettingService.SetGameResolutionSetting(CurrentGameBiz, model)",
            "if (IsResolutionSettingEnable)",
            "Hypergryph game settings must not write HoYo resolution/fullscreen registry values.");
        AssertMethodContainsBefore(
            pageSource,
            "private void ApplySetting()",
            "GameSettingService.SetGameVoiceLanguageSetting(CurrentGameBiz, LanguageIndex)",
            "if (IsLanguageSettingEnable)",
            "Hypergryph game settings must not write HoYo voice-language registry values.");
        AssertMethodContainsBefore(
            pageSource,
            "private void ApplySetting()",
            "GameSettingService.SetStarRailFPSIndex(CurrentGameBiz, StarRailFpsIndex)",
            "if (CurrentGameBiz.Game is GameBiz.hkrpg)",
            "Hypergryph game settings must not write Star Rail graphics registry values.");
        AssertContains(
            "StackPanel_HypergryphFPS",
            xamlSource,
            "Hypergryph official game settings should expose the verified FPS dropdown in the graphics area.");
        AssertMethodContains(
            pageSource,
            "private async Task InitializeGameSettingAsync()",
            "GameSettingService.IsHypergryphFpsSettingSupported(CurrentGameBiz)",
            "Hypergryph FPS UI must be gated by the service support boundary.");
        AssertMethodContains(
            pageSource,
            "private void ApplySetting()",
            "GameSettingService.SetHypergryphFPSIndex(CurrentGameBiz, HypergryphFpsIndex)",
            "Hypergryph FPS writes must go through the provider-specific service method.");
        AssertMethodContains(
            serviceSource,
            "public static bool IsHypergryphFpsSettingSupported(GameBiz biz)",
            "return IsHypergryphOfficialGameSettingSupported(biz);",
            "Hypergryph FPS support must stay limited to verified official game settings.");
        AssertMethodContains(
            serviceSource,
            "public static int GetHypergryphFPSIndex(GameBiz biz)",
            "3000 => 0",
            "Endfield FPS mapping must preserve the verified 30 FPS registry value.");
        AssertMethodContains(
            serviceSource,
            "public static int GetHypergryphFPSIndex(GameBiz biz)",
            "2000 => 1",
            "Endfield FPS mapping must preserve the verified 60 FPS registry value.");
        AssertMethodContains(
            serviceSource,
            "public static int GetHypergryphFPSIndex(GameBiz biz)",
            "1000 => 2",
            "Endfield FPS mapping must preserve the verified 120 FPS registry value.");
        AssertMethodContains(
            serviceSource,
            "public static void SetHypergryphFPSIndex(GameBiz biz, int fpsIndex)",
            "node[\"fpsStrategy\"] = fpsIndex;",
            "Arknights FPS writes must update common_setting.fpsStrategy.");
        AssertMethodContains(
            serviceSource,
            "public static void SetHypergryphFPSIndex(GameBiz biz, int fpsIndex)",
            "Registry.SetValue(Hypergryph_GamePath_EndfieldCn, Endfield_Video_Frame_Rate_8_h697513772, value);",
            "Endfield FPS writes must update the verified video_frame_rate registry key.");
        AssertMethodContainsBefore(
            pageSource,
            "private void ApplySetting()",
            "GameSettingService.SetGenshinEnableHDR(CurrentGameBiz, EnableGenshinHDR)",
            "if (CurrentGameBiz.Game is GameBiz.hk4e)",
            "Hypergryph game settings must not write Genshin HDR registry values.");
        AssertMethodContainsBefore(
            pageSource,
            "private async Task OpenGenshinHDRLumianceSettingWindow()",
            "new GenshinHDRLuminanceSettingDialog",
            "if (!IsGenshinHdrSettingSupported(CurrentGameBiz))",
            "Game settings HDR command must reject Hypergryph pages before opening the HoYo-only HDR dialog.");
        AssertMethodContains(
            pageSource,
            "private static bool IsGenshinHdrSettingSupported(GameBiz gameBiz)",
            "return gameBiz.Game is GameBiz.hk4e;",
            "Game settings HDR support must be limited to Genshin and must not include Hypergryph games.");
        AssertMethodContainsBefore(
            hdrDialogSource,
            "private async void GenshinHDRLuminanceSettingDialog_Loaded(object sender, RoutedEventArgs e)",
            "GameSettingService.GetGenshinHDRLuminance(CurrentGameBiz)",
            "if (!IsGenshinHdrSettingSupported())",
            "HDR luminance dialog must reject Hypergryph pages before reading HoYo HDR registry values.");
        AssertMethodContainsBefore(
            hdrDialogSource,
            "private void Save()",
            "GameSettingService.SetGenshinHDRLuminance(CurrentGameBiz, MaxLuminance, SceneLuminance, UILuminance)",
            "if (!IsGenshinHdrSettingSupported())",
            "HDR luminance dialog must reject Hypergryph pages before writing HoYo HDR registry values.");
        AssertMethodContains(
            hdrDialogSource,
            "private bool IsGenshinHdrSettingSupported()",
            "return CurrentGameBiz.Game is GameBiz.hk4e;",
            "HDR luminance dialog support must be limited to Genshin and must not include Hypergryph games.");
        AssertMethodContainsBefore(
            serviceSource,
            "public static GraphicsSettings_PCResolution_h431323223? GetGameResolutionSetting(GameBiz biz)",
            "if (IsHypergryphOfficialGameSettingSupported(biz))",
            "if (!IsResolutionSettingSupported(biz))",
            "GameSettingService must reject unsupported games before reading provider-specific resolution registry keys.");
        AssertMethodContainsBefore(
            serviceSource,
            "public static GraphicsSettings_PCResolution_h431323223? GetGameResolutionSetting(GameBiz biz)",
            "var keyPath = biz.GetGameRegistryKey();",
            "if (IsHypergryphOfficialGameSettingSupported(biz))",
            "GameSettingService must route Hypergryph official games to their own registry path before HoYo registry key resolution.");
        AssertMethodContainsBefore(
            serviceSource,
            "public static void SetGameResolutionSetting(GameBiz biz, GraphicsSettings_PCResolution_h431323223 model)",
            "if (IsHypergryphOfficialGameSettingSupported(biz))",
            "if (!IsResolutionSettingSupported(biz))",
            "GameSettingService must reject unsupported games before writing provider-specific resolution registry keys.");
        AssertMethodContainsBefore(
            serviceSource,
            "public static void SetGameResolutionSetting(GameBiz biz, GraphicsSettings_PCResolution_h431323223 model)",
            "var keyPath = biz.GetGameRegistryKey();",
            "if (IsHypergryphOfficialGameSettingSupported(biz))",
            "GameSettingService must route Hypergryph official games to their own registry path before HoYo registry key writes.");
        AssertMethodContainsBefore(
            serviceSource,
            "public static int? GetGameVoiceLanguageSetting(GameBiz biz)",
            "var keyPath = biz.GetGameRegistryKey();",
            "if (!IsVoiceLanguageSettingSupported(biz))",
            "GameSettingService must reject unsupported games before reading HoYo voice-language registry keys.");
        AssertMethodContainsBefore(
            serviceSource,
            "public static void SetGameVoiceLanguageSetting(GameBiz biz, int lang)",
            "var keyPath = biz.GetGameRegistryKey();",
            "if (!IsVoiceLanguageSettingSupported(biz))",
            "GameSettingService must reject unsupported games before writing HoYo voice-language registry keys.");
        AssertMethodContains(
            serviceSource,
            "public static bool IsResolutionSettingSupported(GameBiz biz)",
            "return biz.Game is GameBiz.bh3 or GameBiz.hk4e or GameBiz.hkrpg or GameBiz.nap",
            "GameSettingService resolution support must preserve existing HoYo registry-backed games.");
        AssertMethodContains(
            serviceSource,
            "public static bool IsResolutionSettingSupported(GameBiz biz)",
            "|| IsHypergryphOfficialGameSettingSupported(biz)",
            "GameSettingService resolution support must add only the verified Hypergryph official gate.");
        AssertMethodContains(
            serviceSource,
            "private static bool IsVoiceLanguageSettingSupported(GameBiz biz)",
            "return biz.Game is GameBiz.hk4e or GameBiz.hkrpg;",
            "GameSettingService voice-language support must stay limited to existing HoYo registry-backed games.");
        AssertMethodContains(
            serviceSource,
            "private static void SetHypergryphGameResolutionSetting(GameBiz biz, GraphicsSettings_PCResolution_h431323223 model)",
            "GetHypergryphOfficialGameRegistryKey(biz)",
            "Hypergryph official resolution writes must use the dedicated Hypergryph registry path resolver.");
    }

    private static void AssertHoYoPlayServiceBoundaries()
    {
        string source = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "HoYoPlay", "HoYoPlayService.cs"));
        AssertMethodContains(
            source,
            "private static string GetLauncherId(GameId gameId)",
            "GameId expectedGameId = GameId.FromGameBiz(gameId.GameBiz)",
            "HoYoPlay service must validate that the GameBiz has a canonical HoYoPlay identity before resolving launcher metadata.");
        AssertMethodContains(
            source,
            "private static string GetLauncherId(GameId gameId)",
            "GameId.IsSupportedHoYoPlayGameId(gameId)",
            "HoYoPlay service must use the shared supported HoYoPlay GameId guard.");
        AssertMethodContains(
            source,
            "private static string GetLauncherId(GameId gameId)",
            "throw new NotSupportedException($\"{gameId.GameBiz} is not a HoYoPlay game.\")",
            "HoYoPlay service must reject non-HoYoPlay GameBiz before client calls.");
        AssertMethodContains(
            source,
            "private static string GetLauncherId(GameId gameId)",
            "throw new InvalidOperationException($\"HoYoPlay game id for {gameId.GameBiz} does not match the verified game id.\")",
            "HoYoPlay service must reject forged HoYoPlay GameId values before client calls.");

        LoadStarwardAssembly();
        Type hoYoPlayServiceType = AssertNotNull(
            Type.GetType("Starward.Features.HoYoPlay.HoYoPlayService, Starward", throwOnError: false),
            "HoYoPlayService type should be available.");
        MethodInfo getLauncherIdMethod = AssertNotNull(
            hoYoPlayServiceType.GetMethod("GetLauncherId", BindingFlags.NonPublic | BindingFlags.Static),
            "HoYoPlayService.GetLauncherId should be available.");
        foreach (string serverId in new[] { "g0mMIvshDb", "uxB4MC7nzC", "bxPTXSET5t", "wkE5P5WsIf" })
        {
            object? launcherId = getLauncherIdMethod.Invoke(null, [new GameId { GameBiz = GameBiz.bh3_global, Id = serverId }]);
            AssertEqual(LauncherId.GlobalOfficial, launcherId as string, $"BH3 global server GameId {serverId} should use the global HoYoPlay launcher.");
        }

        string[] cacheGuardedMethods =
        [
            "public async Task<GameInfo> GetGameInfoAsync(GameId gameId, CancellationToken cancellationToken = default)",
            "public async Task<GameBackgroundInfo> GetGameBackgroundAsync(GameId gameId, CancellationToken cancellationToken = default)",
            "public async Task<GameContent> GetGameContentAsync(GameId gameId, CancellationToken cancellationToken = default)",
            "public async Task<GamePackage> GetGamePackageAsync(GameId gameId, CancellationToken cancellationToken = default)",
            "public async Task<GameConfig?> GetGameConfigAsync(GameId gameId, CancellationToken cancellationToken = default)",
            "public async Task<GameChannelSDK?> GetGameChannelSDKAsync(GameId gameId, CancellationToken cancellationToken = default)",
            "public async Task<GameBranch?> GetGameBranchAsync(GameId gameId, CancellationToken cancellationToken = default)",
        ];
        foreach (string method in cacheGuardedMethods)
        {
            AssertMethodContains(
                source,
                method,
                "GetLauncherId(gameId)",
                $"{method} must use the shared HoYoPlay identity guard.");
            AssertMethodContainsBefore(
                source,
                method,
                "_memoryCache.TryGetValue",
                "GetLauncherId(gameId)",
                $"{method} must validate HoYoPlay identity before reading cached metadata.");
        }

        AssertMethodDoesNotContain(
            source,
            "private async Task DownloadGameVersionPosterAsync(List<GameInfo> infos)",
            "Path.GetFileName(url)",
            "Version poster cache file names must not include signed URL query strings.");
        AssertMethodContains(
            source,
            "private async Task DownloadGameVersionPosterAsync(List<GameInfo> infos)",
            "UrlFileName.GetFromUrlPath(url)",
            "Version poster cache file names should use the shared URL path filename helper.");
        AssertEqual(
            "poster.png",
            UrlFileName.GetFromUrlPath("https://example.invalid/poster.png?auth_key=secret#fragment"),
            "Version poster URL filename helper should strip signed URL query strings.");

        AssertMethodContains(
            source,
            "public async Task<List<GameDeprecatedFile>> GetGameDeprecatedFilesAsync(GameId gameId, CancellationToken cancellationToken = default)",
            "GetLauncherId(gameId)",
            "Deprecated-file metadata must use the shared HoYoPlay identity guard.");
        AssertMethodContainsBefore(
            source,
            "public async Task<List<GameDeprecatedFile>> GetGameDeprecatedFilesAsync(GameId gameId, CancellationToken cancellationToken = default)",
            "_client.GetGameDeprecatedFileConfigAsync",
            "GetLauncherId(gameId)",
            "Deprecated-file metadata must validate HoYoPlay identity before client calls.");
        AssertMethodDoesNotContain(
            source,
            "public async Task<GamePackage> GetGamePackageAsync(GameId gameId, CancellationToken cancellationToken = default)",
            "LauncherId.FromGameId(gameId)!",
            "HoYoPlay package metadata must not use nullable launcher id suppression.");
        AssertMethodDoesNotContain(
            source,
            "public async Task<GameConfig?> GetGameConfigAsync(GameId gameId, CancellationToken cancellationToken = default)",
            "LauncherId.FromGameId(gameId)!",
            "HoYoPlay config metadata must not use nullable launcher id suppression.");
        AssertMethodDoesNotContain(
            source,
            "public async Task<GameBranch?> GetGameBranchAsync(GameId gameId, CancellationToken cancellationToken = default)",
            "LauncherId.FromGameId(gameId)!",
            "HoYoPlay branch metadata must not use nullable launcher id suppression.");
    }

    private static void AssertHypergryphHoYoPlayDirectCallBoundaries()
    {
        LoadStarwardAssembly();

        Type hoYoPlayServiceType = AssertNotNull(
            Type.GetType("Starward.Features.HoYoPlay.HoYoPlayService, Starward", throwOnError: false),
            "HoYoPlayService type should be available.");
        object hoYoPlayService = CreateHoYoPlayService(hoYoPlayServiceType);

        string[] hoYoPlayGameIdMethods =
        [
            "GetGameInfoAsync",
            "GetGameBackgroundAsync",
            "GetGameContentAsync",
            "GetGamePackageAsync",
            "GetGameConfigAsync",
            "GetGameDeprecatedFilesAsync",
            "GetGameChannelSDKAsync",
            "GetGameBranchAsync",
        ];

        foreach (GameBiz gameBiz in KnownHypergryphGames)
        {
            var fakeGameId = new GameId { GameBiz = gameBiz, Id = gameBiz.Value };
            foreach (string methodName in hoYoPlayGameIdMethods)
            {
                AssertThrowsWithMessage(
                    () => AwaitReflectedTask(InvokeInstance(hoYoPlayService, methodName, fakeGameId, CancellationToken.None)),
                    "is not a HoYoPlay game",
                    $"{methodName} must reject {gameBiz} before HoYoPlay HTTP or cache access.");
            }
        }

        var forgedHoYoPlayGameId = new GameId { GameBiz = GameBiz.hk4e_cn, Id = HypergryphClient.ArknightsGameId };
        foreach (string methodName in hoYoPlayGameIdMethods)
        {
            AssertThrowsWithMessage(
                () => AwaitReflectedTask(InvokeInstance(hoYoPlayService, methodName, forgedHoYoPlayGameId, CancellationToken.None)),
                "does not match the verified game id",
                $"{methodName} must reject forged HoYoPlay GameId values before HoYoPlay HTTP or cache access.");
        }

        Type launcherServiceType = AssertNotNull(
            Type.GetType("Starward.Features.GameLauncher.GameLauncherService, Starward", throwOnError: false),
            "GameLauncherService type should be available.");
        object launcherService = CreateGameLauncherService(launcherServiceType);
        var unknownHoYoFamilyGameBiz = new GameBiz("hkrpg_experimental");
        AssertThrowsWithMessage(
            () => AwaitReflectedTask(InvokeInstance(launcherService, "GetGameProcessAsync", [typeof(GameBiz)], unknownHoYoFamilyGameBiz)),
            "direct launch is not supported",
            "GameBiz process lookup must reject unknown HoYo-family values before executable-name inference.");
        AssertThrowsWithMessage(
            () => AwaitReflectedTask(InvokeInstance(launcherService, "StartGameAsync", [typeof(GameBiz)], unknownHoYoFamilyGameBiz)),
            "direct launch is not supported",
            "GameBiz direct launch must reject unknown HoYo-family values before custom-launch or process lookup.");

        var forgedLauncherGameId = new GameId { GameBiz = GameBiz.hk4e_cn, Id = HypergryphClient.ArknightsGameId };
        AssertThrowsWithMessage(
            () => InvokeStaticObject(launcherServiceType, "GetGameInstallPath", [typeof(GameId)], [forgedLauncherGameId]),
            "does not match the verified game id",
            "Forged HoYoPlay install-path GameId overload must reject before GameBiz path access.");
        AssertThrowsWithMessage(
            () => InvokeStaticObject(launcherServiceType, "ChangeGameInstallPath", [typeof(GameId), typeof(string)], [forgedLauncherGameId, null]),
            "does not match the verified game id",
            "Forged HoYoPlay install-path writer must reject before GameBiz path settings writes.");
        AssertThrowsWithMessage(
            () => AwaitReflectedTask(InvokeInstance(launcherService, "GetLocalGameVersionAsync", [typeof(GameId), typeof(string)], forgedLauncherGameId, null)),
            "does not match the verified game id",
            "Forged HoYoPlay local-version GameId overload must reject before GameBiz path access.");
        AssertThrowsWithMessage(
            () => AwaitReflectedTask(InvokeInstance(launcherService, "GetLatestGameVersionAsync", [typeof(GameId)], forgedLauncherGameId)),
            "does not match the verified game id",
            "Forged HoYoPlay latest-version GameId overload must reject before HoYoPlay metadata HTTP.");
        AssertThrowsWithMessage(
            () => AwaitReflectedTask(InvokeInstance(launcherService, "GetGameExeNameAsync", [typeof(GameId)], forgedLauncherGameId)),
            "does not match the verified game id",
            "Forged HoYoPlay exe-name GameId overload must reject before HoYoPlay config HTTP.");
        AssertThrowsWithMessage(
            () => AwaitReflectedTask(InvokeInstance(launcherService, "IsGameExeExistsAsync", [typeof(GameId), typeof(string)], forgedLauncherGameId, null)),
            "does not match the verified game id",
            "Forged HoYoPlay exe-exists GameId overload must reject before path/config lookup.");
        AssertThrowsWithMessage(
            () => AwaitReflectedTask(InvokeInstance(launcherService, "GetGameProcessAsync", [typeof(GameId)], forgedLauncherGameId)),
            "does not match the verified game id",
            "Forged HoYoPlay process GameId overload must reject before process lookup.");
        AssertThrowsWithMessage(
            () => AwaitReflectedTask(InvokeInstance(launcherService, "StartGameAsync", [typeof(GameId), typeof(string)], forgedLauncherGameId, null)),
            "does not match the verified game id",
            "Forged HoYoPlay start GameId overload must reject before launch/auth-ticket work.");
        AssertThrowsWithMessage(
            () => InvokeStaticObject(launcherServiceType, "GetThirdPartyToolPath", [typeof(GameId)], [forgedLauncherGameId]),
            "does not match the verified game id",
            "Forged HoYoPlay third-party path reader must reject before GameBiz path settings reads.");
        AssertThrowsWithMessage(
            () => InvokeStaticObject(launcherServiceType, "SetThirdPartyToolPath", [typeof(GameId), typeof(string)], [forgedLauncherGameId, null]),
            "does not match the verified game id",
            "Forged HoYoPlay third-party path writer must reject before GameBiz path settings writes.");

        foreach (GameBiz gameBiz in KnownHypergryphGames)
        {
            var fakeGameId = new GameId { GameBiz = gameBiz, Id = gameBiz.Value };
            AssertThrowsWithMessage(
                () => InvokeStaticObject(launcherServiceType, "GetGameInstallPath", [typeof(GameId)], [fakeGameId]),
                "is not a HoYoPlay game",
                $"{gameBiz} install-path GameId overload must reject before GameBiz path access.");
            AssertThrowsWithMessage(
                () => InvokeStaticObject(launcherServiceType, "ChangeGameInstallPath", [typeof(GameId), typeof(string)], [fakeGameId, null]),
                "is not a HoYoPlay game",
                $"{gameBiz} install-path writer GameId overload must reject before GameBiz path settings writes.");
            AssertThrowsWithMessage(
                () => AwaitReflectedTask(InvokeInstance(launcherService, "GetLocalGameVersionAsync", [typeof(GameId), typeof(string)], fakeGameId, null)),
                "is not a HoYoPlay game",
                $"{gameBiz} local-version GameId overload must reject before GameBiz path access.");
            AssertThrowsWithMessage(
                () => AwaitReflectedTask(InvokeInstance(launcherService, "GetLatestGameVersionAsync", [typeof(GameId)], fakeGameId)),
                "is not a HoYoPlay game",
                $"{gameBiz} latest-version GameId overload must reject before HoYoPlay metadata HTTP.");
            AssertThrowsWithMessage(
                () => AwaitReflectedTask(InvokeInstance(launcherService, "GetGameExeNameAsync", [typeof(GameId)], fakeGameId)),
                "is not a HoYoPlay game",
                $"{gameBiz} exe-name GameId overload must reject before HoYoPlay config HTTP.");
            AssertThrowsWithMessage(
                () => AwaitReflectedTask(InvokeInstance(launcherService, "IsGameExeExistsAsync", [typeof(GameId), typeof(string)], fakeGameId, null)),
                "is not a HoYoPlay game",
                $"{gameBiz} exe-exists GameId overload must reject before path/config lookup.");
            AssertThrowsWithMessage(
                () => AwaitReflectedTask(InvokeInstance(launcherService, "GetGameProcessAsync", [typeof(GameId)], fakeGameId)),
                "is not a HoYoPlay game",
                $"{gameBiz} process GameId overload must reject before process lookup.");
            AssertThrowsWithMessage(
                () => AwaitReflectedTask(InvokeInstance(launcherService, "StartGameAsync", [typeof(GameId), typeof(string)], fakeGameId, null)),
                "is not a HoYoPlay game",
                $"{gameBiz} start GameId overload must reject before launch/auth-ticket work.");
            AssertThrowsWithMessage(
                () => InvokeStaticObject(launcherServiceType, "GetThirdPartyToolPath", [typeof(GameId)], [fakeGameId]),
                "is not a HoYoPlay game",
                $"{gameBiz} third-party path reader GameId overload must reject before GameBiz path settings reads.");
            AssertThrowsWithMessage(
                () => InvokeStaticObject(launcherServiceType, "SetThirdPartyToolPath", [typeof(GameId), typeof(string)], [fakeGameId, null]),
                "is not a HoYoPlay game",
                $"{gameBiz} third-party path writer GameId overload must reject before GameBiz path settings writes.");
        }

        Type packageServiceType = AssertNotNull(
            Type.GetType("Starward.Features.GameInstall.GamePackageService, Starward", throwOnError: false),
            "App GamePackageService type should be available.");
        object packageService = CreateAppGamePackageService(packageServiceType);
        foreach (GameBiz gameBiz in KnownHypergryphGames)
        {
            var fakeGameId = new GameId { GameBiz = gameBiz, Id = gameBiz.Value };
            AssertThrowsWithMessage(
                () => InvokeStaticObject(packageServiceType, "GetGameInstallPath", [typeof(GameId)], [fakeGameId]),
                "is not a HoYoPlay game",
                $"{gameBiz} install-path package helper must reject before GameBiz path access.");
            AssertThrowsWithMessage(
                () => AwaitReflectedTask(InvokeInstance(packageService, "GetLocalGameVersionAsync", fakeGameId, null)),
                "is not a HoYoPlay game",
                $"{gameBiz} local-version package helper must reject before GameBiz path access.");
            AssertFalse(
                InvokeReflectedTaskResult<bool>(packageService, "CheckPreDownloadFinishedAsync", fakeGameId, null),
                $"{gameBiz} predownload-finished check must return false before HoYoPlay package HTTP.");
            AssertThrowsWithMessage(
                () => AwaitReflectedTask(InvokeInstance(packageService, "GetAudioLanguageAsync", fakeGameId, null)),
                "is not a HoYoPlay game",
                $"{gameBiz} audio-language package helper must reject before HoYoPlay config HTTP.");
            string audioLanguageInstallPath = Path.Join(Path.GetTempPath(), "StarwardContractTests", "HoYoPlayDirectCallBoundaries", Guid.NewGuid().ToString("N"), gameBiz.Value);
            AssertThrowsWithMessage(
                () => AwaitReflectedTask(InvokeInstance(packageService, "SetAudioLanguageAsync", fakeGameId, audioLanguageInstallPath, AudioLanguage.English)),
                "is not a HoYoPlay game",
                $"{gameBiz} audio-language package writer must reject before HoYoPlay config HTTP or file writes.");
            AssertFalse(
                Directory.Exists(audioLanguageInstallPath),
                $"{gameBiz} audio-language package writer must reject before creating install-path directories.");
        }

        Type playTimeServiceType = AssertNotNull(
            Type.GetType("Starward.Features.PlayTime.PlayTimeService, Starward", throwOnError: false),
            "PlayTimeService type should be available.");
        object playTimeService = CreatePlayTimeService(playTimeServiceType);
        AssertThrowsWithMessage(
            () => InvokeReflectedTaskResult<string>(playTimeService, "GetGameExeNameWithoutExtensionAsync", forgedLauncherGameId),
            "does not match the verified game id",
            "Forged HoYoPlay playtime exe-name helper must reject before HoYoPlay config HTTP.");
    }

    private static void AssertCustomLaunchDoesNotInferGameProcessIdentity()
    {
        string launcherSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameLauncher", "GameLauncherService.cs"));
        AssertMethodDoesNotContain(
            launcherSource,
            "public Task<Process?> GetGameProcessAsync(GameBiz gameBiz)",
            "GetThirdPartyToolPath",
            "GameBiz process lookup must not use a custom-launch helper executable as game identity.");
        AssertMethodDoesNotContain(
            launcherSource,
            "public Task<Process?> GetGameProcessAsync(GameBiz gameBiz)",
            "GetEnableCustomLaunch",
            "GameBiz process lookup must come from verified local executable identity, not custom-launch state.");
        AssertMethodContainsBefore(
            launcherSource,
            "public Task<Process?> GetGameProcessAsync(GameBiz gameBiz)",
            "GetGameExeName(gameBiz)",
            "EnsureGameBizDirectLaunchSupported(gameBiz)",
            "GameBiz process lookup must reject unsupported values before executable-name inference.");
        AssertMethodContainsBefore(
            launcherSource,
            "public async Task<Process?> StartGameAsync(GameBiz gameBiz)",
            "GetThirdPartyToolPath(gameBiz)",
            "if (!CanDirectLaunchGame(gameBiz))",
            "GameBiz direct launch must reject games without a verified local launch target before custom-launch path reads.");
        AssertMethodContainsBefore(
            launcherSource,
            "public async Task<Process?> StartGameAsync(GameBiz gameBiz)",
            "await _playTimeService.StartProcessToLogAsync(gameBiz)",
            "string.IsNullOrWhiteSpace(exeName) ? null",
            "Custom-launch-only GameBiz start must not return or log the helper process as the game process.");
        AssertMethodContainsBefore(
            launcherSource,
            "public async Task<Process?> StartGameAsync(GameId gameId, string? installPath = null)",
            "_gameAuthLoginService.CreateAuthTicketByGameBiz(gameId)",
            "GameFeatureConfig.FromGameId(gameId).SupportGameAccountSwitcher",
            "Auth-ticket game start must re-check SupportGameAccountSwitcher before calling HoYo account login services.");

        string launcherPageSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameLauncher", "GameLauncherPage.xaml.cs"));
        AssertMethodContains(
            launcherPageSource,
            "partial void OnGameProcessChanged(Process? oldValue, Process? newValue)",
            "RunningGameService.AddRuninngGame(CurrentGameBiz, newValue)",
            "Launcher running-game registration should stay centralized on the verified GameProcess property.");
        AssertMethodContains(
            launcherPageSource,
            "private async Task<bool> CheckGameRunningAsync()",
            "await _gameLauncherService.GetGameProcessAsync(CurrentGameBiz)",
            "GameBiz-only running-game detection must use verified executable identity from GameLauncherService.");
        AssertMethodContainsBefore(
            launcherPageSource,
            "private async Task StartGameAsync()",
            "GameProcess = arknightsProcess",
            "var arknightsProcess = await _gameLauncherService.StartGameAsync(CurrentGameBiz)",
            "GameBiz-only launcher start must register only the process returned by the guarded launcher service.");
        AssertMethodDoesNotContain(
            launcherPageSource,
            "private async Task StartGameAsync()",
            "RunningGameService.AddRuninngGame",
            "Launcher start command must not directly register a custom-launch helper process as a running game.");

        string playTimeSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "PlayTime", "PlayTimeService.cs"));
        AssertMethodContains(
            playTimeSource,
            "private static void EnsureHoYoPlayGame(GameId gameId)",
            "GameId.FromGameBiz(gameId.GameBiz)",
            "PlayTimeService GameId overloads must validate against canonical HoYoPlay identity.");
        AssertMethodContainsBefore(
            playTimeSource,
            "public async Task<Process?> StartProcessToLogAsync(GameId gameId)",
            "GetGameExeNameWithoutExtensionAsync(gameId)",
            "EnsureHoYoPlayGame(gameId)",
            "PlayTimeService GameId process lookup must reject fake Hypergryph GameId before HoYoPlay config lookup.");
        AssertMethodContainsBefore(
            playTimeSource,
            "public async Task StartProcessToLogAsync(GameId gameId, int pid)",
            "GetGameExeNameWithoutExtensionAsync(gameId)",
            "EnsureHoYoPlayGame(gameId)",
            "PlayTimeService GameId pid logging must reject fake Hypergryph GameId before HoYoPlay config lookup.");
        AssertMethodContainsBefore(
            playTimeSource,
            "public async Task<string> GetGameExeNameWithoutExtensionAsync(GameId gameId)",
            "_hoYoPlayService.GetGameConfigAsync(gameId)",
            "EnsureHoYoPlayGame(gameId)",
            "PlayTimeService GameId exe-name helper must reject fake Hypergryph GameId before HoYoPlay config lookup.");
        AssertMethodDoesNotContain(
            playTimeSource,
            "private static string GetGameExeNameWithoutExtension(GameBiz gameBiz)",
            "GetThirdPartyToolPath",
            "GameBiz playtime identity must not use a custom-launch helper executable.");
        AssertMethodDoesNotContain(
            playTimeSource,
            "private static string GetGameExeNameWithoutExtension(GameBiz gameBiz)",
            "GetEnableCustomLaunch",
            "GameBiz playtime identity must come from verified local executable identity, not custom-launch state.");
        AssertMethodContainsBefore(
            playTimeSource,
            "public async Task LogPlayTimeAsync(GameBiz biz, int pid)",
            "LogStartState(biz, process)",
            "IsExpectedGameProcess(biz, process)",
            "GameBiz playtime worker must verify the target process identity before logging starts.");
        AssertMethodContainsBefore(
            playTimeSource,
            "private bool IsExpectedGameProcess(GameBiz biz, Process process)",
            "if (process.ProcessName != processName)",
            "GameLauncherService.GetGameExeName(biz)",
            "GameBiz playtime worker identity must come from verified local executable identity.");
        AssertMethodDoesNotContain(
            playTimeSource,
            "private bool IsExpectedGameProcess(GameBiz biz, Process process)",
            "GetThirdPartyToolPath",
            "GameBiz playtime worker identity must not use a custom-launch helper executable.");
        AssertMethodDoesNotContain(
            playTimeSource,
            "private bool IsExpectedGameProcess(GameBiz biz, Process process)",
            "GetEnableCustomLaunch",
            "GameBiz playtime worker identity must not trust custom-launch state.");
        AssertMethodContainsBefore(
            playTimeSource,
            "public async Task LogPlayTimeAsync(GameBiz biz, int pid)",
            "Process.GetProcessById(pid)",
            "if (!IsGameBizPlayTimeWorkerSupported(biz))",
            "Playtime worker must reject unsupported GameBiz values before opening a process by id.");
        AssertMethodContainsBefore(
            playTimeSource,
            "public async Task<Process?> StartProcessToLogAsync(GameBiz gameBiz)",
            "GetGameExeNameWithoutExtension(gameBiz)",
            "EnsureHypergryphGameBizPlayTimeSupported(gameBiz)",
            "GameBiz playtime process discovery must reject unsupported values before executable-name inference.");
        AssertMethodContainsBefore(
            playTimeSource,
            "public void StartProcessToLog(GameBiz gameBiz, int pid)",
            "GetGameExeNameWithoutExtension(gameBiz)",
            "EnsureHypergryphGameBizPlayTimeSupported(gameBiz)",
            "GameBiz playtime pid registration must reject unsupported values before executable-name inference.");

        LoadStarwardAssembly();
        Type playTimeServiceType = AssertNotNull(
            Type.GetType("Starward.Features.PlayTime.PlayTimeService, Starward", throwOnError: false),
            "PlayTimeService type should be available.");
        object playTimeService = CreatePlayTimeService(playTimeServiceType);
        foreach (GameBiz gameBiz in KnownHypergryphGames)
        {
            var fakeGameId = new GameId { GameBiz = gameBiz, Id = gameBiz.Value };
            AssertThrowsWithMessage(
                () => InvokeReflectedTaskResult<string>(playTimeService, "GetGameExeNameWithoutExtensionAsync", fakeGameId),
                "is not a HoYoPlay game",
                $"{gameBiz} playtime GameId exe-name helper must reject before HoYoPlay config HTTP.");
            AssertNull(
                InvokeReflectedTaskResult<Process?>(playTimeService, "StartProcessToLogAsync", [typeof(GameId)], fakeGameId),
                $"{gameBiz} playtime GameId process lookup must return null after rejecting unsupported GameId.");
            AwaitReflectedTask(InvokeInstance(playTimeService, "StartProcessToLogAsync", [typeof(GameId), typeof(int)], fakeGameId, 0));
        }

        string urlProtocolSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "UrlProtocol", "UrlProtocolService.cs"));
        AssertMethodContainsBefore(
            urlProtocolSource,
            "public static async Task<bool> HandleUrlProtocolAsync(string url)",
            "await gameLauncherService.StartGameAsync(biz)",
            "string? installPath = kvs[\"install_path\"]",
            "URL startgame may parse install_path, but Hypergryph launch must not pass it into StartGameAsync.");
        AssertMethodDoesNotContain(
            urlProtocolSource,
            "public static async Task<bool> HandleUrlProtocolAsync(string url)",
            "StartGameAsync(biz, installPath",
            "URL startgame must not pass protocol-supplied install_path into Hypergryph GameBiz launch.");
        AssertMethodContainsBefore(
            urlProtocolSource,
            "public static async Task<bool> HandleUrlProtocolAsync(string url)",
            "await gameLauncherService.StartGameAsync(biz)",
            "else if (GameLauncherService.CanDirectLaunchGame(biz))",
            "URL startgame must gate Hypergryph launch to configured or verified local launch targets.");
        AssertMethodContainsBefore(
            urlProtocolSource,
            "public static async Task<bool> HandleUrlProtocolAsync(string url)",
            "playTimeService.StartProcessToLog(biz, pid)",
            "else if (CanTrackHypergryphPlayTime(biz))",
            "URL playtime with pid must gate Hypergryph tracking to verified local executable identities.");
        AssertMethodContainsBefore(
            urlProtocolSource,
            "public static async Task<bool> HandleUrlProtocolAsync(string url)",
            "await playTimeService.StartProcessToLogAsync(biz)",
            "else if (CanTrackHypergryphPlayTime(biz))",
            "URL playtime process discovery must gate Hypergryph tracking to verified local executable identities.");
        AssertMethodContains(
            urlProtocolSource,
            "private static bool CanTrackHypergryphPlayTime(GameBiz biz)",
            "GameLauncherService.GetGameExeName(biz) is not null",
            "URL playtime must not accept Hypergryph games without a verified executable process identity.");
        AssertMethodDoesNotContain(
            urlProtocolSource,
            "public static async Task<bool> HandleUrlProtocolAsync(string url)",
            "StartProcessToLog(biz, Path.GetFileNameWithoutExtension",
            "URL playtime must not use a custom helper executable name as GameBiz playtime identity.");

        string appSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "App.xaml.cs"));
        AssertMethodContainsBefore(
            appSource,
            "private async Task<bool> HandleStartupAsync(string[] args)",
            "await gameLauncherService.StartGameAsync(biz)",
            "GameId? gameId = GameId.FromGameBiz(biz);",
            "CLI startgame should resolve the optional HoYoPlay GameId before falling back to Hypergryph GameBiz launch.");
        AssertMethodContainsBefore(
            appSource,
            "private async Task<bool> HandleStartupAsync(string[] args)",
            "await gameLauncherService.StartGameAsync(biz)",
            "else if (GameLauncherService.CanDirectLaunchGame(biz))",
            "CLI startgame must gate GameBiz launch to configured or verified local Hypergryph launch targets.");
        AssertMethodDoesNotContain(
            appSource,
            "private async Task<bool> HandleStartupAsync(string[] args)",
            "StartGameAsync(biz,",
            "CLI startgame must not pass external install-path input into Hypergryph GameBiz launch.");
    }

    private static void AssertRunningGameRegistrationBoundaries()
    {
        string repoRoot = GetRepoRoot();
        string appRoot = Path.Join(repoRoot, "src", "Starward");
        string launcherPageSource = File.ReadAllText(Path.Join(appRoot, "Features", "GameLauncher", "GameLauncherPage.xaml.cs"));
        string cloudGameSource = File.ReadAllText(Path.Join(appRoot, "Features", "CloudGame", "CloudGameButton.xaml.cs"));

        var callers = new List<string>();
        foreach (string file in EnumerateProductTextFiles([appRoot]))
        {
            string source = File.ReadAllText(file);
            if (source.Contains("RunningGameService.AddRuninngGame", StringComparison.Ordinal))
            {
                callers.Add(Path.GetRelativePath(repoRoot, file).Replace('\\', '/'));
            }
        }

        AssertSetEqual(
            [
                "src/Starward/Features/CloudGame/CloudGameButton.xaml.cs",
                "src/Starward/Features/GameLauncher/GameLauncherPage.xaml.cs",
            ],
            callers.ToHashSet(StringComparer.Ordinal),
            "Running-game registration must stay limited to guarded launcher and HoYo-only cloud-game callers.");
        AssertMethodContainsBefore(
            cloudGameSource,
            "private async Task StartGameAsync()",
            "RunningGameService.AddRuninngGame(CurrentGameId.GameBiz, p)",
            "if (!IsCloudGameSupported)",
            "Cloud-game running registration must re-check HoYo-only SupportCloudGame before adding a running game.");
        AssertMethodContainsBefore(
            cloudGameSource,
            "private async Task StartGameAsync()",
            "RunningGameService.AddRuninngGame(CurrentGameId.GameBiz, p)",
            "if (p is not null && CurrentGameId is not null)",
            "Cloud-game running registration must require a concrete HoYoPlay GameId.");
        AssertMethodContainsBefore(
            launcherPageSource,
            "private void CheckCloudGame()",
            "RunningGameService.AddRuninngGame(CurrentGameBiz, process)",
            "!GameFeatureConfig.FromGameId(currentGameId).SupportCloudGame",
            "Launcher cloud-game detection must re-check HoYo-only SupportCloudGame before adding a running game.");
        AssertMethodContainsBefore(
            launcherPageSource,
            "partial void OnGameProcessChanged(Process? oldValue, Process? newValue)",
            "RunningGameService.AddRuninngGame(CurrentGameBiz, newValue)",
            "if (newValue != null)",
            "Launcher running-game registration must require a concrete process.");
    }

    private static void AssertGameSelectorAutoSearchBoundaries()
    {
        LoadStarwardAssembly();
        Type selectorType = AssertNotNull(
            Type.GetType("Starward.Features.GameSelector.GameSelector, Starward", throwOnError: false),
            "GameSelector type should be available.");
        FieldInfo candidatesField = AssertNotNull(
            selectorType.GetField("HypergryphAutoSearchCandidates", BindingFlags.NonPublic | BindingFlags.Static),
            "GameSelector Hypergryph auto-search candidate list should be available.");
        var candidates = AssertNotNull(
                candidatesField.GetValue(null) as IEnumerable<GameBiz>,
                "Hypergryph auto-search candidates should be readable.")
            .ToHashSet();

        string[] expectedCandidates = KnownHypergryphGames
            .Where(x => x.Value is not GameBiz.endfield_global)
            .Select(x => x.Value)
            .ToArray();
        AssertSetEqual(expectedCandidates, candidates.Select(x => x.Value).ToHashSet(), "GameSelector auto-search should include selectable Hypergryph GameBiz values exactly once.");
        AssertFalse(candidates.Contains(GameBiz.endfield_global), "Hidden Endfield global should not be an auto-search candidate.");
        foreach (GameBiz gameBiz in candidates)
        {
            AssertTrue(HypergryphGameRegistry.IsKnown(gameBiz), $"{gameBiz} auto-search candidate should be a known Hypergryph game.");
        }

        string selectorSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameSelector", "GameSelector.xaml.cs"));
        AssertMethodContains(
            selectorSource,
            "private static bool IsSelectableGameBiz(GameBiz gameBiz)",
            "gameBiz.Value is not GameBiz.endfield_global",
            "Game selector should hide Endfield global without deleting the compatibility GameBiz constant.");
        AssertMethodContains(
            selectorSource,
            "private void InitializeGameIconsArea(List<GameInfo> gameInfos)",
            "IsSelectableGameBiz(biz)",
            "Pinned game icons should not resurrect hidden Endfield global entries.");
        AssertMethodContains(
            selectorSource,
            "private void InitializeGameServerArea(List<GameInfo> gameInfos)",
            "IsSelectableGameBiz(biz)",
            "Server selector should not show hidden Endfield global entries." );
        AssertMethodDoesNotContain(
            selectorSource,
            "public void AutoSearchInstalledGames()",
            "GetGameExeName",
            "Hypergryph auto-search must not guess installed games from executable names.");
        AssertMethodContains(
            selectorSource,
            "private static bool TryGetCustomLaunchPath(GameBiz gameBiz, out string? customLaunchPath)",
            "GameLauncherService.IsHypergryphGame(gameBiz)",
            "Custom-launch selector detection must stay limited to known Hypergryph games.");
        AssertMethodContains(
            selectorSource,
            "private static bool TryGetCustomLaunchPath(GameBiz gameBiz, out string? customLaunchPath)",
            "AppConfig.GetEnableCustomLaunch(gameBiz)",
            "Custom-launch selector detection must require the user-enabled custom launch setting.");
        AssertMethodContains(
            selectorSource,
            "private static bool TryGetCustomLaunchPath(GameBiz gameBiz, out string? customLaunchPath)",
            "GameLauncherService.GetThirdPartyToolPath(gameBiz)",
            "Custom-launch selector detection should reuse the normalized custom executable path.");
        AssertMethodContainsBefore(
            selectorSource,
            "private async Task InitializeInstalledGamesAsync()",
            "TryGetCustomLaunchPath(server.GameBiz, out string? customLaunchPath)",
            "GameLauncherService.GetSelectableGameInstallPath(server.GameBiz)",
            "Installed-games UX should include configured custom-launch-only games after normal install-folder detection.");
        AssertMethodContainsBefore(
            selectorSource,
            "private async Task InitializeInstalledGamesAsync()",
            "Directory.Exists(installPath)",
            "GameLauncherService.GetSelectableGameInstallPath(server.GameBiz)",
            "Installed-games UX must filter saved install directories through the shared selector-visible launch target rule.");
        AssertMethodContainsBefore(
            selectorSource,
            "public void AutoSearchInstalledGames()",
            "TryGetCustomLaunchPath(gameBiz, out _)",
            "foreach (GameBiz gameBiz in HypergryphAutoSearchCandidates)",
            "Auto-search should select configured custom-launch-only Hypergryph entries.");
        AssertMethodContains(
            selectorSource,
            "public void AutoSearchInstalledGames()",
            "GameLauncherService.GetSelectableGameInstallPath(gameBiz)",
            "Hypergryph auto-search must filter saved install directories through the shared selector-visible launch target rule.");
        AssertMethodContains(
            selectorSource,
            "public void AutoSearchInstalledGames()",
            "if (!string.IsNullOrWhiteSpace(path) && (Directory.Exists(path) || AppConfig.GetGameInstallPathRemovable(gameBiz)))",
            "Hypergryph auto-search must check only selector-visible saved install directories before selecting a GameBiz.");
        AssertMethodContainsBefore(
            selectorSource,
            "public void AutoSearchInstalledGames()",
            "foreach (GameBiz gameBiz in HypergryphAutoSearchCandidates)",
            "foreach (GameInfo item in gameInfos)",
            "Hypergryph auto-search should stay separate from HoYoPlay registry discovery.");
        AssertMethodDoesNotContain(
            selectorSource,
            "foreach (GameBiz gameBiz in HypergryphAutoSearchCandidates)",
            "Registry.GetValue",
            "Hypergryph auto-search must not probe HoYoPlay or guessed registry install paths.");
    }

    private static void AssertRpcPackageServiceBoundaries()
    {
        Assembly rpcAssembly = LoadRpcAssembly();
        Type packageServiceType = AssertNotNull(
            rpcAssembly.GetType("Starward.RPC.GameInstall.GamePackageService", throwOnError: false),
            "GamePackageService type should be available.");
        object packageService = CreateRpcService(packageServiceType);
        string source = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward.RPC", "GameInstall", "GamePackageService.cs"));

        foreach (GameBiz gameBiz in new[] { GameBiz.arknights_global, GameBiz.endfield_global, GameBiz.endfield_bilibili })
        {
            AssertRpcPackageOperationRejected(rpcAssembly, packageService, gameBiz, "Install", $"{gameBiz} RPC install should be rejected.");
            AssertRpcPackageOperationRejected(rpcAssembly, packageService, gameBiz, "Update", $"{gameBiz} RPC update should be rejected.");
            AssertRpcPackageOperationRejected(rpcAssembly, packageService, gameBiz, "Repair", $"{gameBiz} RPC repair should be rejected.");
            AssertRpcPackageOperationRejected(rpcAssembly, packageService, gameBiz, "Predownload", $"{gameBiz} RPC predownload should be rejected.");
        }

        foreach (GameBiz gameBiz in new[] { GameBiz.arknights_cn, GameBiz.arknights_bilibili, GameBiz.endfield_cn })
        {
            AssertRpcPackageOperationRejected(rpcAssembly, packageService, gameBiz, "Repair", $"{gameBiz} RPC repair should stay disabled.");
            AssertRpcPackageOperationRejected(rpcAssembly, packageService, gameBiz, "Predownload", $"{gameBiz} RPC predownload should stay disabled.");
        }

        AssertMethodContains(
            source,
            "private static string GetHoYoPlayLauncherId(GameId gameId)",
            "GameInstallIdentityValidator.GetCanonicalPackageTaskIdentity(gameId)",
            "RPC HoYoPlay package helpers must validate canonical package identity before resolving launcher id.");
        AssertFalse(
            source.Contains("LauncherId.FromGameId(gameId)!", StringComparison.Ordinal)
                || source.Contains("LauncherId.FromGameId(context.GameId)!", StringComparison.Ordinal),
            "RPC package service must not use nullable launcher id suppression for HoYoPlay package APIs.");
        AssertMethodContainsBefore(
            source,
            "public async Task SetAudioLanguageAsync(GameId gameId, string installPath, AudioLanguage lang, CancellationToken cancellationToken = default)",
            "GetGameConfigAsync(gameId",
            "GetHoYoPlayLauncherId(gameId)",
            "RPC audio-language writes must validate HoYoPlay identity before reading HoYoPlay config.");
    }

    private static void AssertRpcPackageServiceRejectsForgedTaskIdentity()
    {
        Assembly rpcAssembly = LoadRpcAssembly();
        Type packageServiceType = AssertNotNull(
            rpcAssembly.GetType("Starward.RPC.GameInstall.GamePackageService", throwOnError: false),
            "GamePackageService type should be available.");
        object packageService = CreateRpcService(packageServiceType);

        AssertRpcPackageOperationRejectedWithGameId(
            rpcAssembly,
            packageService,
            GameBiz.hk4e_cn,
            HypergryphClient.ArknightsGameId,
            "Install",
            "does not match the verified HoYoPlay game id",
            "RPC package planning must reject forged HoYoPlay GameBiz/GameId pairs before HoYoPlay HTTP.");
        AssertRpcPackageOperationRejectedWithGameId(
            rpcAssembly,
            packageService,
            GameBiz.arknights_cn,
            GameId.FromGameBiz(GameBiz.hk4e_cn)!.Id,
            "Install",
            "does not match the verified Hypergryph game id",
            "RPC package planning must reject forged Hypergryph GameBiz/GameId pairs before provider HTTP.");
        AssertRpcPackageOperationRejectedWithGameId(
            rpcAssembly,
            packageService,
            new GameBiz("unknown_cn"),
            "unknown_cn",
            "Install",
            "Package management is not supported",
            "RPC package planning must reject unknown suffix GameBiz instead of inferring a provider.");

        Type identityValidatorType = AssertNotNull(
            rpcAssembly.GetType("Starward.RPC.GameInstall.GameInstallIdentityValidator", throwOnError: false),
            "GameInstallIdentityValidator type should be available.");
        foreach (string serverId in new[] { "g0mMIvshDb", "uxB4MC7nzC", "bxPTXSET5t", "wkE5P5WsIf" })
        {
            var bh3GlobalServerGameId = new GameId { GameBiz = GameBiz.bh3_global, Id = serverId };
            var canonicalGameId = AssertNotNull(
                InvokeStaticObject(identityValidatorType, "GetCanonicalPackageTaskIdentity", [bh3GlobalServerGameId]) as GameId,
                "RPC package identity validator should return a GameId.");
            AssertEqual(bh3GlobalServerGameId.Id, canonicalGameId.Id, $"RPC package identity validator should preserve BH3 global server GameId {serverId}.");
            AssertEqual(bh3GlobalServerGameId.GameBiz, canonicalGameId.GameBiz, $"RPC package identity validator should preserve BH3 global GameBiz for server {serverId}.");
            AssertEqual(
                LauncherId.GlobalOfficial,
                InvokeStaticString(packageServiceType, "GetHoYoPlayLauncherId", [bh3GlobalServerGameId]),
                $"RPC HoYoPlay package helper should accept BH3 global server GameId {serverId}.");
        }
    }

    private static void AssertRpcInstallServiceRejectsUnsupportedHypergryphBeforeDirectoryCreation()
    {
        Assembly rpcAssembly = LoadRpcAssembly();
        Type installServiceType = AssertNotNull(
            rpcAssembly.GetType("Starward.RPC.GameInstall.GameInstallService", throwOnError: false),
            "GameInstallService type should be available.");
        object installService = CreateRpcService(installServiceType);
        object context = CreateRpcGameInstallContext(rpcAssembly, GameBiz.arknights_global, "Install");
        string root = Path.Join(Path.GetTempPath(), "StarwardContractTests", Guid.NewGuid().ToString("N"));
        string installPath = Path.Join(root, "install");
        SetProperty(context, "InstallPath", installPath);

        try
        {
            MethodInfo method = AssertNotNull(
                installService.GetType().GetMethod("PrepareGameInstallTaskAsync", BindingFlags.Public | BindingFlags.Instance),
                "GameInstallService.PrepareGameInstallTaskAsync should be available.");
            AwaitReflectedTask(method.Invoke(installService, [context, CancellationToken.None]));

            AssertEqual("Error", GetProperty(context, "State").ToString(), "Unsupported Hypergryph install task should enter error state.");
            AssertFalse(Directory.Exists(installPath), "Unsupported Hypergryph install task must not create an install directory.");
            AssertNull(GetNullableObject(context, "TaskFiles"), "Unsupported Hypergryph install task must not create task files.");
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, true);
            }
        }
    }

    private static void AssertUrlProtocolDocumentationBoundaries()
    {
        string docs = File.ReadAllText(Path.Join(GetRepoRoot(), "docs", "UrlProtocol.md"));

        foreach (GameBiz gameBiz in KnownHypergryphGames)
        {
            AssertContains(
                $"| {gameBiz.Value}",
                docs,
                $"URL protocol docs should list known Hypergryph game_biz {gameBiz}.");
        }

        AssertContains(
            "Hypergryph games are local Starward launch targets in this protocol.",
            docs,
            "URL protocol docs must describe Hypergryph protocol support as local launch only.");
        AssertContains(
            "The URL protocol does not download, install, repair, predownload, uninstall, or open external store/launcher-installer URLs for non-HoYoPlay games.",
            docs,
            "URL protocol docs must not imply package-management support for non-HoYoPlay games.");
        AssertContains(
            "Supported only for HoYoPlay-backed games",
            docs,
            "URL protocol docs must state that protocol install_path is HoYoPlay-only.");

        string[] forbiddenExternalFallbacks =
        [
            "play.google.com",
            "apps.apple.com",
            "www.arknights.global/api/resource/game-download-link",
            "launcher.gryphline.com/game/latest/",
            "launcher.gryphline.com/launcher/latest/",
            "launcher.hypergryph.com/game/latest/",
            "launcher.hypergryph.com/launcher/latest/",
        ];

        foreach (string forbidden in forbiddenExternalFallbacks)
        {
            AssertDoesNotContain(
                forbidden,
                docs,
                $"URL protocol docs must not document external store, direct binary, or standalone launcher URLs as protocol fallbacks: {forbidden}.");
        }
    }

    private static void AssertUrlProtocolRuntimePackageBoundaries()
    {
        string urlProtocolSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "UrlProtocol", "UrlProtocolService.cs"));
        string appSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "App.xaml.cs"));

        string[] forbiddenRuntimePackageEntrypoints =
        [
            "GameInstallService",
            "GamePackageService",
            "InstallGameDialog",
            "PreDownloadDialog",
            "StartInstallAsync",
            "StartUpdateAsync",
            "StartPredownloadAsync",
            "StartRepairAsync",
            "StartUninstallAsync",
            "UninstallGameAsync",
            "LaunchUriAsync",
            "GetOfficialWebsiteUri",
            "GetSklandCommunityUri",
            "game-download-link",
            "play.google.com",
            "launcher.gryphline.com/game/latest",
            "launcher.gryphline.com/launcher/latest",
            "launcher.hypergryph.com/game/latest",
            "launcher.hypergryph.com/launcher/latest",
        ];

        foreach (string forbidden in forbiddenRuntimePackageEntrypoints)
        {
            AssertMethodDoesNotContain(
                urlProtocolSource,
                "public static async Task<bool> HandleUrlProtocolAsync(string url)",
                forbidden,
                $"URL protocol runtime must not expose package management or external download fallback entrypoint: {forbidden}.");
            AssertMethodDoesNotContain(
                appSource,
                "private async Task<bool> HandleStartupAsync(string[] args)",
                forbidden,
                $"CLI startup runtime must not expose package management or external download fallback entrypoint: {forbidden}.");
        }

        AssertMethodContains(
            urlProtocolSource,
            "public static async Task<bool> HandleUrlProtocolAsync(string url)",
            "if (uri.Host is \"startgame\")",
            "URL protocol runtime should keep startgame as an explicit local-launch host.");
        AssertMethodContains(
            urlProtocolSource,
            "public static async Task<bool> HandleUrlProtocolAsync(string url)",
            "if (uri.Host is \"playtime\")",
            "URL protocol runtime should keep playtime as an explicit local-playtime host.");
        AssertMethodContainsBefore(
            urlProtocolSource,
            "public static async Task<bool> HandleUrlProtocolAsync(string url)",
            "await gameLauncherService.StartGameAsync(biz)",
            "else if (GameLauncherService.CanDirectLaunchGame(biz))",
            "URL protocol Hypergryph launch must be gated to configured or verified local Starward targets.");
        AssertMethodContainsBefore(
            urlProtocolSource,
            "public static async Task<bool> HandleUrlProtocolAsync(string url)",
            "await playTimeService.StartProcessToLogAsync(biz)",
            "else if (CanTrackHypergryphPlayTime(biz))",
            "URL protocol Hypergryph playtime must be gated to verified local executable identities.");
    }

    private static void AssertRpcStartOrContinueRejectsInvalidPackageRequestBeforeTaskRegistration()
    {
        AssertRpcStartOrContinueRejectedBeforeTaskRegistration(
            GameBiz.arknights_global,
            GameBiz.arknights_global,
            "Install",
            "Hypergryph package metadata is not verified",
            "Unsupported Hypergryph start request must fail before task registration.");
        AssertRpcStartOrContinueRejectedBeforeTaskRegistration(
            GameBiz.arknights_cn,
            GameId.FromGameBiz(GameBiz.hk4e_cn)!.Id,
            "Install",
            "does not match the verified Hypergryph game id",
            "Forged Hypergryph start request must fail before task registration.");
        AssertRpcStartOrContinueRejectedBeforeTaskRegistration(
            GameBiz.arknights_cn,
            CreateCanonicalInstallTaskGameId(GameBiz.arknights_cn).Id,
            "Repair",
            "repair is not supported",
            "Unsupported Hypergryph repair start request must fail before task registration.");
        AssertRpcStartOrContinueRejectedBeforeTaskRegistration(
            new GameBiz("unknown_cn"),
            "unknown_cn",
            "Install",
            "Package management is not supported",
            "Unknown suffix start request must fail before task registration.");
        AssertRpcStartOrContinueRejectedBeforeTaskRegistration(
            GameBiz.arknights_cn,
            CreateCanonicalInstallTaskGameId(GameBiz.arknights_cn).Id,
            "Uninstall",
            "Package task operation Uninstall is not supported",
            "Unsupported RPC start operation must fail before task registration.");
    }


    private static void AssertRpcTaskControlRejectsForgedIdentityBeforeTaskLookup()
    {
        string source = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward.RPC", "GameInstall", "GameInstallService.cs"));
        AssertMethodContainsBefore(
            source,
            "public GameInstallContextDTO PauseTask(GameInstallRequest request)",
            "TryGetValidatedTask(request.GetGameId()",
            "GameInstallIdentityValidator.ValidatePackageTaskIdentity(request.GetGameId())",
            "RPC pause must validate package identity before task lookup.");
        AssertMethodContainsBefore(
            source,
            "public GameInstallContextDTO StopTask(GameInstallRequest request)",
            "TryRemoveValidatedTask(request.GetGameId()",
            "GameInstallIdentityValidator.ValidatePackageTaskIdentity(request.GetGameId())",
            "RPC stop must validate package identity before task removal.");
        AssertMethodContainsBefore(
            source,
            "public async Task PrepareGameInstallTaskAsync(GameInstallContext context, CancellationToken cancellationToken = default)",
            "gamePackageService.SetAudioLanguageAsync(context.GameId",
            "context.AudioLanguage is not AudioLanguage.None && GameId.FromGameBiz(context.GameId.GameBiz) is not null",
            "RPC install execution must not call HoYoPlay audio-language config for GameBiz-only package tasks.");
        AssertMethodContains(
            source,
            "private bool TryGetValidatedTask(GameId gameId",
            "GetCanonicalPackageTaskIdentity(gameId)",
            "RPC task lookup must use canonical task identity.");
        AssertMethodContains(
            source,
            "private bool TryRemoveValidatedTask(GameId gameId",
            "GetCanonicalPackageTaskIdentity(gameId)",
            "RPC task removal must use canonical task identity.");
    }


    private static void AssertRpcInstallHelperPackageDownloadPathsDoNotExposeSignedUrls()
    {
        string source = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward.RPC", "GameInstall", "GameInstallHelper.cs"));
        AssertMethodDoesNotContain(
            source,
            "public async Task DownloadGameChannelSDKAsync(GameInstallContext task, CancellationToken cancellationToken = default)",
            "Path.GetFileName(url)",
            "Channel SDK package cache paths must not include signed URL query strings.");
        AssertMethodContains(
            source,
            "public async Task DownloadGameChannelSDKAsync(GameInstallContext task, CancellationToken cancellationToken = default)",
            "UrlFileName.GetFromUrlPath(url)",
            "Channel SDK package cache paths should use the shared URL path filename helper.");
        AssertMethodDoesNotContain(
            source,
            "public async Task DownloadWPFPackageAsync(GameInstallContext context, CancellationToken cancellationToken = default)",
            "Path.GetFileName(url)",
            "WPF package cache paths must not include signed URL query strings.");
        AssertMethodContains(
            source,
            "public async Task DownloadWPFPackageAsync(GameInstallContext context, CancellationToken cancellationToken = default)",
            "UrlFileName.GetFromUrlPath(url)",
            "WPF package cache paths should use the shared URL path filename helper.");
        AssertFalse(
            source.Contains("IndexOf('?')", StringComparison.Ordinal),
            "Package URL filename cleanup must strip query and fragment through UrlFileName instead of ad hoc query-only trimming.");
    }


    private static void AssertRpcInstallServiceRejectsForgedTaskIdentityBeforeDirectoryCreation()
    {
        AssertRpcInstallServiceRejectsGameIdBeforeDirectoryCreation(
            GameBiz.hk4e_cn,
            HypergryphClient.ArknightsGameId,
            "does not match the verified HoYoPlay game id",
            "Forged HoYoPlay install task must fail before creating the install directory.");
        AssertRpcInstallServiceRejectsGameIdBeforeDirectoryCreation(
            GameBiz.arknights_cn,
            GameId.FromGameBiz(GameBiz.hk4e_cn)!.Id,
            "does not match the verified Hypergryph game id",
            "Forged Hypergryph install task must fail before creating the install directory.");
        AssertRpcInstallServiceRejectsGameIdBeforeDirectoryCreation(
            new GameBiz("unknown_cn"),
            "unknown_cn",
            "Package management is not supported",
            "Unknown suffix install task must fail before creating the install directory.");
    }

    private static void AssertRpcInstallServiceDoesNotTrustPreplannedHypergryphTaskFiles()
    {
        AssertRpcInstallServiceRejectsPreplannedTaskFiles(
            GameBiz.arknights_global,
            "Install",
            "Hypergryph package metadata is not verified",
            "Unsupported Hypergryph install task with preplanned files must fail before execution.");
        AssertRpcInstallServiceRejectsPreplannedTaskFiles(
            GameBiz.arknights_cn,
            "Repair",
            "repair is not supported",
            "Hypergryph repair task with preplanned files must fail before execution.");
        AssertRpcInstallServiceRejectsPreplannedTaskFiles(
            GameBiz.arknights_cn,
            "Predownload",
            "predownload is not supported",
            "Hypergryph predownload task with preplanned files must fail before execution.");
    }

    private static void AssertRpcHypergryphPackagePlanningUsesOfficialMetadata()
    {
        Assembly rpcAssembly = LoadRpcAssembly();
        Type packageServiceType = AssertNotNull(
            rpcAssembly.GetType("Starward.RPC.GameInstall.GamePackageService", throwOnError: false),
            "GamePackageService type should be available.");

        const string package1Url = "https://example.invalid/official/production.zip.001?auth_key=secret#fragment";
        const string package1Md5 = "0123456789abcdef0123456789abcdef";
        const long package1Size = 1024;
        const string package2Url = "https://example.invalid/official/production.zip.002";
        const string package2Md5 = "fedcba9876543210fedcba9876543210";
        const long package2Size = 2048;
        const long totalSize = 16384;

        string json = CreateLatestGameInfoJson(
            packageJson: CreatePackageJson(
                packsJson: $"[{CreatePackJson(package1Url, package1Md5, package1Size.ToString())}, {CreatePackJson(package2Url, package2Md5, package2Size.ToString())}]",
                totalSizeJson: totalSize.ToString()));
        var handler = new HypergryphLatestGameJsonHandler(json);
        object packageService = CreateRpcService(packageServiceType, handler);
        object context = CreateRpcGameInstallContext(rpcAssembly, GameBiz.arknights_cn, "Install");

        MethodInfo method = AssertNotNull(
            packageService.GetType().GetMethod("PrepareGamePackageAsync", BindingFlags.Public | BindingFlags.Instance),
            "GamePackageService.PrepareGamePackageAsync should be available.");
        AwaitReflectedTask(method.Invoke(packageService, [context, CancellationToken.None]));

        AssertEqual(1, handler.RequestCount, "Hypergryph RPC package planning should refetch one official latest package response.");
        AssertEqual("73.0.0", GetNullableString(context, "LatestGameVersion"), "Hypergryph latest version should come from official response.");
        AssertNull(GetNullableObject(context, "PredownloadVersion"), "Hypergryph package planning must not create a predownload version.");
        AssertNull(GetNullableObject(context, "WPFPackage"), "Hypergryph package planning must not fetch HoYo WPF package.");
        AssertNull(GetNullableObject(context, "GameChannelSDK"), "Hypergryph package planning must not fetch HoYo channel SDK.");
        AssertNull(GetNullableObject(context, "DeprecatedFileConfig"), "Hypergryph package planning must not fetch HoYo deprecated file config.");
        AssertEqual("CompressedPackage", GetProperty(context, "DownloadMode").ToString(), "Hypergryph package planning should use compressed package mode.");

        object gamePackage = AssertNotNull(GetNullableObject(context, "GamePackage"), "Hypergryph GamePackage should be planned.");
        object main = AssertNotNull(GetNullableObject(gamePackage, "Main"), "Hypergryph GamePackage.Main should exist.");
        object major = AssertNotNull(GetNullableObject(main, "Major"), "Hypergryph GamePackage.Main.Major should exist.");
        AssertEqual("73.0.0", GetString(major, "Version"), "Hypergryph GamePackage version should come from official response.");
        AssertPackageFiles(
            AssertObjectList(GetNullableObject(major, "GamePackages"), "Hypergryph game packages should be planned."),
            [
                new(package1Url, package1Md5, package1Size, totalSize),
                new(package2Url, package2Md5, package2Size, 0),
            ],
            "Hypergryph GamePackage should mirror official package metadata.");

        IReadOnlyList<object> taskFiles = AssertObjectList(GetNullableObject(context, "TaskFiles"), "Hypergryph task files should be planned.");
        AssertEqual(1, taskFiles.Count, "Hypergryph package planning should produce one compressed-package task file.");
        AssertEqual(package1Size + package2Size, GetLong(taskFiles[0], "Size"), "Hypergryph task file size should be the sum of official compressed package sizes.");
        AssertPackageFiles(
            AssertObjectList(GetNullableObject(taskFiles[0], "CompressedPackages"), "Hypergryph compressed packages should be planned."),
            [
                new(package1Url, package1Md5, package1Size, totalSize),
                new(package2Url, package2Md5, package2Size, 0),
            ],
            "Hypergryph task compressed packages should mirror official package metadata.");
        AssertSignedPackageUrlQueryDoesNotLeakIntoLocalPath(
            AssertObjectList(GetNullableObject(taskFiles[0], "CompressedPackages"), "Hypergryph compressed packages should be planned."));
    }


    private static void AssertRpcHypergryphIncrementalPatchPlanningUsesOfficialMetadata()
    {
        Assembly rpcAssembly = LoadRpcAssembly();
        Type packageServiceType = AssertNotNull(
            rpcAssembly.GetType("Starward.RPC.GameInstall.GamePackageService", throwOnError: false),
            "GamePackageService type should be available.");

        const string packageUrl = "https://example.invalid/official/full-production.zip.001";
        const string packageMd5 = "0123456789abcdef0123456789abcdef";
        const long packageSize = 4096;
        const long packageTotalSize = 32768;
        const string patch1Url = "https://example.invalid/official/73.0.0/patch.zip.001?auth_key=secret#fragment";
        const string patch1Md5 = "11111111111111111111111111111111";
        const long patch1Size = 1024;
        const string patch2Url = "https://example.invalid/official/73.0.0/patch.zip.002";
        const string patch2Md5 = "22222222222222222222222222222222";
        const long patch2Size = 2048;
        const long patchTotalSize = 8192;

        string json = CreateLatestGameInfoJson(
            versionJson: @"""74.0.0""",
            packageJson: CreatePackageJson(
                packsJson: $"[{CreatePackJson(packageUrl, packageMd5, packageSize.ToString())}]",
                totalSizeJson: packageTotalSize.ToString()),
            patchJson: CreatePatchJson(
                patchesJson: $"[{CreatePackJson(patch1Url, patch1Md5, patch1Size.ToString())}, {CreatePackJson(patch2Url, patch2Md5, patch2Size.ToString())}]",
                totalSizeJson: patchTotalSize.ToString()));
        var handler = new HypergryphLatestGameJsonHandler(json, expectedVersion: "73.0.0");
        object packageService = CreateRpcService(packageServiceType, handler);
        object context = CreateRpcGameInstallContext(rpcAssembly, GameBiz.arknights_cn, "Update");
        string installPath = Path.Join(Path.GetTempPath(), "StarwardContractTests", "hypergryph-incremental", Guid.NewGuid().ToString("N"));
        SetProperty(context, "InstallPath", installPath);
        Directory.CreateDirectory(installPath);
        File.WriteAllText(Path.Join(installPath, "config.ini"), "game_version=73.0.0");

        MethodInfo method = AssertNotNull(
            packageService.GetType().GetMethod("PrepareGamePackageAsync", BindingFlags.Public | BindingFlags.Instance),
            "GamePackageService.PrepareGamePackageAsync should be available.");
        AwaitReflectedTask(method.Invoke(packageService, [context, CancellationToken.None]));

        AssertEqual(1, handler.RequestCount, "Hypergryph incremental planning should fetch one official latest package response.");
        AssertEqual("73.0.0", handler.RequestVersions.Single(), "Hypergryph incremental planning should pass local config.ini game_version to get_latest.");
        AssertEqual("73.0.0", GetNullableString(context, "LocalGameVersion"), "Hypergryph update local version should come from config.ini.");
        AssertEqual("74.0.0", GetNullableString(context, "LatestGameVersion"), "Hypergryph update latest version should come from official response.");
        AssertEqual("CompressedPackage", GetProperty(context, "DownloadMode").ToString(), "Hypergryph patch planning should use compressed package mode.");

        object gamePackage = AssertNotNull(GetNullableObject(context, "GamePackage"), "Hypergryph GamePackage should be planned for update.");
        object main = AssertNotNull(GetNullableObject(gamePackage, "Main"), "Hypergryph GamePackage.Main should exist for update.");
        object major = AssertNotNull(GetNullableObject(main, "Major"), "Hypergryph GamePackage.Main.Major should exist for display metadata.");
        AssertEqual("74.0.0", GetString(major, "Version"), "Hypergryph full package display version should remain latest version.");
        AssertPackageFiles(
            AssertObjectList(GetNullableObject(major, "GamePackages"), "Hypergryph full packages should remain available for display/fallback."),
            [new(packageUrl, packageMd5, packageSize, packageTotalSize)],
            "Hypergryph full package display metadata should use official pkg.packs.");

        IReadOnlyList<object> patches = AssertObjectList(GetNullableObject(main, "Patches"), "Hypergryph patch resources should be planned.");
        AssertEqual(1, patches.Count, "Hypergryph update with a local version should expose one official patch resource.");
        AssertEqual("73.0.0", GetString(patches[0], "Version"), "Hypergryph patch resource should be keyed by the local version.");
        AssertPackageFiles(
            AssertObjectList(GetNullableObject(patches[0], "GamePackages"), "Hypergryph patch packages should be planned."),
            [
                new(patch1Url, patch1Md5, patch1Size, patchTotalSize),
                new(patch2Url, patch2Md5, patch2Size, 0),
            ],
            "Hypergryph patch metadata should mirror official patch.patches.");

        IReadOnlyList<object> taskFiles = AssertObjectList(GetNullableObject(context, "TaskFiles"), "Hypergryph update task files should be planned.");
        AssertEqual(1, taskFiles.Count, "Hypergryph incremental update should produce one compressed patch task file.");
        AssertEqual(patch1Size + patch2Size, GetLong(taskFiles[0], "Size"), "Hypergryph patch task size should be the sum of official patch fragments.");
        AssertPackageFiles(
            AssertObjectList(GetNullableObject(taskFiles[0], "CompressedPackages"), "Hypergryph patch task packages should be planned."),
            [
                new(patch1Url, patch1Md5, patch1Size, patchTotalSize),
                new(patch2Url, patch2Md5, patch2Size, 0),
            ],
            "Hypergryph update task packages should prefer official patch.patches.");

        object fallbackContext = CreateRpcGameInstallContext(rpcAssembly, GameBiz.arknights_cn, "Update");
        SetProperty(fallbackContext, "InstallPath", Path.Join(Path.GetTempPath(), "StarwardContractTests", "hypergryph-fallback", Guid.NewGuid().ToString("N")));
        var fallbackHandler = new HypergryphLatestGameJsonHandler(json, expectedVersion: "");
        object fallbackPackageService = CreateRpcService(packageServiceType, fallbackHandler);
        AwaitReflectedTask(method.Invoke(fallbackPackageService, [fallbackContext, CancellationToken.None]));

        AssertEqual(1, fallbackHandler.RequestCount, "Hypergryph update without local version should still fetch official metadata once.");
        AssertEqual("", fallbackHandler.RequestVersions.Single(), "Hypergryph update without config.ini should request get_latest with an empty version.");
        IReadOnlyList<object> fallbackTaskFiles = AssertObjectList(GetNullableObject(fallbackContext, "TaskFiles"), "Hypergryph fallback task files should be planned.");
        AssertEqual(1, fallbackTaskFiles.Count, "Hypergryph update without local version should fall back to one full-package task file.");
        AssertPackageFiles(
            AssertObjectList(GetNullableObject(fallbackTaskFiles[0], "CompressedPackages"), "Hypergryph fallback compressed packages should be planned."),
            [new(packageUrl, packageMd5, packageSize, packageTotalSize)],
            "Hypergryph update without local version should use official full pkg.packs.");
    }


    private static void AssertSignedPackageUrlQueryDoesNotLeakIntoLocalPath(IReadOnlyList<object> packages)
    {
        string packagePath = GetString(packages[0], "FullPath");
        AssertStringEndsWith(packagePath, $"{Path.DirectorySeparatorChar}production.zip.001", "Signed package local cache path should use only the URL path file name.");
        AssertFalse(packagePath.Contains("auth_key", StringComparison.Ordinal), "Signed package local cache path must not contain signed URL query values.");
        AssertFalse(packagePath.Contains("?", StringComparison.Ordinal), "Signed package local cache path must not contain URL query markers.");
    }


    private static void AssertRpcPackagePlanningLogsDoNotExposeSignedPackageUrls()
    {
        string source = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward.RPC", "GameInstall", "GamePackageService.cs"));
        const string method = "public async Task PrepareGamePackageAsync(GameInstallContext context, CancellationToken cancellationToken = default)";
        AssertMethodDoesNotContain(
            source,
            method,
            "GamePackage: {GamePackage}",
            "Package planning logs must not render package objects because Hypergryph package URLs can contain signed query strings.");
        AssertMethodDoesNotContain(
            source,
            method,
            "TaskFiles: {TaskFiles}",
            "Package planning logs must not render task-file objects because task files contain package URLs.");
        AssertMethodContains(
            source,
            method,
            "GamePackageVersion: {GamePackageVersion}",
            "Package planning logs should keep package metadata diagnostics to non-sensitive version fields.");
        AssertMethodContains(
            source,
            method,
            "TaskFileCount: {TaskFileCount}",
            "Package planning logs should keep task diagnostics to non-sensitive counts.");
    }


    private static void AssertAppInstallServiceRejectsForgedRpcTaskIdentity()
    {
        string source = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameInstall", "GameInstallService.cs"));
        string launcherSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameLauncher", "GameLauncherPage.xaml.cs"));
        AssertMethodContainsBefore(
            source,
            "public GameInstallContext? GetGameInstallTask(GameId gameId)",
            "_tasks.GetValueOrDefault(canonicalGameId)",
            "ValidatePackageTaskIdentity(gameId)",
            "App install task GameId lookup must canonicalize identity before dictionary lookup.");
        AssertMethodContainsBefore(
            source,
            "public GameInstallContext? GetGameInstallTask(GameBiz gameBiz)",
            "return _tasks.Values.FirstOrDefault(x => x.GameId.GameBiz == gameBiz && IsPackageTaskValid(x));",
            "_tasks.TryGetValue(taskGameId, out GameInstallContext? task)",
            "App install task GameBiz lookup should prefer the canonical task id before falling back to a validated same-GameBiz task.");
        AssertMethodContains(
            source,
            "public GameInstallContext? GetGameInstallTask(GameBiz gameBiz)",
            "IsPackageTaskValid(x)",
            "App install task GameBiz lookup must only fall back to validated same-GameBiz tasks, such as BH3 global server ids.");
        AssertMethodContainsBefore(
            source,
            "public async Task SyncGameInstallTasksFromRPCAsync()",
            "_tasks.TryAdd(gameId, task)",
            "TryValidatePackageTask(item.GetGameId()",
            "App install service must validate synced RPC task identity and operation before adding it to local task state.");
        AssertMethodContainsBefore(
            source,
            "private GameInstallContext AddOrUpdateTask(GameInstallContextDTO dto)",
            "if (_tasks.TryGetValue(gameId, out GameInstallContext? task))",
            "TryValidatePackageTask(gameId, operation",
            "App install service must validate RPC task progress identity and operation before updating local task state.");
        AssertMethodContainsBefore(
            source,
            "private static bool TryGetInstallTaskGameId(GameBiz gameBiz, out GameId taskGameId)",
            "return TryGetCanonicalGameId(gameBiz, out taskGameId);",
            "private static bool TryGetInstallTaskGameId(GameBiz gameBiz, out GameId taskGameId)",
            "App install task identity should use one canonical mapping helper.");
        AssertMethodContains(
            source,
            "private static GameId ValidatePackageTaskIdentity(GameId gameId)",
            "GameId.IsSupportedHoYoPlayGameId(gameId)",
            "App install task identity validation must accept all supported HoYoPlay GameIds, including BH3 global server ids.");
        AssertMethodContains(
            source,
            "private static bool IsPackageTaskValid(GameInstallContext task)",
            "ValidatePackageTask(task.GameId, task.Operation)",
            "App install task GameBiz fallback lookup must validate both task identity and operation.");

        LoadStarwardAssembly();
        Type appInstallServiceType = AssertNotNull(
            Type.GetType("Starward.Features.GameInstall.GameInstallService, Starward", throwOnError: false),
            "GameInstallService type should be available.");
        foreach (string serverId in new[] { "g0mMIvshDb", "uxB4MC7nzC", "bxPTXSET5t", "wkE5P5WsIf" })
        {
            var bh3GlobalServerGameId = new GameId { GameBiz = GameBiz.bh3_global, Id = serverId };
            var canonicalGameId = AssertNotNull(
                InvokeStaticObject(appInstallServiceType, "ValidatePackageTaskIdentity", [bh3GlobalServerGameId]) as GameId,
                "App install task identity validator should return a GameId.");
            AssertEqual(bh3GlobalServerGameId.Id, canonicalGameId.Id, $"App install task identity validator should preserve BH3 global server GameId {serverId}.");
            AssertEqual(bh3GlobalServerGameId.GameBiz, canonicalGameId.GameBiz, $"App install task identity validator should preserve BH3 global GameBiz for server {serverId}.");
        }
        AssertThrowsWithMessage(
            () => InvokeStaticObject(appInstallServiceType, "ValidatePackageTaskIdentity", [new GameId { GameBiz = GameBiz.hk4e_cn, Id = HypergryphClient.ArknightsGameId }]),
            "does not match the verified HoYoPlay game id",
            "App install task identity validator must reject forged HoYoPlay GameBiz/GameId pairs.");
        AssertMethodDoesNotContain(
            launcherSource,
            "private void OnGameInstallTaskStarted(object _, GameInstallTaskStartedMessage message)",
            "message.InstallTask.GameId == CurrentGameId",
            "Launcher task-start message matching must not rely on legacy GameId equality.");
        AssertMethodContains(
            launcherSource,
            "private void OnGameInstallTaskStarted(object _, GameInstallTaskStartedMessage message)",
            "IsSameGameId(message.InstallTask.GameId, currentGameId)",
            "Launcher task-start message matching should compare GameBiz and Id explicitly.");
    }


    private static void AssertAppInstallServiceRejectsUnsupportedPackageOperations()
    {
        string source = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameInstall", "GameInstallService.cs"));
        AssertMethodContainsBefore(
            source,
            "private async Task<GameInstallContext?> StartOrContinueTaskAsync(GameInstallOperation operation, GameId gameId, string installPath, AudioLanguage audioLanguage)",
            "GetHardLinkPathAsync(gameId, installPath)",
            "ValidatePackageTask(gameId, operation)",
            "App install service must validate GameId overload starts before hardlink lookup or RPC request creation.");
        AssertMethodContainsBefore(
            source,
            "private async Task<string?> GetHardLinkPathAsync(GameId gameId, string installPath)",
            "string game = gameId.GameBiz.Game;",
            "if (GameFeatureConfig.FromGameId(gameId).SupportHardLink)",
            "App hardlink lookup must remain gated by HoYo feature config before scanning sibling installs.");
        AssertMethodDoesNotContain(
            source,
            "private async Task<string?> GetHardLinkPathAsync(GameId gameId, string installPath)",
            "CanInstallGamePackage",
            "App hardlink lookup must not inherit Hypergryph package-install capability.");
        AssertMethodDoesNotContain(
            source,
            "private async Task<string?> GetHardLinkPathAsync(GameId gameId, string installPath)",
            "HypergryphGameRegistry",
            "App hardlink lookup must not use Hypergryph package metadata as a hardlink contract.");
        AssertMethodContains(
            source,
            "private static void ValidatePackageTaskOperation(GameBiz gameBiz, GameInstallOperation operation)",
            "GameLauncherService.CanRepairGame(gameBiz)",
            "App install operation validation must use the repair capability gate.");
        AssertMethodContains(
            source,
            "private static void ValidatePackageTaskOperation(GameBiz gameBiz, GameInstallOperation operation)",
            "GameLauncherService.CanPreDownloadGame(gameBiz)",
            "App install operation validation must use the predownload capability gate.");
        AssertMethodContains(
            source,
            "private static void ValidatePackageTaskOperation(GameBiz gameBiz, GameInstallOperation operation)",
            "GameLauncherService.CanInstallGamePackage(gameBiz)",
            "App install operation validation must use the install/update capability gate.");
        AssertMethodContainsBefore(
            source,
            "public async Task<bool> StartUninstallAsync(GameId gameId, string installPath)",
            "StartUninstallAsync(gameId.GameBiz, gameId.Id, installPath)",
            "ValidateUninstallTask(gameId)",
            "App uninstall GameId overload must validate package identity and capability before RPC request creation.");
        AssertMethodContainsBefore(
            source,
            "public async Task<GameInstallContext> ContinueTaskAsync(GameInstallContext task)",
            "GameInstallRequest.FromTask(task)",
            "ValidatePackageTask(task.GameId, task.Operation)",
            "App continue task must validate existing task identity and operation before sending RPC.");
    }


    private static void AssertRpcUninstallServiceBoundaries()
    {
        Assembly rpcAssembly = LoadRpcAssembly();
        Type uninstallServiceType = AssertNotNull(
            rpcAssembly.GetType("Starward.RPC.GameInstall.GameUninstallService", throwOnError: false),
            "GameUninstallService type should be available.");
        object uninstallService = CreateRpcService(uninstallServiceType);

        foreach (GameBiz gameBiz in new[] { GameBiz.arknights_global, GameBiz.endfield_global, GameBiz.endfield_bilibili })
        {
            AssertRpcUninstallRejected(rpcAssembly, uninstallService, gameBiz, $"{gameBiz} RPC uninstall should be rejected.");
        }
    }

    private static void AssertRpcUninstallServiceRejectsForgedTaskIdentityBeforeDirectoryDeletion()
    {
        AssertRpcUninstallServiceRejectsGameIdBeforeDirectoryDeletion(
            GameBiz.hk4e_cn,
            HypergryphClient.ArknightsGameId,
            "does not match the verified HoYoPlay game id",
            "Forged HoYoPlay uninstall task must fail before deleting the install directory.");
        AssertRpcUninstallServiceRejectsGameIdBeforeDirectoryDeletion(
            GameBiz.arknights_cn,
            GameId.FromGameBiz(GameBiz.hk4e_cn)!.Id,
            "does not match the verified Hypergryph game id",
            "Forged Hypergryph uninstall task must fail before deleting the install directory.");
        AssertRpcUninstallServiceRejectsGameIdBeforeDirectoryDeletion(
            new GameBiz("unknown_cn"),
            "unknown_cn",
            "Package management is not supported",
            "Unknown suffix uninstall task must fail before deleting the install directory.");
    }


    private static void AssertRpcUninstallControllerRejectsForgedIdentityBeforeTaskCancellation()
    {
        string source = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward.RPC", "GameInstall", "GameInstallController.cs"));
        AssertMethodContainsBefore(
            source,
            "public override async Task<UninstallGameResponse> UninstallGame(UninstallGameRequest request, ServerCallContext context)",
            "_gameInstallService.TryGetTask(gameId",
            "GameInstallIdentityValidator.ValidatePackageTaskIdentity(gameId)",
            "RPC uninstall controller must validate package identity before looking up and canceling an active task.");
    }


    private static void AssertRpcUninstallDoesNotGuessHypergryphScreenshotFolders()
    {
        Assembly rpcAssembly = LoadRpcAssembly();
        Type uninstallServiceType = AssertNotNull(
            rpcAssembly.GetType("Starward.RPC.GameInstall.GameUninstallService", throwOnError: false),
            "GameUninstallService type should be available.");
        object uninstallService = CreateRpcService(uninstallServiceType);
        Type requestType = AssertNotNull(
            rpcAssembly.GetType("Starward.RPC.GameInstall.UninstallGameRequest", throwOnError: false),
            "UninstallGameRequest type should be available.");

        string root = Path.Join(Path.GetTempPath(), "StarwardContractTests", Guid.NewGuid().ToString("N"));
        string installPath = Path.Join(root, "install");
        string guessedScreenshotFolder = Path.Join(installPath, "Screenshot_Guessed");
        string screenshotBackupRoot = Path.Join(root, "screenshots");
        try
        {
            Directory.CreateDirectory(guessedScreenshotFolder);
            Directory.CreateDirectory(screenshotBackupRoot);
            File.WriteAllText(Path.Join(guessedScreenshotFolder, "image.png"), "");

            object request = AssertNotNull(Activator.CreateInstance(requestType), "UninstallGameRequest should be constructible.");
            SetProperty(request, "GameBiz", GameBiz.arknights_cn);
            SetProperty(request, "GameId", CreateCanonicalInstallTaskGameId(GameBiz.arknights_cn).Id);
            SetProperty(request, "InstallPath", installPath);
            SetProperty(request, "UserDataFolder", root);
            SetProperty(request, "ScreenshotFolder", screenshotBackupRoot);
            SetProperty(request, "GameExeName", "Arknights.exe");

            MethodInfo method = AssertNotNull(
                uninstallService.GetType().GetMethod("UninstallGameAsync", BindingFlags.Public | BindingFlags.Instance),
                "GameUninstallService.UninstallGameAsync should be available.");
            AwaitReflectedTask(method.Invoke(uninstallService, [request, CancellationToken.None]));

            AssertFalse(
                Directory.Exists(Path.Join(screenshotBackupRoot, "Arknights")),
                "Hypergryph uninstall must not guess Screenshot* folders inside the install path.");
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, true);
            }
        }
    }

    private static void AssertScreenshotFolderBoundaries()
    {
        LoadStarwardAssembly();
        Type resolverType = AssertNotNull(
            Type.GetType("Starward.Features.Screenshot.ScreenshotFolderResolver, Starward", throwOnError: false),
            "ScreenshotFolderResolver type should be available.");

        AssertScreenshotFolder(resolverType, GameBiz.arknights_cn, "Arknights.exe", "Arknights", null);
        AssertScreenshotFolder(resolverType, GameBiz.arknights_bilibili, "Arknights.exe", "Arknights", null);
        AssertScreenshotFolder(resolverType, GameBiz.arknights_global, null, GameBiz.arknights_global, null);
        AssertScreenshotFolder(resolverType, GameBiz.endfield_cn, "Endfield.exe", "Endfield", null);
        AssertScreenshotFolder(resolverType, GameBiz.endfield_global, "Endfield.exe", "Endfield", null);
        AssertScreenshotFolder(resolverType, GameBiz.endfield_bilibili, null, GameBiz.endfield_bilibili, null);

        AssertScreenshotFolder(resolverType, GameBiz.hk4e_cn, "YuanShen.exe", "YuanShen", "ScreenShot");
        AssertScreenshotFolder(resolverType, GameBiz.hkrpg_global, "StarRail.exe", "StarRail", @"StarRail_Data\ScreenShots");

        string screenshotPageSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "Screenshot", "ScreenshotPage.xaml.cs"));
        string screenshotPage2Source = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "Screenshot", "ScreenshotPage2.xaml.cs"));
        AssertScreenshotPageSourceBoundaries(screenshotPageSource, "ScreenshotPage");
        AssertScreenshotPageSourceBoundaries(screenshotPage2Source, "ScreenshotPage2");

        string folderDialogSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "Screenshot", "ScreenshotFolderManageDialog.xaml.cs"));
        AssertDoesNotContain(
            "HoYoPlayService",
            folderDialogSource,
            "Screenshot folder management must not resolve HoYoPlay services for GameBiz-only games.");
        AssertDoesNotContain(
            "GetGameConfigAsync",
            folderDialogSource,
            "Screenshot folder management must not fetch HoYoPlay config for GameBiz-only games.");
        AssertDoesNotContain(
            "GetGameInstallPath",
            folderDialogSource,
            "Screenshot folder management must only operate on the folders supplied by the screenshot page.");
        AssertDoesNotContain(
            "GetGameExeName",
            folderDialogSource,
            "Screenshot folder management must not infer backup folder names from a custom launcher.");
        AssertContains(
            "CurrentGameId?.GameBiz ?? CurrentGameBiz",
            folderDialogSource,
            "Screenshot folder management diagnostics must fall back to GameBiz when GameId is absent.");
        AssertMethodContains(
            folderDialogSource,
            "private async void Button_BackupFolder_Click(object sender, RoutedEventArgs e)",
            "ScreenshotFolders?.FirstOrDefault(x => x.Default)",
            "Screenshot folder backup must use the page-supplied default backup folder instead of resolving provider install paths.");
        AssertMethodContainsBefore(
            folderDialogSource,
            "private async void Button_BackupFolder_Click(object sender, RoutedEventArgs e)",
            "Directory.CreateDirectory(backupFolder)",
            "string backupFolder = screenshotFolder.Folder;",
            "Screenshot folder backup must create only the default folder selected by the screenshot page.");
        AssertMethodContainsBefore(
            folderDialogSource,
            "private async void Button_BackupFolder_Click(object sender, RoutedEventArgs e)",
            "File.Copy(item, target)",
            "var target = Path.Combine(backupFolder, Path.GetFileName(item));",
            "Screenshot folder backup must copy into the resolved backup folder without preserving external source paths.");

        string captureServiceSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "Screenshot", "ScreenCaptureService.cs"));
        AssertMethodContains(
            captureServiceSource,
            "private static string GetScreenshotFolderName(RunningGame runningGame)",
            "ScreenshotFolderResolver.GetBackupFolderName(runningGame.GameBiz, GameLauncherService.GetGameExeName(runningGame.GameBiz))",
            "Runtime screenshot capture must use the verified executable name or GameBiz fallback, not custom-launch helper process names.");
    }

    private static void AssertScreenshotPageSourceBoundaries(string source, string pageName)
    {
        const string method = "public async Task<(string? BackupFolder, string? ScreenshotFolder)> GetGameScreenshotPathAsync()";

        AssertMethodContainsBefore(
            source,
            method,
            "_hoyoplayService.GetGameConfigAsync(currentGameId)",
            "ScreenshotFolderResolver.GetExecutableFolderName(GameLauncherService.GetGameExeName(CurrentGameBiz))",
            $"{pageName} must resolve screenshot backup names from CurrentGameBiz before any HoYoPlay config fallback.");
        AssertMethodContainsBefore(
            source,
            method,
            "_hoyoplayService.GetGameConfigAsync(currentGameId)",
            "ScreenshotFolderResolver.GetKnownInGameScreenshotRelativePath(CurrentGameBiz)",
            $"{pageName} must resolve only verified in-game screenshot paths before any HoYoPlay config fallback.");
        AssertMethodContainsBefore(
            source,
            method,
            "_hoyoplayService.GetGameConfigAsync(currentGameId)",
            "if ((name is null || relativePath is null) && currentGameId is not null)",
            $"{pageName} must not fetch HoYoPlay config when the verified current HoYoPlay GameId is absent.");
        AssertMethodContains(
            source,
            "private GameId? CurrentHoYoPlayGameId",
            "CurrentGameId.GameBiz == CurrentGameBiz",
            $"{pageName} must reject stale or mismatched GameId values before using HoYoPlay screenshot config.");
        AssertMethodContains(
            source,
            "private GameId? CurrentHoYoPlayGameId",
            "GameId.IsSupportedHoYoPlayGameId(CurrentGameId)",
            $"{pageName} must accept only verified HoYoPlay GameIds before using HoYoPlay screenshot config.");
        AssertMethodContainsBefore(
            source,
            method,
            "Directory.CreateDirectory(folder)",
            "name ??= ScreenshotFolderResolver.GetFallbackFolderName(CurrentGameBiz);",
            $"{pageName} must create a Starward-owned backup folder using GameBiz when no verified executable name exists.");
        AssertMethodContainsBefore(
            source,
            method,
            "folder = Path.Join(installPath, relativePath);",
            "string? installPath = GameLauncherService.GetGameInstallPath(CurrentGameBiz);",
            $"{pageName} must resolve install paths by GameBiz, not nullable HoYoPlay GameId.");
        AssertMethodDoesNotContain(
            source,
            method,
            "GameLauncherService.GetGameInstallPath(CurrentGameId",
            $"{pageName} must not require HoYoPlay GameId to resolve screenshot folders.");
        AssertMethodDoesNotContain(
            source,
            method,
            "AppConfig.GetThirdPartyToolPath",
            $"{pageName} must not use a custom-launch helper executable as the screenshot folder identity.");
        AssertMethodContains(
            source,
            "private async Task ManageScreenshotFolderAsync()",
            "CurrentGameBiz = CurrentGameBiz,",
            $"{pageName} must pass CurrentGameBiz to the screenshot folder dialog.");
        AssertMethodContains(
            source,
            "private async Task ManageScreenshotFolderAsync()",
            "CurrentGameId = CurrentHoYoPlayGameId,",
            $"{pageName} must pass only the verified current HoYoPlay GameId to the screenshot folder dialog.");
        AssertMethodContains(
            source,
            "private async Task ManageScreenshotFolderAsync()",
            "AppConfig.SetExternalScreenshotFolder(CurrentGameBiz, folder)",
            $"{pageName} must persist external screenshot folders by GameBiz.");
        AssertContains(
            "string? externalFolder = AppConfig.GetExternalScreenshotFolder(CurrentGameBiz);",
            source,
            $"{pageName} must read external screenshot folders by GameBiz.");
    }

    private static void AssertHypergryphBackgroundBoundaries()
    {
        LoadStarwardAssembly();
        Type backgroundServiceType = AssertNotNull(
            Type.GetType("Starward.Features.Background.BackgroundService, Starward", throwOnError: false),
            "BackgroundService type should be available.");

        AssertEqual(
            "bg_arknights.png",
            InvokeStaticNullableString(backgroundServiceType, "GetFallbackBackgroundImageFileName", [(GameBiz)GameBiz.arknights_global]),
            "Arknights GameBiz-only backgrounds should use the bundled Arknights fallback asset.");
        AssertEqual(
            "bg_endfield.jpg",
            InvokeStaticNullableString(backgroundServiceType, "GetFallbackBackgroundImageFileName", [(GameBiz)GameBiz.endfield_global]),
            "Endfield GameBiz-only backgrounds should use the bundled Endfield fallback asset.");

        string backgroundServiceSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "Background", "BackgroundService.cs"));
        AssertMethodContainsBefore(
            backgroundServiceSource,
            "public async Task<List<GameBackground>> GetGameBackgroundsAsync(GameId gameId, CancellationToken cancellationToken = default)",
            "_hoYoPlayService.GetGameBackgroundAsync(gameId, cancellationToken)",
            "EnsureHoYoPlayGame(gameId)",
            "BackgroundService GameId background loading must reject non-HoYoPlay or forged GameIds before HoYoPlay background APIs.");
        AssertMethodContainsBefore(
            backgroundServiceSource,
            "public async Task<GameBackground?> GetSuggestedGameBackgroundAsync(GameId gameId, CancellationToken cancellationToken = default)",
            "GetSuggestedGameBackgroundAsync(gameId.GameBiz, () => GetGameBackgroundsAsync(gameId, cancellationToken), cancellationToken)",
            "EnsureHoYoPlayGame(gameId)",
            "BackgroundService suggested GameId loading must reject non-HoYoPlay or forged GameIds before HoYoPlay background APIs.");
        AssertMethodContains(
            backgroundServiceSource,
            "private static void EnsureHoYoPlayGame(GameId gameId)",
            "GameId.IsSupportedHoYoPlayGameId(gameId)",
            "BackgroundService must use the shared HoYoPlay identity guard for GameId overloads.");
        AssertMethodContainsBefore(
            backgroundServiceSource,
            "public async Task<List<GameBackground>> GetGameBackgroundsAsync(GameBiz gameBiz, CancellationToken cancellationToken = default)",
            "_hypergryphClient.GetLauncherVisualAssetsAsync(gameBiz, CultureInfo.CurrentUICulture.Name, cancellationToken)",
            "HypergryphGameRegistry.HasCapability(gameBiz, HypergryphGameCapabilityKind.LauncherVisualAssets)",
            "Hypergryph dynamic background loading must stay behind the verified visual-assets capability.");
        AssertMethodContainsBefore(
            backgroundServiceSource,
            "public async Task<List<GameBackground>> GetGameBackgroundsAsync(GameBiz gameBiz, CancellationToken cancellationToken = default)",
            "_hypergryphClient.GetArknightsGlobalOfficialVersionAsync(cancellationToken)",
            "HypergryphGameRegistry.HasCapability(gameBiz, HypergryphGameCapabilityKind.OfficialVisualAssets)",
            "Official-site visual assets must stay behind the standalone official visual-assets capability.");
        AssertMethodContainsBefore(
            backgroundServiceSource,
            "public async Task<List<GameBackground>> GetGameBackgroundsAsync(GameBiz gameBiz, CancellationToken cancellationToken = default)",
            "_hypergryphClient.GetEndfieldOfficialVideosAsync(gameBiz, CultureInfo.CurrentUICulture.Name, cancellationToken)",
            "HypergryphGameRegistry.HasCapability(gameBiz, HypergryphGameCapabilityKind.OfficialVisualAssets)",
            "Endfield official-site visual assets must stay behind the standalone official visual-assets capability.");
        AssertMethodContains(
            backgroundServiceSource,
            "private static GameBackground? CreateHypergryphMainBackground(HypergryphLauncherMainBackgroundImage? image)",
            "if (!IsPublicHttpUrl(image.Url))",
            "Hypergryph dynamic background URLs must reject non-HTTP(S) schemes.");
        AssertMethodContains(
            backgroundServiceSource,
            "private static List<GameBackground> CreateYostarOfficialVersionBackgrounds(YostarOfficialVersion version)",
            "GameBackground.BACKGROUND_TYPE_VIDEO",
            "Arknights global official-site visual assets should support the public version video when a public preview image is present.");
        AssertMethodContains(
            backgroundServiceSource,
            "private static List<GameBackground> CreateGryphlineOfficialVideoBackgrounds(GryphlineOfficialVideos videos)",
            "GameBackground.BACKGROUND_TYPE_VIDEO",
            "Endfield global official-site visual assets should support the public media preview video when a public cover image is present.");
        AssertMethodContains(
            backgroundServiceSource,
            "private static GameBackground? CreateHypergryphMainBackground(HypergryphLauncherMainBackgroundImage? image)",
            "if (!IsMd5(image.Md5))",
            "Hypergryph dynamic backgrounds must require verified MD5 metadata.");
        AssertMethodContains(
            backgroundServiceSource,
            "public async Task<string> GetBackgroundFileAsync(string url, CancellationToken cancellationToken = default)",
            "UrlFileName.GetFromUrlPath(url)",
            "Background cache file names must strip signed URL query strings.");
        AssertMethodDoesNotContain(
            backgroundServiceSource,
            "private static async Task<GameBackground?> GetSuggestedGameBackgroundAsync(GameBiz gameBiz, Func<Task<List<GameBackground>>> backgroundFactory, CancellationToken cancellationToken)",
            "Path.GetFileName(x.Background.Url)",
            "Saved background selection must not compare signed URL query strings.");
        AssertMethodDoesNotContain(
            backgroundServiceSource,
            "private static async Task<GameBackground?> GetSuggestedGameBackgroundAsync(GameBiz gameBiz, Func<Task<List<GameBackground>>> backgroundFactory, CancellationToken cancellationToken)",
            "Path.GetFileName(x.Video.Url)",
            "Saved video background selection must not compare signed URL query strings.");
        AssertEqual(
            "main-bg.png",
            UrlFileName.GetFromUrlPath("https://example.invalid/assets/main-bg.png?auth_key=secret#fragment"),
            "Background URL filename helper should strip signed URL query strings.");

        string launcherPageSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameLauncher", "GameLauncherPage.xaml.cs"));
        AssertMethodDoesNotContain(
            launcherPageSource,
            "private async Task CopyCurrentBackgroundImageAsync()",
            "Path.GetFileName(background.",
            "Copy-current-background must use URL path filenames for signed background URLs.");
        AssertMethodDoesNotContain(
            launcherPageSource,
            "private async Task SaveCurrentBackgroundImageAsync()",
            "Path.GetFileName(background.",
            "Save-current-background must use URL path filenames for signed background URLs.");

        string appBackgroundSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "Background", "AppBackground.xaml.cs"));
        AssertMethodContains(
            appBackgroundSource,
            "private GameId? CurrentHoYoPlayGameId",
            "CurrentGameId.GameBiz == CurrentGameBiz",
            "App background must reject stale or mismatched GameId values before using HoYoPlay background paths.");
        AssertMethodContains(
            appBackgroundSource,
            "private GameId? CurrentHoYoPlayGameId",
            "GameId.IsSupportedHoYoPlayGameId(CurrentGameId)",
            "App background must accept only verified HoYoPlay GameIds before using HoYoPlay background paths.");
        AssertMethodContainsBefore(
            appBackgroundSource,
            "private void InitializeBackgroundImage()",
            "BackgroundService.GetCachedBackgroundFile(currentGameId)",
            "GameId? currentGameId = CurrentHoYoPlayGameId;",
            "Initial background cache lookup must use the verified current HoYoPlay GameId.");
        AssertMethodContainsBefore(
            appBackgroundSource,
            "public async Task UpdateBackgroundAsync(GameBackground? background = null)",
            "GameId gameId = currentGameId;",
            "if (currentGameId is null)",
            "GameBiz-only background updates must branch before HoYoPlay GameId background loading.");
        AssertMethodContainsBefore(
            appBackgroundSource,
            "private async Task UpdateGameBizBackgroundAsync(GameBackground? selectedBackground, CancellationToken cancellationToken)",
            "BackgroundService.GetCachedBackgroundFile(CurrentGameBiz)",
            "_backgroundService.GetSuggestedGameBackgroundAsync(CurrentGameBiz, apiCancellationToken)",
            "GameBiz-only background updates should try verified/custom GameBiz backgrounds before cached fallback.");
    }

    private static void AssertHypergryphDisplayServiceDirectCallBoundaries()
    {
        var hypergryphClient = new HypergryphClient(new HttpClient(new ThrowIfUsedHttpMessageHandler()));

        foreach (GameBiz gameBiz in KnownHypergryphGames.Where(x => !HypergryphGameRegistry.HasCapability(x, HypergryphGameCapabilityKind.LauncherVisualAssets)))
        {
            AssertThrows<NotSupportedException>(
                () => hypergryphClient.GetLauncherVisualAssetsAsync(gameBiz).GetAwaiter().GetResult(),
                $"{gameBiz} launcher visual assets must reject before Hypergryph HTTP.");
        }

        foreach (GameBiz gameBiz in KnownHypergryphGames.Where(x => !HypergryphGameRegistry.HasCapability(x, HypergryphGameCapabilityKind.LauncherFeed)))
        {
            var fakeGameId = new HypergryphGameId
            {
                GameBiz = gameBiz,
                AppCode = HypergryphClient.ArknightsAppCode,
                Channel = 1,
                SubChannel = 1,
                LauncherAppCode = HypergryphClient.HypergryphLauncherAppCode,
                LauncherSubChannel = 1,
            };
            AssertThrows<NotSupportedException>(
                () => hypergryphClient.GetLauncherContentAsync(fakeGameId).GetAwaiter().GetResult(),
                $"{gameBiz} launcher feed must reject before Hypergryph HTTP.");
        }

        const string endfieldCnMainBackgroundMd5 = "0123456789abcdef0123456789abcdef";
        var endfieldCnLauncherVisualAssetHandler = new HypergryphLauncherVisualAssetJsonHandler(
            "launcher.hypergryph.com",
            HypergryphClient.EndfieldCnAppCode,
            "1",
            "1",
            "zh-cn",
            endfieldCnMainBackgroundMd5,
            "endfield-cn-main-bg.webp");
        var endfieldCnLauncherVisualAssetClient = new HypergryphClient(new HttpClient(endfieldCnLauncherVisualAssetHandler));
        HypergryphLauncherVisualAssets endfieldCnLauncherVisualAssets = endfieldCnLauncherVisualAssetClient.GetLauncherVisualAssetsAsync(GameBiz.endfield_cn, "en-us", CancellationToken.None).GetAwaiter().GetResult();
        AssertEqual(1, endfieldCnLauncherVisualAssetHandler.RequestCount, "Endfield CN launcher visual assets should request Hypergryph batch_proxy once.");
        AssertLauncherVisualAssets(endfieldCnLauncherVisualAssets, endfieldCnMainBackgroundMd5, "endfield-cn-main-bg.webp", "Endfield CN launcher visual assets");

        const string endfieldBilibiliMainBackgroundMd5 = "fedcba9876543210fedcba9876543210";
        var endfieldBilibiliLauncherVisualAssetHandler = new HypergryphLauncherVisualAssetJsonHandler(
            "launcher.hypergryph.com",
            HypergryphClient.EndfieldCnAppCode,
            "2",
            "2",
            "zh-cn",
            endfieldBilibiliMainBackgroundMd5,
            "endfield-bilibili-main-bg.webp");
        var endfieldBilibiliLauncherVisualAssetClient = new HypergryphClient(new HttpClient(endfieldBilibiliLauncherVisualAssetHandler));
        HypergryphLauncherVisualAssets endfieldBilibiliLauncherVisualAssets = endfieldBilibiliLauncherVisualAssetClient.GetLauncherVisualAssetsAsync(GameBiz.endfield_bilibili, "en-us", CancellationToken.None).GetAwaiter().GetResult();
        AssertEqual(1, endfieldBilibiliLauncherVisualAssetHandler.RequestCount, "Endfield Bilibili launcher visual assets should request Hypergryph batch_proxy once.");
        AssertLauncherVisualAssets(endfieldBilibiliLauncherVisualAssets, endfieldBilibiliMainBackgroundMd5, "endfield-bilibili-main-bg.webp", "Endfield Bilibili launcher visual assets");

        LoadStarwardAssembly();
        Type contentServiceType = AssertNotNull(
            Type.GetType("Starward.Features.GameLauncher.HypergryphLauncherContentService, Starward", throwOnError: false),
            "HypergryphLauncherContentService type should be available.");
        object contentService = CreateHypergryphLauncherContentService(contentServiceType);

        Type backgroundServiceType = AssertNotNull(
            Type.GetType("Starward.Features.Background.BackgroundService, Starward", throwOnError: false),
            "BackgroundService type should be available.");
        object backgroundService = CreateBackgroundService(backgroundServiceType);

        foreach (GameBiz gameBiz in KnownHypergryphGames.Where(x => !HypergryphGameRegistry.HasCapability(x, HypergryphGameCapabilityKind.LauncherFeed) && !HypergryphGameRegistry.HasCapability(x, HypergryphGameCapabilityKind.OfficialNewsFeed)))
        {
            AssertNull(
                InvokeReflectedTaskResult<object?>(contentService, "GetLauncherContentAsync", gameBiz, CancellationToken.None),
                $"{gameBiz} launcher content service must return null before Hypergryph feed HTTP.");
        }

        var officialNewsHandler = new GryphlineOfficialNewsJsonHandler();
        var officialNewsClient = new HypergryphClient(new HttpClient(officialNewsHandler));
        GryphlineOfficialNews officialNews = officialNewsClient.GetEndfieldOfficialNewsAsync("en-us").GetAwaiter().GetResult();
        AssertEqual(1, officialNewsHandler.RequestCount, "Endfield global official news client should request the public Gryphline CMS once.");
        AssertEqual("en-us", officialNews.Language, "Endfield global official news should record the CMS language used for detail links.");
        AssertEqual(3, officialNews.Items.Count, "Endfield global official news client should parse public CMS items.");

        var zhCnOfficialNewsHandler = new GryphlineOfficialNewsJsonHandler();
        var zhCnOfficialNewsClient = new HypergryphClient(new HttpClient(zhCnOfficialNewsHandler));
        GryphlineOfficialNews zhCnOfficialNews = zhCnOfficialNewsClient.GetEndfieldOfficialNewsAsync("zh-cn").GetAwaiter().GetResult();
        AssertEqual(1, zhCnOfficialNewsHandler.RequestCount, "Endfield global official news should map zh-cn to the supported Gryphline locale without extra fallback requests.");
        AssertEqual("zh-tw", zhCnOfficialNews.Language, "Endfield global official news should use zh-tw CMS/detail links for zh-cn UI culture.");

        var fallbackOfficialNewsHandler = new GryphlineOfficialNewsJsonHandler("zh-tw");
        var fallbackOfficialNewsClient = new HypergryphClient(new HttpClient(fallbackOfficialNewsHandler));
        GryphlineOfficialNews fallbackOfficialNews = fallbackOfficialNewsClient.GetEndfieldOfficialNewsAsync("zh-cn").GetAwaiter().GetResult();
        AssertEqual(2, fallbackOfficialNewsHandler.RequestCount, "Endfield global official news should fall back to en-us when the selected CMS language has no items.");
        AssertEqual("en-us", fallbackOfficialNews.Language, "Endfield global official news fallback should record en-us for detail links.");

        var endfieldCnOfficialNewsHandler = new HypergryphOfficialNewsJsonHandler();
        var endfieldCnOfficialNewsClient = new HypergryphClient(new HttpClient(endfieldCnOfficialNewsHandler));
        GryphlineOfficialNews endfieldCnOfficialNews = endfieldCnOfficialNewsClient.GetEndfieldOfficialNewsAsync(GameBiz.endfield_cn, "en-us").GetAwaiter().GetResult();
        AssertEqual(1, endfieldCnOfficialNewsHandler.RequestCount, "Endfield CN official news client should request the public Hypergryph CMS once.");
        AssertEqual("zh-cn", endfieldCnOfficialNews.Language, "Endfield CN official news should use the official zh-cn CMS/detail language.");
        AssertEqual("https://endfield.hypergryph.com", endfieldCnOfficialNews.SiteBaseUrl, "Endfield CN official news links should use the CN official site.");
        AssertEqual(3, endfieldCnOfficialNews.Items.Count, "Endfield CN official news client should parse public CMS items.");

        var yostarOfficialNewsHandler = new YostarOfficialNewsJsonHandler();
        var yostarOfficialNewsClient = new HypergryphClient(new HttpClient(yostarOfficialNewsHandler));
        YostarOfficialNews yostarOfficialNews = yostarOfficialNewsClient.GetArknightsGlobalOfficialNewsAsync().GetAwaiter().GetResult();
        AssertEqual(1, yostarOfficialNewsHandler.RequestCount, "Arknights global official news client should request the public Yostar site once.");
        AssertEqual(4, yostarOfficialNews.Items.Count, "Arknights global official news client should parse public site rows.");

        var yostarOfficialVersionHandler = new YostarOfficialVersionJsonHandler();
        var yostarOfficialVersionClient = new HypergryphClient(new HttpClient(yostarOfficialVersionHandler));
        YostarOfficialVersion yostarOfficialVersion = yostarOfficialVersionClient.GetArknightsGlobalOfficialVersionAsync().GetAwaiter().GetResult();
        AssertEqual(1, yostarOfficialVersionHandler.RequestCount, "Arknights global official visual-assets client should request the public Yostar version endpoint once.");
        AssertStringEndsWith(AssertNotNull(yostarOfficialVersion.Image, "Arknights global official visual-assets poster should be present."), "/version-poster.jpeg", "Arknights global official visual-assets client should parse the public poster image.");
        AssertStringEndsWith(AssertNotNull(yostarOfficialVersion.Video, "Arknights global official visual-assets video should be present."), "/version-video.mp4", "Arknights global official visual-assets client should parse the public version video.");

        var gryphlineOfficialVideoHandler = new GryphlineOfficialVideoJsonHandler();
        var gryphlineOfficialVideoClient = new HypergryphClient(new HttpClient(gryphlineOfficialVideoHandler));
        GryphlineOfficialVideos gryphlineOfficialVideos = gryphlineOfficialVideoClient.GetEndfieldOfficialVideosAsync("zh-cn").GetAwaiter().GetResult();
        AssertEqual(1, gryphlineOfficialVideoHandler.RequestCount, "Endfield global official visual-assets client should request the public Gryphline media endpoint once.");
        AssertEqual("zh-tw", gryphlineOfficialVideos.Language, "Endfield global official visual-assets should map zh-cn to the supported Gryphline locale.");
        AssertEqual(3, gryphlineOfficialVideos.Items.Count, "Endfield global official visual-assets client should parse public media rows.");

        var endfieldCnOfficialVideoHandler = new GryphlineOfficialVideoJsonHandler("endfield.hypergryph.com");
        var endfieldCnOfficialVideoClient = new HypergryphClient(new HttpClient(endfieldCnOfficialVideoHandler));
        GryphlineOfficialVideos endfieldCnOfficialVideos = endfieldCnOfficialVideoClient.GetEndfieldOfficialVideosAsync(GameBiz.endfield_cn, "en-us").GetAwaiter().GetResult();
        AssertEqual(1, endfieldCnOfficialVideoHandler.RequestCount, "Endfield CN official visual-assets client should request the public Hypergryph media endpoint once.");
        AssertEqual("zh-cn", endfieldCnOfficialVideos.Language, "Endfield CN official visual-assets should use the official zh-cn endpoint language.");
        AssertEqual(3, endfieldCnOfficialVideos.Items.Count, "Endfield CN official visual-assets client should parse public media rows.");

        object yostarOfficialNewsContentService = CreateHypergryphLauncherContentService(contentServiceType, new YostarOfficialNewsJsonHandler());
        object yostarOfficialNewsContent = AssertNotNull(
            InvokeReflectedTaskResult<object?>(yostarOfficialNewsContentService, "GetLauncherContentAsync", (GameBiz)GameBiz.arknights_global, CancellationToken.None),
            "arknights_global launcher content service should convert verified official-site news into feed content.");
        var yostarBanners = AssertObjectList(GetNullableObject(yostarOfficialNewsContent, "Banners"), "arknights_global official news should produce banners.");
        var yostarPostGroups = AssertObjectList(GetNullableObject(yostarOfficialNewsContent, "PostGroups"), "arknights_global official news should produce post groups.");
        AssertEqual(3, yostarBanners.Count, "Only Arknights global official news with public image URLs should produce banners.");
        AssertEqual(3, yostarPostGroups.Count, "Arknights global official news should group events, news, and default notices as post groups.");
        AssertYostarOfficialNewsLinks(yostarOfficialNewsContent);

        CultureInfo originalCulture = CultureInfo.CurrentCulture;
        CultureInfo originalUICulture = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("zh-CN");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-CN");

            var arknightsLauncherFeedHandler = new HypergryphLauncherContentJsonHandler("launcher.hypergryph.com", HypergryphClient.ArknightsAppCode, "1", "1", "zh-cn");
            object arknightsLauncherFeedContentService = CreateHypergryphLauncherContentService(contentServiceType, arknightsLauncherFeedHandler);
            object arknightsLauncherFeedContent = AssertNotNull(
                InvokeReflectedTaskResult<object?>(arknightsLauncherFeedContentService, "GetLauncherContentAsync", (GameBiz)GameBiz.arknights_bilibili, CancellationToken.None),
                "arknights_bilibili launcher content service should reuse the CN launcher feed content.");
            AssertEqual(1, arknightsLauncherFeedHandler.RequestCount, "arknights_bilibili should request Hypergryph launcher batch_proxy once through the CN source.");
            AssertLauncherFeedHasContent(arknightsLauncherFeedContent, "arknights_bilibili launcher feed should be populated from the CN source.");

            var endfieldBilibiliLauncherFeedHandler = new HypergryphLauncherContentJsonHandler("launcher.hypergryph.com", HypergryphClient.EndfieldCnAppCode, "1", "1", "zh-cn");
            object endfieldBilibiliLauncherFeedContentService = CreateHypergryphLauncherContentService(contentServiceType, endfieldBilibiliLauncherFeedHandler);
            object endfieldBilibiliLauncherFeedContent = AssertNotNull(
                InvokeReflectedTaskResult<object?>(endfieldBilibiliLauncherFeedContentService, "GetLauncherContentAsync", (GameBiz)GameBiz.endfield_bilibili, CancellationToken.None),
                "endfield_bilibili launcher content service should reuse the CN launcher feed content.");
            AssertEqual(1, endfieldBilibiliLauncherFeedHandler.RequestCount, "endfield_bilibili should request Hypergryph launcher batch_proxy once through the CN source.");
            AssertLauncherFeedHasContent(endfieldBilibiliLauncherFeedContent, "endfield_bilibili launcher feed should be populated from the CN source.");

            var gryphlineLauncherFeedHandler = new HypergryphLauncherContentJsonHandler("launcher.gryphline.com", HypergryphClient.GryphlineEndfieldAppCode, "6", "6", "zh-tw");
            object launcherFeedContentService = CreateHypergryphLauncherContentService(contentServiceType, gryphlineLauncherFeedHandler);
            object launcherFeedContent = AssertNotNull(
                InvokeReflectedTaskResult<object?>(launcherFeedContentService, "GetLauncherContentAsync", (GameBiz)GameBiz.endfield_global, CancellationToken.None),
                "endfield_global launcher content service should convert verified Gryphline launcher feed into feed content.");
            AssertEqual(1, gryphlineLauncherFeedHandler.RequestCount, "endfield_global should request Gryphline launcher batch_proxy once.");
            AssertLauncherFeedContent(launcherFeedContent, "https://endfield.gryphline.com/zh-tw/news/", "Notices", "News");

            var hypergryphLauncherFeedHandler = new HypergryphLauncherContentJsonHandler("launcher.hypergryph.com", HypergryphClient.EndfieldCnAppCode, "1", "1", "zh-cn");
            object endfieldCnLauncherFeedContentService = CreateHypergryphLauncherContentService(contentServiceType, hypergryphLauncherFeedHandler);
            object endfieldCnLauncherFeedContent = AssertNotNull(
                InvokeReflectedTaskResult<object?>(endfieldCnLauncherFeedContentService, "GetLauncherContentAsync", (GameBiz)GameBiz.endfield_cn, CancellationToken.None),
                "endfield_cn launcher content service should convert verified Hypergryph launcher feed into feed content.");
            AssertEqual(1, hypergryphLauncherFeedHandler.RequestCount, "endfield_cn should request Hypergryph launcher batch_proxy once.");
            AssertLauncherFeedContent(endfieldCnLauncherFeedContent, "https://endfield.hypergryph.com/news/", "公告", "新闻");
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUICulture;
        }

        var yostarOfficialVersionBackgroundHandler = new YostarOfficialVersionJsonHandler();
        object yostarOfficialVersionBackgroundService = CreateBackgroundService(backgroundServiceType, yostarOfficialVersionBackgroundHandler);
        var yostarBackgrounds = AssertObjectList(
            InvokeReflectedTaskResult<object>(yostarOfficialVersionBackgroundService, "GetGameBackgroundsAsync", [typeof(GameBiz), typeof(CancellationToken)], (GameBiz)GameBiz.arknights_global, CancellationToken.None),
            "arknights_global official visual assets should return backgrounds.");
        AssertEqual(1, yostarOfficialVersionBackgroundHandler.RequestCount, "arknights_global background loading should call only the public Yostar version endpoint.");
        AssertEqual(2, yostarBackgrounds.Count, "arknights_global official visual assets should produce video and poster backgrounds.");
        AssertYostarOfficialVersionBackgrounds(yostarBackgrounds);

        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("zh-CN");
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("zh-CN");

            var gryphlineOfficialVideoBackgroundHandler = new GryphlineOfficialVideoJsonHandler();
            object gryphlineOfficialVideoBackgroundService = CreateBackgroundService(backgroundServiceType, gryphlineOfficialVideoBackgroundHandler);
            var gryphlineBackgrounds = AssertObjectList(
                InvokeReflectedTaskResult<object>(gryphlineOfficialVideoBackgroundService, "GetGameBackgroundsAsync", [typeof(GameBiz), typeof(CancellationToken)], (GameBiz)GameBiz.endfield_global, CancellationToken.None),
                "endfield_global official visual assets should return backgrounds.");
            AssertEqual(1, gryphlineOfficialVideoBackgroundHandler.RequestCount, "endfield_global background loading should call only the public Gryphline media endpoint.");
            AssertEqual(1, gryphlineBackgrounds.Count, "Endfield global official visual assets should produce only valid public media backgrounds.");
            AssertGryphlineOfficialVideoBackgrounds(gryphlineBackgrounds);

            var endfieldCnBackgroundHandler = new EndfieldBackgroundJsonHandler(
                "launcher.hypergryph.com",
                HypergryphClient.EndfieldCnAppCode,
                "1",
                "1",
                "zh-cn",
                endfieldCnMainBackgroundMd5,
                "endfield-cn-main-bg.webp",
                "endfield.hypergryph.com",
                "zh-cn");
            object endfieldCnOfficialVideoBackgroundService = CreateBackgroundService(backgroundServiceType, endfieldCnBackgroundHandler);
            var endfieldCnBackgrounds = AssertObjectList(
                InvokeReflectedTaskResult<object>(endfieldCnOfficialVideoBackgroundService, "GetGameBackgroundsAsync", [typeof(GameBiz), typeof(CancellationToken)], (GameBiz)GameBiz.endfield_cn, CancellationToken.None),
                "endfield_cn visual assets should return backgrounds.");
            AssertEqual(1, endfieldCnBackgroundHandler.LauncherVisualAssetRequestCount, "endfield_cn background loading should call the public Hypergryph launcher visual-assets endpoint once.");
            AssertEqual(1, endfieldCnBackgroundHandler.OfficialVideoRequestCount, "endfield_cn background loading should call the public Hypergryph media endpoint once.");
            AssertEqual(2, endfieldCnBackgrounds.Count, "Endfield CN visual assets should produce launcher main background plus valid public media background.");
            AssertHypergryphMainBackground(endfieldCnBackgrounds[0], endfieldCnMainBackgroundMd5, "endfield-cn-main-bg.webp", "Endfield CN launcher main background");
            AssertGryphlineOfficialVideoBackgrounds(new[] { endfieldCnBackgrounds[1] }, "zh-cn");

            var endfieldBilibiliBackgroundHandler = new HypergryphLauncherVisualAssetJsonHandler(
                "launcher.hypergryph.com",
                HypergryphClient.EndfieldCnAppCode,
                "2",
                "2",
                "zh-cn",
                endfieldBilibiliMainBackgroundMd5,
                "endfield-bilibili-main-bg.webp");
            object endfieldBilibiliBackgroundService = CreateBackgroundService(backgroundServiceType, endfieldBilibiliBackgroundHandler);
            var endfieldBilibiliBackgrounds = AssertObjectList(
                InvokeReflectedTaskResult<object>(endfieldBilibiliBackgroundService, "GetGameBackgroundsAsync", [typeof(GameBiz), typeof(CancellationToken)], (GameBiz)GameBiz.endfield_bilibili, CancellationToken.None),
                "endfield_bilibili visual assets should return backgrounds.");
            AssertEqual(1, endfieldBilibiliBackgroundHandler.RequestCount, "endfield_bilibili background loading should call the public Hypergryph launcher visual-assets endpoint once.");
            AssertEqual(1, endfieldBilibiliBackgrounds.Count, "Endfield Bilibili visual assets should produce only the launcher main background.");
            AssertHypergryphMainBackground(endfieldBilibiliBackgrounds[0], endfieldBilibiliMainBackgroundMd5, "endfield-bilibili-main-bg.webp", "Endfield Bilibili launcher main background");
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
            CultureInfo.CurrentUICulture = originalUICulture;
        }

        foreach (GameBiz gameBiz in KnownHypergryphGames.Where(x => !HypergryphGameRegistry.HasCapability(x, HypergryphGameCapabilityKind.LauncherVisualAssets) && !HypergryphGameRegistry.HasCapability(x, HypergryphGameCapabilityKind.OfficialVisualAssets)))
        {
            var backgrounds = AssertObjectList(
                InvokeReflectedTaskResult<object>(backgroundService, "GetGameBackgroundsAsync", [typeof(GameBiz), typeof(CancellationToken)], gameBiz, CancellationToken.None),
                $"{gameBiz} background service should return a list.");
            AssertEqual(0, backgrounds.Count, $"{gameBiz} dynamic backgrounds must stay empty before Hypergryph visual-asset HTTP.");
            AssertNull(
                InvokeReflectedTaskResult<object?>(backgroundService, "GetSuggestedGameBackgroundAsync", [typeof(GameBiz), typeof(CancellationToken)], gameBiz, CancellationToken.None),
                $"{gameBiz} suggested dynamic background must stay null before Hypergryph visual-asset HTTP.");
        }

        var fakeHypergryphGameId = new GameId { GameBiz = GameBiz.arknights_global, Id = GameBiz.arknights_global };
        AssertThrowsWithMessage(
            () => AwaitReflectedTask(InvokeInstance(backgroundService, "GetGameBackgroundsAsync", [typeof(GameId), typeof(CancellationToken)], fakeHypergryphGameId, CancellationToken.None)),
            "is not a HoYoPlay game",
            "BackgroundService GameId overload must reject fake Hypergryph GameId before HoYoPlay background HTTP.");
        AssertThrowsWithMessage(
            () => AwaitReflectedTask(InvokeInstance(backgroundService, "GetSuggestedGameBackgroundAsync", [typeof(GameId), typeof(CancellationToken)], fakeHypergryphGameId, CancellationToken.None)),
            "is not a HoYoPlay game",
            "Suggested background GameId overload must reject fake Hypergryph GameId before HoYoPlay background HTTP.");
    }

    private static void AssertGameSelectorDisplayBoundaries()
    {
        LoadStarwardAssembly();
        Type displayType = AssertNotNull(
            Type.GetType("Starward.Features.GameSelector.GameBizDisplay, Starward", throwOnError: false),
            "GameBizDisplay type should be available.");
        Type iconType = AssertNotNull(
            Type.GetType("Starward.Features.GameSelector.GameBizIcon, Starward", throwOnError: false),
            "GameBizIcon type should be available.");

        AssertGameBizDisplay(displayType, GameBiz.arknights_global, "thumbnail_arknights.jpg", "icon_arknights.jpg");
        AssertGameBizDisplay(displayType, GameBiz.endfield_global, "thumbnail_endfield.jpg", "icon_endfield.jpg");
        AssertGameBizDisplay(displayType, GameBiz.endfield_bilibili, "thumbnail_endfield.jpg", "icon_endfield.jpg");

        AssertGameBizIcon(iconType, GameBiz.arknights_global, null, "icon_arknights.jpg", true, "GL");
        AssertGameBizIcon(iconType, GameBiz.arknights_bilibili, null, "icon_arknights.jpg", true, "B");
        AssertGameBizIcon(iconType, GameBiz.endfield_cn, null, "icon_endfield.jpg", true, "CN");
        AssertGameBizIcon(iconType, GameBiz.endfield_global, null, "icon_endfield.jpg", true, "GL");
        AssertGameBizIconRejectsForgedGameInfo(iconType, GameBiz.arknights_global);
        AssertGameBizIconRejectsForgedGameInfo(iconType, GameBiz.endfield_global);

        string selectorXaml = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameSelector", "GameSelector.xaml"));
        AssertContains(
            "ScrollViewer.HorizontalScrollBarVisibility=\"Auto\"",
            selectorXaml,
            "Game selector top icon list should expose a horizontal scrollbar when icons overflow.");
        AssertContains(
            "MaxWidth=\"{x:Bind GameIconsAreaMaxWidth, Mode=OneWay}\"",
            selectorXaml,
            "Game selector top icon list should be constrained so horizontal overflow can scroll instead of expanding indefinitely.");

        string selectorSource = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward", "Features", "GameSelector", "GameSelector.xaml.cs"));
        AssertMethodContains(
            selectorSource,
            "private void Button_GameServer_Click(object sender, RoutedEventArgs e)",
            "CurrentGameChanged?.Invoke(this, (CurrentGameBiz, CurrentGameId, false));",
            "Game selector server clicks must publish the final selected and normalized GameId state.");
        AssertMethodDoesNotContain(
            selectorSource,
            "private void Button_GameServer_Click(object sender, RoutedEventArgs e)",
            "CurrentGameChanged?.Invoke(this, (server.GameBiz, server.GameId, false));",
            "Game selector server clicks must not publish a transient server GameId that may come from stale cached GameInfo.");
    }

    private static void AssertGameId(
        GameBiz gameBiz,
        string appCode,
        int channel,
        int subChannel,
        string launcherAppCode = HypergryphClient.HypergryphLauncherAppCode,
        int launcherSubChannel = 1,
        string launcherApiBaseUrl = HypergryphClient.HypergryphLauncherApiBaseUrl)
    {
        HypergryphGameId gameId = AssertNotNull(HypergryphGameId.FromGameBiz(gameBiz), $"{gameBiz} should have a verified launcher identity.");
        AssertEqual(gameBiz, gameId.GameBiz, $"{gameBiz} GameBiz mismatch.");
        AssertEqual(launcherApiBaseUrl, gameId.LauncherApiBaseUrl, $"{gameBiz} launcher API base URL mismatch.");
        AssertEqual(appCode, gameId.AppCode, $"{gameBiz} app code mismatch.");
        AssertEqual(channel, gameId.Channel, $"{gameBiz} channel mismatch.");
        AssertEqual(subChannel, gameId.SubChannel, $"{gameBiz} sub-channel mismatch.");
        AssertEqual(launcherAppCode, gameId.LauncherAppCode, $"{gameBiz} launcher app code mismatch.");
        AssertEqual(launcherSubChannel, gameId.LauncherSubChannel, $"{gameBiz} launcher sub-channel mismatch.");
    }

    private static void LoadStarwardAssembly()
    {
        if (AppDomain.CurrentDomain.GetAssemblies().Any(x => x.GetName().Name == "Starward"))
        {
            return;
        }

        string starwardAssemblyPath = Path.Join(GetApplicationOutputDirectory(), "Starward.dll");
        if (!File.Exists(starwardAssemblyPath))
        {
            throw new FileNotFoundException("Build Starward.csproj for x64 before running UI contract checks.", starwardAssemblyPath);
        }

        Assembly.LoadFrom(starwardAssemblyPath);
    }

    private static Assembly LoadRpcAssembly()
    {
        if (AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(x => x.GetName().Name == "Starward.RPC") is Assembly assembly)
        {
            return assembly;
        }

        string rpcAssemblyPath = Path.Join(GetApplicationOutputDirectory(), "Starward.RPC.dll");
        if (!File.Exists(rpcAssemblyPath))
        {
            throw new FileNotFoundException("Build Starward.csproj for x64 before running RPC contract checks.", rpcAssemblyPath);
        }

        EnsureApplicationAssemblyResolver();
        return Assembly.LoadFrom(rpcAssemblyPath);
    }

    private static string GetRepoRoot()
    {
        return Path.GetFullPath(Path.Join(AppContext.BaseDirectory, "..", "..", "..", "..", ".."));
    }

    private static string GetApplicationOutputDirectory()
    {
        return Path.Join(
            GetRepoRoot(),
            "src",
            "Starward",
            "bin",
            "x64",
            "Debug",
            "net10.0-windows10.0.26100.0",
            "win-x64");
    }


    private static IEnumerable<string> EnumerateProductTextFiles(IEnumerable<string> roots)
    {
        string[] allowedExtensions =
        [
            ".cs",
            ".xaml",
            ".resx",
            ".json",
            ".props",
            ".targets",
            ".xml",
        ];

        foreach (string root in roots)
        {
            foreach (string file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
            {
                if (file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase)
                    || file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                if (allowedExtensions.Contains(Path.GetExtension(file), StringComparer.OrdinalIgnoreCase))
                {
                    yield return file;
                }
            }
        }
    }


    private static void EnsureApplicationAssemblyResolver()
    {
        if (assemblyResolverInitialized)
        {
            return;
        }

        string applicationOutputDirectory = GetApplicationOutputDirectory();
        AssemblyLoadContext.Default.Resolving += (_, assemblyName) =>
        {
            string assemblyPath = Path.Join(applicationOutputDirectory, $"{assemblyName.Name}.dll");
            return File.Exists(assemblyPath) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(assemblyPath) : null;
        };
        assemblyResolverInitialized = true;
    }

    private static void AssertCapabilities(
        GameBiz gameBiz,
        bool packageMetadata,
        bool packageInstall,
        bool launcherFeed,
        bool launcherVisualAssets,
        bool officialNewsFeed,
        bool officialVisualAssets,
        bool repair,
        bool predownload,
        bool announcementWindow,
        bool announcementRedDot)
    {
        AssertEqual(packageMetadata, Has(gameBiz, HypergryphGameCapabilityKind.PackageMetadata), $"{gameBiz} PackageMetadata mismatch.");
        AssertEqual(packageInstall, Has(gameBiz, HypergryphGameCapabilityKind.PackageInstall), $"{gameBiz} PackageInstall mismatch.");
        AssertEqual(launcherFeed, Has(gameBiz, HypergryphGameCapabilityKind.LauncherFeed), $"{gameBiz} LauncherFeed mismatch.");
        AssertEqual(launcherVisualAssets, Has(gameBiz, HypergryphGameCapabilityKind.LauncherVisualAssets), $"{gameBiz} LauncherVisualAssets mismatch.");
        AssertEqual(officialNewsFeed, Has(gameBiz, HypergryphGameCapabilityKind.OfficialNewsFeed), $"{gameBiz} OfficialNewsFeed mismatch.");
        AssertEqual(officialVisualAssets, Has(gameBiz, HypergryphGameCapabilityKind.OfficialVisualAssets), $"{gameBiz} OfficialVisualAssets mismatch.");
        AssertEqual(repair, Has(gameBiz, HypergryphGameCapabilityKind.Repair), $"{gameBiz} Repair mismatch.");
        AssertEqual(predownload, Has(gameBiz, HypergryphGameCapabilityKind.Predownload), $"{gameBiz} Predownload mismatch.");
        AssertEqual(announcementWindow, Has(gameBiz, HypergryphGameCapabilityKind.AnnouncementWindow), $"{gameBiz} AnnouncementWindow mismatch.");
        AssertEqual(announcementRedDot, Has(gameBiz, HypergryphGameCapabilityKind.AnnouncementRedDot), $"{gameBiz} AnnouncementRedDot mismatch.");
    }

    private static void AssertAllProviderCapabilitiesDisabled(GameBiz gameBiz)
    {
        AssertCapabilities(gameBiz, false, false, false, false, false, false, false, false, false, false);
    }

    private static void AssertPackageAdapter(GameBiz gameBiz, bool packageContract, bool packageViewContract, bool repairContract, bool predownloadContract)
    {
        HypergryphGameId gameId = AssertNotNull(HypergryphGameId.FromGameBiz(gameBiz), $"{gameBiz} package adapter should exist.");
        AssertEqual(packageContract, gameId.HasVerifiedPackageContract, $"{gameBiz} package contract mismatch.");
        AssertEqual(packageViewContract, gameId.HasVerifiedPackageViewContract, $"{gameBiz} package view contract mismatch.");
        AssertEqual(repairContract, gameId.HasVerifiedRepairContract, $"{gameBiz} repair contract mismatch.");
        AssertEqual(predownloadContract, gameId.HasVerifiedPredownloadContract, $"{gameBiz} predownload contract mismatch.");
    }

    private static void AssertLauncherServicePackageGates(
        GameBiz gameBiz,
        bool canCheckPackage,
        bool canInstallPackage,
        bool canRepair,
        bool canPredownload)
    {
        Type launcherServiceType = AssertNotNull(
            Type.GetType("Starward.Features.GameLauncher.GameLauncherService, Starward", throwOnError: false),
            "GameLauncherService type should be available.");
        AssertEqual(canCheckPackage, InvokeBool(launcherServiceType, "CanCheckGamePackage", gameBiz), $"{gameBiz} package check gate mismatch.");
        AssertEqual(canInstallPackage, InvokeBool(launcherServiceType, "CanInstallGamePackage", gameBiz), $"{gameBiz} package install gate mismatch.");
        AssertEqual(canRepair, InvokeBool(launcherServiceType, "CanRepairGame", gameBiz), $"{gameBiz} repair gate mismatch.");
        AssertEqual(canPredownload, InvokeBool(launcherServiceType, "CanPreDownloadGame", gameBiz), $"{gameBiz} predownload gate mismatch.");
    }

    private static void AssertRpcPackageOperationRejected(Assembly rpcAssembly, object packageService, GameBiz gameBiz, string operation, string message)
    {
        Type contextType = AssertNotNull(
            rpcAssembly.GetType("Starward.RPC.GameInstall.GameInstallContext", throwOnError: false),
            "GameInstallContext type should be available.");
        Type operationType = AssertNotNull(
            rpcAssembly.GetType("Starward.RPC.GameInstall.GameInstallOperation", throwOnError: false),
            "GameInstallOperation type should be available.");
        object context = AssertNotNull(Activator.CreateInstance(contextType), "GameInstallContext should be constructible.");
        SetProperty(context, "GameId", CreateCanonicalInstallTaskGameId(gameBiz));
        SetProperty(context, "InstallPath", Path.Join(Path.GetTempPath(), "StarwardContractTests", gameBiz.Value));
        SetProperty(context, "Operation", Enum.Parse(operationType, operation));
        SetProperty(context, "AudioLanguage", AudioLanguage.None);

        MethodInfo method = AssertNotNull(
            packageService.GetType().GetMethod("PrepareGamePackageAsync", BindingFlags.Public | BindingFlags.Instance),
            "GamePackageService.PrepareGamePackageAsync should be available.");
        AssertThrows<NotSupportedException>(
            () => AwaitReflectedTask(method.Invoke(packageService, [context, CancellationToken.None])),
            message);
    }

    private static void AssertRpcPackageOperationRejectedWithGameId(Assembly rpcAssembly, object packageService, GameBiz gameBiz, string gameId, string operation, string expectedErrorText, string message)
    {
        object context = CreateRpcGameInstallContext(rpcAssembly, gameBiz, operation);
        SetProperty(context, "GameId", new GameId { GameBiz = gameBiz, Id = gameId });

        MethodInfo method = AssertNotNull(
            packageService.GetType().GetMethod("PrepareGamePackageAsync", BindingFlags.Public | BindingFlags.Instance),
            "GamePackageService.PrepareGamePackageAsync should be available.");
        AssertThrowsWithMessage(
            () => AwaitReflectedTask(method.Invoke(packageService, [context, CancellationToken.None])),
            expectedErrorText,
            message);
        AssertNull(GetNullableObject(context, "TaskFiles"), "Rejected package task must not create task files.");
    }

    private static void AssertRpcInstallServiceRejectsGameIdBeforeDirectoryCreation(GameBiz gameBiz, string gameId, string expectedErrorText, string message)
    {
        Assembly rpcAssembly = LoadRpcAssembly();
        Type installServiceType = AssertNotNull(
            rpcAssembly.GetType("Starward.RPC.GameInstall.GameInstallService", throwOnError: false),
            "GameInstallService type should be available.");
        object installService = CreateRpcService(installServiceType);
        object context = CreateRpcGameInstallContext(rpcAssembly, gameBiz, "Install");
        SetProperty(context, "GameId", new GameId { GameBiz = gameBiz, Id = gameId });

        string root = Path.Join(Path.GetTempPath(), "StarwardContractTests", Guid.NewGuid().ToString("N"));
        string installPath = Path.Join(root, "install");
        SetProperty(context, "InstallPath", installPath);

        try
        {
            MethodInfo method = AssertNotNull(
                installService.GetType().GetMethod("PrepareGameInstallTaskAsync", BindingFlags.Public | BindingFlags.Instance),
                "GameInstallService.PrepareGameInstallTaskAsync should be available.");
            AwaitReflectedTask(method.Invoke(installService, [context, CancellationToken.None]));

            AssertEqual("Error", GetProperty(context, "State").ToString(), message);
            AssertContains(expectedErrorText, GetNullableString(context, "ErrorMessage"), $"{message} Error message mismatch.");
            AssertFalse(Directory.Exists(installPath), "Rejected install task must not create an install directory.");
            AssertNull(GetNullableObject(context, "TaskFiles"), "Rejected install task must not create task files.");
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, true);
            }
        }
    }

    private static void AssertRpcStartOrContinueRejectedBeforeTaskRegistration(GameBiz gameBiz, string gameId, string operation, string expectedErrorText, string message)
    {
        Assembly rpcAssembly = LoadRpcAssembly();
        Type installServiceType = AssertNotNull(
            rpcAssembly.GetType("Starward.RPC.GameInstall.GameInstallService", throwOnError: false),
            "GameInstallService type should be available.");
        object installService = CreateRpcService(installServiceType);
        object request = CreateRpcGameInstallRequest(rpcAssembly, gameBiz, gameId, operation);

        MethodInfo method = AssertNotNull(
            installService.GetType().GetMethod("StartOrContinueTask", BindingFlags.Public | BindingFlags.Instance),
            "GameInstallService.StartOrContinueTask should be available.");
        AssertThrowsWithMessage(
            () => method.Invoke(installService, [request]),
            expectedErrorText,
            message);

        var requestedGameId = new GameId { GameBiz = gameBiz, Id = gameId };
        AssertFalse(RpcInstallServiceHasTask(installService, requestedGameId), $"{message} Rejected task must not be stored.");
        AssertNull(GetNullableObject(installService, "CurrentTask"), $"{message} Rejected task must not become the current task.");
    }


    private static void AssertRpcInstallServiceRejectsPreplannedTaskFiles(GameBiz gameBiz, string operation, string expectedErrorText, string message)
    {
        Assembly rpcAssembly = LoadRpcAssembly();
        Type installServiceType = AssertNotNull(
            rpcAssembly.GetType("Starward.RPC.GameInstall.GameInstallService", throwOnError: false),
            "GameInstallService type should be available.");
        object installService = CreateRpcService(installServiceType);
        object context = CreateRpcGameInstallContext(rpcAssembly, gameBiz, operation);

        string root = Path.Join(Path.GetTempPath(), "StarwardContractTests", Guid.NewGuid().ToString("N"));
        string installPath = Path.Join(root, "install");
        SetProperty(context, "InstallPath", installPath);
        SetFakePreparedTaskFiles(rpcAssembly, context, installPath);

        try
        {
            AssertNotNull(GetNullableObject(context, "TaskFiles"), "Test setup should prepopulate task files.");
            MethodInfo method = AssertNotNull(
                installService.GetType().GetMethod("PrepareGameInstallTaskAsync", BindingFlags.Public | BindingFlags.Instance),
                "GameInstallService.PrepareGameInstallTaskAsync should be available.");
            AwaitReflectedTask(method.Invoke(installService, [context, CancellationToken.None]));

            AssertEqual("Error", GetProperty(context, "State").ToString(), message);
            AssertContains(expectedErrorText, GetNullableString(context, "ErrorMessage"), $"{message} Error message mismatch.");
            AssertFalse(Directory.Exists(installPath), "Rejected preplanned task must not create the install directory.");
            AssertNull(GetNullableObject(context, "TaskFiles"), "Rejected preplanned Hypergryph task must discard stale task files.");
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, true);
            }
        }
    }

    private static void AssertRpcUninstallServiceRejectsGameIdBeforeDirectoryDeletion(GameBiz gameBiz, string gameId, string expectedErrorText, string message)
    {
        Assembly rpcAssembly = LoadRpcAssembly();
        Type uninstallServiceType = AssertNotNull(
            rpcAssembly.GetType("Starward.RPC.GameInstall.GameUninstallService", throwOnError: false),
            "GameUninstallService type should be available.");
        object uninstallService = CreateRpcService(uninstallServiceType);
        Type requestType = AssertNotNull(
            rpcAssembly.GetType("Starward.RPC.GameInstall.UninstallGameRequest", throwOnError: false),
            "UninstallGameRequest type should be available.");

        string root = Path.Join(Path.GetTempPath(), "StarwardContractTests", Guid.NewGuid().ToString("N"));
        string installPath = Path.Join(root, "install");
        try
        {
            Directory.CreateDirectory(installPath);
            File.WriteAllText(Path.Join(installPath, "keep.txt"), "");

            object request = AssertNotNull(Activator.CreateInstance(requestType), "UninstallGameRequest should be constructible.");
            SetProperty(request, "GameBiz", gameBiz.Value);
            SetProperty(request, "GameId", gameId);
            SetProperty(request, "InstallPath", installPath);
            SetProperty(request, "UserDataFolder", root);
            SetProperty(request, "ScreenshotFolder", Path.Join(root, "screenshots"));
            SetProperty(request, "GameExeName", null);

            MethodInfo method = AssertNotNull(
                uninstallService.GetType().GetMethod("UninstallGameAsync", BindingFlags.Public | BindingFlags.Instance),
                "GameUninstallService.UninstallGameAsync should be available.");
            AssertThrowsWithMessage(
                () => AwaitReflectedTask(method.Invoke(uninstallService, [request, CancellationToken.None])),
                expectedErrorText,
                message);

            AssertTrue(Directory.Exists(installPath), "Rejected uninstall task must not delete the install directory.");
            AssertTrue(File.Exists(Path.Join(installPath, "keep.txt")), "Rejected uninstall task must not delete install files.");
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, true);
            }
        }
    }

    private static void AssertRpcUninstallRejected(Assembly rpcAssembly, object uninstallService, GameBiz gameBiz, string message)
    {
        Type requestType = AssertNotNull(
            rpcAssembly.GetType("Starward.RPC.GameInstall.UninstallGameRequest", throwOnError: false),
            "UninstallGameRequest type should be available.");
        object request = AssertNotNull(Activator.CreateInstance(requestType), "UninstallGameRequest should be constructible.");
        SetProperty(request, "GameBiz", gameBiz.Value);
        SetProperty(request, "GameId", gameBiz.Value);
        SetProperty(request, "InstallPath", Path.Join(Path.GetTempPath(), "StarwardContractTests", gameBiz.Value));
        SetProperty(request, "UserDataFolder", Path.GetTempPath());

        MethodInfo method = AssertNotNull(
            uninstallService.GetType().GetMethod("UninstallGameAsync", BindingFlags.Public | BindingFlags.Instance),
            "GameUninstallService.UninstallGameAsync should be available.");
        AssertThrows<NotSupportedException>(
            () => AwaitReflectedTask(method.Invoke(uninstallService, [request, CancellationToken.None])),
            message);
    }

    private static void AssertScreenshotFolder(Type resolverType, GameBiz gameBiz, string? exeFileName, string expectedBackupFolderName, string? expectedInGameRelativePath)
    {
        AssertEqual(
            expectedBackupFolderName,
            InvokeStaticString(resolverType, "GetBackupFolderName", [gameBiz, exeFileName]),
            $"{gameBiz} backup screenshot folder name mismatch.");
        AssertEqual(
            expectedInGameRelativePath,
            InvokeStaticNullableString(resolverType, "GetKnownInGameScreenshotRelativePath", [gameBiz]),
            $"{gameBiz} in-game screenshot relative path mismatch.");
    }

    private static void AssertGameBizDisplay(Type displayType, GameBiz gameBiz, string expectedThumbnailFileName, string expectedIconFileName)
    {
        object display = AssertNotNull(Activator.CreateInstance(displayType), "GameBizDisplay should be constructible.");
        SetProperty(display, "GameBiz", gameBiz);
        AssertStringEndsWith(GetString(display, "ThumbnailUrl"), expectedThumbnailFileName, $"{gameBiz} selector thumbnail fallback mismatch.");
        AssertStringEndsWith(GetString(display, "IconUrl"), expectedIconFileName, $"{gameBiz} selector icon fallback mismatch.");
        AssertEqual(true, GetBool(display, "ShowNameFallback"), $"{gameBiz} selector should show text fallback without HoYoPlay logo.");
        AssertFalse(string.IsNullOrWhiteSpace(GetString(display, "GameName")), $"{gameBiz} selector should have a text name fallback.");
    }

    private static void AssertGameBizIcon(Type iconType, GameBiz gameBiz, GameId? expectedGameId, string expectedIconFileName, bool expectedTextBadge, string expectedBadge)
    {
        object icon = AssertNotNull(Activator.CreateInstance(iconType, [gameBiz]), "GameBizIcon should be constructible from GameBiz.");
        AssertEqual(expectedGameId, GetNullableGameId(icon, "GameId"), $"{gameBiz} GameBizIcon GameId mismatch.");
        AssertStringEndsWith(GetString(icon, "GameIcon"), expectedIconFileName, $"{gameBiz} GameBizIcon icon mismatch.");
        AssertStringEndsWith(GetString(icon, "ServerIcon"), "Transparent.png", $"{gameBiz} GameBizIcon server image should be transparent.");
        AssertEqual(expectedTextBadge, GetBool(icon, "ShowServerTextBadge"), $"{gameBiz} GameBizIcon text badge visibility mismatch.");
        AssertEqual(expectedBadge, GetString(icon, "ServerTextBadge"), $"{gameBiz} GameBizIcon badge text mismatch.");
    }

    private static void AssertGameBizIconRejectsForgedGameInfo(Type iconType, GameBiz gameBiz)
    {
        GameInfo forgedInfo = CreateGameInfo(gameBiz, gameBiz.Value);
        object icon = AssertNotNull(Activator.CreateInstance(iconType, [forgedInfo]), "GameBizIcon should be constructible from GameInfo.");
        AssertNull(GetNullableGameId(icon, "GameId"), $"{gameBiz} cached GameInfo must not create a HoYoPlay GameId.");

        GameInfo canonicalInfo = CreateGameInfo(GameBiz.hk4e_cn, GameId.FromGameBiz(GameBiz.hk4e_cn)!.Id);
        InvokeInstance(icon, "UpdateInfo", [typeof(GameInfo)], canonicalInfo);
        AssertEqual(GameId.FromGameBiz(GameBiz.hk4e_cn), GetNullableGameId(icon, "GameId"), "Canonical HoYoPlay cached GameInfo should stay usable.");

        InvokeInstance(icon, "UpdateInfo", [typeof(GameInfo)], forgedInfo);
        AssertNull(GetNullableGameId(icon, "GameId"), $"{gameBiz} cached GameInfo update must clear forged HoYoPlay identity.");
    }

    private static object CreateRpcService(Type serviceType, HttpMessageHandler? hypergryphHandler = null)
    {
        ConstructorInfo constructor = AssertNotNull(
            serviceType.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SingleOrDefault(),
            $"{serviceType.FullName} should have one constructor.");
        object?[] args = constructor.GetParameters().Select(parameter => CreateRpcServiceArgument(parameter, hypergryphHandler)).ToArray();
        return AssertNotNull(constructor.Invoke(args), $"{serviceType.FullName} should be constructible.");
    }

    private static object CreateRpcServiceArgument(ParameterInfo parameter, HttpMessageHandler? hypergryphHandler = null)
    {
        Type parameterType = parameter.ParameterType;
        if (parameterType.IsGenericType && parameterType.GetGenericTypeDefinition().FullName == "Microsoft.Extensions.Logging.ILogger`1")
        {
            return CreateNullLogger(parameterType.GetGenericArguments()[0]);
        }
        if (parameterType.FullName is "Starward.Core.HoYoPlay.HoYoPlayClient")
        {
            return AssertNotNull(
                Activator.CreateInstance(parameterType, [new HttpClient(new ThrowIfUsedHttpMessageHandler())]),
                $"{parameterType.FullName} should be constructible.");
        }
        if (parameterType.FullName is "Starward.Core.Hypergryph.HypergryphClient")
        {
            return AssertNotNull(
                Activator.CreateInstance(parameterType, [new HttpClient(hypergryphHandler ?? new ThrowIfUsedHttpMessageHandler())]),
                $"{parameterType.FullName} should be constructible.");
        }
        if (parameterType == typeof(HttpClient))
        {
            return new HttpClient(new ThrowIfUsedHttpMessageHandler());
        }
        if (parameterType == typeof(IServiceProvider))
        {
            Assembly rpcAssembly = LoadRpcAssembly();
            Type packageServiceType = AssertNotNull(
                rpcAssembly.GetType("Starward.RPC.GameInstall.GamePackageService", throwOnError: false),
                "GamePackageService type should be available.");
            return new ContractServiceProvider(packageServiceType, CreateRpcService(packageServiceType, hypergryphHandler));
        }
        if (parameterType.FullName is "Starward.RPC.GameInstall.GameInstallHelper")
        {
            return null!;
        }
        throw new InvalidOperationException($"Unsupported RPC service constructor parameter: {parameter.Name} ({parameterType.FullName}).");
    }

    private static object CreateArknightsGachaService(Type serviceType)
    {
        ConstructorInfo constructor = AssertNotNull(
            serviceType.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SingleOrDefault(),
            $"{serviceType.FullName} should have one constructor.");
        object?[] args = constructor.GetParameters().Select(CreateArknightsGachaServiceArgument).ToArray();
        return AssertNotNull(constructor.Invoke(args), $"{serviceType.FullName} should be constructible.");
    }

    private static object CreateArknightsGachaServiceArgument(ParameterInfo parameter)
    {
        Type parameterType = parameter.ParameterType;
        if (parameterType.IsGenericType && parameterType.GetGenericTypeDefinition().FullName == "Microsoft.Extensions.Logging.ILogger`1")
        {
            return CreateNullLogger(parameterType.GetGenericArguments()[0]);
        }
        if (parameterType.FullName is "Starward.Core.Gacha.Arknights.ArknightsGachaClient")
        {
            return AssertNotNull(
                Activator.CreateInstance(parameterType, [new HttpClient(new ThrowIfUsedHttpMessageHandler())]),
                $"{parameterType.FullName} should be constructible.");
        }
        throw new InvalidOperationException($"Unsupported Arknights gacha service constructor parameter: {parameter.Name} ({parameterType.FullName}).");
    }

    private static object CreateArknightsCredentials(GameBiz gameBiz)
    {
        Type credentialsType = AssertNotNull(
            Type.GetType("Starward.Core.Gacha.Arknights.ArknightsGachaCredentials, Starward.Core", throwOnError: false),
            "ArknightsGachaCredentials type should be available.");
        object credentials = AssertNotNull(Activator.CreateInstance(credentialsType), "ArknightsGachaCredentials should be constructible.");
        SetProperty(credentials, "GameBiz", gameBiz);
        SetProperty(credentials, "Uid", 1L);
        SetProperty(credentials, "AccountToken", "contract-account-token");
        SetProperty(credentials, "RoleToken", "contract-role-token");
        return credentials;
    }

    private static object CreateEndfieldCredentials(GameBiz gameBiz)
    {
        Type credentialsType = AssertNotNull(
            Type.GetType("Starward.Core.Gacha.Arknights.EndfieldGachaCredentials, Starward.Core", throwOnError: false),
            "EndfieldGachaCredentials type should be available.");
        object credentials = AssertNotNull(Activator.CreateInstance(credentialsType), "EndfieldGachaCredentials should be constructible.");
        SetProperty(credentials, "GameBiz", gameBiz);
        SetProperty(credentials, "Uid", 1L);
        SetProperty(credentials, "U8Token", "contract-u8-token");
        SetProperty(credentials, "ServerId", "1");
        return credentials;
    }

    private static object CreateGameAuthLoginService(Type serviceType)
    {
        ConstructorInfo constructor = AssertNotNull(
            serviceType.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SingleOrDefault(),
            $"{serviceType.FullName} should have one constructor.");
        object?[] args = constructor.GetParameters().Select(CreateGameAuthLoginServiceArgument).ToArray();
        return AssertNotNull(constructor.Invoke(args), $"{serviceType.FullName} should be constructible.");
    }

    private static object CreateGameAuthLoginServiceArgument(ParameterInfo parameter)
    {
        Type parameterType = parameter.ParameterType;
        if (parameterType.IsGenericType && parameterType.GetGenericTypeDefinition().FullName == "Microsoft.Extensions.Logging.ILogger`1")
        {
            return CreateNullLogger(parameterType.GetGenericArguments()[0]);
        }
        if (parameterType == typeof(HttpClient))
        {
            return new HttpClient(new ThrowIfUsedHttpMessageHandler());
        }
        throw new InvalidOperationException($"Unsupported auth-login service constructor parameter: {parameter.Name} ({parameterType.FullName}).");
    }

    private static object CreateGameNoticeService(Type serviceType)
    {
        ConstructorInfo constructor = AssertNotNull(
            serviceType.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SingleOrDefault(),
            $"{serviceType.FullName} should have one constructor.");
        object?[] args = constructor.GetParameters().Select(CreateGameNoticeServiceArgument).ToArray();
        return AssertNotNull(constructor.Invoke(args), $"{serviceType.FullName} should be constructible.");
    }

    private static object CreateGameNoticeServiceArgument(ParameterInfo parameter)
    {
        Type parameterType = parameter.ParameterType;
        if (parameterType.IsGenericType && parameterType.GetGenericTypeDefinition().FullName == "Microsoft.Extensions.Logging.ILogger`1")
        {
            return CreateNullLogger(parameterType.GetGenericArguments()[0]);
        }
        if (parameterType.FullName is "Starward.Features.GameRecord.GameRecordService")
        {
            return CreateGameRecordService(parameterType);
        }
        if (parameterType.FullName is "Starward.Core.GameNotice.GameNoticeClient")
        {
            return AssertNotNull(
                Activator.CreateInstance(parameterType, [new HttpClient(new ThrowIfUsedHttpMessageHandler())]),
                $"{parameterType.FullName} should be constructible.");
        }
        throw new InvalidOperationException($"Unsupported notice service constructor parameter: {parameter.Name} ({parameterType.FullName}).");
    }

    private static object CreateHoYoPlayService(Type serviceType)
    {
        ConstructorInfo constructor = AssertNotNull(
            serviceType.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SingleOrDefault(),
            $"{serviceType.FullName} should have one constructor.");
        object?[] args = constructor.GetParameters().Select(CreateHoYoPlayServiceArgument).ToArray();
        return AssertNotNull(constructor.Invoke(args), $"{serviceType.FullName} should be constructible.");
    }

    private static object CreateHoYoPlayServiceArgument(ParameterInfo parameter)
    {
        Type parameterType = parameter.ParameterType;
        if (parameterType.IsGenericType && parameterType.GetGenericTypeDefinition().FullName == "Microsoft.Extensions.Logging.ILogger`1")
        {
            return CreateNullLogger(parameterType.GetGenericArguments()[0]);
        }
        if (parameterType.FullName is "Starward.Core.HoYoPlay.HoYoPlayClient")
        {
            return AssertNotNull(
                Activator.CreateInstance(parameterType, [new HttpClient(new ThrowIfUsedHttpMessageHandler())]),
                $"{parameterType.FullName} should be constructible.");
        }
        if (parameterType == typeof(HttpClient))
        {
            return new HttpClient(new ThrowIfUsedHttpMessageHandler());
        }
        if (parameterType.FullName is "Microsoft.Extensions.Caching.Memory.IMemoryCache")
        {
            return CreateMemoryCache();
        }
        throw new InvalidOperationException($"Unsupported HoYoPlay service constructor parameter: {parameter.Name} ({parameterType.FullName}).");
    }

    private static object CreatePlayTimeService(Type serviceType)
    {
        ConstructorInfo constructor = AssertNotNull(
            serviceType.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SingleOrDefault(),
            $"{serviceType.FullName} should have one constructor.");
        object?[] args = constructor.GetParameters().Select(CreatePlayTimeServiceArgument).ToArray();
        return AssertNotNull(constructor.Invoke(args), $"{serviceType.FullName} should be constructible.");
    }

    private static object CreatePlayTimeServiceArgument(ParameterInfo parameter)
    {
        Type parameterType = parameter.ParameterType;
        if (parameterType.IsGenericType && parameterType.GetGenericTypeDefinition().FullName == "Microsoft.Extensions.Logging.ILogger`1")
        {
            return CreateNullLogger(parameterType.GetGenericArguments()[0]);
        }
        if (parameterType.FullName is "Starward.Features.HoYoPlay.HoYoPlayService")
        {
            return CreateHoYoPlayService(parameterType);
        }
        throw new InvalidOperationException($"Unsupported playtime service constructor parameter: {parameter.Name} ({parameterType.FullName}).");
    }

    private static object CreateGameLauncherService(Type serviceType)
    {
        ConstructorInfo constructor = AssertNotNull(
            serviceType.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SingleOrDefault(),
            $"{serviceType.FullName} should have one constructor.");
        object?[] args = constructor.GetParameters().Select(CreateGameLauncherServiceArgument).ToArray();
        return AssertNotNull(constructor.Invoke(args), $"{serviceType.FullName} should be constructible.");
    }

    private static object CreateGameLauncherServiceArgument(ParameterInfo parameter)
    {
        Type parameterType = parameter.ParameterType;
        if (parameterType.IsGenericType && parameterType.GetGenericTypeDefinition().FullName == "Microsoft.Extensions.Logging.ILogger`1")
        {
            return CreateNullLogger(parameterType.GetGenericArguments()[0]);
        }
        if (parameterType.FullName is "Starward.Features.HoYoPlay.HoYoPlayService")
        {
            return CreateHoYoPlayService(parameterType);
        }
        if (parameterType.FullName is "Starward.Core.Hypergryph.HypergryphClient")
        {
            return AssertNotNull(
                Activator.CreateInstance(parameterType, [new HttpClient(new ThrowIfUsedHttpMessageHandler())]),
                $"{parameterType.FullName} should be constructible.");
        }
        if (parameterType.FullName is "Starward.Features.PlayTime.PlayTimeService")
        {
            return CreatePlayTimeService(parameterType);
        }
        if (parameterType.FullName is "Starward.Features.GameLauncher.GameAuthLoginService")
        {
            return CreateGameAuthLoginService(parameterType);
        }
        throw new InvalidOperationException($"Unsupported launcher service constructor parameter: {parameter.Name} ({parameterType.FullName}).");
    }

    private static object CreateAppGamePackageService(Type serviceType)
    {
        ConstructorInfo constructor = AssertNotNull(
            serviceType.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SingleOrDefault(),
            $"{serviceType.FullName} should have one constructor.");
        object?[] args = constructor.GetParameters().Select(CreateAppGamePackageServiceArgument).ToArray();
        return AssertNotNull(constructor.Invoke(args), $"{serviceType.FullName} should be constructible.");
    }

    private static object CreateAppGamePackageServiceArgument(ParameterInfo parameter)
    {
        Type parameterType = parameter.ParameterType;
        if (parameterType.IsGenericType && parameterType.GetGenericTypeDefinition().FullName == "Microsoft.Extensions.Logging.ILogger`1")
        {
            return CreateNullLogger(parameterType.GetGenericArguments()[0]);
        }
        if (parameterType.FullName is "Starward.Features.HoYoPlay.HoYoPlayService")
        {
            return CreateHoYoPlayService(parameterType);
        }
        if (parameterType.FullName is "Starward.Features.GameLauncher.GameLauncherService")
        {
            return CreateGameLauncherService(parameterType);
        }
        throw new InvalidOperationException($"Unsupported app package service constructor parameter: {parameter.Name} ({parameterType.FullName}).");
    }

    private static object CreateHypergryphLauncherContentService(Type serviceType, HttpMessageHandler? hypergryphHandler = null)
    {
        ConstructorInfo constructor = AssertNotNull(
            serviceType.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SingleOrDefault(),
            $"{serviceType.FullName} should have one constructor.");
        object?[] args = constructor.GetParameters().Select(x => CreateHypergryphLauncherContentServiceArgument(x, hypergryphHandler)).ToArray();
        return AssertNotNull(constructor.Invoke(args), $"{serviceType.FullName} should be constructible.");
    }

    private static object CreateHypergryphLauncherContentServiceArgument(ParameterInfo parameter, HttpMessageHandler? hypergryphHandler = null)
    {
        Type parameterType = parameter.ParameterType;
        if (parameterType.IsGenericType && parameterType.GetGenericTypeDefinition().FullName == "Microsoft.Extensions.Logging.ILogger`1")
        {
            return CreateNullLogger(parameterType.GetGenericArguments()[0]);
        }
        if (parameterType.FullName is "Starward.Core.Hypergryph.HypergryphClient")
        {
            return AssertNotNull(
                Activator.CreateInstance(parameterType, [new HttpClient(hypergryphHandler ?? new ThrowIfUsedHttpMessageHandler())]),
                $"{parameterType.FullName} should be constructible.");
        }
        if (parameterType.FullName is "Microsoft.Extensions.Caching.Memory.IMemoryCache")
        {
            return CreateMemoryCache();
        }
        throw new InvalidOperationException($"Unsupported Hypergryph launcher-content service constructor parameter: {parameter.Name} ({parameterType.FullName}).");
    }

    private static object CreateBackgroundService(Type serviceType, HttpMessageHandler? hypergryphHandler = null)
    {
        ConstructorInfo constructor = AssertNotNull(
            serviceType.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SingleOrDefault(),
            $"{serviceType.FullName} should have one constructor.");
        object?[] args = constructor.GetParameters().Select(x => CreateBackgroundServiceArgument(x, hypergryphHandler)).ToArray();
        return AssertNotNull(constructor.Invoke(args), $"{serviceType.FullName} should be constructible.");
    }

    private static object CreateBackgroundServiceArgument(ParameterInfo parameter, HttpMessageHandler? hypergryphHandler = null)
    {
        Type parameterType = parameter.ParameterType;
        if (parameterType.IsGenericType && parameterType.GetGenericTypeDefinition().FullName == "Microsoft.Extensions.Logging.ILogger`1")
        {
            return CreateNullLogger(parameterType.GetGenericArguments()[0]);
        }
        if (parameterType.FullName is "Starward.Features.HoYoPlay.HoYoPlayService")
        {
            return CreateHoYoPlayService(parameterType);
        }
        if (parameterType.FullName is "Starward.Core.Hypergryph.HypergryphClient")
        {
            return AssertNotNull(
                Activator.CreateInstance(parameterType, [new HttpClient(hypergryphHandler ?? new ThrowIfUsedHttpMessageHandler())]),
                $"{parameterType.FullName} should be constructible.");
        }
        if (parameterType == typeof(HttpClient))
        {
            return new HttpClient(new ThrowIfUsedHttpMessageHandler());
        }
        throw new InvalidOperationException($"Unsupported background service constructor parameter: {parameter.Name} ({parameterType.FullName}).");
    }

    private static object CreateGameAccountService(Type serviceType)
    {
        object logger = CreateNullLogger(serviceType);
        return AssertNotNull(
            Activator.CreateInstance(serviceType, logger),
            "GameAccountService should be constructible.");
    }

    private static object CreateGameAccount(Type accountType, GameBiz gameBiz)
    {
        object account = AssertNotNull(Activator.CreateInstance(accountType), "GameAccount should be constructible.");
        SetProperty(account, "SHA256", "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef");
        SetProperty(account, "GameBiz", gameBiz);
        SetProperty(account, "Uid", 100000001L);
        SetProperty(account, "Name", "unsupported");
        SetProperty(account, "Value", new byte[] { 1, 2, 3 });
        return account;
    }

    private static object CreateGameRecordService(Type serviceType)
    {
        ConstructorInfo constructor = AssertNotNull(
            serviceType.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SingleOrDefault(),
            $"{serviceType.FullName} should have one constructor.");
        object?[] args = constructor.GetParameters().Select(CreateGameRecordServiceArgument).ToArray();
        return AssertNotNull(constructor.Invoke(args), "GameRecordService should be constructible.");
    }

    private static object CreateGameRecordServiceArgument(ParameterInfo parameter)
    {
        Type parameterType = parameter.ParameterType;
        if (parameterType.IsGenericType && parameterType.GetGenericTypeDefinition().FullName == "Microsoft.Extensions.Logging.ILogger`1")
        {
            return CreateNullLogger(parameterType.GetGenericArguments()[0]);
        }
        if (parameterType.FullName is "Starward.Core.GameRecord.HyperionClient" or "Starward.Core.GameRecord.HoyolabClient")
        {
            return AssertNotNull(
                Activator.CreateInstance(parameterType, [new HttpClient(new ThrowIfUsedHttpMessageHandler())]),
                $"{parameterType.FullName} should be constructible.");
        }
        if (parameterType.FullName is "Microsoft.Extensions.Caching.Memory.IMemoryCache")
        {
            return CreateMemoryCache();
        }
        throw new InvalidOperationException($"Unsupported game-record service constructor parameter: {parameter.Name} ({parameterType.FullName}).");
    }

    private static object CreateSelfQueryService(Type serviceType)
    {
        ConstructorInfo constructor = AssertNotNull(
            serviceType.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).SingleOrDefault(),
            $"{serviceType.FullName} should have one constructor.");
        object?[] args = constructor.GetParameters().Select(CreateSelfQueryServiceArgument).ToArray();
        return AssertNotNull(constructor.Invoke(args), "SelfQueryService should be constructible.");
    }

    private static object CreateSelfQueryServiceArgument(ParameterInfo parameter)
    {
        Type parameterType = parameter.ParameterType;
        if (parameterType.IsGenericType && parameterType.GetGenericTypeDefinition().FullName == "Microsoft.Extensions.Logging.ILogger`1")
        {
            return CreateNullLogger(parameterType.GetGenericArguments()[0]);
        }
        if (parameterType.FullName is "Starward.Core.SelfQuery.SelfQueryClient")
        {
            return AssertNotNull(
                Activator.CreateInstance(parameterType, [new HttpClient(new ThrowIfUsedHttpMessageHandler())]),
                $"{parameterType.FullName} should be constructible.");
        }
        throw new InvalidOperationException($"Unsupported SelfQuery service constructor parameter: {parameter.Name} ({parameterType.FullName}).");
    }

    private static object CreateMemoryCache()
    {
        Assembly cachingAssembly = Assembly.Load(new AssemblyName("Microsoft.Extensions.Caching.Memory"));
        Type memoryCacheType = AssertNotNull(
            cachingAssembly.GetType("Microsoft.Extensions.Caching.Memory.MemoryCache", throwOnError: false),
            "MemoryCache type should be available.");
        Type memoryCacheOptionsType = AssertNotNull(
            cachingAssembly.GetType("Microsoft.Extensions.Caching.Memory.MemoryCacheOptions", throwOnError: false),
            "MemoryCacheOptions type should be available.");
        object options = AssertNotNull(Activator.CreateInstance(memoryCacheOptionsType), "MemoryCacheOptions should be constructible.");
        return AssertNotNull(Activator.CreateInstance(memoryCacheType, [options]), "MemoryCache should be constructible.");
    }

    private static GameRecordRole CreateGameRecordRole(GameBiz gameBiz)
    {
        return new GameRecordRole
        {
            Uid = 100000001,
            GameBiz = gameBiz,
            Nickname = "unsupported",
            Level = 1,
            Region = "contract",
            RegionName = "Contract",
            Cookie = "unsupported=1",
            HeadIcon = "",
        };
    }

    private static GameInfo CreateGameInfo(GameBiz gameBiz, string gameId)
    {
        return new GameInfo
        {
            GameBiz = gameBiz,
            Id = gameId,
            Display = new GameInfoDisplay
            {
                Language = "en-us",
                Name = gameBiz.ToGameName(),
                Icon = new GameImage { Url = "https://example.invalid/icon.png", Link = "" },
                Title = gameBiz.ToGameName(),
                Subtitle = gameBiz.ToGameServerName(),
            },
            DisplayStatus = GameInfoDisplayStatus.LAUNCHER_GAME_DISPLAY_STATUS_AVAILABLE,
            GameServerConfigs = [],
        };
    }

    private static object?[] CreateUnsupportedGameRecordRoleArguments(MethodInfo method, GameRecordRole role)
    {
        ParameterInfo[] parameters = method.GetParameters();
        object?[] args = new object?[parameters.Length];
        args[0] = role;
        for (int i = 1; i < parameters.Length; i++)
        {
            args[i] = CreateDefaultArgument(parameters[i]);
        }
        return args;
    }

    private static object? CreateDefaultArgument(ParameterInfo parameter)
    {
        if (parameter.HasDefaultValue)
        {
            return parameter.DefaultValue;
        }

        Type parameterType = parameter.ParameterType;
        if (parameterType == typeof(int))
        {
            return 1;
        }
        if (parameterType == typeof(bool))
        {
            return false;
        }
        if (parameterType == typeof(string))
        {
            return "contract";
        }
        if (parameterType == typeof(long) || parameterType == typeof(long?))
        {
            return 1L;
        }
        if (parameterType == typeof(CancellationToken))
        {
            return CancellationToken.None;
        }
        if (parameterType.IsValueType)
        {
            return Activator.CreateInstance(parameterType);
        }
        return null;
    }

    private static object CreateRpcGameInstallContext(Assembly rpcAssembly, GameBiz gameBiz, string operation)
    {
        Type contextType = AssertNotNull(
            rpcAssembly.GetType("Starward.RPC.GameInstall.GameInstallContext", throwOnError: false),
            "GameInstallContext type should be available.");
        Type operationType = AssertNotNull(
            rpcAssembly.GetType("Starward.RPC.GameInstall.GameInstallOperation", throwOnError: false),
            "GameInstallOperation type should be available.");
        object context = AssertNotNull(Activator.CreateInstance(contextType), "GameInstallContext should be constructible.");
        SetProperty(context, "GameId", CreateCanonicalInstallTaskGameId(gameBiz));
        SetProperty(context, "InstallPath", Path.Join(Path.GetTempPath(), "StarwardContractTests", gameBiz.Value));
        SetProperty(context, "Operation", Enum.Parse(operationType, operation));
        SetProperty(context, "AudioLanguage", AudioLanguage.None);
        return context;
    }

    private static object CreateRpcGameInstallRequest(Assembly rpcAssembly, GameBiz gameBiz, string gameId, string operation)
    {
        Type requestType = AssertNotNull(
            rpcAssembly.GetType("Starward.RPC.GameInstall.GameInstallRequest", throwOnError: false),
            "GameInstallRequest type should be available.");
        Type operationType = AssertNotNull(
            rpcAssembly.GetType("Starward.RPC.GameInstall.GameInstallOperation", throwOnError: false),
            "GameInstallOperation type should be available.");
        object request = AssertNotNull(Activator.CreateInstance(requestType), "GameInstallRequest should be constructible.");
        SetProperty(request, "GameBiz", gameBiz.Value);
        SetProperty(request, "GameId", gameId);
        SetProperty(request, "InstallPath", Path.Join(Path.GetTempPath(), "StarwardContractTests", gameBiz.Value));
        SetProperty(request, "Operation", Convert.ToInt32(Enum.Parse(operationType, operation)));
        SetProperty(request, "AudioLanguage", (int)AudioLanguage.None);
        return request;
    }


    private static void SetFakePreparedTaskFiles(Assembly rpcAssembly, object context, string installPath)
    {
        Type fileType = AssertNotNull(
            rpcAssembly.GetType("Starward.RPC.GameInstall.GameInstallFile", throwOnError: false),
            "GameInstallFile type should be available.");
        Type downloadModeType = AssertNotNull(
            rpcAssembly.GetType("Starward.RPC.GameInstall.GameInstallDownloadMode", throwOnError: false),
            "GameInstallDownloadMode type should be available.");

        object file = AssertNotNull(Activator.CreateInstance(fileType), "GameInstallFile should be constructible.");
        SetProperty(file, "DownloadMode", Enum.Parse(downloadModeType, "CompressedPackage"));
        SetProperty(file, "FullPath", Path.Join(installPath, "forged.zip"));
        SetProperty(file, "File", "forged.zip");
        SetProperty(file, "Url", "https://example.invalid/forged.zip");
        SetProperty(file, "MD5", "0123456789abcdef0123456789abcdef");
        SetProperty(file, "Size", 1L);

        object taskFiles = AssertNotNull(
            Activator.CreateInstance(typeof(List<>).MakeGenericType(fileType)),
            "GameInstallFile list should be constructible.");
        ((System.Collections.IList)taskFiles).Add(file);
        SetProperty(context, "DownloadMode", Enum.Parse(downloadModeType, "CompressedPackage"));
        SetProperty(context, "TaskFiles", taskFiles);
    }

    private static GameId CreateCanonicalInstallTaskGameId(GameBiz gameBiz)
    {
        if (GameId.FromGameBiz(gameBiz) is GameId hoYoPlayGameId)
        {
            return hoYoPlayGameId;
        }
        if (HypergryphGameRegistry.HasCapability(gameBiz, HypergryphGameCapabilityKind.PackageMetadata)
            && HypergryphGameId.FromGameBiz(gameBiz) is HypergryphGameId hypergryphGameId)
        {
            return HypergryphGamePackageConverter.CreateGameId(hypergryphGameId);
        }
        return new GameId { GameBiz = gameBiz, Id = gameBiz.Value };
    }

    private static object CreateNullLogger(Type categoryType)
    {
        EnsureApplicationAssemblyResolver();
        Assembly loggingAssembly = Assembly.Load(new AssemblyName("Microsoft.Extensions.Logging.Abstractions"));
        Type nullLoggerType = AssertNotNull(
            loggingAssembly.GetType("Microsoft.Extensions.Logging.Abstractions.NullLogger`1", throwOnError: false),
            "NullLogger<T> type should be available.").MakeGenericType(categoryType);
        if (nullLoggerType.GetProperty("Instance", BindingFlags.Public | BindingFlags.Static) is PropertyInfo instanceProperty)
        {
            return AssertNotNull(instanceProperty.GetValue(null), "NullLogger<T>.Instance should return a logger.");
        }
        return AssertNotNull(Activator.CreateInstance(nullLoggerType), "NullLogger<T> should be constructible.");
    }

    private static bool RpcInstallServiceHasTask(object installService, GameId gameId)
    {
        MethodInfo method = AssertNotNull(
            installService.GetType().GetMethod("TryGetTask", BindingFlags.Public | BindingFlags.Instance),
            "GameInstallService.TryGetTask should be available.");
        object?[] args = [gameId, null];
        return method.Invoke(installService, args) as bool?
            ?? throw new InvalidOperationException("GameInstallService.TryGetTask should return a bool.");
    }


    private static IReadOnlyList<InvalidLatestPackageCase> CreateInvalidLatestPackageCases()
    {
        return
        [
            new("missing version", CreateLatestGameInfoJson(versionJson: null)),
            new("empty version", CreateLatestGameInfoJson(versionJson: @"""""")),
            new("missing package", CreateLatestGameInfoJson(packageJson: "null")),
            new("missing packs", CreateLatestGameInfoJson(packageJson: CreatePackageJson(includePacks: false))),
            new("empty packs", CreateLatestGameInfoJson(packageJson: CreatePackageJson("[]"))),
            new("zero total size", CreateLatestGameInfoJson(packageJson: CreatePackageJson(totalSizeJson: "0"))),
            new("non-http pack url", CreateLatestGameInfoJson(packageJson: CreatePackageJson(packJson: CreatePackJson(url: "ftp://example.invalid/package.zip.001")))),
            new("zero pack size", CreateLatestGameInfoJson(packageJson: CreatePackageJson(packJson: CreatePackJson(packageSizeJson: "0")))),
            new("non-hex pack md5", CreateLatestGameInfoJson(packageJson: CreatePackageJson(packJson: CreatePackJson(md5: "zzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzz")))),
            new("non-http patch url", CreateLatestGameInfoJson(patchJson: CreatePatchJson(url: "ftp://example.invalid/patch.zip"))),
            new("zero patch size", CreateLatestGameInfoJson(patchJson: CreatePatchJson(packageSizeJson: "0"))),
            new("non-hex patch md5", CreateLatestGameInfoJson(patchJson: CreatePatchJson(md5: "zzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzz"))),
            new("missing patch packs", CreateLatestGameInfoJson(patchJson: CreatePatchJson(includePatches: false))),
            new("empty patch packs", CreateLatestGameInfoJson(patchJson: CreatePatchJson(patchesJson: "[]"))),
            new("zero patch total size", CreateLatestGameInfoJson(patchJson: CreatePatchJson(totalSizeJson: "0"))),
            new("non-http patch pack url", CreateLatestGameInfoJson(patchJson: CreatePatchJson(patchJson: CreatePackJson(url: "ftp://example.invalid/patch.zip.001")))),
            new("zero patch pack size", CreateLatestGameInfoJson(patchJson: CreatePatchJson(patchJson: CreatePackJson(packageSizeJson: "0")))),
            new("non-hex patch pack md5", CreateLatestGameInfoJson(patchJson: CreatePatchJson(patchJson: CreatePackJson(md5: "zzzzzzzzzzzzzzzzzzzzzzzzzzzzzzzz")))),
        ];
    }

    private static string CreateLatestGameInfoJson(string? versionJson = @"""73.0.0""", string? packageJson = null, string? patchJson = null, string? requestVersionJson = null)
    {
        var properties = new List<string>
        {
            @"""action"": 1",
            @"""state"": 1",
            @"""launcher_action"": 0",
        };
        if (versionJson is not null)
        {
            properties.Add($@"""version"": {versionJson}");
        }
        if (requestVersionJson is not null)
        {
            properties.Add($@"""request_version"": {requestVersionJson}");
        }
        properties.Add($@"""pkg"": {packageJson ?? CreatePackageJson()}");
        if (patchJson is not null)
        {
            properties.Add($@"""patch"": {patchJson}");
        }
        return "{ " + string.Join(", ", properties) + " }";
    }

    private static string CreatePackageJson(string? packsJson = null, string totalSizeJson = "2048", bool includePacks = true, string? packJson = null)
    {
        var properties = new List<string>();
        if (includePacks)
        {
            properties.Add($@"""packs"": {packsJson ?? $"[{packJson ?? CreatePackJson()}]"}");
        }
        properties.Add($@"""total_size"": {totalSizeJson}");
        return "{ " + string.Join(", ", properties) + " }";
    }

    private static string CreatePackJson(
        string url = "https://example.invalid/package.zip.001",
        string md5 = "0123456789abcdef0123456789abcdef",
        string packageSizeJson = "1024")
    {
        return $@"{{ ""url"": ""{url}"", ""md5"": ""{md5}"", ""package_size"": {packageSizeJson} }}";
    }

    private static string CreatePatchJson(
        string url = "https://example.invalid/patch.zip",
        string md5 = "abcdef0123456789abcdef0123456789",
        string packageSizeJson = "1024",
        string totalSizeJson = "2048",
        bool includePatches = true,
        string? patchesJson = null,
        string? patchJson = null)
    {
        var properties = new List<string>
        {
            $@"""url"": ""{url}""",
            $@"""md5"": ""{md5}""",
            $@"""package_size"": {packageSizeJson}",
            $@"""total_size"": {totalSizeJson}",
        };
        if (includePatches)
        {
            properties.Add($@"""patches"": {patchesJson ?? $"[{patchJson ?? CreatePackJson("https://example.invalid/patch.zip.001")}]"}");
        }
        return "{ " + string.Join(", ", properties) + " }";
    }

    private static void SetProperty(object target, string propertyName, object? value)
    {
        PropertyInfo property = GetPropertyInfo(target, propertyName);
        property.SetValue(target, value);
    }

    private static object GetProperty(object target, string propertyName)
    {
        return AssertNotNull(
            GetPropertyInfo(target, propertyName).GetValue(target),
            $"{target.GetType().FullName}.{propertyName} should not be null.");
    }

    private static object? GetNullableObject(object target, string propertyName)
    {
        return GetPropertyInfo(target, propertyName).GetValue(target);
    }

    private static string? GetNullableString(object target, string propertyName)
    {
        return GetNullableObject(target, propertyName) as string;
    }

    private static long GetLong(object target, string propertyName)
    {
        object value = GetProperty(target, propertyName);
        return value as long? ?? throw new InvalidOperationException($"{target.GetType().FullName}.{propertyName} should be a long.");
    }

    private static PropertyInfo GetPropertyInfo(object target, string propertyName)
    {
        return AssertNotNull(
            target.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance),
            $"{target.GetType().FullName}.{propertyName} should be available.");
    }

    private static IReadOnlyList<object> AssertObjectList(object? value, string message)
    {
        if (value is not System.Collections.IEnumerable enumerable)
        {
            throw new InvalidOperationException(message);
        }

        return enumerable.Cast<object>().ToList();
    }

    private static void AssertOfficialNewsLinks(object officialNewsContent, string expectedLanguage, string expectedBaseUrl = "https://endfield.gryphline.com")
    {
        string expectedPrefix = $"{expectedBaseUrl}/{expectedLanguage}/news/";
        foreach (object banner in AssertObjectList(GetNullableObject(officialNewsContent, "Banners"), "Official news banners should be readable."))
        {
            object image = GetProperty(banner, "Image");
            AssertContains(expectedPrefix, GetString(image, "Link"), "Official news banner links should use the resolved official CMS language and host.");
        }
        foreach (object postGroup in AssertObjectList(GetNullableObject(officialNewsContent, "PostGroups"), "Official news post groups should be readable."))
        {
            foreach (object post in AssertObjectList(GetNullableObject(postGroup, "List"), "Official news posts should be readable."))
            {
                AssertContains(expectedPrefix, GetString(post, "Link"), "Official news post links should use the resolved official CMS language and host.");
            }
        }
    }

    private static void AssertLauncherFeedContent(object launcherFeedContent, string expectedLinkPrefix, string firstExpectedHeader, string secondExpectedHeader)
    {
        var banners = AssertObjectList(GetNullableObject(launcherFeedContent, "Banners"), "Launcher feed banners should be readable.");
        var postGroups = AssertObjectList(GetNullableObject(launcherFeedContent, "PostGroups"), "Launcher feed post groups should be readable.");

        AssertEqual(2, banners.Count, "Launcher feed should keep public banner images but strip blocked navigation links.");
        object image = GetProperty(banners[0], "Image");
        AssertStringEndsWith(GetString(image, "Url"), "/launcher-banner.jpg", "Launcher feed banner image should come from batch_proxy.");
        AssertContains(expectedLinkPrefix, GetString(image, "Link"), "Launcher feed banner link should use the official public site.");
        AssertAllowedPublicContentNavigation(GetString(image, "Link"), "Launcher feed banner link must not expose a store/download fallback.");
        object blockedNavigationImage = GetProperty(banners[1], "Image");
        AssertStringEndsWith(GetString(blockedNavigationImage, "Url"), "/launcher-download-banner.jpg", "Launcher feed should keep safe public images even when their navigation link is blocked.");
        AssertEqual("", GetString(blockedNavigationImage, "Link"), "Launcher feed should strip blocked store/download navigation links from banners.");

        AssertEqual(2, postGroups.Count, "Launcher feed should keep announcement tabs with public links.");
        AssertEqual(firstExpectedHeader, GetString(postGroups[0], "Header"), "Launcher feed first post group header mismatch.");
        AssertEqual(secondExpectedHeader, GetString(postGroups[1], "Header"), "Launcher feed second post group header mismatch.");

        foreach (object postGroup in postGroups)
        {
            var posts = AssertObjectList(GetNullableObject(postGroup, "List"), "Launcher feed posts should be readable.");
            AssertEqual(1, posts.Count, "Launcher feed test groups should each contain one public post.");
            object post = posts[0];
            AssertContains(expectedLinkPrefix, GetString(post, "Link"), "Launcher feed post link should use the official public site.");
            AssertFalse(string.IsNullOrWhiteSpace(GetString(post, "Title")), "Launcher feed post title should be converted from announcement content.");
            AssertAllowedPublicContentNavigation(GetString(post, "Link"), "Launcher feed post link must not expose a store/download fallback.");
        }
    }

    private static void AssertLauncherFeedHasContent(object launcherFeedContent, string message)
    {
        var banners = AssertObjectList(GetNullableObject(launcherFeedContent, "Banners"), $"{message} Launcher feed banners should be readable.");
        var postGroups = AssertObjectList(GetNullableObject(launcherFeedContent, "PostGroups"), $"{message} Launcher feed post groups should be readable.");
        AssertTrue(banners.Count > 0, $"{message} Launcher feed should include at least one banner.");
        AssertTrue(postGroups.Count > 0, $"{message} Launcher feed should include at least one post group.");
    }

    private static void AssertYostarOfficialNewsLinks(object officialNewsContent)
    {
        const string expectedPrefix = "https://arknights.global/news/";
        foreach (object banner in AssertObjectList(GetNullableObject(officialNewsContent, "Banners"), "Yostar official news banners should be readable."))
        {
            object image = GetProperty(banner, "Image");
            AssertContains(expectedPrefix, GetString(image, "Link"), "Yostar official news banner links should use public official news detail pages.");
            AssertAllowedPublicContentNavigation(GetString(image, "Link"), "Yostar official news banner link must not expose a store/download fallback.");
        }
        foreach (object postGroup in AssertObjectList(GetNullableObject(officialNewsContent, "PostGroups"), "Yostar official news post groups should be readable."))
        {
            foreach (object post in AssertObjectList(GetNullableObject(postGroup, "List"), "Yostar official news posts should be readable."))
            {
                AssertContains(expectedPrefix, GetString(post, "Link"), "Yostar official news post links should use public official news detail pages.");
                AssertAllowedPublicContentNavigation(GetString(post, "Link"), "Yostar official news post link must not expose a store/download fallback.");
            }
        }
    }

    private static void AssertPublicContentNavigationFilter(Type contentServiceType)
    {
        MethodInfo method = AssertNotNull(
            contentServiceType.GetMethod("IsAllowedPublicNavigationUrl", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic),
            "HypergryphLauncherContentService.IsAllowedPublicNavigationUrl should be available for announcement and feed filtering.");

        bool IsAllowed(string? url)
        {
            return method.Invoke(null, [url]) as bool?
                ?? throw new InvalidOperationException("IsAllowedPublicNavigationUrl should return a bool.");
        }

        string[] allowedContentLinks =
        [
            "https://arknights.global/news/3001",
            "https://endfield.gryphline.com/zh-tw/news/6400",
            "https://endfield.hypergryph.com/zh-cn/news/6400",
        ];
        foreach (string url in allowedContentLinks)
        {
            AssertTrue(IsAllowed(url), $"Public content navigation should allow official article links: {url}.");
        }

        string[] blockedLinks =
        [
            "javascript:alert(1)",
            "https://play.google.com/store/apps/details?id=com.YoStarEN.Arknights",
            "https://apps.apple.com/app/arknights/id1464872022",
            "https://github.com/hypergryph/example/releases/download/v1/game.zip",
            "https://raw.githubusercontent.com/example/game.exe",
            "https://d.gryphline.com/GRYPHLINK_v1.2.3.exe",
            "https://launcher.gryphline.com/game/latest/example",
            "https://launcher.hypergryph.com/launcher/get_latest_launcher",
            "https://www.arknights.global/api/resource/game-download-link",
            "https://endfield.gryphline.com/en-us/download/client.apk",
            "https://endfield.gryphline.com/en-us/download/client.xapk",
            "https://endfield.hypergryph.com/zh-cn/download/client.msi",
            "https://endfield.hypergryph.com/zh-cn/download/client.msix",
            "https://endfield.hypergryph.com/zh-cn/download/client.appx",
            "https://endfield.gryphline.com/en-us/download/client.dmg",
            "https://endfield.gryphline.com/en-us/download/client.pkg",
            "https://endfield.gryphline.com/en-us/download/client.7z",
            "https://endfield.gryphline.com/en-us/download/client.rar",
            "https://endfield.gryphline.com/en-us/download/client.tar.gz",
            "https://endfield.gryphline.com/en-us/download/client.tar.xz",
        ];
        foreach (string url in blockedLinks)
        {
            AssertFalse(IsAllowed(url), $"Public content navigation must reject store, launcher, package, and direct binary links: {url}.");
        }
    }

    private static void AssertLauncherVisualAssets(HypergryphLauncherVisualAssets visualAssets, string expectedMd5, string expectedFileName, string message)
    {
        HypergryphLauncherMainBackgroundImage image = AssertNotNull(visualAssets.MainBackgroundImage, $"{message} main background should be present.");
        AssertContains($"/{expectedFileName}?auth_key=secret", AssertNotNull(image.Url, $"{message} URL should be present."), $"{message} URL mismatch.");
        AssertEqual(expectedMd5, image.Md5, $"{message} MD5 mismatch.");
        AssertTrue(string.IsNullOrWhiteSpace(image.VideoUrl), $"{message} should not synthesize video support from an empty launcher field.");
    }

    private static void AssertHypergryphMainBackground(object background, string expectedMd5, string expectedFileName, string message)
    {
        AssertEqual($"hypergryph-main-bg:{expectedMd5}", GetString(background, "Id"), $"{message} id should be MD5-based.");
        AssertEqual(GameBackground.BACKGROUND_TYPE_POSTER, GetString(background, "Type"), $"{message} should be a poster background.");
        AssertStringEndsWith(GetString(GetProperty(background, "Background"), "Url"), $"/{expectedFileName}?auth_key=secret", $"{message} URL mismatch.");
        AssertNull(GetNullableObject(background, "Video"), $"{message} should not synthesize a video background.");
    }

    private static void AssertYostarOfficialVersionBackgrounds(IReadOnlyList<object> backgrounds)
    {
        object videoBackground = backgrounds[0];
        AssertContains("yostar-official-version-video:Test Version:version-video.mp4", GetString(videoBackground, "Id"), "Yostar official version video background id should be URL-path based.");
        AssertEqual(GameBackground.BACKGROUND_TYPE_VIDEO, GetString(videoBackground, "Type"), "Yostar official version video should be a video background.");
        AssertStringEndsWith(GetString(GetProperty(videoBackground, "Background"), "Url"), "/version-preview.png", "Yostar official version video background should use the public preview image.");
        AssertStringEndsWith(GetString(GetProperty(videoBackground, "Video"), "Url"), "/version-video.mp4", "Yostar official version video should use the public video URL.");
        AssertNull(GetNullableObject(videoBackground, "Theme"), "Yostar official version video should not treat the preview image as a full-screen overlay.");

        object posterBackground = backgrounds[1];
        AssertContains("yostar-official-version-poster:Test Version:version-poster.jpeg", GetString(posterBackground, "Id"), "Yostar official version poster background id should be URL-path based.");
        AssertEqual(GameBackground.BACKGROUND_TYPE_POSTER, GetString(posterBackground, "Type"), "Yostar official version poster should be a poster background.");
        AssertStringEndsWith(GetString(GetProperty(posterBackground, "Background"), "Url"), "/version-poster.jpeg", "Yostar official version poster should use the public poster image.");
        AssertNull(GetNullableObject(posterBackground, "Video"), "Yostar official version poster should not synthesize a video URL.");
    }

    private static void AssertGryphlineOfficialVideoBackgrounds(IReadOnlyList<object> backgrounds, string expectedLanguage = "zh-tw")
    {
        object videoBackground = backgrounds[0];
        AssertContains($"gryphline-official-video:{expectedLanguage}:6400:version-preview.mp4", GetString(videoBackground, "Id"), "Gryphline official video background id should include language, cid, and URL-path video file.");
        AssertEqual(GameBackground.BACKGROUND_TYPE_VIDEO, GetString(videoBackground, "Type"), "Gryphline official media item should be a video background.");
        AssertStringEndsWith(GetString(GetProperty(videoBackground, "Background"), "Url"), "/version-cover.png", "Gryphline official media background should use the public cover image.");
        AssertStringEndsWith(GetString(GetProperty(videoBackground, "Video"), "Url"), "/version-preview.mp4", "Gryphline official media background should use the public preview video URL.");
        AssertNull(GetNullableObject(videoBackground, "Theme"), "Gryphline official media cover should not be treated as a full-screen video overlay.");
    }

    private static void AssertPackageFiles(IReadOnlyList<object> actual, IReadOnlyList<ExpectedPackageFile> expected, string message)
    {
        AssertEqual(expected.Count, actual.Count, $"{message} Package count mismatch.");
        for (int i = 0; i < expected.Count; i++)
        {
            AssertEqual(expected[i].Url, GetString(actual[i], "Url"), $"{message} URL mismatch at index {i}.");
            AssertEqual(expected[i].Md5, GetString(actual[i], "MD5"), $"{message} MD5 mismatch at index {i}.");
            AssertEqual(expected[i].Size, GetLong(actual[i], "Size"), $"{message} size mismatch at index {i}.");
            AssertEqual(expected[i].DecompressedSize, GetLong(actual[i], "DecompressedSize"), $"{message} decompressed size mismatch at index {i}.");
        }
    }

    private static void AwaitReflectedTask(object? value)
    {
        Task task = value as Task ?? throw new InvalidOperationException("Reflected async method should return a Task.");
        task.GetAwaiter().GetResult();
    }

    private static bool Has(GameBiz gameBiz, HypergryphGameCapabilityKind capability)
    {
        return HypergryphGameRegistry.HasCapability(gameBiz, capability);
    }

    private static T AssertNotNull<T>(T? value, string message)
    {
        if (value is null)
        {
            throw new InvalidOperationException(message);
        }
        return value;
    }

    private static void AssertNull<T>(T? value, string message)
    {
        if (value is not null)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static void AssertTrue(bool value, string message)
    {
        if (!value)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static void AssertFalse(bool value, string message)
    {
        if (value)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static void AssertEqual<T>(T expected, T actual, string message)
    {
        if (!EqualityComparer<T>.Default.Equals(expected, actual))
        {
            throw new InvalidOperationException($"{message} Expected: {expected}; actual: {actual}.");
        }
    }

    private static void AssertContains(string expectedSubstring, string? actual, string message)
    {
        if (actual?.Contains(expectedSubstring, StringComparison.Ordinal) is not true)
        {
            throw new InvalidOperationException($"{message} Expected substring: {expectedSubstring}; actual: {actual}.");
        }
    }

    private static void AssertDoesNotContain(string forbiddenSubstring, string? actual, string message)
    {
        if (actual?.Contains(forbiddenSubstring, StringComparison.Ordinal) is true)
        {
            throw new InvalidOperationException($"{message} Forbidden substring: {forbiddenSubstring}.");
        }
    }

    private static void AssertAllowedPublicContentNavigation(string link, string message)
    {
        if (!Uri.TryCreate(link, UriKind.Absolute, out Uri? uri) || uri.Scheme is not ("http" or "https"))
        {
            throw new InvalidOperationException($"{message} Actual: {link}.");
        }

        AssertUriDoesNotPointToStore(uri, message);

        string pathAndQuery = uri.PathAndQuery.ToLowerInvariant();
        string[] forbiddenParts =
        [
            "game-download-link",
            "/game/latest",
            "/launcher/latest",
            "get_latest_launcher",
            "gryphlink_v",
            "gryphlinelauncher_v",
            "hypergryphlauncher_v",
            ".apk",
            ".xapk",
            ".exe",
            ".msi",
            ".msix",
            ".appx",
            ".dmg",
            ".pkg",
            ".zip",
            ".7z",
            ".rar",
            ".tar",
            ".gz",
            ".xz",
        ];
        foreach (string forbidden in forbiddenParts)
        {
            if (pathAndQuery.Contains(forbidden, StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"{message} Forbidden path segment: {forbidden}; actual: {link}.");
            }
        }
    }

    private static void AssertResourceContainsAll(string resourceFileName, string resourceName, IReadOnlyList<string> expectedSubstrings, string message)
    {
        string value = GetResourceValue(resourceFileName, resourceName);
        foreach (string expected in expectedSubstrings)
        {
            AssertContains(expected, value, message);
        }
    }

    private static void AssertResourceDoesNotContainAny(string resourceFileName, string resourceName, IReadOnlyList<string> forbiddenSubstrings, string message)
    {
        string value = GetResourceValue(resourceFileName, resourceName);
        foreach (string forbidden in forbiddenSubstrings)
        {
            AssertDoesNotContain(forbidden, value, message);
        }
    }

    private static bool GetBool(object value, string propertyName)
    {
        PropertyInfo property = AssertNotNull(
            value.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance),
            $"{propertyName} should be available.");
        return property.GetValue(value) as bool? ?? throw new InvalidOperationException($"{propertyName} should be a bool.");
    }

    private static string GetString(object value, string propertyName)
    {
        PropertyInfo property = AssertNotNull(
            value.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance),
            $"{propertyName} should be available.");
        return property.GetValue(value) as string ?? throw new InvalidOperationException($"{propertyName} should be a string.");
    }

    private static GameId? GetNullableGameId(object value, string propertyName)
    {
        PropertyInfo property = AssertNotNull(
            value.GetType().GetProperty(propertyName, BindingFlags.Public | BindingFlags.Instance),
            $"{propertyName} should be available.");
        return property.GetValue(value) as GameId;
    }

    private static bool InvokeBool(Type type, string methodName, GameBiz gameBiz)
    {
        object? value = InvokeStatic(type, methodName, gameBiz);
        return value as bool? ?? throw new InvalidOperationException($"{type.FullName}.{methodName} should return a bool.");
    }

    private static string? InvokeNullableString(Type type, string methodName, GameBiz gameBiz)
    {
        object? value = InvokeStatic(type, methodName, gameBiz);
        return value as string;
    }

    private static Uri? InvokeNullableUri(Type type, string methodName, GameBiz gameBiz)
    {
        object? value = InvokeStatic(type, methodName, gameBiz, publicMethod: false);
        return value as Uri;
    }

    private static string GetResourceValue(string resourceFileName, string resourceName)
    {
        string source = File.ReadAllText(Path.Join(GetRepoRoot(), "src", "Starward.Language", resourceFileName));
        string dataStart = $"<data name=\"{resourceName}\"";
        int dataStartIndex = source.IndexOf(dataStart, StringComparison.Ordinal);
        if (dataStartIndex < 0)
        {
            throw new InvalidOperationException($"{resourceFileName} must contain resource {resourceName}.");
        }
        int dataEndIndex = source.IndexOf("</data>", dataStartIndex, StringComparison.Ordinal);
        if (dataEndIndex < 0)
        {
            throw new InvalidOperationException($"{resourceFileName} resource {resourceName} must have a closing data tag.");
        }
        int valueStartIndex = source.IndexOf("<value>", dataStartIndex, dataEndIndex - dataStartIndex, StringComparison.Ordinal);
        if (valueStartIndex < 0)
        {
            throw new InvalidOperationException($"{resourceFileName} resource {resourceName} must have a value tag.");
        }
        valueStartIndex += "<value>".Length;
        int valueEndIndex = source.IndexOf("</value>", valueStartIndex, dataEndIndex - valueStartIndex, StringComparison.Ordinal);
        if (valueEndIndex < 0)
        {
            throw new InvalidOperationException($"{resourceFileName} resource {resourceName} must close its value tag.");
        }
        return source[valueStartIndex..valueEndIndex];
    }

    private static object? InvokeStatic(Type type, string methodName, GameBiz gameBiz, bool publicMethod = true)
    {
        BindingFlags visibility = publicMethod ? BindingFlags.Public : BindingFlags.NonPublic;
        MethodInfo method = AssertNotNull(
            type.GetMethod(methodName, visibility | BindingFlags.Static),
            $"{type.FullName}.{methodName} should be available.");
        return method.Invoke(null, [gameBiz]);
    }

    private static object? InvokeInstance(object target, string methodName, params object?[] args)
    {
        MethodInfo method = AssertNotNull(
            target.GetType().GetMethod(methodName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance),
            $"{target.GetType().FullName}.{methodName} should be available.");
        return method.Invoke(target, args);
    }

    private static object? InvokeInstance(object target, string methodName, Type[] parameterTypes, params object?[] args)
    {
        MethodInfo method = AssertNotNull(
            target.GetType().GetMethod(methodName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, parameterTypes),
            $"{target.GetType().FullName}.{methodName} should be available.");
        return method.Invoke(target, args);
    }

    private static string InvokeString(object target, string methodName, params object?[] args)
    {
        return InvokeInstance(target, methodName, args) as string
            ?? throw new InvalidOperationException($"{target.GetType().FullName}.{methodName} should return a string.");
    }

    private static T InvokeReflectedTaskResult<T>(object target, string methodName, params object?[] args)
    {
        MethodInfo method = AssertNotNull(
            target.GetType().GetMethod(methodName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance),
            $"{target.GetType().FullName}.{methodName} should be available.");
        return InvokeReflectedTaskResult<T>(target, method, args);
    }

    private static T InvokeReflectedTaskResult<T>(object target, string methodName, Type[] parameterTypes, params object?[] args)
    {
        MethodInfo method = AssertNotNull(
            target.GetType().GetMethod(methodName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance, parameterTypes),
            $"{target.GetType().FullName}.{methodName} should be available.");
        return InvokeReflectedTaskResult<T>(target, method, args);
    }

    private static T InvokeReflectedTaskResult<T>(object target, MethodInfo method, params object?[] args)
    {
        object? value = method.Invoke(target, args);
        if (value is Task<T> task)
        {
            return task.GetAwaiter().GetResult();
        }
        if (value is Task taskWithResult && value.GetType().IsGenericType)
        {
            taskWithResult.GetAwaiter().GetResult();
            return (T)value.GetType().GetProperty("Result")!.GetValue(value)!;
        }
        throw new InvalidOperationException($"{target.GetType().FullName}.{method.Name} should return Task<{typeof(T).Name}>.");
    }

    private static object? InvokeMaybeAwait(MethodInfo method, object target, object?[] args)
    {
        object? value = method.Invoke(target, args);
        if (value is Task task)
        {
            task.GetAwaiter().GetResult();
        }
        return value;
    }

    private static string InvokeStaticString(Type type, string methodName, object?[] args)
    {
        return InvokeStaticNullableString(type, methodName, args) ?? throw new InvalidOperationException($"{type.FullName}.{methodName} should return a string.");
    }

    private static string? InvokeStaticNullableString(Type type, string methodName, object?[] args)
    {
        MethodInfo method = AssertNotNull(
            type.GetMethod(methodName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static),
            $"{type.FullName}.{methodName} should be available.");
        object? value = method.Invoke(null, args);
        return value as string;
    }

    private static object? InvokeStaticObject(Type type, string methodName, object?[] args)
    {
        MethodInfo method = AssertNotNull(
            type.GetMethod(methodName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static),
            $"{type.FullName}.{methodName} should be available.");
        return method.Invoke(null, args);
    }

    private static object? InvokeStaticObject(Type type, string methodName, Type[] parameterTypes, object?[] args)
    {
        MethodInfo method = AssertNotNull(
            type.GetMethod(methodName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static, binder: null, parameterTypes, modifiers: null),
            $"{type.FullName}.{methodName} should be available.");
        return method.Invoke(null, args);
    }

    private static void AssertUriDoesNotPointToStore(Uri? uri, string message)
    {
        if (uri is null)
        {
            return;
        }

        string value = uri.AbsoluteUri.ToLowerInvariant();
        string host = uri.Host.ToLowerInvariant();
        if (host is "play.google.com"
            or "googleplaygames.com"
            or "apps.apple.com"
            or "github.com"
            or "launcher.gryphline.com"
            or "launcher-web.gryphline.com"
            or "game-config.gryphline.com"
            or "d.gryphline.com"
            or "launcher.hg-cdn.com"
            or "launcher.hypergryph.com"
            or "launcher-sign.hycdn.cn"
            or "beyond.hg-cdn.com"
            or "beyond.hycdn.cn"
            || host.EndsWith(".github.com", StringComparison.Ordinal)
            || value.Contains("googleplaygames", StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"{message} Actual: {uri.AbsoluteUri}.");
        }
    }

    private static void AssertStringEndsWith(string value, string expectedSuffix, string message)
    {
        if (!value.EndsWith(expectedSuffix, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"{message} Expected suffix: {expectedSuffix}; actual: {value}.");
        }
    }

    private static void AssertMethodContainsBefore(string source, string methodSignature, string laterText, string earlierText, string message)
    {
        int methodStart = source.IndexOf(methodSignature, StringComparison.Ordinal);
        if (methodStart < 0)
        {
            throw new InvalidOperationException($"{message} Method not found: {methodSignature}.");
        }
        int laterIndex = source.IndexOf(laterText, methodStart, StringComparison.Ordinal);
        if (laterIndex < 0)
        {
            throw new InvalidOperationException($"{message} Target call not found: {laterText}.");
        }
        int earlierIndex = source.IndexOf(earlierText, methodStart, laterIndex - methodStart, StringComparison.Ordinal);
        if (earlierIndex < 0)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static void AssertMethodContains(string source, string methodSignature, string expectedText, string message)
    {
        int methodStart = source.IndexOf(methodSignature, StringComparison.Ordinal);
        if (methodStart < 0)
        {
            throw new InvalidOperationException($"{message} Method not found: {methodSignature}.");
        }
        int methodEnd = GetMethodEnd(source, methodStart + methodSignature.Length);
        if (source.IndexOf(expectedText, methodStart, methodEnd - methodStart, StringComparison.Ordinal) < 0)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static void AssertMethodDoesNotContain(string source, string methodSignature, string forbiddenText, string message)
    {
        int methodStart = source.IndexOf(methodSignature, StringComparison.Ordinal);
        if (methodStart < 0)
        {
            throw new InvalidOperationException($"{message} Method not found: {methodSignature}.");
        }
        int methodEnd = GetMethodEnd(source, methodStart + methodSignature.Length);
        if (source.IndexOf(forbiddenText, methodStart, methodEnd - methodStart, StringComparison.Ordinal) >= 0)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static string GetXamlElement(string source, string startText, string endText)
    {
        int start = source.IndexOf(startText, StringComparison.Ordinal);
        if (start < 0)
        {
            throw new InvalidOperationException($"XAML element not found: {startText}.");
        }
        int end = source.IndexOf(endText, start, StringComparison.Ordinal);
        if (end < 0)
        {
            throw new InvalidOperationException($"XAML element terminator not found: {startText}.");
        }
        return source[start..(end + endText.Length)];
    }

    private static int GetMethodEnd(string source, int searchStart)
    {
        int methodEnd = source.IndexOf("\n    public ", searchStart, StringComparison.Ordinal);
        if (methodEnd < 0)
        {
            methodEnd = source.IndexOf("\n    private ", searchStart, StringComparison.Ordinal);
        }
        if (methodEnd < 0)
        {
            methodEnd = source.IndexOf("\n    [", searchStart, StringComparison.Ordinal);
        }
        if (methodEnd < 0)
        {
            methodEnd = source.Length;
        }
        return methodEnd;
    }

    private static void AssertSetEqual(IEnumerable<string> expected, IReadOnlySet<string> actual, string message)
    {
        var expectedSet = expected.ToHashSet(StringComparer.Ordinal);
        if (!expectedSet.SetEquals(actual))
        {
            throw new InvalidOperationException($"{message} Expected: {string.Join(", ", expectedSet)}; actual: {string.Join(", ", actual)}.");
        }
    }

    private static void AssertThrows<TException>(Action action, string message)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException)
        {
            return;
        }

        throw new InvalidOperationException(message);
    }

    private static void AssertThrowsWithMessage(Action action, string expectedMessageSubstring, string message)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            Exception actual = ex;
            if (ex is TargetInvocationException targetInvocationException && targetInvocationException.InnerException is Exception innerException)
            {
                actual = innerException;
            }
            AssertContains(expectedMessageSubstring, actual.Message, message);
            return;
        }

        throw new InvalidOperationException(message);
    }

    private sealed class ThrowIfUsedHttpMessageHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            throw new InvalidOperationException("HTTP should not be called by this contract check.");
        }
    }

    private sealed class ContractServiceProvider(Type serviceType, object service) : IServiceProvider
    {
        public object? GetService(Type requestedType)
        {
            return requestedType == serviceType ? service : null;
        }
    }

    private sealed record InvalidLatestPackageCase(string Name, string Json);

    private sealed record ExpectedPackageFile(string Url, string Md5, long Size, long DecompressedSize);

    private sealed class HypergryphLatestGameJsonHandler(string json, string? expectedVersion = null) : HttpMessageHandler
    {
        public int RequestCount { get; private set; }

        public List<string> RequestVersions { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            if (request.Method != HttpMethod.Get
                || request.RequestUri?.Host != "launcher.hypergryph.com"
                || request.RequestUri.AbsolutePath != "/api/game/get_latest")
            {
                throw new InvalidOperationException($"Unexpected Hypergryph latest package request: {request.Method} {request.RequestUri}");
            }

            string version = GetQueryValue(request.RequestUri, "version");
            RequestVersions.Add(version);
            if (expectedVersion is not null)
            {
                AssertEqual(expectedVersion, version, "Hypergryph latest package request version query mismatch.");
            }

            var response = new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json"),
            };
            return Task.FromResult(response);
        }

        private static string GetQueryValue(Uri uri, string name)
        {
            string query = uri.Query.TrimStart('?');
            foreach (string pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                string[] parts = pair.Split('=', 2);
                string key = Uri.UnescapeDataString(parts[0].Replace("+", " "));
                if (key == name)
                {
                    string value = parts.Length > 1 ? parts[1] : "";
                    return Uri.UnescapeDataString(value.Replace("+", " "));
                }
            }
            return "";
        }
    }

    private sealed class HypergryphLauncherVisualAssetJsonHandler(
        string expectedHost,
        string expectedAppCode,
        string expectedChannel,
        string expectedSubChannel,
        string expectedLanguage,
        string expectedMd5,
        string expectedFileName) : HttpMessageHandler
    {
        public int RequestCount { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            return await CreateLauncherVisualAssetResponseAsync(
                request,
                cancellationToken,
                expectedHost,
                expectedAppCode,
                expectedChannel,
                expectedSubChannel,
                expectedLanguage,
                expectedMd5,
                expectedFileName);
        }
    }

    private sealed class EndfieldBackgroundJsonHandler(
        string expectedLauncherHost,
        string expectedAppCode,
        string expectedChannel,
        string expectedSubChannel,
        string expectedLanguage,
        string expectedMd5,
        string expectedFileName,
        string expectedOfficialVideoHost,
        string expectedOfficialVideoLanguage) : HttpMessageHandler
    {
        public int LauncherVisualAssetRequestCount { get; private set; }

        public int OfficialVideoRequestCount { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            if (request.Method == HttpMethod.Post)
            {
                LauncherVisualAssetRequestCount++;
                return await CreateLauncherVisualAssetResponseAsync(
                    request,
                    cancellationToken,
                    expectedLauncherHost,
                    expectedAppCode,
                    expectedChannel,
                    expectedSubChannel,
                    expectedLanguage,
                    expectedMd5,
                    expectedFileName);
            }

            OfficialVideoRequestCount++;
            return CreateOfficialVideoResponse(request, expectedOfficialVideoHost, expectedOfficialVideoLanguage);
        }
    }

    private static async Task<HttpResponseMessage> CreateLauncherVisualAssetResponseAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken,
        string expectedHost,
        string expectedAppCode,
        string expectedChannel,
        string expectedSubChannel,
        string expectedLanguage,
        string expectedMd5,
        string expectedFileName)
    {
        if (request.Method != HttpMethod.Post
            || request.RequestUri?.Host != expectedHost
            || request.RequestUri.AbsolutePath != "/api/proxy/web/batch_proxy")
        {
            throw new InvalidOperationException($"Unexpected Hypergryph launcher visual asset request: {request.Method} {request.RequestUri}");
        }

        string body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
        AssertContains(@"""kind"":""get_main_bg_image""", body, "Launcher visual asset request should include get_main_bg_image.");
        AssertContains($@"""appcode"":""{expectedAppCode}""", body, "Launcher visual asset request appcode mismatch.");
        AssertContains($@"""channel"":""{expectedChannel}""", body, "Launcher visual asset request channel mismatch.");
        AssertContains($@"""sub_channel"":""{expectedSubChannel}""", body, "Launcher visual asset request sub_channel mismatch.");
        AssertContains($@"""language"":""{expectedLanguage}""", body, "Launcher visual asset request language mismatch.");
        AssertContains(@"""platform"":""Windows""", body, "Launcher visual asset request platform mismatch.");
        AssertContains(@"""source"":""launcher""", body, "Launcher visual asset request source mismatch.");

        string json = $$"""
            {
              "proxy_rsps": [
                {
                  "kind": "get_main_bg_image",
                  "get_main_bg_image_rsp": {
                    "main_bg_image": {
                      "url": "https://launcher-static.example.invalid/assets/{{expectedFileName}}?auth_key=secret",
                      "md5": "{{expectedMd5}}",
                      "video_url": ""
                    }
                  }
                }
              ]
            }
            """;
        return new HttpResponseMessage(System.Net.HttpStatusCode.OK)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json"),
        };
    }

    private static HttpResponseMessage CreateOfficialVideoResponse(HttpRequestMessage request, string expectedHost, string expectedLanguage)
    {
        if (request.Method != HttpMethod.Get
            || request.RequestUri?.Host != expectedHost
            || request.RequestUri.AbsolutePath != "/api/content/info_video"
            || GetQueryValueFromQuery(request.RequestUri.Query, "lang") != expectedLanguage
            || GetQueryValueFromQuery(request.RequestUri.Query, "page") != "1"
            || GetQueryValueFromQuery(request.RequestUri.Query, "pageSize") != "10")
        {
            throw new InvalidOperationException($"Unexpected Gryphline official video request: {request.Method} {request.RequestUri}");
        }

        const string json = """
            {
              "code": 0,
              "msg": "",
              "data": {
                "list": [
                  {
                    "cid": "6400",
                    "name": "1.3PV",
                    "content": {
                      "cate": "VERSION",
                      "cover": {
                        "url": "https://web-static.hg-cdn.com/upload/image/20260525/version-cover.png",
                        "size": 1864613,
                        "width": 1280,
                        "height": 720
                      },
                      "title": "Version Trailer",
                      "video": "https://www.youtube.com/embed/example",
                      "preview": {
                        "url": "https://web-static.hg-cdn.com/upload/video/20260525/version-preview.mp4",
                        "size": 45034242,
                        "width": 1920,
                        "height": 1080,
                        "duration": 5.033333
                      },
                      "displayTime": "2026-05-22T07:43:54.285Z"
                    },
                    "sticky": false,
                    "status": 1
                  },
                  {
                    "cid": "7763",
                    "name": "Invalid cover",
                    "content": {
                      "cate": "CHARACTER",
                      "cover": {
                        "url": "javascript:alert(1)",
                        "size": 1258662,
                        "width": 1280,
                        "height": 720
                      },
                      "title": "Invalid Cover",
                      "preview": {
                        "url": "https://web-static.hg-cdn.com/upload/video/20260416/invalid-cover-preview.mp4",
                        "size": 34114843,
                        "width": 2340,
                        "height": 1080,
                        "duration": 14.25
                      }
                    },
                    "sticky": false,
                    "status": 1
                  },
                  {
                    "cid": "4176",
                    "name": "Disabled media",
                    "content": {
                      "cate": "VERSION",
                      "cover": {
                        "url": "https://web-static.hg-cdn.com/upload/image/20260411/disabled-cover.jpg",
                        "size": 445574,
                        "width": 1280,
                        "height": 720
                      },
                      "title": "Disabled Media",
                      "preview": {
                        "url": "https://web-static.hg-cdn.com/upload/video/20260411/disabled-preview.mp4",
                        "size": 19913823,
                        "width": 2340,
                        "height": 1080,
                        "duration": 8.166667
                      }
                    },
                    "sticky": false,
                    "status": 0
                  }
                ],
                "total": 3
              }
            }
            """;
        return new HttpResponseMessage(System.Net.HttpStatusCode.OK)
        {
            Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json"),
        };
    }

    private static string GetQueryValueFromQuery(string query, string name)
    {
        string prefix = $"{name}=";
        foreach (string item in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            if (item.StartsWith(prefix, StringComparison.Ordinal))
            {
                return Uri.UnescapeDataString(item[prefix.Length..]);
            }
        }
        return "";
    }

    private sealed class HypergryphLauncherContentJsonHandler(string expectedHost, string expectedAppCode, string expectedChannel, string expectedSubChannel, string expectedLanguage) : HttpMessageHandler
    {
        public int RequestCount { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            if (request.Method != HttpMethod.Post
                || request.RequestUri?.Host != expectedHost
                || request.RequestUri.AbsolutePath != "/api/proxy/web/batch_proxy")
            {
                throw new InvalidOperationException($"Unexpected Hypergryph launcher content request: {request.Method} {request.RequestUri}");
            }

            string body = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
            AssertContains(@"""kind"":""get_banner""", body, "Launcher feed request should include get_banner.");
            AssertContains(@"""kind"":""get_announcement""", body, "Launcher feed request should include get_announcement.");
            AssertContains($@"""appcode"":""{expectedAppCode}""", body, "Launcher feed request appcode mismatch.");
            AssertContains($@"""channel"":""{expectedChannel}""", body, "Launcher feed request channel mismatch.");
            AssertContains($@"""sub_channel"":""{expectedSubChannel}""", body, "Launcher feed request sub_channel mismatch.");
            AssertContains($@"""language"":""{expectedLanguage}""", body, "Launcher feed request language mismatch.");
            AssertContains(@"""platform"":""Windows""", body, "Launcher feed request platform mismatch.");
            AssertContains(@"""source"":""launcher""", body, "Launcher feed request source mismatch.");

            string siteBaseUrl = expectedHost == "launcher.gryphline.com"
                ? $"https://endfield.gryphline.com/{expectedLanguage}/news"
                : "https://endfield.hypergryph.com/news";
            string firstHeader = expectedHost == "launcher.gryphline.com" ? "Notices" : "公告";
            string secondHeader = expectedHost == "launcher.gryphline.com" ? "News" : "新闻";
            string json = $$"""
                {
                  "proxy_rsps": [
                    {
                      "kind": "get_banner",
                      "get_banner_rsp": {
                        "banners": [
                          {
                            "url": "https://launcher-static.example.invalid/launcher-banner.jpg",
                            "jump_url": "{{siteBaseUrl}}/banner",
                            "need_token": false
                          },
                          {
                            "url": "https://launcher-static.example.invalid/launcher-download-banner.jpg",
                            "jump_url": "https://d.gryphline.com/GRYPHLINK_v1.2.3.exe",
                            "need_token": false
                          },
                          {
                            "url": "javascript:alert(1)",
                            "jump_url": "{{siteBaseUrl}}/invalid-banner",
                            "need_token": false
                          }
                        ]
                      }
                    },
                    {
                      "kind": "get_announcement",
                      "get_announcement_rsp": {
                        "tabs": [
                          {
                            "tabName": "{{firstHeader}}",
                            "announcements": [
                              {
                                "content": "<b>Service Notice</b>",
                                "jump_url": "{{siteBaseUrl}}/notice",
                                "need_token": false,
                                "start_ts": 1779510600
                              },
                              {
                                "content": "Private Notice",
                                "jump_url": "starward://invalid",
                                "need_token": true,
                                "start_ts": 1779510600
                              },
                              {
                                "content": "Download Notice",
                                "jump_url": "https://github.com/hypergryph/example/releases/download/v1/game.zip",
                                "need_token": false,
                                "start_ts": 1779510600
                              }
                            ]
                          },
                          {
                            "tabName": "{{secondHeader}}",
                            "announcements": [
                              {
                                "content": "Development News",
                                "jump_url": "{{siteBaseUrl}}/news",
                                "need_token": false,
                                "start_ts": 1779508800
                              },
                              {
                                "content": "Store News",
                                "jump_url": "https://www.arknights.global/api/resource/game-download-link",
                                "need_token": false,
                                "start_ts": 1779508800
                              }
                            ]
                          }
                        ]
                      }
                    }
                  ]
                }
                """;
            var response = new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json"),
            };
            return response;
        }
    }

    private sealed class YostarOfficialNewsJsonHandler : HttpMessageHandler
    {
        public int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            if (request.Method != HttpMethod.Get
                || request.RequestUri?.Host != "www.arknights.global"
                || request.RequestUri.AbsolutePath != "/api/resource/news/list"
                || request.RequestUri.Query.Contains("index=1", StringComparison.Ordinal) is not true
                || request.RequestUri.Query.Contains("size=12", StringComparison.Ordinal) is not true
                || request.RequestUri.Query.Contains("type=latest", StringComparison.Ordinal) is not true)
            {
                throw new InvalidOperationException($"Unexpected Yostar official news request: {request.Method} {request.RequestUri}");
            }

            const string json = """
                {
                  "code": 0,
                  "message": "OK",
                  "data": {
                    "count": 4,
                    "rows": [
                      {
                        "id": 3001,
                        "title": "Official Event",
                        "type": "event",
                        "publishTime": 1779510600000,
                        "smallImage": "https://webusstatic.yo-star.com/arknights-us/arknights-us-website/news/event-small.jpg",
                        "bigImage": "https://webusstatic.yo-star.com/arknights-us/arknights-us-website/news/event-big.jpg",
                        "link": ""
                      },
                      {
                        "id": 3002,
                        "title": "Official News",
                        "type": "news",
                        "publishTime": 1779508800000,
                        "smallImage": "https://webusstatic.yo-star.com/arknights-us/arknights-us-website/news/news-small.jpg",
                        "bigImage": "",
                        "link": "https://play.google.com/store/apps/details?id=com.YoStarEN.Arknights"
                      },
                      {
                        "id": 3003,
                        "title": "Official Contest",
                        "type": "contest",
                        "publishTime": 1778644800000,
                        "smallImage": "",
                        "bigImage": "https://webusstatic.yo-star.com/arknights-us/arknights-us-website/news/contest-big.jpg",
                        "link": "https://arknights.global/news/3003"
                      },
                      {
                        "id": 3004,
                        "title": "Official Notice",
                        "type": "notice",
                        "publishTime": 1778558400000,
                        "smallImage": "",
                        "bigImage": "",
                        "link": ""
                      }
                    ]
                  }
                }
                """;
            var response = new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json"),
            };
            return Task.FromResult(response);
        }
    }

    private sealed class YostarOfficialVersionJsonHandler : HttpMessageHandler
    {
        public int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            if (request.Method != HttpMethod.Get
                || request.RequestUri?.Host != "www.arknights.global"
                || request.RequestUri.AbsolutePath != "/api/resource/version"
                || !string.IsNullOrEmpty(request.RequestUri.Query))
            {
                throw new InvalidOperationException($"Unexpected Yostar official version request: {request.Method} {request.RequestUri}");
            }

            const string json = """
                {
                  "code": 0,
                  "message": "OK",
                  "data": {
                    "image": "https://webusstatic.yo-star.com/web-cms-prod/upload/content/2026/05/30/version-poster.jpeg",
                    "video": "https://webusstatic.yo-star.com/web-cms-prod/upload/content/2026/05/30/version-video.mp4",
                    "versionName": "Test Version",
                    "imageM": "https://webusstatic.yo-star.com/web-cms-prod/upload/content/2026/05/30/version-mobile.jpeg",
                    "videoImage": "https://webusstatic.yo-star.com/web-cms-prod/upload/content/2026/05/30/version-preview.png",
                    "avatars": [
                      {
                        "name": "Amiya",
                        "image": "https://webusstatic.yo-star.com/web-cms-prod/upload/content/2026/05/30/avatar.png"
                      }
                    ]
                  }
                }
                """;
            var response = new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json"),
            };
            return Task.FromResult(response);
        }
    }

    private sealed class GryphlineOfficialVideoJsonHandler(string expectedHost = "endfield.gryphline.com", params string[] emptyLanguages) : HttpMessageHandler
    {
        public int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            if (request.Method != HttpMethod.Get
                || request.RequestUri?.Host != expectedHost
                || request.RequestUri.AbsolutePath != "/api/content/info_video"
                || GetQueryValue(request.RequestUri.Query, "page") != "1"
                || GetQueryValue(request.RequestUri.Query, "pageSize") != "10")
            {
                throw new InvalidOperationException($"Unexpected Gryphline official video request: {request.Method} {request.RequestUri}");
            }

            string language = GetQueryValue(request.RequestUri.Query, "lang");
            string json = emptyLanguages.Contains(language, StringComparer.Ordinal)
                ? """
                {
                  "code": 0,
                  "msg": "",
                  "data": {
                    "list": [],
                    "total": 0
                  }
                }
                """
                : """
                {
                  "code": 0,
                  "msg": "",
                  "data": {
                    "list": [
                      {
                        "cid": "6400",
                        "name": "1.3PV",
                        "content": {
                          "cate": "VERSION",
                          "cover": {
                            "url": "https://web-static.hg-cdn.com/upload/image/20260525/version-cover.png",
                            "size": 1864613,
                            "width": 1280,
                            "height": 720
                          },
                          "title": "Version Trailer",
                          "video": "https://www.youtube.com/embed/example",
                          "preview": {
                            "url": "https://web-static.hg-cdn.com/upload/video/20260525/version-preview.mp4",
                            "size": 45034242,
                            "width": 1920,
                            "height": 1080,
                            "duration": 5.033333
                          },
                          "displayTime": "2026-05-22T07:43:54.285Z"
                        },
                        "sticky": false,
                        "status": 1
                      },
                      {
                        "cid": "7763",
                        "name": "Invalid cover",
                        "content": {
                          "cate": "CHARACTER",
                          "cover": {
                            "url": "javascript:alert(1)",
                            "size": 1258662,
                            "width": 1280,
                            "height": 720
                          },
                          "title": "Invalid Cover",
                          "preview": {
                            "url": "https://web-static.hg-cdn.com/upload/video/20260416/invalid-cover-preview.mp4",
                            "size": 34114843,
                            "width": 2340,
                            "height": 1080,
                            "duration": 14.25
                          }
                        },
                        "sticky": false,
                        "status": 1
                      },
                      {
                        "cid": "4176",
                        "name": "Disabled media",
                        "content": {
                          "cate": "VERSION",
                          "cover": {
                            "url": "https://web-static.hg-cdn.com/upload/image/20260411/disabled-cover.jpg",
                            "size": 445574,
                            "width": 1280,
                            "height": 720
                          },
                          "title": "Disabled Media",
                          "preview": {
                            "url": "https://web-static.hg-cdn.com/upload/video/20260411/disabled-preview.mp4",
                            "size": 19913823,
                            "width": 2340,
                            "height": 1080,
                            "duration": 8.166667
                          }
                        },
                        "sticky": false,
                        "status": 0
                      }
                    ],
                    "total": 3
                  }
                }
                """;
            var response = new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json"),
            };
            return Task.FromResult(response);
        }

        private static string GetQueryValue(string query, string name)
        {
            string prefix = $"{name}=";
            foreach (string item in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                if (item.StartsWith(prefix, StringComparison.Ordinal))
                {
                    return Uri.UnescapeDataString(item[prefix.Length..]);
                }
            }
            return "";
        }
    }

    private sealed class GryphlineOfficialNewsJsonHandler(params string[] emptyLanguages) : HttpMessageHandler
    {
        public int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            if (request.Method != HttpMethod.Get
                || request.RequestUri?.Host != "web-news.gryphline.com"
                || request.RequestUri.AbsolutePath != "/api/bulletin"
                || request.RequestUri.Query.Contains("code=arknights_endfield_official", StringComparison.Ordinal) is not true
                || request.RequestUri.Query.Contains("tabs%5B%5D=notices", StringComparison.Ordinal) is not true
                || request.RequestUri.Query.Contains("tabs%5B%5D=news", StringComparison.Ordinal) is not true
                || request.RequestUri.Query.Contains("tabs%5B%5D=events", StringComparison.Ordinal) is not true)
            {
                throw new InvalidOperationException($"Unexpected Gryphline official news request: {request.Method} {request.RequestUri}");
            }

            string language = GetQueryValue(request.RequestUri.Query, "lang");
            string json = emptyLanguages.Contains(language, StringComparer.Ordinal)
                ? """
                {
                  "code": 0,
                  "msg": "",
                  "data": {
                    "list": [],
                    "current": 1,
                    "pageSize": 3,
                    "total": 0
                  }
                }
                """
                : """
                {
                  "code": 0,
                  "msg": "",
                  "data": {
                    "list": [
                      {
                        "cid": "6186",
                        "tab": "notices",
                        "title": "Service Notice",
                        "displayTime": 1779510600,
                        "cover": "https://web-static.hg-cdn.com/upload/image/20260522/notice.jpg",
                        "brief": "Notice"
                      },
                      {
                        "cid": "9577",
                        "tab": "news",
                        "title": "Development News",
                        "displayTime": 1779508800,
                        "cover": "https://web-static.hg-cdn.com/upload/image/20260521/news.jpg",
                        "brief": "News"
                      },
                      {
                        "cid": "7024",
                        "tab": "events",
                        "title": "Event Details",
                        "displayTime": 1778644800,
                        "cover": "javascript:alert(1)",
                        "brief": "Event"
                      }
                    ],
                    "current": 1,
                    "pageSize": 3,
                    "total": 3
                  }
                }
                """;
            var response = new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json"),
            };
            return Task.FromResult(response);
        }

        private static string GetQueryValue(string query, string name)
        {
            string prefix = $"{name}=";
            foreach (string item in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                if (item.StartsWith(prefix, StringComparison.Ordinal))
                {
                    return Uri.UnescapeDataString(item[prefix.Length..]);
                }
            }
            return "";
        }
    }

    private sealed class HypergryphOfficialNewsJsonHandler : HttpMessageHandler
    {
        public int RequestCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            if (request.Method != HttpMethod.Get
                || request.RequestUri?.Host != "web-news.hypergryph.com"
                || request.RequestUri.AbsolutePath != "/api/bulletin"
                || GetQueryValue(request.RequestUri.Query, "lang") != "zh-cn"
                || request.RequestUri.Query.Contains("code=endfield_web", StringComparison.Ordinal) is not true
                || request.RequestUri.Query.Contains("tabs%5B%5D=notices", StringComparison.Ordinal) is not true
                || request.RequestUri.Query.Contains("tabs%5B%5D=news", StringComparison.Ordinal) is not true
                || request.RequestUri.Query.Contains("tabs%5B%5D=events", StringComparison.Ordinal) is not true)
            {
                throw new InvalidOperationException($"Unexpected Hypergryph official news request: {request.Method} {request.RequestUri}");
            }

            const string json = """
                {
                  "code": 0,
                  "msg": "",
                  "data": {
                    "list": [
                      {
                        "cid": "0430",
                        "tab": "news",
                        "title": "Development Bulletin",
                        "displayTime": 1779508800,
                        "cover": "https://web.hycdn.cn/upload/image/20260522/news.jpg",
                        "brief": "News"
                      },
                      {
                        "cid": "9342",
                        "tab": "notices",
                        "title": "Service Notice",
                        "displayTime": 1778644800,
                        "cover": "https://web.hycdn.cn/upload/image/20260429/notice.jpg",
                        "brief": "Notice"
                      },
                      {
                        "cid": "3815",
                        "tab": "events",
                        "title": "Event Details",
                        "displayTime": 1777536000,
                        "cover": "javascript:alert(1)",
                        "brief": "Event"
                      }
                    ],
                    "current": 1,
                    "pageSize": 3,
                    "total": 3
                  }
                }
                """;
            var response = new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent(json, System.Text.Encoding.UTF8, "application/json"),
            };
            return Task.FromResult(response);
        }

        private static string GetQueryValue(string query, string name)
        {
            string prefix = $"{name}=";
            foreach (string item in query.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
            {
                if (item.StartsWith(prefix, StringComparison.Ordinal))
                {
                    return Uri.UnescapeDataString(item[prefix.Length..]);
                }
            }
            return "";
        }
    }
}

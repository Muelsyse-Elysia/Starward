// 文件说明：HypergryphGameRegistry Hypergryph 游戏静态注册表，集中管理已知游戏与已验证能力。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
namespace Starward.Core.Hypergryph;

public static class HypergryphGameRegistry
{

    private static readonly HypergryphGameDescriptor arknights_cn = new()
    {
        GameBiz = GameBiz.arknights_cn,
        LauncherIdentity = new()
        {
            AppCode = HypergryphClient.ArknightsAppCode,
            Channel = 1,
            SubChannel = 1,
            LauncherAppCode = HypergryphClient.HypergryphLauncherAppCode,
            LauncherSubChannel = 1,
        },
        LocalIdentity = new()
        {
            ExecutableName = "Arknights.exe",
            DefaultInstallFolderName = GameBiz.arknights_cn,
        },
        Capability = new()
        {
            PackageMetadata = true,
            PackageInstall = true,
            LauncherFeed = true,
            LauncherVisualAssets = true,
            AnnouncementWindow = true,
        },
    };


    private static readonly HypergryphGameDescriptor arknights_global = new()
    {
        GameBiz = GameBiz.arknights_global,
        Capability = new()
        {
            OfficialNewsFeed = true,
            OfficialVisualAssets = true,
        },
    };


    private static readonly HypergryphGameDescriptor arknights_bilibili = new()
    {
        GameBiz = GameBiz.arknights_bilibili,
        LauncherIdentity = new()
        {
            AppCode = HypergryphClient.ArknightsAppCode,
            Channel = 2,
            SubChannel = 2,
            LauncherAppCode = HypergryphClient.HypergryphLauncherAppCode,
            LauncherSubChannel = 1,
        },
        LocalIdentity = new()
        {
            ExecutableName = "Arknights.exe",
            DefaultInstallFolderName = GameBiz.arknights_bilibili,
        },
        Capability = new()
        {
            PackageMetadata = true,
            PackageInstall = true,
            AnnouncementWindow = true,
        },
    };


    private static readonly HypergryphGameDescriptor endfield_cn = new()
    {
        GameBiz = GameBiz.endfield_cn,
        LauncherIdentity = new()
        {
            AppCode = HypergryphClient.EndfieldCnAppCode,
            Channel = 1,
            SubChannel = 1,
            LauncherAppCode = HypergryphClient.HypergryphLauncherAppCode,
            LauncherSubChannel = 1,
        },
        LocalIdentity = new()
        {
            ExecutableName = "Endfield.exe",
            DefaultInstallFolderName = GameBiz.endfield_cn,
        },
        Capability = new()
        {
            PackageMetadata = true,
            PackageInstall = true,
            LauncherFeed = true,
            LauncherVisualAssets = true,
            OfficialNewsFeed = true,
            OfficialVisualAssets = true,
            AnnouncementWindow = true,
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
        LocalIdentity = new()
        {
            ExecutableName = "Endfield.exe",
            DefaultInstallFolderName = GameBiz.endfield_global,
        },
        Capability = new()
        {
            LauncherFeed = true,
            OfficialNewsFeed = true,
            OfficialVisualAssets = true,
        },
    };


    private static readonly HypergryphGameDescriptor endfield_bilibili = new()
    {
        GameBiz = GameBiz.endfield_bilibili,
        LauncherIdentity = new()
        {
            AppCode = HypergryphClient.EndfieldCnAppCode,
            Channel = 2,
            SubChannel = 2,
            LauncherAppCode = HypergryphClient.HypergryphLauncherAppCode,
            LauncherSubChannel = 1,
        },
        Capability = new()
        {
            LauncherVisualAssets = true,
            AnnouncementWindow = true,
        },
    };


    public static HypergryphGameDescriptor? FromGameBiz(GameBiz gameBiz)
    {
        return gameBiz.Value switch
        {
            GameBiz.arknights_cn => arknights_cn,
            GameBiz.arknights_global => arknights_global,
            GameBiz.arknights_bilibili => arknights_bilibili,
            GameBiz.endfield_cn => endfield_cn,
            GameBiz.endfield_global => endfield_global,
            GameBiz.endfield_bilibili => endfield_bilibili,
            _ => null,
        };
    }


    public static bool IsKnown(GameBiz gameBiz)
    {
        return FromGameBiz(gameBiz) is not null;
    }


    public static bool HasCapability(GameBiz gameBiz, HypergryphGameCapabilityKind capability)
    {
        HypergryphGameDescriptor? descriptor = FromGameBiz(gameBiz);
        if (descriptor is null)
        {
            return false;
        }
        bool hasLauncherIdentity = descriptor.LauncherIdentity is not null;
        return capability switch
        {
            HypergryphGameCapabilityKind.PackageMetadata => descriptor.Capability.PackageMetadata && hasLauncherIdentity,
            HypergryphGameCapabilityKind.PackageInstall => descriptor.Capability.PackageInstall && descriptor.Capability.PackageMetadata && hasLauncherIdentity,
            HypergryphGameCapabilityKind.LauncherFeed => descriptor.Capability.LauncherFeed && hasLauncherIdentity,
            HypergryphGameCapabilityKind.LauncherVisualAssets => descriptor.Capability.LauncherVisualAssets && hasLauncherIdentity,
            HypergryphGameCapabilityKind.OfficialNewsFeed => descriptor.Capability.OfficialNewsFeed,
            HypergryphGameCapabilityKind.OfficialVisualAssets => descriptor.Capability.OfficialVisualAssets,
            HypergryphGameCapabilityKind.Repair => descriptor.Capability.Repair && descriptor.Capability.PackageMetadata && hasLauncherIdentity,
            HypergryphGameCapabilityKind.Predownload => descriptor.Capability.Predownload && descriptor.Capability.PackageMetadata && hasLauncherIdentity,
            HypergryphGameCapabilityKind.AnnouncementRedDot => descriptor.Capability.AnnouncementRedDot && hasLauncherIdentity,
            HypergryphGameCapabilityKind.AnnouncementWindow => descriptor.Capability.AnnouncementWindow,
            _ => false,
        };
    }

}

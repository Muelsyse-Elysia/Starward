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
        },
    };


    private static readonly HypergryphGameDescriptor arknights_global = new()
    {
        GameBiz = GameBiz.arknights_global,
        Capability = new(),
    };


    private static readonly HypergryphGameDescriptor arknights_bilibili = new()
    {
        GameBiz = GameBiz.arknights_bilibili,
        Capability = new(),
    };


    private static readonly HypergryphGameDescriptor endfield_cn = new()
    {
        GameBiz = GameBiz.endfield_cn,
        Capability = new(),
    };


    private static readonly HypergryphGameDescriptor endfield_global = new()
    {
        GameBiz = GameBiz.endfield_global,
        Capability = new(),
    };


    private static readonly HypergryphGameDescriptor endfield_bilibili = new()
    {
        GameBiz = GameBiz.endfield_bilibili,
        Capability = new(),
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
        if (descriptor?.LauncherIdentity is null || !descriptor.Capability.Has(capability))
        {
            return false;
        }
        return capability switch
        {
            HypergryphGameCapabilityKind.PackageInstall => descriptor.Capability.PackageMetadata,
            _ => true,
        };
    }

}

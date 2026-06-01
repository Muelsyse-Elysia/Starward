// 文件说明：HypergryphGameId Hypergryph 游戏身份模型，隔离非 HoYoPlay 平台参数。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
namespace Starward.Core.Hypergryph;

public sealed class HypergryphGameId
{

    public GameBiz GameBiz { get; init; }

    public string AppCode { get; init; } = "";

    public string LauncherApiBaseUrl { get; init; } = HypergryphClient.HypergryphLauncherApiBaseUrl;

    public int Channel { get; init; }

    public int SubChannel { get; init; }

    public string? LauncherAppCode { get; init; }

    public int LauncherSubChannel { get; init; }


    public static HypergryphGameId? FromGameBiz(GameBiz gameBiz)
    {
        HypergryphGameDescriptor? descriptor = HypergryphGameRegistry.FromGameBiz(gameBiz);
        HypergryphLauncherIdentity? identity = descriptor?.LauncherIdentity;
        if (descriptor is null || identity is null)
        {
            return null;
        }
        return new()
        {
            GameBiz = descriptor.GameBiz,
            LauncherApiBaseUrl = identity.LauncherApiBaseUrl,
            AppCode = identity.AppCode,
            Channel = identity.Channel,
            SubChannel = identity.SubChannel,
            LauncherAppCode = identity.LauncherAppCode,
            LauncherSubChannel = identity.LauncherSubChannel,
        };
    }


    public static bool IsKnownGameBiz(GameBiz gameBiz)
    {
        return HypergryphGameRegistry.IsKnown(gameBiz);
    }


    public bool HasVerifiedPackageContract => HypergryphGameRegistry.HasCapability(GameBiz, HypergryphGameCapabilityKind.PackageInstall);

    public bool HasVerifiedPackageViewContract => HypergryphGameRegistry.HasCapability(GameBiz, HypergryphGameCapabilityKind.PackageMetadata);

    public bool HasVerifiedRepairContract => HypergryphGameRegistry.HasCapability(GameBiz, HypergryphGameCapabilityKind.Repair);

    public bool HasVerifiedPredownloadContract => HypergryphGameRegistry.HasCapability(GameBiz, HypergryphGameCapabilityKind.Predownload);

}

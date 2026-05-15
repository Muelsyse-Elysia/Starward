// 文件说明：HypergryphGameId Hypergryph 游戏身份模型，隔离非 HoYoPlay 平台参数。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
namespace Starward.Core.Hypergryph;

public sealed class HypergryphGameId
{

    public GameBiz GameBiz { get; init; }

    public string AppCode { get; init; } = "";

    public int Channel { get; init; }

    public int SubChannel { get; init; }

    public string? LauncherAppCode { get; init; }

    public int LauncherSubChannel { get; init; }


    public static HypergryphGameId? FromGameBiz(GameBiz gameBiz)
    {
        return gameBiz.Value switch
        {
            GameBiz.arknights_cn => new()
            {
                GameBiz = GameBiz.arknights_cn,
                AppCode = HypergryphClient.ArknightsAppCode,
                Channel = 1,
                SubChannel = 1,
                LauncherAppCode = HypergryphClient.HypergryphLauncherAppCode,
                LauncherSubChannel = 1,
            },
            _ => null,
        };
    }


    public static bool IsKnownGameBiz(GameBiz gameBiz)
    {
        return gameBiz.Value switch
        {
            GameBiz.arknights_cn or GameBiz.arknights_global or GameBiz.arknights_bilibili => true,
            GameBiz.endfield_cn or GameBiz.endfield_global or GameBiz.endfield_bilibili => true,
            _ => false,
        };
    }


    public bool HasVerifiedPackageContract => GameBiz.Value is GameBiz.arknights_cn;

    public bool HasVerifiedPackageViewContract => GameBiz.Value is GameBiz.arknights_cn;

    public bool HasVerifiedRepairContract => false;

    public bool HasVerifiedPredownloadContract => false;

}

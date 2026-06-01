// 文件说明：GameBizDisplay 属于 Features 功能模块，承担该模块的界面、模型或业务辅助职责。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Core;
using Starward.Core.Hypergryph;
using Starward.Core.HoYoPlay;
using System.Collections.Generic;
using System.Linq;


namespace Starward.Features.GameSelector;

public class GameBizDisplay
{

    private const string PlaceholderImage = "ms-appx:///Assets/Image/Transparent.png";

    private const string ArknightsThumbnail = "ms-appx:///Assets/Image/thumbnail_arknights.jpg";

    private const string EndfieldThumbnail = "ms-appx:///Assets/Image/thumbnail_endfield.jpg";

    private const string ArknightsIcon = "ms-appx:///Assets/Image/icon_arknights.jpg";

    private const string EndfieldIcon = "ms-appx:///Assets/Image/icon_endfield.jpg";


    public GameInfo? GameInfo { get; set; }


    public GameBiz GameBiz { get; set; }


    public string ThumbnailUrl => GameInfo?.Display?.Thumbnail?.Url ?? GameBizToThumbnail(GameBiz);


    public string LogoUrl => GameInfo?.Display?.Logo?.Url ?? PlaceholderImage;


    public string IconUrl => GameInfo?.Display?.Icon?.Url ?? GameBizToIcon(GameBiz);


    public string GameName => GameInfo?.Display?.Name ?? GameBiz.ToGameName();


    public bool ShowNameFallback => string.IsNullOrWhiteSpace(GameInfo?.Display?.Logo?.Url);


    public List<GameBizIcon> Servers { get; set; } = new();


    private static string GameBizToThumbnail(GameBiz gameBiz)
    {
        return gameBiz.Game switch
        {
            GameBiz.arknights => ArknightsThumbnail,
            GameBiz.endfield when HypergryphGameRegistry.IsKnown(gameBiz) => EndfieldThumbnail,
            _ => PlaceholderImage,
        };
    }


    private static string GameBizToIcon(GameBiz gameBiz)
    {
        return gameBiz.Game switch
        {
            GameBiz.arknights => ArknightsIcon,
            GameBiz.endfield when HypergryphGameRegistry.IsKnown(gameBiz) => EndfieldIcon,
            _ => PlaceholderImage,
        };
    }

}

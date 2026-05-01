using Starward.Core;
using Starward.Core.HoYoPlay;
using System.Collections.Generic;
using System.Linq;


namespace Starward.Features.GameSelector;

public class GameBizDisplay
{

    private const string PlaceholderImage = "ms-appx:///Assets/Image/Transparent.png";


    public GameInfo? GameInfo { get; set; }


    public GameBiz GameBiz { get; set; }


    public string ThumbnailUrl => GameInfo?.Display?.Thumbnail?.Url ?? PlaceholderImage;


    public string LogoUrl => GameInfo?.Display?.Logo?.Url ?? PlaceholderImage;


    public string IconUrl => GameInfo?.Display?.Icon?.Url ?? Servers.FirstOrDefault()?.GameIcon ?? PlaceholderImage;


    public string GameName => GameInfo?.Display?.Name ?? GameBiz.ToGameName();


    public bool ShowNameFallback => string.IsNullOrWhiteSpace(GameInfo?.Display?.Logo?.Url);


    public List<GameBizIcon> Servers { get; set; } = new();

}

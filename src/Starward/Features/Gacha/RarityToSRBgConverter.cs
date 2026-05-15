// 文件说明：RarityToSRBgConverter 转换器，用于 JSON 序列化或 XAML 绑定中的类型/显示值转换。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Microsoft.UI.Xaml.Data;
using System;

namespace Starward.Features.Gacha;

internal partial class RarityToSRBgConverter : IValueConverter
{

    private const string Rarity1Background = "ms-appx:///Assets/Image/FrameIconRarity01.png";
    private const string Rarity2Background = "ms-appx:///Assets/Image/FrameIconRarity02.png";
    private const string Rarity3Background = "ms-appx:///Assets/Image/FrameIconRarity03.png";
    private const string Rarity4Background = "ms-appx:///Assets/Image/FrameIconRarity04.png";
    private const string Rarity5Background = "ms-appx:///Assets/Image/FrameIconRarity05.png";
    private const string TransparentBackground = "ms-appx:///Assets/Image/Transparent.png";

    public object Convert(object value, Type targetType, object parameter, string language)
    {
        return (int)value switch
        {
            1 => Rarity1Background,
            2 => Rarity2Background,
            3 => Rarity3Background,
            4 => Rarity4Background,
            5 => Rarity5Background,
            _ => TransparentBackground,
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
    {
        throw new NotImplementedException();
    }

}

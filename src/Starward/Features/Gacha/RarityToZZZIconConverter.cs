// 文件说明：RarityToZZZIconConverter 转换器，用于 JSON 序列化或 XAML 绑定中的类型/显示值转换。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Microsoft.UI.Xaml.Data;
using System;

namespace Starward.Features.Gacha;

internal partial class RarityToZZZIconConverter : IValueConverter
{

    private const string Rarity2Background = "ms-appx:///Assets/Image/B_Level_S.png";
    private const string Rarity3Background = "ms-appx:///Assets/Image/A_Level_S.png";
    private const string Rarity4Background = "ms-appx:///Assets/Image/S_Level_S.png";
    private const string TransparentBackground = "ms-appx:///Assets/Image/Transparent.png";


    public object Convert(object value, Type targetType, object parameter, string language)
    {
        return (int)value switch
        {
            2 => Rarity2Background,
            3 => Rarity3Background,
            4 => Rarity4Background,
            _ => TransparentBackground,
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
    {
        throw new NotImplementedException();
    }
}

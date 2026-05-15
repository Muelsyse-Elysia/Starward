// 文件说明：ZZZRarityToIconConverter 转换器，用于 JSON 序列化或 XAML 绑定中的类型/显示值转换。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media.Imaging;
using System;

namespace Starward.Features.GameRecord.ZZZ;

internal partial class ZZZRarityToIconConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        var img = value switch
        {
            "S+" => "ms-appx:///Assets/Image/rating-s_plus.c6cbdc49.png",
            "S" => "ms-appx:///Assets/Image/S_Level_S.png",
            "A" => "ms-appx:///Assets/Image/A_Level_S.png",
            "B" => "ms-appx:///Assets/Image/B_Level_S.png",
            _ => "ms-appx:///Assets/Image/Transparent.png",
        };
        return new BitmapImage(new Uri(img));
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
    {
        throw new NotImplementedException();
    }
}

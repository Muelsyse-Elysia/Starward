// 文件说明：SimulatedUniverseWorldIconConverter 转换器，用于 JSON 序列化或 XAML 绑定中的类型/显示值转换。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Microsoft.UI.Xaml.Data;
using System;

namespace Starward.Features.GameRecord.StarRail;

internal partial class SimulatedUniverseWorldIconConverter : IValueConverter
{

    public object Convert(object value, Type targetType, object parameter, string language)
    {
        return $"ms-appx:///Assets/Image/PicRoguePlanetM{(int)value}.png";
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
    {
        throw new NotImplementedException();
    }

}

// 文件说明：SimulatedUniverseRomanNumberConverter 转换器，用于 JSON 序列化或 XAML 绑定中的类型/显示值转换。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Microsoft.UI.Xaml.Data;
using System;

namespace Starward.Features.GameRecord.StarRail;

internal partial class SimulatedUniverseRomanNumberConverter : IValueConverter
{

    public object Convert(object value, Type targetType, object parameter, string language)
    {
        return (int)value switch
        {
            1 => "Ⅰ",
            2 => "Ⅱ",
            3 => "Ⅲ",
            4 => "Ⅳ",
            5 => "Ⅴ",
            6 => "Ⅵ",
            7 => "Ⅶ",
            8 => "Ⅷ",
            9 => "Ⅸ",
            10 => "Ⅹ",
            _ => "",
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
    {
        throw new NotImplementedException();
    }

}
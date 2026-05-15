// 文件说明：SelfQueryStatsNumberConverter 转换器，用于 JSON 序列化或 XAML 绑定中的类型/显示值转换。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using System;

namespace Starward.Features.SelfQuery;

internal partial class SelfQueryStatsNumberConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        long num = (long)value;
        if (num > 0)
        {
            return $"+{num}";
        }
        if (num < 0)
        {
            return num.ToString();
        }
        return "-";
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
    {
        throw new NotImplementedException();
    }
}



internal partial class SelfQueryStatsNumberBrushConverter : IValueConverter
{

    private static Brush? GreenBrush = App.Current.Resources["SystemFillColorSuccessBrush"] as Brush;
    private static Brush? RedBrush = App.Current.Resources["SystemFillColorCriticalBrush"] as Brush;
    private static Brush? DefaultBrush = App.Current.Resources["TextFillColorSecondaryBrush"] as Brush;

    public object Convert(object value, Type targetType, object parameter, string language)
    {
        long num = (long)value;
        if (num > 0)
        {
            return GreenBrush!;
        }
        if (num < 0)
        {
            return RedBrush!;
        }
        return DefaultBrush!;
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
    {
        throw new NotImplementedException();
    }
}

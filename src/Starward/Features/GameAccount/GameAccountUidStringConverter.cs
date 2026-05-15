// 文件说明：GameAccountUidStringConverter 转换器，用于 JSON 序列化或 XAML 绑定中的类型/显示值转换。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Microsoft.UI.Xaml.Data;
using System;


namespace Starward.Features.GameAccount;

public partial class GameAccountUidStringConverter : IValueConverter
{

    public object Convert(object value, Type targetType, object parameter, string language)
    {
        return value switch
        {
            long uid when uid > 0 => uid.ToString(),
            _ => string.Empty
        };
    }


    public object ConvertBack(object value, Type targetType, object parameter, string language)
    {
        if (long.TryParse(value as string, out long uid))
        {
            return uid;
        }
        else
        {
            return 0L;
        }
    }

}
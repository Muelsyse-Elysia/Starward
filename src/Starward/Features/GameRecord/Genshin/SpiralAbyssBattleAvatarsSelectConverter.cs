// 文件说明：SpiralAbyssBattleAvatarsSelectConverter 转换器，用于 JSON 序列化或 XAML 绑定中的类型/显示值转换。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Microsoft.UI.Xaml.Data;
using Starward.Core.GameRecord.Genshin.SpiralAbyss;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Starward.Features.GameRecord.Genshin;

public partial class SpiralAbyssBattleAvatarsSelectConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
    {
        if (value is SpiralAbyssLevel level)
        {
            if (parameter is "1")
            {
                if (level.Battles?.Count > 1)
                {
                    return level.Battles[1].Avatars;
                }
            }
            else
            {
                return level.Battles?.FirstOrDefault()?.Avatars!;
            }
        }
        if (value is IList<SpiralAbyssBattle> battles)
        {
            if (parameter is "1")
            {
                if (battles.Count > 1)
                {
                    return battles[1].Avatars;
                }
            }
            else
            {
                return battles.FirstOrDefault()?.Avatars!;
            }
        }
        return null!;
    }

    public object ConvertBack(object value, Type targetType, object parameter, string language)
    {
        throw new NotImplementedException();
    }
}

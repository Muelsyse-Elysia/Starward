// 文件说明：EnumExtension 源文件，属于 Starward.Core 项目的一部分。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.ComponentModel;
using System.Reflection;

namespace Starward.Core;

public static class EnumExtension
{

    public static string ToDescription(this Enum @enum)
    {
        var text = @enum.ToString();
        var attr = @enum.GetType().GetField(text)?.GetCustomAttribute<DescriptionAttribute>();
        if (attr != null)
        {
            return attr.Description;
        }
        else
        {
            return text;
        }
    }

}

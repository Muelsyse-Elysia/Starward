// 文件说明：AudioLanguage 源文件，属于 Starward.Core 项目的一部分。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.ComponentModel;

namespace Starward.Core;

[Flags]
public enum AudioLanguage
{

    None = 0,

    [Description("zh-cn")]
    Chinese = 1,

    [Description("en-us")]
    English = 2,

    [Description("ja-jp")]
    Japanese = 4,

    [Description("ko-kr")]
    Korean = 8,

    All = Chinese | English | Japanese | Korean,

}

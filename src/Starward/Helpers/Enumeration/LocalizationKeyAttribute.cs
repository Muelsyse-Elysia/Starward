// 文件说明：LocalizationKeyAttribute 源文件，属于 Starward 项目的一部分。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System;


namespace Starward.Helpers.Enumeration;


/// <summary>
/// 与本地化语言的 Key 相关联
/// </summary>
[AttributeUsage(AttributeTargets.All)]
public class LocalizationKeyAttribute : Attribute
{
    public string Key { get; set; }

    public LocalizationKeyAttribute(string key)
    {
        Key = key;
    }
}
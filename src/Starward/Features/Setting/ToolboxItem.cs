// 文件说明：ToolboxItem 数据项模型，表示列表、记录或接口响应中的单个条目。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using CommunityToolkit.Mvvm.ComponentModel;


namespace Starward.Features.Setting;

public class ToolboxItem : ObservableObject
{


    public string? Icon { get; set; }


    public string? Image { get; set; }


    public string Name { get; set => SetProperty(ref field, value); }


    public string Description { get; set => SetProperty(ref field, value); }


    public string Tag { get; set; }


    public string NameResourceKey { get; set; }


    public string DescriptionResourceKey { get; set; }



    public void UpdateLanguage()
    {
        Name = Lang.ResourceManager.GetString(NameResourceKey) ?? Name;
        Description = Lang.ResourceManager.GetString(DescriptionResourceKey) ?? Description;
    }



    public ToolboxItem(string? icon, string? image, string tag, string nameResourceKey, string descriptionResourceKey)
    {
        Icon = icon;
        Image = image;
        Tag = tag;
        NameResourceKey = nameResourceKey;
        DescriptionResourceKey = descriptionResourceKey;
        UpdateLanguage();
    }



}
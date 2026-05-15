// 文件说明：ScreenshotFolder 属于 Features 功能模块，承担该模块的界面、模型或业务辅助职责。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
namespace Starward.Features.Screenshot;

public class ScreenshotFolder
{

    public string Folder { get; set; }

    public bool Default { get; set; }

    public bool InGame { get; set; }

    public bool CanRemove => !(InGame || Default);


    public ScreenshotFolder(string folder)
    {
        Folder = folder;
    }

}
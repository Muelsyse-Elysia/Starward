// 文件说明：ScreenshotFolderResolver 集中解析截图备份目录名称和已验证的游戏内截图相对路径。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Core;
using System.IO;

namespace Starward.Features.Screenshot;

internal static class ScreenshotFolderResolver
{

    public static string? GetExecutableFolderName(string? exeFileName)
    {
        if (string.IsNullOrWhiteSpace(exeFileName))
        {
            return null;
        }

        string folderName = Path.GetFileNameWithoutExtension(exeFileName);
        return string.IsNullOrWhiteSpace(folderName) ? null : folderName;
    }


    public static string GetFallbackFolderName(GameBiz gameBiz)
    {
        return gameBiz.Value;
    }


    public static string GetBackupFolderName(GameBiz gameBiz, string? exeFileName)
    {
        return GetExecutableFolderName(exeFileName) ?? GetFallbackFolderName(gameBiz);
    }


    public static string? GetKnownInGameScreenshotRelativePath(GameBiz gameBiz)
    {
        return gameBiz.Game switch
        {
            GameBiz.hk4e => "ScreenShot",
            GameBiz.hkrpg => @"StarRail_Data\ScreenShots",
            GameBiz.bh3 => "ScreenShot",
            GameBiz.nap => "ScreenShot",
            _ => null,
        };
    }

}

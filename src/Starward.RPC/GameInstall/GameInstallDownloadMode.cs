// 文件说明：GameInstallDownloadMode RPC 游戏安装模块文件，参与安装、更新、校验、解压或进度同步。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System;

namespace Starward.RPC.GameInstall;

[Flags]
public enum GameInstallDownloadMode
{

    Undefined = 0,

    SingleFile = 1,

    CompressedPackage = 2,

    Chunk = 4,

    Patch = 8,

}

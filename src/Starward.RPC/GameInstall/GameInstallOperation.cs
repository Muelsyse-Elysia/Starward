// 文件说明：GameInstallOperation RPC 游戏安装模块文件，参与安装、更新、校验、解压或进度同步。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
namespace Starward.RPC.GameInstall;

public enum GameInstallOperation
{

    None = 0,


    Install = 1,


    Predownload = 2,


    Update = 3,


    Repair = 4,


    Uninstall = 5,
}
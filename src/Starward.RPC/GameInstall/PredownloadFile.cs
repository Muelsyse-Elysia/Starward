// 文件说明：PredownloadFile RPC 游戏安装模块文件，参与安装、更新、校验、解压或进度同步。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
namespace Starward.RPC.GameInstall;

internal class PredownloadFile
{

    public string FullPath { get; set; }

    public string Url { get; set; }

    public long Size { get; set; }

    public string MD5 { get; set; }

}



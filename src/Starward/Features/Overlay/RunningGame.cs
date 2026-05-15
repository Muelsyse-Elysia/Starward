// 文件说明：RunningGame 属于 Features 功能模块，承担该模块的界面、模型或业务辅助职责。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Core;
using System.Diagnostics;
using Vanara.PInvoke;

namespace Starward.Features.Overlay;

public class RunningGame
{

    public GameBiz GameBiz { get; set; }

    public Process Process { get; set; }

    public int Pid { get; set; }

    public string Name { get; set; }

    public nint WindowHandle
    {
        get
        {
            if (!User32.IsWindow(field) || !User32.IsWindowVisible(field))
            {
                Process.Refresh();
                field = Process.MainWindowHandle;
            }
            return field;
        }
        set { field = value; }
    }


    public User32.HWINEVENTHOOK WinEventHook { get; set; }



    public RunningGame(GameBiz gameBiz, Process process)
    {
        GameBiz = gameBiz;
        Process = process;
        Pid = process.Id;
        Name = process.ProcessName;
        WindowHandle = process.MainWindowHandle;
    }




}

// 文件说明：GameState 状态枚举或状态模型，用于描述该流程当前所处阶段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
namespace Starward.Features.GameLauncher;

public enum GameState
{

    None = 0,


    StartGame = 1,


    GameIsRunning = 2,


    InstallGame = 3,


    UpdateGame = 4,


    UpdatePlugin = 5,


    Installing = 6,


    ResumeDownload = 7,


    ComingSoon = 8,


    LocateGame = 9,


    ConfigureLaunch = 10,

}

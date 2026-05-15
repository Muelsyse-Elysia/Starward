// 文件说明：GameConfigIni 属于 Features 功能模块，承担该模块的界面、模型或业务辅助职责。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Microsoft.Extensions.Configuration;
using Starward.Core;
using System;

namespace Starward.Features.GameLauncher;

public class GameConfigIni
{

    [ConfigurationKeyName("channel")]
    public int Channel { get; set; }


    [ConfigurationKeyName("sub_channel")]
    public int SubChannel { get; set; }


    [ConfigurationKeyName("cps")]
    public string Cps { get; set; }


    [ConfigurationKeyName("game_version")]
    public Version? GameVersion { get; set; }


    [ConfigurationKeyName("sdk_version")]
    public Version? SdkVersion { get; set; }


    [ConfigurationKeyName("game_biz")]
    public GameBiz GameBiz { get; set; }


    [ConfigurationKeyName("uapc")]
    public string Uapc { get; set; }


    [ConfigurationKeyName("downloading_mode")]
    public string DownloadingMode { get; set; }

}
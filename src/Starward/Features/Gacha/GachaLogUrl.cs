// 文件说明：GachaLogUrl 属于 Features 功能模块，承担该模块的界面、模型或业务辅助职责。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Core;
using System;

namespace Starward.Features.Gacha;

public class GachaLogUrl
{

    public GachaLogUrl() { }


    public GachaLogUrl(GameBiz gameBiz, long uid, string url)
    {
        GameBiz = gameBiz;
        Uid = uid;
        Url = url;
        Time = DateTime.Now;
    }


    public GameBiz GameBiz { get; set; }


    public long Uid { get; set; }


    public string Url { get; set; }


    public DateTime Time { get; set; }


}

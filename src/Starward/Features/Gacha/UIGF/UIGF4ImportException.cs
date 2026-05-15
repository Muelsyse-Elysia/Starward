// 文件说明：UIGF4ImportException 属于 Features 功能模块，承担该模块的界面、模型或业务辅助职责。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Core;
using System;

namespace Starward.Features.Gacha.UIGF;

public class UIGF4ImportException : Exception
{

    public GameBiz Game { get; set; }

    public long Uid { get; set; }


    public UIGF4ImportException(GameBiz game, long uid, string message) : base(message)
    {
        Game = game;
        Uid = uid;
    }


}
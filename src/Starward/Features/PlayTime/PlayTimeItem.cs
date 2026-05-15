// 文件说明：PlayTimeItem 数据项模型，表示列表、记录或接口响应中的单个条目。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Core;

namespace Starward.Features.PlayTime;

public class PlayTimeItem
{


    public long TimeStamp { get; set; }


    public GameBiz GameBiz { get; set; }


    public int Pid { get; set; }


    public PlayTimeState State { get; set; }


    public long CursorPos { get; set; }


    public string? Message { get; set; }


}

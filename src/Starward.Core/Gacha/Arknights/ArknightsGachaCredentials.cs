// 文件说明：ArknightsGachaCredentials 抽卡记录相关模型或逻辑，服务抽卡历史拉取、解析与展示。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
namespace Starward.Core.Gacha.Arknights;

public class ArknightsGachaCredentials
{

    public GameBiz GameBiz { get; set; } = Starward.Core.GameBiz.arknights_cn;


    public long Uid { get; set; }


    public string AccountToken { get; set; } = "";


    public string RoleToken { get; set; } = "";


    public string? Cookie { get; set; }

}

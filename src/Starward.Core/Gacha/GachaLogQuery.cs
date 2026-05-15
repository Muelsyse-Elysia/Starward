// 文件说明：GachaLogQuery 抽卡记录相关模型或逻辑，服务抽卡历史拉取、解析与展示。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Core.Gacha.ZZZ;

namespace Starward.Core.Gacha;

public struct GachaLogQuery
{

    public IGachaType GachaType { get; set; }

    public int Page { get; set; }

    public long EndId { get; set; }

    public int Size { get; set; }



    public GachaLogQuery(IGachaType gachaType, int page, int size, long endId)
    {
        GachaType = gachaType;
        Page = page;
        Size = size;
        EndId = endId;
    }


    public override string ToString()
    {
        if (GachaType is ZZZGachaType)
        {
            return $"real_gacha_type={GachaType}&page={Page}&size={Size}&end_id={EndId}";
        }
        else
        {
            return $"gacha_type={GachaType}&page={Page}&size={Size}&end_id={EndId}";
        }
    }


}



public struct BeyondGachaLogQuery
{

    public int GachaType { get; set; }

    public int Page { get; set; }

    public long EndId { get; set; }

    public int Size { get; set; }



    public BeyondGachaLogQuery(int gachaType, int page, int size, long endId)
    {
        GachaType = gachaType;
        Page = page;
        Size = size;
        EndId = endId;
    }


    public override string ToString()
    {
        return $"gacha_type={GachaType}&page={Page}&size={Size}&end_id={EndId}";
    }


}

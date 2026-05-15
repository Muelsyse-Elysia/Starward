// 文件说明：ChallengePeakRecordMob 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
namespace Starward.Core.GameRecord.StarRail.ChallengePeak;

public class ChallengePeakRecordMob
{
    public ChallengePeakRecordMob(ChallengePeakMobInfo mobInfo, ChallengePeakMobRecord? mobRecord)
    {
        MobInfo = mobInfo;
        MobRecord = mobRecord;
    }

    public ChallengePeakMobInfo MobInfo { get; set; }

    public ChallengePeakMobRecord? MobRecord { get; set; }


    public bool HasChallengeRecord => MobRecord?.HasChallengeRecord ?? false;

}

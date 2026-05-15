// 文件说明：TravelersDiaryDetail 战绩接口数据模型，映射对应游戏玩法的 API 响应字段。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.GameRecord.Genshin.TravelersDiary;

/// <summary>
/// 旅行札记收入记录详细信息
/// </summary>
public class TravelersDiaryDetail : TravelersDiaryBase, IJsonOnDeserialized
{

    [JsonPropertyName("page")]
    public int Page { get; set; }


    [JsonPropertyName("list")]
    public List<TravelersDiaryAwardItem> List { get; set; }


    /// <summary>
    /// 反序列化后<see cref="TravelersDiaryAwardItem.Type"/>没有赋值
    /// </summary>
    public void OnDeserialized()
    {
        if (List?.Count > 0)
        {
            var year = List[0].Time.Year;
            var month = List[0].Time.Month;
            foreach (var item in List)
            {
                item.Uid = Uid;
                item.Year = year;
                item.Month = month;
            }
        }
    }
}

// 文件说明：ArknightsGachaCategory 抽卡记录相关模型或逻辑，服务抽卡历史拉取、解析与展示。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.Gacha.Arknights;

public class ArknightsGachaCategory
{

    [JsonPropertyName("id")]
    public string Id { get; set; } = "";


    [JsonPropertyName("name")]
    public string Name { get; set; } = "";


    [JsonIgnore]
    public int Value => int.TryParse(Id, out int value) ? value : GetStableCategoryValue(Id);


    private static int GetStableCategoryValue(string value)
    {
        unchecked
        {
            uint hash = 2166136261;
            foreach (char ch in value)
            {
                hash ^= ch;
                hash *= 16777619;
            }
            int result = (int)(hash & 0x7FFFFFFF);
            return result == 0 ? 1 : result;
        }
    }

}

// 文件说明：ArknightsGachaHistoryResult 结果模型，封装接口调用或业务处理后的返回数据。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;
using System.Text.Json;

namespace Starward.Core.Gacha.Arknights;

public class ArknightsGachaHistoryResult
{

    [JsonPropertyName("list")]
    public List<ArknightsGachaHistoryItem> List { get; set; } = [];


    [JsonPropertyName("hasMore")]
    [JsonConverter(typeof(ArknightsNullableBoolJsonConverter))]
    public bool? HasMore { get; set; }


    [JsonPropertyName("has_more")]
    [JsonConverter(typeof(ArknightsNullableBoolJsonConverter))]
    public bool? HasMoreSnakeCase { get; set; }


    public bool ShouldFetchNextPage(int pageSize)
    {
        return HasMore ?? HasMoreSnakeCase ?? List.Count >= pageSize;
    }

}


public class ArknightsGachaHistoryItem
{

    [JsonPropertyName("poolName")]
    public string PoolName { get; set; } = "";


    [JsonPropertyName("charName")]
    public string CharName { get; set; } = "";


    [JsonPropertyName("rarity")]
    public int? Rarity { get; set; }


    [JsonPropertyName("isNew")]
    [JsonConverter(typeof(ArknightsNullableBoolJsonConverter))]
    public bool? IsNew { get; set; }


    [JsonPropertyName("pos")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public long? Position { get; set; }


    [JsonPropertyName("gachaTs")]
    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public long? GachaTs { get; set; }

}


internal class ArknightsNullableBoolJsonConverter : JsonConverter<bool?>
{

    public override bool? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType switch
        {
            JsonTokenType.True => true,
            JsonTokenType.False => false,
            JsonTokenType.Null => null,
            JsonTokenType.Number when reader.TryGetInt32(out int value) => value != 0,
            JsonTokenType.String => ParseString(reader.GetString()),
            _ => null,
        };
    }


    public override void Write(Utf8JsonWriter writer, bool? value, JsonSerializerOptions options)
    {
        if (value.HasValue)
        {
            writer.WriteBooleanValue(value.Value);
        }
        else
        {
            writer.WriteNullValue();
        }
    }


    private static bool? ParseString(string? value)
    {
        if (bool.TryParse(value, out bool result))
        {
            return result;
        }
        if (int.TryParse(value, out int number))
        {
            return number != 0;
        }
        return null;
    }

}

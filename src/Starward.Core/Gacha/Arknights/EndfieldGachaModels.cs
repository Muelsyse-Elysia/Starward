using System.Text.Json;
using System.Text.Json.Serialization;

namespace Starward.Core.Gacha.Arknights;

public class EndfieldGachaCredentials
{

    public GameBiz GameBiz { get; set; } = Starward.Core.GameBiz.endfield_cn;


    public long Uid { get; set; }


    public string U8Token { get; set; } = "";


    public string ServerId { get; set; } = "1";

}


public class EndfieldRoleInfo
{

    [JsonPropertyName("uid")]
    public string? Uid { get; set; }


    [JsonPropertyName("roles")]
    public List<EndfieldRoleItem> Roles { get; set; } = [];

}


public class EndfieldRoleItem
{

    [JsonPropertyName("roleId")]
    public string? RoleId { get; set; }


    [JsonPropertyName("nickname")]
    public string? Nickname { get; set; }


    [JsonPropertyName("nickName")]
    public string? NickName { get; set; }


    [JsonPropertyName("serverId")]
    public string? ServerId { get; set; }


    [JsonPropertyName("serverName")]
    public string? ServerName { get; set; }

}


public class EndfieldGachaResult<T>
{

    [JsonPropertyName("list")]
    public List<T> List { get; set; } = [];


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


public class EndfieldCharacterGachaItem
{

    [JsonPropertyName("charId")]
    public string? CharId { get; set; }


    [JsonPropertyName("charName")]
    public string? CharName { get; set; }


    [JsonPropertyName("gachaTs")]
    [JsonConverter(typeof(EndfieldStringJsonConverter))]
    public string? GachaTs { get; set; }


    [JsonPropertyName("isFree")]
    [JsonConverter(typeof(ArknightsNullableBoolJsonConverter))]
    public bool? IsFree { get; set; }


    [JsonPropertyName("isNew")]
    [JsonConverter(typeof(ArknightsNullableBoolJsonConverter))]
    public bool? IsNew { get; set; }


    [JsonPropertyName("poolId")]
    public string? PoolId { get; set; }


    [JsonPropertyName("poolName")]
    public string? PoolName { get; set; }


    [JsonPropertyName("rarity")]
    public int? Rarity { get; set; }


    [JsonPropertyName("seqId")]
    [JsonConverter(typeof(EndfieldStringJsonConverter))]
    public string? SeqId { get; set; }

}


public class EndfieldWeaponPool
{

    [JsonPropertyName("poolId")]
    public string? PoolId { get; set; }


    [JsonPropertyName("poolName")]
    public string? PoolName { get; set; }

}


public class EndfieldWeaponGachaItem
{

    [JsonPropertyName("poolId")]
    public string? PoolId { get; set; }


    [JsonPropertyName("poolName")]
    public string? PoolName { get; set; }


    [JsonPropertyName("weaponId")]
    public string? WeaponId { get; set; }


    [JsonPropertyName("weaponName")]
    public string? WeaponName { get; set; }


    [JsonPropertyName("weaponType")]
    public string? WeaponType { get; set; }


    [JsonPropertyName("rarity")]
    public int? Rarity { get; set; }


    [JsonPropertyName("isNew")]
    [JsonConverter(typeof(ArknightsNullableBoolJsonConverter))]
    public bool? IsNew { get; set; }


    [JsonPropertyName("gachaTs")]
    [JsonConverter(typeof(EndfieldStringJsonConverter))]
    public string? GachaTs { get; set; }


    [JsonPropertyName("seqId")]
    [JsonConverter(typeof(EndfieldStringJsonConverter))]
    public string? SeqId { get; set; }

}


internal class EndfieldStringJsonConverter : JsonConverter<string?>
{

    public override string? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType switch
        {
            JsonTokenType.String => reader.GetString(),
            JsonTokenType.Number when reader.TryGetInt64(out long value) => value.ToString(),
            JsonTokenType.Number => reader.GetDecimal().ToString(System.Globalization.CultureInfo.InvariantCulture),
            JsonTokenType.True => bool.TrueString,
            JsonTokenType.False => bool.FalseString,
            JsonTokenType.Null => null,
            _ => null,
        };
    }


    public override void Write(Utf8JsonWriter writer, string? value, JsonSerializerOptions options)
    {
        if (value is null)
        {
            writer.WriteNullValue();
        }
        else
        {
            writer.WriteStringValue(value);
        }
    }

}

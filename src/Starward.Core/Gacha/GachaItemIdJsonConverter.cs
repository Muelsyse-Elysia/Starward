// 文件说明：GachaItemIdJsonConverter 转换器，用于 JSON 序列化或 XAML 绑定中的类型/显示值转换。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Starward.Core.Gacha;

internal class GachaItemIdJsonConverter : JsonConverter<int>
{
    public override int Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType is JsonTokenType.Number)
        {
            return reader.GetInt32();
        }
        if ((reader.TokenType is JsonTokenType.String))
        {
            var str = reader.GetString();
            if (int.TryParse(str, out var id))
            {
                return id;
            }
        }
        return 0;
    }

    public override void Write(Utf8JsonWriter writer, int value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}

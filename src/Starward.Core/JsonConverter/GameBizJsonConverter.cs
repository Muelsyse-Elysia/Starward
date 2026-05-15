// 文件说明：GameBizJsonConverter 转换器，用于 JSON 序列化或 XAML 绑定中的类型/显示值转换。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Starward.Core.JsonConverter;

public class GameBizJsonConverter : JsonConverter<GameBiz>
{
    public override GameBiz Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return new GameBiz(reader.GetString());
    }

    public override void Write(Utf8JsonWriter writer, GameBiz value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.Value);
    }
}

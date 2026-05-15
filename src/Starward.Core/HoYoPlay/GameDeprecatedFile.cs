// 文件说明：GameDeprecatedFile HoYoPlay 元数据模型或客户端逻辑，描述游戏、资源、包体或启动器内容。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System.Text.Json.Serialization;

namespace Starward.Core.HoYoPlay;


/// <summary>
/// 需要删除的文件
/// </summary>
public class GameDeprecatedFileConfig
{

    [JsonPropertyName("game")]
    public GameId GameId { get; set; }


    [JsonPropertyName("deprecated_files")]
    public List<GameDeprecatedFile> DeprecatedFiles { get; set; }

}

public class GameDeprecatedFile
{
    [JsonPropertyName("name")]
    public string Name { get; set; }
}
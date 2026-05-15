// 文件说明：GachaLogExportFile 属于 Features 功能模块，承担该模块的界面、模型或业务辅助职责。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Starward.Core.Gacha;
using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Starward.Features.Gacha;

internal class GachaLogExportFile<T> where T : GachaLogItem
{


    public GachaLogExportFile(int uid, List<T> list)
    {
        var time = DateTimeOffset.Now;
        Info = new WarpRecordExportInfo
        {
            Uid = uid.ToString(),
            ExportTime = time.ToString("yyyy-MM-dd HH:mm:ss"),
            ExportTimestamp = time.ToUnixTimeSeconds().ToString(),
            Count = list.Count.ToString(),
        };
        List = list;
    }



    public class WarpRecordExportInfo
    {
        [JsonPropertyName("uid")]
        public string Uid { get; set; }

        [JsonPropertyName("export_time")]
        public string ExportTime { get; set; }

        [JsonPropertyName("export_timestamp")]
        public string ExportTimestamp { get; set; }

        [JsonPropertyName("export_app")]
        public string ExportApp { get; set; } = "Starward";

        [JsonPropertyName("export_app_version")]
        public string ExportAppVersion { get; set; } = AppConfig.AppVersion ?? "";

        [JsonPropertyName("count")]
        public string Count { get; set; }
    }


    [JsonPropertyName("info")]
    public WarpRecordExportInfo Info { get; set; }


    [JsonPropertyName("list")]
    public List<T> List { get; set; }


}

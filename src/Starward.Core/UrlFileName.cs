// 文件说明：URL 文件名辅助方法，统一从下载地址中提取本地显示/缓存文件名。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System;
using System.IO;

namespace Starward.Core;

public static class UrlFileName
{

    public static string GetFromUrlPath(string url)
    {
        if (Uri.TryCreate(url, UriKind.Absolute, out Uri? uri))
        {
            string fileName = Path.GetFileName(uri.LocalPath);
            if (!string.IsNullOrWhiteSpace(fileName))
            {
                return fileName;
            }
        }

        int queryOrFragment = url.IndexOfAny(['?', '#']);
        string path = queryOrFragment >= 0 ? url[..queryOrFragment] : url;
        return Path.GetFileName(path);
    }

}

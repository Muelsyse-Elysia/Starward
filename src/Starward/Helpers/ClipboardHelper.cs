// 文件说明：ClipboardHelper 辅助类，集中封装可复用的底层操作或格式处理。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using System;
using System.Threading.Tasks;
using Windows.ApplicationModel.DataTransfer;
using Windows.Storage;
using Windows.Storage.Streams;

namespace Starward.Helpers;

internal static class ClipboardHelper
{

    public static void SetText(string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            var data = new DataPackage
            {
                RequestedOperation = DataPackageOperation.Copy
            };
            data.SetText(value);
            Clipboard.SetContent(data);
        }
    }


    public static void SetBitmap(IRandomAccessStream stream)
    {
        var value = RandomAccessStreamReference.CreateFromStream(stream);
        var data = new DataPackage
        {
            RequestedOperation = DataPackageOperation.Copy
        };
        data.SetBitmap(value);
        Clipboard.SetContent(data);
    }


    public static void SetBitmap(IStorageFile file)
    {
        var value = RandomAccessStreamReference.CreateFromFile(file);
        var data = new DataPackage
        {
            RequestedOperation = DataPackageOperation.Copy
        };
        data.SetBitmap(value);
        Clipboard.SetContent(data);
    }


    public static void SetBitmap(Uri uri)
    {
        var value = RandomAccessStreamReference.CreateFromUri(uri);
        var data = new DataPackage
        {
            RequestedOperation = DataPackageOperation.Copy
        };
        data.SetBitmap(value);
        Clipboard.SetContent(data);
    }



    public static void SetStorageItems(DataPackageOperation operation, params IStorageItem[] items)
    {
        var data = new DataPackage
        {
            RequestedOperation = operation,
        };
        data.SetStorageItems(items);
        Clipboard.SetContent(data);
    }



    public static async Task<string?> GetTextAsync()
    {
        var data = Clipboard.GetContent();
        if (data.Contains(StandardDataFormats.Text))
        {
            return await data.GetTextAsync();
        }
        else
        {
            return null;
        }
    }


}

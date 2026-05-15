// 文件说明：ImageInfo 信息模型，承载接口返回或界面展示所需的结构化数据。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Microsoft.Graphics.Canvas;
using Starward.Codec.ICC;
using System;

namespace Starward.Features.Codec;

internal class ImageInfo : IDisposable
{

    public CanvasBitmap CanvasBitmap { get; set; }

    public bool HDR { get; set; }

    public ColorPrimaries ColorPrimaries { get; set; }

    public byte[]? IccData { get; set; }



    private bool disposedValue;

    protected virtual void Dispose(bool disposing)
    {
        if (!disposedValue)
        {
            if (disposing)
            {
            }
            CanvasBitmap.Dispose();
            disposedValue = true;
        }
    }

    public void Dispose()
    {
        Dispose(disposing: true);
        GC.SuppressFinalize(this);
    }

}
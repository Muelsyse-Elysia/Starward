// 文件说明：ScrollViewerExtensions 属于 Features 功能模块，承担该模块的界面、模型或业务辅助职责。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Microsoft.UI.Xaml.Controls;
using System;
using WinRT;
using WinRT.Interop;

namespace Starward.Features.Screenshot;


/// <summary>
/// 用于在 ScrollViewer 的缩放率大于 1 时忽略鼠标滚轮操作
/// </summary>
public static class ScrollViewerExtensions
{

    private static readonly Guid IScrollViewerPrivateGuid = new Guid("7cc9bcb8-947e-582a-ae91-6a76597477c9");


    public static bool GetArePointerWheelEventsIgnored(this ScrollViewer scrollViewer)
    {
        IObjectReference iScrollViewerPrivate = ((IWinRTObject)scrollViewer).NativeObject.As<IUnknownVftbl>(IScrollViewerPrivateGuid);
        return get_ArePointerWheelEventsIgnored(iScrollViewerPrivate);
    }

    public static unsafe void SetArePointerWheelEventsIgnored(this ScrollViewer scrollViewer, bool value)
    {
        IObjectReference iScrollViewerPrivate = ((IWinRTObject)scrollViewer).NativeObject.As<IUnknownVftbl>(IScrollViewerPrivateGuid);
        set_ArePointerWheelEventsIgnored(iScrollViewerPrivate, value);
    }

    private static unsafe bool get_ArePointerWheelEventsIgnored(IObjectReference _obj)
    {
        IntPtr thisPtr = _obj.ThisPtr;
        byte b = 0;
        ExceptionHelpers.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<IntPtr, byte*, int>)(*(IntPtr*)(*(IntPtr*)(void*)thisPtr + 7 * (nint)sizeof(delegate* unmanaged[Stdcall]<IntPtr, byte*, int>))))(thisPtr, &b));
        return b != 0;
    }

    private static unsafe void set_ArePointerWheelEventsIgnored(IObjectReference _obj, bool value)
    {
        IntPtr thisPtr = _obj.ThisPtr;
        ExceptionHelpers.ThrowExceptionForHR(((delegate* unmanaged[Stdcall]<IntPtr, byte, int>)(*(IntPtr*)(*(IntPtr*)(void*)thisPtr + 8 * (nint)sizeof(delegate* unmanaged[Stdcall]<IntPtr, byte, int>))))(thisPtr, value ? ((byte)1) : ((byte)0)));
    }

}

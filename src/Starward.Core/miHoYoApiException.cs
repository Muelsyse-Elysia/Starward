// 文件说明：miHoYoApiException 源文件，属于 Starward.Core 项目的一部分。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
namespace Starward.Core;

public class miHoYoApiException : Exception
{

    public int ReturnCode { get; init; }


    public miHoYoApiException(int returnCode, string? message) : base($"{message} ({returnCode})")
    {
        ReturnCode = returnCode;
    }

}

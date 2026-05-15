// 文件说明：AvatarRankHelper 辅助类，集中封装可复用的底层操作或格式处理。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using Microsoft.UI.Xaml;

namespace Starward.Features.GameRecord;

public static class AvatarRankHelper
{
    public static Visibility RankToVisibility(int rank)
    {
        return rank > 0 ? Visibility.Visible : Visibility.Collapsed;
    }

}

// 文件说明：PageBase 源文件，属于 Starward 项目的一部分。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Navigation;
using Starward.Core;
using Starward.Core.HoYoPlay;

namespace Starward.Frameworks;

[INotifyPropertyChanged]
public abstract partial class PageBase : Page
{


    public GameId? CurrentGameId { get; protected set => SetProperty(ref field, value); }


    public GameBiz CurrentGameBiz { get; protected set => SetProperty(ref field, value); }



    public PageBase()
    {
        Loaded += PageEx_Loaded;
        Unloaded += PageEx_Unloaded;
    }



    private void PageEx_Loaded(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        OnLoaded();
    }


    private void PageEx_Unloaded(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        Loaded -= PageEx_Loaded;
        Unloaded -= PageEx_Unloaded;
        OnUnloaded();
    }



    protected override void OnNavigatedTo(NavigationEventArgs e)
    {
        if (e.Parameter is GameId id)
        {
            CurrentGameBiz = id.GameBiz;
            CurrentGameId = GameId.NormalizeHoYoPlayGameId(id);
        }
        else if (e.Parameter is GameBiz biz)
        {
            CurrentGameBiz = biz;
            CurrentGameId = GameId.FromGameBiz(biz);
        }
    }



    protected virtual void OnLoaded()
    {

    }



    protected virtual void OnUnloaded()
    {

    }


}

// 文件说明：MainWindowCloseDialog 对话框的代码后置，负责弹窗数据绑定、确认/取消和校验逻辑。
// 注意：此注释仅用于帮助理解代码，不改变程序行为。
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml.Controls;
using Starward.Helpers.Enumeration;
using System.ComponentModel;


namespace Starward.Features.ViewHost;

[INotifyPropertyChanged]
public sealed partial class MainWindowCloseDialog : ContentDialog
{


    public MainWindowCloseDialog()
    {
        this.InitializeComponent();
    }



    public EnumItemsSource<MainWindowCloseOption> MainWindowCloseOption
    {
        get;
        set => SetProperty(ref field, value);
    } = new(ViewHost.MainWindowCloseOption.Hide);



}

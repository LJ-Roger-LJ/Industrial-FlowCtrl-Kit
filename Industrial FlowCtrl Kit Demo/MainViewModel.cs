using CommunityToolkit.Mvvm.ComponentModel;
using Industrial_FlowCtrl_Kit.Core;

namespace Industrial_FlowCtrl_Kit_Demo
{
    public partial class MainViewModel : ObservableObject
    {
        [ObservableProperty]
        private FlowDocument _document = new();
    }
}

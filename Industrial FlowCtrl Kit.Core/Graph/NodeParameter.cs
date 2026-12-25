using CommunityToolkit.Mvvm.ComponentModel;

namespace Industrial_FlowCtrl_Kit.Core
{
    /// <summary>
    /// 节点上的可序列化参数。计算表达式、PLC 地址、写入值以后都放在这里。
    /// </summary>
    public partial class NodeParameter : ObservableObject
    {
        public Guid Id { get; init; } = Guid.NewGuid();

        [ObservableProperty]
        private string _key = "";

        [ObservableProperty]
        private string? _value;
    }
}

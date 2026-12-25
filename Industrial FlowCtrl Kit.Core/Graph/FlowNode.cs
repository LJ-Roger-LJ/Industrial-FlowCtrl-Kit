using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Industrial_FlowCtrl_Kit.Core
{
    public partial class FlowNode : ObservableObject
    {
        public Guid Id { get; init; }

        public FlowNodeKind Kind { get; init; }

        [ObservableProperty]
        private string _title = "";

        [ObservableProperty]
        private double _x;

        [ObservableProperty]
        private double _y;

        [ObservableProperty]
        private double _width;

        [ObservableProperty]
        private double _height;

        /// <summary>
        /// 以后挂执行动作，例如 math、plc.write、condition。设计器本阶段不编辑它。
        /// </summary>
        [ObservableProperty]
        private string _activityKind = "";

        public ObservableCollection<FlowPort> Ports { get; } = new();

        public ObservableCollection<NodeParameter> Parameters { get; } = new();
    }
}

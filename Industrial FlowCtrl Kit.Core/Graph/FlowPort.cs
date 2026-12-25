using CommunityToolkit.Mvvm.ComponentModel;

namespace Industrial_FlowCtrl_Kit.Core
{
    public partial class FlowPort : ObservableObject
    {
        public Guid Id { get; init; }

        public Guid NodeId { get; init; }

        public PortDirection Direction { get; init; }

        public PortRole Role { get; init; }

        [ObservableProperty]
        private int _maxLinks = 1;
    }
}

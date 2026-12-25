using CommunityToolkit.Mvvm.ComponentModel;

namespace Industrial_FlowCtrl_Kit.Core
{
    public partial class FlowLink : ObservableObject
    {
        public Guid Id { get; init; }

        public Guid SourceNodeId { get; init; }

        public Guid SourcePortId { get; init; }

        public Guid TargetNodeId { get; init; }

        public Guid TargetPortId { get; init; }
    }
}

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Industrial_FlowCtrl_Kit.Core
{
    public partial class FlowDocument : ObservableObject
    {
        public ObservableCollection<FlowNode> Nodes { get; } = new();

        public ObservableCollection<FlowLink> Links { get; } = new();

        [ObservableProperty]
        private FlowNode? _selectedNode;

        [ObservableProperty]
        private FlowLink? _selectedLink;

        partial void OnSelectedNodeChanged(FlowNode? value)
        {
            if (value != null && SelectedLink != null)
            {
                SelectedLink = null;
            }
        }

        partial void OnSelectedLinkChanged(FlowLink? value)
        {
            if (value != null && SelectedNode != null)
            {
                SelectedNode = null;
            }
        }

        public FlowNode AddNode(FlowNodeKind kind, double centerX, double centerY)
        {
            var node = FlowNodeFactory.Create(kind, centerX, centerY);
            Nodes.Add(node);
            SelectedNode = node;
            return node;
        }

        public FlowNode? FindNode(Guid id)
        {
            return Nodes.FirstOrDefault(node => node.Id == id);
        }

        public bool TryConnect(FlowPort source, FlowPort target)
        {
            if (source.Direction != PortDirection.Output || target.Direction != PortDirection.Input)
            {
                return false;
            }

            if (source.NodeId == target.NodeId)
            {
                return false;
            }

            if (Links.Any(link => link.SourceNodeId == source.NodeId && link.TargetNodeId == target.NodeId))
            {
                return false;
            }

            if (Links.Count(link => link.SourcePortId == source.Id) >= source.MaxLinks)
            {
                return false;
            }

            if (Links.Count(link => link.TargetPortId == target.Id) >= target.MaxLinks)
            {
                return false;
            }

            Links.Add(CreateLink(source, target));
            return true;
        }

        public bool ConnectReplacing(FlowPort source, FlowPort target)
        {
            if (source.Direction != PortDirection.Output || target.Direction != PortDirection.Input)
            {
                return false;
            }

            if (source.NodeId == target.NodeId)
            {
                return false;
            }

            var sourceIsStart = FindNode(source.NodeId)?.Kind == FlowNodeKind.Start;
            for (var i = Links.Count - 1; i >= 0; i--)
            {
                var link = Links[i];
                var sameDirection = link.SourceNodeId == source.NodeId && link.TargetNodeId == target.NodeId;
                var replacesStartOutput = sourceIsStart && link.SourceNodeId == source.NodeId;
                if (!sameDirection && !replacesStartOutput)
                {
                    continue;
                }

                if (SelectedLink == link)
                {
                    SelectedLink = null;
                }

                Links.RemoveAt(i);
            }

            Links.Add(CreateLink(source, target));
            return true;
        }

        private static FlowLink CreateLink(FlowPort source, FlowPort target)
        {
            return new FlowLink
            {
                Id = Guid.NewGuid(),
                SourceNodeId = source.NodeId,
                SourcePortId = source.Id,
                TargetNodeId = target.NodeId,
                TargetPortId = target.Id
            };
        }

        public void RemoveNode(FlowNode node)
        {
            var portIds = node.Ports.Select(port => port.Id).ToHashSet();
            for (var i = Links.Count - 1; i >= 0; i--)
            {
                var link = Links[i];
                if (link.SourceNodeId == node.Id
                    || link.TargetNodeId == node.Id
                    || portIds.Contains(link.SourcePortId)
                    || portIds.Contains(link.TargetPortId))
                {
                    if (SelectedLink == link)
                    {
                        SelectedLink = null;
                    }

                    Links.RemoveAt(i);
                }
            }

            if (SelectedNode == node)
            {
                SelectedNode = null;
            }

            Nodes.Remove(node);
        }

        public void RemoveLink(FlowLink link)
        {
            if (SelectedLink == link)
            {
                SelectedLink = null;
            }

            Links.Remove(link);
        }

        public void DeleteSelection()
        {
            if (SelectedNode is { } node)
            {
                RemoveNode(node);
            }
            else if (SelectedLink is { } link)
            {
                RemoveLink(link);
            }
        }
    }
}

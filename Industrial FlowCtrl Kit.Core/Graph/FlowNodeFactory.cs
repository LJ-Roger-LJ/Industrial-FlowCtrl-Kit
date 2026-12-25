namespace Industrial_FlowCtrl_Kit.Core
{
    public static class FlowNodeFactory
    {
        public static FlowNode Create(FlowNodeKind kind, double centerX, double centerY)
        {
            var (width, height) = kind switch
            {
                FlowNodeKind.Start => (72d, 72d),
                FlowNodeKind.End => (72d, 72d),
                FlowNodeKind.Process => (148d, 64d),
                FlowNodeKind.Decision => (150d, 96d),
                _ => throw new ArgumentOutOfRangeException(nameof(kind))
            };

            var node = new FlowNode
            {
                Id = Guid.NewGuid(),
                Kind = kind,
                Title = "",
                Width = width,
                Height = height,
                X = centerX - width / 2,
                Y = centerY - height / 2
            };

            foreach (var port in CreatePorts(node.Id, kind))
            {
                node.Ports.Add(port);
            }

            return node;
        }

        private static IEnumerable<FlowPort> CreatePorts(Guid nodeId, FlowNodeKind kind)
        {
            switch (kind)
            {
                case FlowNodeKind.Start:
                    yield return CreatePort(nodeId, PortDirection.Output, PortRole.Default, 1);
                    break;
                case FlowNodeKind.End:
                    yield return CreatePort(nodeId, PortDirection.Input, PortRole.Default);
                    break;
                case FlowNodeKind.Process:
                    yield return CreatePort(nodeId, PortDirection.Input, PortRole.Default);
                    yield return CreatePort(nodeId, PortDirection.Output, PortRole.Default);
                    break;
                case FlowNodeKind.Decision:
                    yield return CreatePort(nodeId, PortDirection.Input, PortRole.Default);
                    yield return CreatePort(nodeId, PortDirection.Output, PortRole.True);
                    yield return CreatePort(nodeId, PortDirection.Output, PortRole.False);
                    break;
            }
        }

        private static FlowPort CreatePort(Guid nodeId, PortDirection direction, PortRole role, int maxLinks = int.MaxValue)
        {
            return new FlowPort
            {
                Id = Guid.NewGuid(),
                NodeId = nodeId,
                Direction = direction,
                Role = role,
                MaxLinks = maxLinks
            };
        }
    }
}

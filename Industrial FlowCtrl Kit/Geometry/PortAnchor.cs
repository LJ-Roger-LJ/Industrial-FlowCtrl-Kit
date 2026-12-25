using Industrial_FlowCtrl_Kit.Core;
using System.Windows;

namespace Industrial_FlowCtrl_Kit
{
    public static class PortAnchor
    {
        public static Point GetLocal(FlowNode node, FlowPort port)
        {
            if (port.Direction == PortDirection.Input)
            {
                return new Point(node.Width / 2, 0);
            }

            if (node.Kind == FlowNodeKind.Decision)
            {
                if (port.Role == PortRole.True)
                {
                    return new Point(node.Width * 0.75, node.Height * 0.75);
                }

                if (port.Role == PortRole.False)
                {
                    return new Point(node.Width * 0.25, node.Height * 0.75);
                }
            }

            return new Point(node.Width / 2, node.Height);
        }

        public static Point GetCanvas(FlowNode node, FlowPort port)
        {
            var local = GetLocal(node, port);
            return new Point(node.X + local.X, node.Y + local.Y);
        }
    }
}

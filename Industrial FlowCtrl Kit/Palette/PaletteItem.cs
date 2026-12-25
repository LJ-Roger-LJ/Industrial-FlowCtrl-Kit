using Industrial_FlowCtrl_Kit.Core;

namespace Industrial_FlowCtrl_Kit
{
    public sealed class PaletteItem
    {
        public PaletteItem(FlowNodeKind kind, string title, double iconWidth, double iconHeight)
        {
            Kind = kind;
            Title = title;
            IconWidth = iconWidth;
            IconHeight = iconHeight;
        }

        public FlowNodeKind Kind { get; }

        public string Title { get; }

        public double IconWidth { get; }

        public double IconHeight { get; }
    }
}

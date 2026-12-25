using System.Windows;
using System.Windows.Media;
using Industrial_FlowCtrl_Kit.Core;

namespace Industrial_FlowCtrl_Kit
{
    public class FlowNodeChrome : FrameworkElement
    {
        private static readonly Brush StartFill = Freeze(Color.FromRgb(231, 246, 236));
        private static readonly Brush EndFill = Freeze(Color.FromRgb(253, 236, 236));
        private static readonly Brush ProcessFill = Freeze(Colors.White);
        private static readonly Brush DecisionFill = Freeze(Color.FromRgb(255, 248, 232));
        private static readonly Pen StartPen = CreatePen(Color.FromRgb(46, 125, 50), 1.6);
        private static readonly Pen EndPen = CreatePen(Color.FromRgb(198, 40, 40), 1.6);
        private static readonly Pen ProcessPen = CreatePen(Color.FromRgb(60, 68, 84), 1.6);
        private static readonly Pen DecisionPen = CreatePen(Color.FromRgb(196, 123, 0), 1.6);
        private static readonly Pen SelectedPen = CreatePen(Color.FromRgb(21, 101, 192), 2.4);
        private static readonly Pen IconPen = CreatePen(Color.FromRgb(90, 90, 90), 1.5);

        public static readonly DependencyProperty KindProperty = DependencyProperty.Register(
            nameof(Kind),
            typeof(FlowNodeKind),
            typeof(FlowNodeChrome),
            new FrameworkPropertyMetadata(FlowNodeKind.Process, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty IsSelectedProperty = DependencyProperty.Register(
            nameof(IsSelected),
            typeof(bool),
            typeof(FlowNodeChrome),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty OutlineOnlyProperty = DependencyProperty.Register(
            nameof(OutlineOnly),
            typeof(bool),
            typeof(FlowNodeChrome),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.AffectsRender));

        public FlowNodeChrome()
        {
            SnapsToDevicePixels = true;
            IsHitTestVisible = false;
        }

        public FlowNodeKind Kind
        {
            get => (FlowNodeKind)GetValue(KindProperty);
            set => SetValue(KindProperty, value);
        }

        public bool IsSelected
        {
            get => (bool)GetValue(IsSelectedProperty);
            set => SetValue(IsSelectedProperty, value);
        }

        public bool OutlineOnly
        {
            get => (bool)GetValue(OutlineOnlyProperty);
            set => SetValue(OutlineOnlyProperty, value);
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            var width = ActualWidth;
            var height = ActualHeight;
            if (width <= 1 || height <= 1)
            {
                return;
            }

            var outlineOnly = OutlineOnly;
            var pen = outlineOnly ? IconPen : IsSelected ? SelectedPen : PenFor(Kind);
            var bounds = new Rect(0.8, 0.8, Math.Max(0, width - 1.6), Math.Max(0, height - 1.6));
            switch (Kind)
            {
                case FlowNodeKind.Start:
                    drawingContext.DrawEllipse(outlineOnly ? null : StartFill, pen, new Point(width / 2, height / 2), width / 2 - 1, height / 2 - 1);
                    break;
                case FlowNodeKind.End:
                    drawingContext.DrawEllipse(outlineOnly ? null : EndFill, pen, new Point(width / 2, height / 2), width / 2 - 1, height / 2 - 1);
                    drawingContext.DrawEllipse(null, pen, new Point(width / 2, height / 2), Math.Max(1, width / 2 - 7), Math.Max(1, height / 2 - 7));
                    break;
                case FlowNodeKind.Decision:
                    drawingContext.DrawGeometry(outlineOnly ? null : DecisionFill, pen, CreateDiamond(width, height));
                    break;
                default:
                    drawingContext.DrawRoundedRectangle(outlineOnly ? null : ProcessFill, pen, bounds, 8, 8);
                    break;
            }
        }

        private static StreamGeometry CreateDiamond(double width, double height)
        {
            var geometry = new StreamGeometry();
            using (var context = geometry.Open())
            {
                context.BeginFigure(new Point(width / 2, 0.8), true, true);
                context.LineTo(new Point(width - 0.8, height / 2), true, true);
                context.LineTo(new Point(width / 2, height - 0.8), true, true);
                context.LineTo(new Point(0.8, height / 2), true, true);
            }

            geometry.Freeze();
            return geometry;
        }

        private static Pen PenFor(FlowNodeKind kind)
        {
            return kind switch
            {
                FlowNodeKind.Start => StartPen,
                FlowNodeKind.End => EndPen,
                FlowNodeKind.Decision => DecisionPen,
                _ => ProcessPen
            };
        }

        private static Brush Freeze(Color color)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }

        private static Pen CreatePen(Color color, double thickness)
        {
            var pen = new Pen(Freeze(color), thickness)
            {
                LineJoin = PenLineJoin.Round,
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round
            };
            pen.Freeze();
            return pen;
        }
    }
}

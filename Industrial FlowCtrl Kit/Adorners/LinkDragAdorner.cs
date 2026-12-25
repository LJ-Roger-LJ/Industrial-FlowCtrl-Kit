using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace Industrial_FlowCtrl_Kit
{
    public class LinkDragAdorner : Adorner
    {
        private static readonly Brush ArrowBrush = Freeze(Color.FromArgb(190, 21, 101, 192));
        private static readonly Pen LinePen = CreatePen();
        private readonly Point _start;
        private Point _end;

        public LinkDragAdorner(UIElement adornedElement, Point start)
            : base(adornedElement)
        {
            IsHitTestVisible = false;
            _start = start;
            _end = start;
        }

        public void UpdateEnd(Point end)
        {
            _end = end;
            InvalidateVisual();
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            drawingContext.DrawGeometry(ArrowBrush, LinePen, OrthogonalRouter.CreateGeometry(_start, _end));
        }

        private static Brush Freeze(Color color)
        {
            var brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }

        private static Pen CreatePen()
        {
            var pen = new Pen(Freeze(Color.FromRgb(21, 101, 192)), 1.6)
            {
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round
            };
            pen.Freeze();
            return pen;
        }
    }
}

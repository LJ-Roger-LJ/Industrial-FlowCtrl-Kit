using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Industrial_FlowCtrl_Kit.Core;

namespace Industrial_FlowCtrl_Kit
{
    public class NodePortAdorner : System.Windows.Documents.Adorner
    {
        private const double MinSize = 32;
        private const double HandleSize = 10;
        private const double ArrowWidth = 22;
        private const double ArrowLength = 30;
        private const double ArrowGap = 8;

        private static readonly Brush Accent = Freeze(Color.FromRgb(30, 136, 229));
        private static readonly Brush HandleFill = Freeze(Color.FromRgb(33, 150, 243));
        private static readonly Pen ArrowPen = CreatePen(Color.FromRgb(30, 136, 229), 1.6);
        private static readonly Pen DashPen = CreateDashedPen();

        private readonly FlowNodeView _view;
        private readonly FlowNode _node;
        private readonly List<ArrowThumb> _arrows = new();
        private readonly List<ResizeThumb> _handles = new();
        private bool _selected;

        public NodePortAdorner(FlowNodeView view, FlowNode node)
            : base(view)
        {
            _view = view;
            _node = node;
            foreach (var port in node.Ports)
            {
                if (port.Direction != PortDirection.Output)
                {
                    continue;
                }

                var arrow = new ArrowThumb(port);
                arrow.ConnectRequested += OnConnectRequested;
                AddVisualChild(arrow);
                AddLogicalChild(arrow);
                _arrows.Add(arrow);
            }

            foreach (var edge in Enum.GetValues<ResizeEdge>())
            {
                var handle = new ResizeThumb(node, edge);
                handle.Visibility = Visibility.Collapsed;
                AddVisualChild(handle);
                AddLogicalChild(handle);
                _handles.Add(handle);
            }
        }

        protected override int VisualChildrenCount => _arrows.Count + _handles.Count;

        protected override Visual GetVisualChild(int index)
        {
            return index < _arrows.Count ? _arrows[index] : _handles[index - _arrows.Count];
        }

        public void SetSelected(bool selected)
        {
            if (_selected == selected)
            {
                return;
            }

            _selected = selected;
            foreach (var handle in _handles)
            {
                handle.Visibility = selected ? Visibility.Visible : Visibility.Collapsed;
            }

            InvalidateVisual();
        }

        protected override HitTestResult HitTestCore(PointHitTestParameters hitTestParameters)
        {
            return null!;
        }

        protected override Size MeasureOverride(Size constraint)
        {
            foreach (var arrow in _arrows)
            {
                arrow.Measure(new Size(ArrowWidth, ArrowLength));
            }

            foreach (var handle in _handles)
            {
                handle.Measure(new Size(HandleSize, HandleSize));
            }

            return AdornedElement.RenderSize;
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            foreach (var arrow in _arrows)
            {
                var center = PortAnchor.GetLocal(_node, arrow.Port);
                arrow.Arrange(new Rect(center.X - ArrowWidth / 2, center.Y + ArrowGap, ArrowWidth, ArrowLength));
            }

            foreach (var handle in _handles)
            {
                var center = HandleCenter(_node, handle.Edge);
                handle.Arrange(new Rect(center.X - HandleSize / 2, center.Y - HandleSize / 2, HandleSize, HandleSize));
            }

            return AdornedElement.RenderSize;
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            if (_selected)
            {
                var bounds = new Rect(0.5, 0.5, Math.Max(0, _node.Width - 1), Math.Max(0, _node.Height - 1));
                drawingContext.DrawRectangle(null, DashPen, bounds);
            }

            var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            foreach (var arrow in _arrows)
            {
                var label = arrow.Port.Role switch
                {
                    PortRole.True => "是",
                    PortRole.False => "否",
                    _ => null
                };
                if (label == null)
                {
                    continue;
                }

                var text = new FormattedText(
                    label,
                    CultureInfo.CurrentUICulture,
                    FlowDirection.LeftToRight,
                    new Typeface("Segoe UI"),
                    11,
                    Accent,
                    dpi);
                var center = PortAnchor.GetLocal(_node, arrow.Port);
                var x = arrow.Port.Role == PortRole.True
                    ? center.X + ArrowWidth / 2 + 4
                    : center.X - ArrowWidth / 2 - text.Width - 4;
                drawingContext.DrawText(text, new Point(x, center.Y + ArrowGap + 4));
            }
        }

        protected override void OnMouseEnter(MouseEventArgs e)
        {
            base.OnMouseEnter(e);
            _view.UpdatePorts();
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            _view.SchedulePortUpdate();
        }

        private void OnConnectRequested(FlowPort port)
        {
            FlowDesigner.TryFind(_view)?.BeginConnect(_node, port);
        }

        private static Point HandleCenter(FlowNode node, ResizeEdge edge)
        {
            var right = node.Width;
            var bottom = node.Height;
            var midX = node.Width / 2;
            var midY = node.Height / 2;
            return edge switch
            {
                ResizeEdge.NorthWest => new Point(0, 0),
                ResizeEdge.North => new Point(midX, 0),
                ResizeEdge.NorthEast => new Point(right, 0),
                ResizeEdge.East => new Point(right, midY),
                ResizeEdge.SouthEast => new Point(right, bottom),
                ResizeEdge.South => new Point(midX, bottom),
                ResizeEdge.SouthWest => new Point(0, bottom),
                _ => new Point(0, midY)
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
                StartLineCap = PenLineCap.Round,
                EndLineCap = PenLineCap.Round,
                LineJoin = PenLineJoin.Round
            };
            pen.Freeze();
            return pen;
        }

        private static Pen CreateDashedPen()
        {
            var dashes = new DashStyle(new[] { 3d, 2d }, 0);
            dashes.Freeze();
            var pen = new Pen(Freeze(Color.FromRgb(66, 165, 245)), 1)
            {
                DashStyle = dashes
            };
            pen.Freeze();
            return pen;
        }

        private enum ResizeEdge
        {
            NorthWest,
            North,
            NorthEast,
            East,
            SouthEast,
            South,
            SouthWest,
            West
        }

        private sealed class ArrowThumb : FrameworkElement
        {
            public ArrowThumb(FlowPort port)
            {
                Port = port;
                Cursor = Cursors.Cross;
            }

            public FlowPort Port { get; }

            public event Action<FlowPort>? ConnectRequested;

            protected override void OnRender(DrawingContext drawingContext)
            {
                var mid = ActualWidth / 2;
                var head = ActualHeight - 1;
                var neck = head - 11;
                var geometry = new StreamGeometry();
                using (var context = geometry.Open())
                {
                    context.BeginFigure(new Point(mid, 0), false, false);
                    context.LineTo(new Point(mid, neck), true, false);
                    context.BeginFigure(new Point(mid, head), true, true);
                    context.LineTo(new Point(mid - 6, neck), true, true);
                    context.LineTo(new Point(mid + 6, neck), true, true);
                }

                geometry.Freeze();
                drawingContext.DrawGeometry(Accent, ArrowPen, geometry);
            }

            protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
            {
                ConnectRequested?.Invoke(Port);
                e.Handled = true;
            }
        }

        private sealed class ResizeThumb : FrameworkElement
        {
            private readonly FlowNode _node;
            private Point _start;
            private double _originX;
            private double _originY;
            private double _originWidth;
            private double _originHeight;
            private bool _dragging;

            public ResizeThumb(FlowNode node, ResizeEdge edge)
            {
                _node = node;
                Edge = edge;
                Cursor = edge switch
                {
                    ResizeEdge.North or ResizeEdge.South => Cursors.SizeNS,
                    ResizeEdge.East or ResizeEdge.West => Cursors.SizeWE,
                    ResizeEdge.NorthEast or ResizeEdge.SouthWest => Cursors.SizeNESW,
                    _ => Cursors.SizeNWSE
                };
            }

            public ResizeEdge Edge { get; }

            protected override void OnRender(DrawingContext drawingContext)
            {
                drawingContext.DrawEllipse(HandleFill, null, new Point(ActualWidth / 2, ActualHeight / 2), 4.2, 4.2);
            }

            protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
            {
                var canvas = FindCanvas();
                if (canvas == null)
                {
                    return;
                }

                _start = e.GetPosition(canvas);
                _originX = _node.X;
                _originY = _node.Y;
                _originWidth = _node.Width;
                _originHeight = _node.Height;
                _dragging = true;
                CaptureMouse();
                e.Handled = true;
            }

            protected override void OnMouseMove(MouseEventArgs e)
            {
                var canvas = FindCanvas();
                if (!_dragging || canvas == null || e.LeftButton != MouseButtonState.Pressed)
                {
                    return;
                }

                var current = e.GetPosition(canvas);
                ApplySize(current.X - _start.X, current.Y - _start.Y);
            }

            protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
            {
                if (!_dragging)
                {
                    return;
                }

                _dragging = false;
                ReleaseMouseCapture();
                e.Handled = true;
            }

            private void ApplySize(double dx, double dy)
            {
                var width = _originWidth;
                var height = _originHeight;
                var x = _originX;
                var y = _originY;

                if (ChangesWidth(Edge))
                {
                    if (AnchorsLeft(Edge))
                    {
                        width = _originWidth + dx;
                    }
                    else
                    {
                        width = _originWidth - dx;
                        x = _originX + dx;
                    }
                }

                if (ChangesHeight(Edge))
                {
                    if (AnchorsTop(Edge))
                    {
                        height = _originHeight + dy;
                    }
                    else
                    {
                        height = _originHeight - dy;
                        y = _originY + dy;
                    }
                }

                if (_node.Kind is FlowNodeKind.Start or FlowNodeKind.End)
                {
                    var diameter = Edge is ResizeEdge.North or ResizeEdge.South
                        ? height
                        : Edge is ResizeEdge.East or ResizeEdge.West
                            ? width
                            : Math.Max(width, height);
                    diameter = Math.Max(MinSize, diameter);
                    x = AnchorsRight(Edge)
                        ? _originX + _originWidth - diameter
                        : AnchorsLeft(Edge)
                            ? _originX
                            : _originX + (_originWidth - diameter) / 2;
                    y = AnchorsBottom(Edge)
                        ? _originY + _originHeight - diameter
                        : AnchorsTop(Edge)
                            ? _originY
                            : _originY + (_originHeight - diameter) / 2;
                    _node.X = x;
                    _node.Y = y;
                    _node.Width = diameter;
                    _node.Height = diameter;
                    return;
                }

                width = Math.Max(MinSize, width);
                height = Math.Max(MinSize, height);
                if (ChangesWidth(Edge) && !AnchorsLeft(Edge))
                {
                    x = _originX + _originWidth - width;
                }

                if (ChangesHeight(Edge) && !AnchorsTop(Edge))
                {
                    y = _originY + _originHeight - height;
                }

                _node.X = x;
                _node.Y = y;
                _node.Width = width;
                _node.Height = height;
            }

            private Canvas? FindCanvas()
            {
                var view = VisualTreeHelper.GetParent(this);
                while (view != null && view is not NodePortAdorner)
                {
                    view = VisualTreeHelper.GetParent(view);
                }

                return view is NodePortAdorner adorner
                    ? FlowDesigner.TryFind(adorner)?.WorldCanvas
                    : null;
            }

            private static bool ChangesWidth(ResizeEdge edge)
            {
                return edge is not (ResizeEdge.North or ResizeEdge.South);
            }

            private static bool ChangesHeight(ResizeEdge edge)
            {
                return edge is not (ResizeEdge.East or ResizeEdge.West);
            }

            private static bool AnchorsLeft(ResizeEdge edge)
            {
                return edge is ResizeEdge.East or ResizeEdge.NorthEast or ResizeEdge.SouthEast;
            }

            private static bool AnchorsRight(ResizeEdge edge)
            {
                return edge is ResizeEdge.West or ResizeEdge.NorthWest or ResizeEdge.SouthWest;
            }

            private static bool AnchorsTop(ResizeEdge edge)
            {
                return edge is ResizeEdge.South or ResizeEdge.SouthEast or ResizeEdge.SouthWest;
            }

            private static bool AnchorsBottom(ResizeEdge edge)
            {
                return edge is ResizeEdge.North or ResizeEdge.NorthEast or ResizeEdge.NorthWest;
            }
        }
    }
}

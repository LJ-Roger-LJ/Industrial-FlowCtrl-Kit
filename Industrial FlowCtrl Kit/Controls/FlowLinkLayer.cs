using System.Collections.Specialized;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using Industrial_FlowCtrl_Kit.Core;

namespace Industrial_FlowCtrl_Kit
{
    public class FlowLinkLayer : FrameworkElement
    {
        private static readonly Brush LinkBrush = Freeze(Color.FromRgb(60, 68, 84));
        private static readonly Brush SelectedBrush = Freeze(Color.FromRgb(21, 101, 192));
        private static readonly Pen LinkPen = CreatePen(Color.FromRgb(60, 68, 84), 1.6);
        private static readonly Pen SelectedPen = CreatePen(Color.FromRgb(21, 101, 192), 2.2);
        private const double HitTolerance = 8;

        public static readonly DependencyProperty DocumentProperty = DependencyProperty.Register(
            nameof(Document),
            typeof(FlowDocument),
            typeof(FlowLinkLayer),
            new FrameworkPropertyMetadata(null, OnDocumentChanged));

        public FlowLinkLayer()
        {
            SnapsToDevicePixels = true;
        }

        public FlowDocument? Document
        {
            get => (FlowDocument?)GetValue(DocumentProperty);
            set => SetValue(DocumentProperty, value);
        }

        protected override HitTestResult HitTestCore(PointHitTestParameters hitTestParameters)
        {
            if (FindLink(hitTestParameters.HitPoint) == null)
            {
                return null!;
            }

            return new PointHitTestResult(this, hitTestParameters.HitPoint);
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            var link = FindLink(e.GetPosition(this));
            if (link == null || Document == null)
            {
                return;
            }

            Document.SelectedLink = link;
            FlowDesigner.TryFind(this)?.FocusDesigner();
            e.Handled = true;
        }

        protected override void OnRender(DrawingContext drawingContext)
        {
            if (Document == null)
            {
                return;
            }

            foreach (var link in Document.Links)
            {
                if (link == Document.SelectedLink)
                {
                    continue;
                }

                DrawLink(drawingContext, link, LinkBrush, LinkPen);
            }

            if (Document.SelectedLink != null)
            {
                DrawLink(drawingContext, Document.SelectedLink, SelectedBrush, SelectedPen);
            }
        }

        private void DrawLink(DrawingContext drawingContext, FlowLink link, Brush brush, Pen pen)
        {
            if (!TryGetEnds(link, out var start, out var end))
            {
                return;
            }

            drawingContext.DrawGeometry(brush, pen, OrthogonalRouter.CreateGeometry(start, end));
        }

        private FlowLink? FindLink(Point point)
        {
            if (Document == null)
            {
                return null;
            }

            FlowLink? best = null;
            var bestDistance = HitTolerance;
            foreach (var link in Document.Links)
            {
                if (!TryGetEnds(link, out var start, out var end))
                {
                    continue;
                }

                var points = OrthogonalRouter.CreatePoints(start, end);
                for (var i = 1; i < points.Count; i++)
                {
                    var distance = DistanceToSegment(point, points[i - 1], points[i]);
                    if (distance <= bestDistance)
                    {
                        bestDistance = distance;
                        best = link;
                    }
                }
            }

            return best;
        }

        private bool TryGetEnds(FlowLink link, out Point start, out Point end)
        {
            start = default;
            end = default;
            if (Document == null)
            {
                return false;
            }

            var sourceNode = Document.FindNode(link.SourceNodeId);
            var targetNode = Document.FindNode(link.TargetNodeId);
            if (sourceNode == null || targetNode == null)
            {
                return false;
            }

            var sourcePort = sourceNode.Ports.FirstOrDefault(port => port.Id == link.SourcePortId);
            var targetPort = targetNode.Ports.FirstOrDefault(port => port.Id == link.TargetPortId);
            if (sourcePort == null || targetPort == null)
            {
                return false;
            }

            start = PortAnchor.GetCanvas(sourceNode, sourcePort);
            end = PortAnchor.GetCanvas(targetNode, targetPort);
            return true;
        }

        private static double DistanceToSegment(Point point, Point start, Point end)
        {
            var segment = end - start;
            var lengthSquared = segment.LengthSquared;
            if (lengthSquared < 0.001)
            {
                return (point - start).Length;
            }

            var t = ((point.X - start.X) * segment.X + (point.Y - start.Y) * segment.Y) / lengthSquared;
            t = Math.Clamp(t, 0, 1);
            var projection = start + segment * t;
            return (point - projection).Length;
        }

        private static void OnDocumentChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var layer = (FlowLinkLayer)d;
            if (e.OldValue is FlowDocument oldDocument)
            {
                layer.Unhook(oldDocument);
            }

            if (e.NewValue is FlowDocument newDocument)
            {
                layer.Hook(newDocument);
            }

            layer.InvalidateVisual();
        }

        private void Hook(FlowDocument document)
        {
            document.PropertyChanged += OnDocumentPropertyChanged;
            document.Links.CollectionChanged += OnLinksChanged;
            document.Nodes.CollectionChanged += OnNodesChanged;
            foreach (var node in document.Nodes)
            {
                node.PropertyChanged += OnNodePropertyChanged;
            }
        }

        private void Unhook(FlowDocument document)
        {
            document.PropertyChanged -= OnDocumentPropertyChanged;
            document.Links.CollectionChanged -= OnLinksChanged;
            document.Nodes.CollectionChanged -= OnNodesChanged;
            foreach (var node in document.Nodes)
            {
                node.PropertyChanged -= OnNodePropertyChanged;
            }
        }

        private void OnDocumentPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(FlowDocument.SelectedLink) or nameof(FlowDocument.SelectedNode))
            {
                InvalidateVisual();
            }
        }

        private void OnLinksChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            InvalidateVisual();
        }

        private void OnNodesChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            if (e.OldItems != null)
            {
                foreach (FlowNode node in e.OldItems)
                {
                    node.PropertyChanged -= OnNodePropertyChanged;
                }
            }

            if (e.NewItems != null)
            {
                foreach (FlowNode node in e.NewItems)
                {
                    node.PropertyChanged += OnNodePropertyChanged;
                }
            }

            if (e.Action == NotifyCollectionChangedAction.Reset && Document != null)
            {
                foreach (var node in Document.Nodes)
                {
                    node.PropertyChanged -= OnNodePropertyChanged;
                    node.PropertyChanged += OnNodePropertyChanged;
                }
            }

            InvalidateVisual();
        }

        private void OnNodePropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(FlowNode.X) or nameof(FlowNode.Y) or nameof(FlowNode.Width) or nameof(FlowNode.Height))
            {
                InvalidateVisual();
            }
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
    }
}

using System.Collections;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using GongSolutions.Wpf.DragDrop;
using Industrial_FlowCtrl_Kit.Core;
using FlowDocument = Industrial_FlowCtrl_Kit.Core.FlowDocument;
using GongDragDrop = GongSolutions.Wpf.DragDrop.DragDrop;

namespace Industrial_FlowCtrl_Kit
{
    public class FlowDesigner : Control, IDragSource, IDropTarget
    {
        private const double MinZoom = 0.2;
        private const double MaxZoom = 3;

        private Grid? _viewport;
        private Grid? _worldHost;
        private Canvas? _canvas;
        private Rectangle? _background;
        private ItemsControl? _toolbox;
        private ScaleTransform? _scale;
        private TranslateTransform? _translate;
        private bool _panning;
        private bool _armingLeftPan;
        private bool _leftPanning;
        private Point _panStart;
        private Point _panOrigin;
        private FlowPort? _sourcePort;
        private LinkDragAdorner? _linkAdorner;

        public static readonly DependencyProperty DocumentProperty = DependencyProperty.Register(
            nameof(Document),
            typeof(FlowDocument),
            typeof(FlowDesigner),
            new PropertyMetadata(null, OnDocumentPropertyChanged));

        static FlowDesigner()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FlowDesigner), new FrameworkPropertyMetadata(typeof(FlowDesigner)));
        }

        public FlowDesigner()
        {
            Focusable = true;
            FocusVisualStyle = null;
            Palette = new[]
            {
                new PaletteItem(FlowNodeKind.Start, "开始", 40, 40),
                new PaletteItem(FlowNodeKind.End, "结束", 40, 40),
                new PaletteItem(FlowNodeKind.Process, "流程", 76, 32),
                new PaletteItem(FlowNodeKind.Decision, "判断", 56, 40)
            };
        }

        public IReadOnlyList<PaletteItem> Palette { get; }

        public FlowDocument? Document
        {
            get => (FlowDocument?)GetValue(DocumentProperty);
            set => SetValue(DocumentProperty, value);
        }

        internal Canvas? WorldCanvas => _canvas;

        internal bool IsConnecting { get; private set; }

        internal event EventHandler? InteractionChanged;

        internal event EventHandler? DocumentChanged;

        public override void OnApplyTemplate()
        {
            Unwire();
            base.OnApplyTemplate();

            _viewport = GetTemplateChild("PART_Viewport") as Grid;
            _worldHost = GetTemplateChild("PART_WorldHost") as Grid;
            _canvas = GetTemplateChild("PART_Canvas") as Canvas;
            _background = GetTemplateChild("PART_Background") as Rectangle;
            _toolbox = GetTemplateChild("PART_Toolbox") as ItemsControl;

            if (_worldHost != null)
            {
                _scale = new ScaleTransform(1, 1);
                _translate = new TranslateTransform(48, 40);
                var group = new TransformGroup();
                group.Children.Add(_scale);
                group.Children.Add(_translate);
                _worldHost.RenderTransform = group;
            }

            if (_toolbox != null)
            {
                GongDragDrop.SetIsDragSource(_toolbox, true);
                GongDragDrop.SetDragHandler(_toolbox, this);
                GongDragDrop.SetUseDefaultDragAdorner(_toolbox, true);
            }

            if (_viewport != null)
            {
                GongDragDrop.SetIsDropTarget(_viewport, true);
                GongDragDrop.SetDropHandler(_viewport, this);
                _viewport.PreviewMouseWheel += OnViewportWheel;
                _viewport.PreviewMouseDown += OnViewportPreviewMouseDown;
                _viewport.MouseMove += OnViewportMouseMove;
                _viewport.MouseUp += OnViewportMouseUp;
                _viewport.LostMouseCapture += OnViewportLostMouseCapture;
            }

            if (_canvas != null)
            {
                _canvas.MouseMove += OnCanvasMouseMove;
                _canvas.MouseLeftButtonUp += OnCanvasMouseLeftButtonUp;
                _canvas.LostMouseCapture += OnCanvasLostMouseCapture;
            }

            if (_background != null)
            {
                _background.MouseLeftButtonDown += OnBackgroundMouseLeftButtonDown;
                _background.MouseMove += OnBackgroundMouseMove;
                _background.MouseLeftButtonUp += OnBackgroundMouseLeftButtonUp;
                _background.LostMouseCapture += OnBackgroundLostMouseCapture;
            }
        }

        internal static FlowDesigner? TryFind(DependencyObject? source)
        {
            while (source != null)
            {
                if (source is FlowDesigner designer)
                {
                    return designer;
                }

                source = VisualTreeHelper.GetParent(source) ?? LogicalTreeHelper.GetParent(source);
            }

            return null;
        }

        internal void FocusDesigner()
        {
            Focus();
        }

        internal void SelectNode(FlowNode node)
        {
            if (Document == null)
            {
                return;
            }

            Document.SelectedNode = node;
            FocusDesigner();
        }

        internal void BeginConnect(FlowNode node, FlowPort port)
        {
            if (port.Direction != PortDirection.Output || _canvas == null || Document == null)
            {
                return;
            }

            EndConnect(false, default);
            _sourcePort = port;
            IsConnecting = true;
            _linkAdorner = new LinkDragAdorner(_canvas, PortAnchor.GetCanvas(node, port));
            AdornerLayer.GetAdornerLayer(_canvas)?.Add(_linkAdorner);
            _canvas.CaptureMouse();
            FocusDesigner();
            InteractionChanged?.Invoke(this, EventArgs.Empty);
        }

        public bool CanStartDrag(IDragInfo dragInfo)
        {
            return ReadPaletteItem(dragInfo.SourceItem) != null;
        }

        public void StartDrag(IDragInfo dragInfo)
        {
            var item = ReadPaletteItem(dragInfo.SourceItem);
            if (item == null)
            {
                dragInfo.Effects = DragDropEffects.None;
                return;
            }

            dragInfo.Data = item;
            dragInfo.Effects = DragDropEffects.Copy;
        }

        public void Dropped(IDropInfo dropInfo)
        {
        }

        public void DragDropOperationFinished(DragDropEffects operationResult, IDragInfo dragInfo)
        {
        }

        public void DragCancelled()
        {
        }

        public bool TryCatchOccurredException(Exception exception)
        {
            return false;
        }

        void IDropTarget.DragOver(IDropInfo dropInfo)
        {
            dropInfo.Effects = ReadPaletteItem(dropInfo.Data) != null && Document != null
                ? DragDropEffects.Copy
                : DragDropEffects.None;
            dropInfo.DropTargetAdorner = null;
        }

        void IDropTarget.Drop(IDropInfo dropInfo)
        {
            var item = ReadPaletteItem(dropInfo.Data);
            if (item == null || Document == null)
            {
                return;
            }

            var canvasPoint = ToCanvas(dropInfo.DropPosition);
            Document.AddNode(item.Kind, canvasPoint.X, canvasPoint.Y);
            FocusDesigner();
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            if (e.Key == Key.Escape && IsConnecting)
            {
                EndConnect(false, default);
                e.Handled = true;
                return;
            }

            if (e.Key == Key.Delete && Document != null)
            {
                if (IsConnecting)
                {
                    EndConnect(false, default);
                }

                Document.DeleteSelection();
                e.Handled = true;
                return;
            }

            base.OnPreviewKeyDown(e);
        }

        private static void OnDocumentPropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var designer = (FlowDesigner)d;
            designer.DocumentChanged?.Invoke(designer, EventArgs.Empty);
        }

        private void OnViewportWheel(object sender, MouseWheelEventArgs e)
        {
            if (_scale == null || _translate == null || _viewport == null)
            {
                return;
            }

            var position = e.GetPosition(_viewport);
            var oldScale = _scale.ScaleX;
            var factor = e.Delta > 0 ? 1.1 : 1 / 1.1;
            var newScale = Math.Clamp(oldScale * factor, MinZoom, MaxZoom);
            var ratio = newScale / oldScale;
            _translate.X = position.X - (position.X - _translate.X) * ratio;
            _translate.Y = position.Y - (position.Y - _translate.Y) * ratio;
            _scale.ScaleX = newScale;
            _scale.ScaleY = newScale;
            e.Handled = true;
        }

        private void OnViewportPreviewMouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Middle || _viewport == null || _translate == null)
            {
                return;
            }

            _panning = true;
            _panStart = e.GetPosition(_viewport);
            _panOrigin = new Point(_translate.X, _translate.Y);
            _viewport.CaptureMouse();
            e.Handled = true;
        }

        private void OnViewportMouseMove(object sender, MouseEventArgs e)
        {
            if (!_panning || _viewport == null || _translate == null)
            {
                return;
            }

            var current = e.GetPosition(_viewport);
            _translate.X = _panOrigin.X + current.X - _panStart.X;
            _translate.Y = _panOrigin.Y + current.Y - _panStart.Y;
        }

        private void OnViewportMouseUp(object sender, MouseButtonEventArgs e)
        {
            if (!_panning || e.ChangedButton != MouseButton.Middle)
            {
                return;
            }

            StopPan();
            e.Handled = true;
        }

        private void OnViewportLostMouseCapture(object sender, MouseEventArgs e)
        {
            _panning = false;
        }

        private void OnCanvasMouseMove(object sender, MouseEventArgs e)
        {
            if (!IsConnecting || _linkAdorner == null || _canvas == null)
            {
                return;
            }

            _linkAdorner.UpdateEnd(e.GetPosition(_canvas));
        }

        private void OnCanvasMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!IsConnecting || _canvas == null)
            {
                return;
            }

            EndConnect(true, e.GetPosition(_canvas));
            e.Handled = true;
        }

        private void OnCanvasLostMouseCapture(object sender, MouseEventArgs e)
        {
            if (IsConnecting)
            {
                EndConnect(false, default);
            }
        }

        private void OnBackgroundMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (_viewport == null || _translate == null || _background == null)
            {
                return;
            }

            _armingLeftPan = true;
            _leftPanning = false;
            _panStart = e.GetPosition(_viewport);
            _panOrigin = new Point(_translate.X, _translate.Y);
            _background.CaptureMouse();
            FocusDesigner();
            e.Handled = true;
        }

        private void OnBackgroundMouseMove(object sender, MouseEventArgs e)
        {
            if (!_armingLeftPan || _viewport == null || _translate == null || e.LeftButton != MouseButtonState.Pressed)
            {
                return;
            }

            var current = e.GetPosition(_viewport);
            var dx = current.X - _panStart.X;
            var dy = current.Y - _panStart.Y;
            if (!_leftPanning && dx * dx + dy * dy < 16)
            {
                return;
            }

            _leftPanning = true;
            _translate.X = _panOrigin.X + dx;
            _translate.Y = _panOrigin.Y + dy;
        }

        private void OnBackgroundMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!_armingLeftPan)
            {
                return;
            }

            var clicked = !_leftPanning;
            _armingLeftPan = false;
            _leftPanning = false;
            if (clicked && Document != null)
            {
                Document.SelectedNode = null;
                Document.SelectedLink = null;
            }

            if (_background?.IsMouseCaptured == true)
            {
                _background.ReleaseMouseCapture();
            }

            e.Handled = true;
        }

        private void OnBackgroundLostMouseCapture(object sender, MouseEventArgs e)
        {
            _armingLeftPan = false;
            _leftPanning = false;
        }

        private void EndConnect(bool commit, Point canvasPoint)
        {
            if (!IsConnecting)
            {
                return;
            }

            if (commit && _sourcePort != null && Document != null)
            {
                var target = FindConnectionTarget(canvasPoint);
                if (target != null)
                {
                    Document.ConnectReplacing(_sourcePort, target);
                }
            }

            if (_linkAdorner != null && _canvas != null)
            {
                AdornerLayer.GetAdornerLayer(_canvas)?.Remove(_linkAdorner);
                _linkAdorner = null;
            }

            _sourcePort = null;
            IsConnecting = false;
            if (_canvas?.IsMouseCaptured == true)
            {
                _canvas.ReleaseMouseCapture();
            }

            InteractionChanged?.Invoke(this, EventArgs.Empty);
        }

        private FlowPort? FindConnectionTarget(Point canvasPoint)
        {
            if (Document == null)
            {
                return null;
            }

            for (var i = Document.Nodes.Count - 1; i >= 0; i--)
            {
                var node = Document.Nodes[i];
                var bounds = new Rect(node.X, node.Y, node.Width, node.Height);
                if (!bounds.Contains(canvasPoint))
                {
                    continue;
                }

                return node.Ports.FirstOrDefault(port => port.Direction == PortDirection.Input);
            }

            return FindInputPort(canvasPoint);
        }

        private FlowPort? FindInputPort(Point canvasPoint)
        {
            if (Document == null)
            {
                return null;
            }

            var tolerance = 16 / Math.Max(_scale?.ScaleX ?? 1, MinZoom);
            FlowPort? best = null;
            var bestDistance = tolerance;
            foreach (var node in Document.Nodes)
            {
                foreach (var port in node.Ports)
                {
                    if (port.Direction != PortDirection.Input)
                    {
                        continue;
                    }

                    var distance = (PortAnchor.GetCanvas(node, port) - canvasPoint).Length;
                    if (distance <= bestDistance)
                    {
                        bestDistance = distance;
                        best = port;
                    }
                }
            }

            return best;
        }

        private Point ToCanvas(Point viewportPoint)
        {
            var scale = Math.Max(_scale?.ScaleX ?? 1, 0.0001);
            var translateX = _translate?.X ?? 0;
            var translateY = _translate?.Y ?? 0;
            return new Point((viewportPoint.X - translateX) / scale, (viewportPoint.Y - translateY) / scale);
        }

        private void StopPan()
        {
            _panning = false;
            if (_viewport?.IsMouseCaptured == true)
            {
                _viewport.ReleaseMouseCapture();
            }
        }

        private void Unwire()
        {
            if (_viewport != null)
            {
                _viewport.PreviewMouseWheel -= OnViewportWheel;
                _viewport.PreviewMouseDown -= OnViewportPreviewMouseDown;
                _viewport.MouseMove -= OnViewportMouseMove;
                _viewport.MouseUp -= OnViewportMouseUp;
                _viewport.LostMouseCapture -= OnViewportLostMouseCapture;
            }

            if (_canvas != null)
            {
                _canvas.MouseMove -= OnCanvasMouseMove;
                _canvas.MouseLeftButtonUp -= OnCanvasMouseLeftButtonUp;
                _canvas.LostMouseCapture -= OnCanvasLostMouseCapture;
            }

            if (_background != null)
            {
                _background.MouseLeftButtonDown -= OnBackgroundMouseLeftButtonDown;
                _background.MouseMove -= OnBackgroundMouseMove;
                _background.MouseLeftButtonUp -= OnBackgroundMouseLeftButtonUp;
                _background.LostMouseCapture -= OnBackgroundLostMouseCapture;
            }
        }

        private static PaletteItem? ReadPaletteItem(object? data)
        {
            if (data is PaletteItem item)
            {
                return item;
            }

            if (data is IEnumerable enumerable and not string)
            {
                return enumerable.OfType<PaletteItem>().FirstOrDefault();
            }

            return null;
        }
    }
}

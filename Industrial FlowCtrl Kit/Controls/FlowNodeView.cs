using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Threading;
using Industrial_FlowCtrl_Kit.Core;
using FlowDocument = Industrial_FlowCtrl_Kit.Core.FlowDocument;

namespace Industrial_FlowCtrl_Kit
{
    public class FlowNodeView : Control
    {
        private FlowDesigner? _designer;
        private FlowDocument? _document;
        private NodePortAdorner? _portAdorner;
        private TextBox? _editor;
        private string _titleBeforeEdit = "";
        private bool _moving;
        private Point _moveStart;
        private double _originX;
        private double _originY;

        public static readonly DependencyProperty NodeProperty = DependencyProperty.Register(
            nameof(Node),
            typeof(FlowNode),
            typeof(FlowNodeView),
            new PropertyMetadata(null, OnNodeChanged));

        public static readonly DependencyProperty IsSelectedProperty = DependencyProperty.Register(
            nameof(IsSelected),
            typeof(bool),
            typeof(FlowNodeView),
            new PropertyMetadata(false, OnIsSelectedChanged));

        public static readonly DependencyProperty IsEditingProperty = DependencyProperty.Register(
            nameof(IsEditing),
            typeof(bool),
            typeof(FlowNodeView),
            new PropertyMetadata(false));

        static FlowNodeView()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(FlowNodeView), new FrameworkPropertyMetadata(typeof(FlowNodeView)));
        }

        public FlowNodeView()
        {
            Cursor = Cursors.SizeAll;
        }

        public FlowNode? Node
        {
            get => (FlowNode?)GetValue(NodeProperty);
            set => SetValue(NodeProperty, value);
        }

        public bool IsSelected
        {
            get => (bool)GetValue(IsSelectedProperty);
            set => SetValue(IsSelectedProperty, value);
        }

        public bool IsEditing
        {
            get => (bool)GetValue(IsEditingProperty);
            set => SetValue(IsEditingProperty, value);
        }

        public override void OnApplyTemplate()
        {
            if (_editor != null)
            {
                _editor.LostKeyboardFocus -= OnEditorLostKeyboardFocus;
                _editor.PreviewKeyDown -= OnEditorPreviewKeyDown;
            }

            base.OnApplyTemplate();
            _editor = GetTemplateChild("PART_Editor") as TextBox;
            if (_editor != null)
            {
                _editor.LostKeyboardFocus += OnEditorLostKeyboardFocus;
                _editor.PreviewKeyDown += OnEditorPreviewKeyDown;
            }

            AttachDesigner();
        }

        private int _portCheck;

        public void UpdatePorts()
        {
            _portCheck++;
            var show = IsMouseOver || (_portAdorner?.IsMouseOver ?? false) || IsSelected || (_designer?.IsConnecting ?? false);
            var layer = AdornerLayer.GetAdornerLayer(this);
            if (!show || layer == null || Node == null)
            {
                if (_portAdorner != null)
                {
                    layer?.Remove(_portAdorner);
                    _portAdorner = null;
                }

                return;
            }

            if (_portAdorner == null)
            {
                _portAdorner = new NodePortAdorner(this, Node);
                layer.Add(_portAdorner);
            }

            _portAdorner.SetSelected(IsSelected);
        }

        public void SchedulePortUpdate()
        {
            var check = ++_portCheck;
            Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, new Action(() =>
            {
                if (check == _portCheck)
                {
                    UpdatePorts();
                }
            }));
        }

        protected override void OnVisualParentChanged(DependencyObject oldParent)
        {
            base.OnVisualParentChanged(oldParent);
            AttachDesigner();
        }

        protected override void OnMouseEnter(MouseEventArgs e)
        {
            base.OnMouseEnter(e);
            UpdatePorts();
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);
            SchedulePortUpdate();
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            if (IsEditing)
            {
                EndEdit(true);
                e.Handled = true;
                return;
            }

            if (Node == null || _designer?.WorldCanvas == null)
            {
                return;
            }

            _designer.SelectNode(Node);
            _moveStart = e.GetPosition(_designer.WorldCanvas);
            _originX = Node.X;
            _originY = Node.Y;
            _moving = true;
            CaptureMouse();
            e.Handled = true;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (!_moving || Node == null || _designer?.WorldCanvas == null || e.LeftButton != MouseButtonState.Pressed)
            {
                return;
            }

            var current = e.GetPosition(_designer.WorldCanvas);
            Node.X = _originX + (current.X - _moveStart.X);
            Node.Y = _originY + (current.Y - _moveStart.Y);
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            if (!_moving)
            {
                return;
            }

            _moving = false;
            ReleaseMouseCapture();
        }

        protected override void OnMouseDoubleClick(MouseButtonEventArgs e)
        {
            if (e.ChangedButton != MouseButton.Left || Node == null)
            {
                return;
            }

            _moving = false;
            if (IsMouseCaptured)
            {
                ReleaseMouseCapture();
            }

            BeginEdit();
            e.Handled = true;
        }

        protected override void OnMouseRightButtonDown(MouseButtonEventArgs e)
        {
            if (Node != null)
            {
                _designer?.SelectNode(Node);
                e.Handled = true;
            }
        }

        private void BeginEdit()
        {
            if (Node == null || _editor == null)
            {
                return;
            }

            _titleBeforeEdit = Node.Title;
            IsEditing = true;
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
            {
                if (!IsEditing || _editor == null)
                {
                    return;
                }

                _editor.Focus();
                _editor.SelectAll();
            }));
        }

        private void EndEdit(bool commit)
        {
            if (!IsEditing)
            {
                return;
            }

            IsEditing = false;
            if (!commit && Node != null)
            {
                Node.Title = _titleBeforeEdit;
            }

            if (_editor?.IsKeyboardFocusWithin == true)
            {
                Focus();
            }
        }

        private void OnEditorLostKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
        {
            EndEdit(true);
        }

        private void OnEditorPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                EndEdit(true);
                Focus();
                e.Handled = true;
            }
            else if (e.Key == Key.Escape)
            {
                EndEdit(false);
                Focus();
                e.Handled = true;
            }
        }

        private static void OnNodeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var view = (FlowNodeView)d;
            view.DataContext = e.NewValue;
            view.UpdateSelection();
        }

        private static void OnIsSelectedChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            ((FlowNodeView)d).UpdatePorts();
        }

        private void AttachDesigner()
        {
            var designer = FlowDesigner.TryFind(this);
            if (ReferenceEquals(designer, _designer))
            {
                HookDocument(designer?.Document);
                return;
            }

            DetachDesigner();
            _designer = designer;
            if (_designer == null)
            {
                return;
            }

            _designer.InteractionChanged += OnDesignerInteractionChanged;
            _designer.DocumentChanged += OnDesignerDocumentChanged;
            HookDocument(_designer.Document);
        }

        private void DetachDesigner()
        {
            if (_designer != null)
            {
                _designer.InteractionChanged -= OnDesignerInteractionChanged;
                _designer.DocumentChanged -= OnDesignerDocumentChanged;
            }

            HookDocument(null);
            _designer = null;
            UpdatePorts();
        }

        private void HookDocument(FlowDocument? document)
        {
            if (ReferenceEquals(_document, document))
            {
                UpdateSelection();
                return;
            }

            if (_document != null)
            {
                _document.PropertyChanged -= OnDocumentPropertyChanged;
            }

            _document = document;
            if (_document != null)
            {
                _document.PropertyChanged += OnDocumentPropertyChanged;
            }

            UpdateSelection();
        }

        private void OnDesignerInteractionChanged(object? sender, EventArgs e)
        {
            UpdatePorts();
        }

        private void OnDesignerDocumentChanged(object? sender, EventArgs e)
        {
            HookDocument(_designer?.Document);
        }

        private void OnDocumentPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName is nameof(FlowDocument.SelectedNode) or nameof(FlowDocument.SelectedLink))
            {
                UpdateSelection();
            }
        }

        private void UpdateSelection()
        {
            IsSelected = Node != null && _document?.SelectedNode == Node;
        }
    }
}

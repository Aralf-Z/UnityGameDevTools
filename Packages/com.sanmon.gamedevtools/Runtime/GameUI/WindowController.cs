using System;
using UnityEngine;
using UnityEngine.UIElements;
using Sanmon.GameDevTools.Extension;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> 管理相对视口的窗口尺寸, 拖动缩放和浮标停靠. </summary>
    public sealed class WindowController : IDisposable
    {
        private const float SNAP_DISTANCE = 24f; // 浮标距边缘小于此面板单位时自动停靠.

        public event Action<bool> e_onMinimizedChanged;

        public event Action<bool> e_onFloatingSettingsChanged;

        public bool IsMinimized { get; private set; }

        public bool IsFloatingSettingsOpen => _floatingPreview.IsSettingsOpen;

        /// <summary> 只更新浮标设置和空日志提示, 不改变显示状态. </summary>
        internal void RefreshLanguage() => _floatingPreview.RefreshLanguage();

        internal void ResetPreviewLogs() => _floatingPreview.ResetLogs();

        internal void BindMacros(MacroSystem system) => _floatingPreview.BindMacros(system);

        public Rect WindowBounds => _bounds;

        public Rect FloatingBounds => new(_floatingPosition, FloatingSize);

        private readonly VisualElement _root;

        private readonly VisualElement _window;

        private readonly VisualElement _floating;

        private readonly VisualElement _header;

        private readonly VisualElement _resize;

        private readonly VisualElement _resizePreview;

        private readonly Button _btnMinimize;

        private readonly WindowRail _rail;

        private readonly FloatingPreview _floatingPreview;

        private readonly PointerGestureManipulator _drag;

        private readonly PointerGestureManipulator _scale;

        private readonly PointerGestureManipulator _floatDrag;

        private Rect _bounds; // 主窗口几何信息, 最小化时保留以供还原.

        private Rect _resizeBounds; // 拖动中的候选边界, 松手前不写入主窗口.

        private Vector2 _viewport; // 当前文档尺寸, 单位为面板单位.

        private Vector2 _floatingPosition;

        private int _dockEdge;

        private int _resizePreviewFrame = -1;

        private bool _isResizing;

        private bool _resizePreviewDirty;

        private bool _visible;

        private bool _disposed; // 释放后不再响应尺寸事件.

        private Vector2 FloatingSize => Vector2.Min(new Vector2(76f, 56f), _viewport);

        private float FloatingMinimumY => Mathf.Min(_floatingPreview.ShortcutSpaceAbove, Mathf.Max(0f, _viewport.y - FloatingSize.y));

        public WindowController(VisualElement root, ConsoleRenderer renderer, WindowSettings settings)
        {
            _root = root;
            _window = View.Require<VisualElement>(root, "window");
            _floating = View.Require<VisualElement>(root, "floatingTool");
            _header = View.Require<VisualElement>(root, "windowHeader");
            _resize = View.Require<VisualElement>(root, "windowResizeHandle");
            _resizePreview = View.Require<VisualElement>(root, "windowResizePreview");
            _btnMinimize = View.Require<Button>(root, "minimizeWindow");
            _rail = new WindowRail(root);
            _floatingPreview = new FloatingPreview(root, renderer, settings);
            _floatingPreview.e_onSettingsVisibilityChanged += OnFloatingSettingsChanged;
            _floatingPreview.e_onShortcutLayoutChanged += OnShortcutLayoutChanged;
            _drag = new PointerGestureManipulator(root, () => _bounds.position, MoveWindow, ignoreButtons: true, doubleClick: ResetWindowPosition);
            _scale = new PointerGestureManipulator(root, () => _bounds.size, PreviewResize, CommitResize, start: BeginResize, cancel: CancelResize);
            _floatDrag = new PointerGestureManipulator(root, () => _floatingPosition, MoveFloating, DockFloating, Restore, ignoreButtons: true);
            _header.AddManipulator(_drag);
            _resize.AddManipulator(_scale);
            _floating.AddManipulator(_floatDrag);
            _btnMinimize.clicked += Minimize;
            _root.RegisterCallback<GeometryChangedEvent>(OnViewportChanged);
            SetVisible(false);
        }

        public void SetVisible(bool visible)
        {
            _visible = visible;
            IsMinimized = false;
            CancelPointers();
            UpdateVisibility();
            UpdateViewport();
        }

        /// <summary> 切换浮标状态, 不改变主窗口之前的位置与大小. </summary>
        public void SetMinimized(bool minimized)
        {
            if (_disposed || !_visible || IsMinimized == minimized) return;

            CancelPointers();
            IsMinimized = minimized;
            UpdateVisibility();
            e_onMinimizedChanged?.Invoke(minimized);
        }

        /// <summary> 即使 Console 页隐藏, 浮标仍读取新的输出日志. </summary>
        public void Tick(bool keyboardBlocked = false)
        {
            if (_disposed) return;

            UpdateViewport();
            if (!Application.isFocused)
            {
                _scale.Cancel();
                CancelResize();
            }

            UpdateResizePreview();
            _floatingPreview.Tick(keyboardBlocked);
        }

        public void Dispose()
        {
            _disposed = true;
            CancelPointers();
            _header.RemoveManipulator(_drag);
            _resize.RemoveManipulator(_scale);
            _floating.RemoveManipulator(_floatDrag);
            _btnMinimize.clicked -= Minimize;
            _root.UnregisterCallback<GeometryChangedEvent>(OnViewportChanged);
            _floatingPreview.e_onSettingsVisibilityChanged -= OnFloatingSettingsChanged;
            _floatingPreview.e_onShortcutLayoutChanged -= OnShortcutLayoutChanged;
            _floatingPreview.Dispose();
            _rail.Dispose();
            e_onMinimizedChanged = null;
            e_onFloatingSettingsChanged = null;
            _floating.AddToClassList("is-hidden");
        }

        private void Minimize() => SetMinimized(true);

        private void Restore() => SetMinimized(false);

        private void OnViewportChanged(GeometryChangedEvent evt) => UpdateViewport();

        private void UpdateViewport()
        {
            var size = _root.layout.size;

            if (_disposed || size == _viewport) return;

            _scale.Cancel();
            CancelResize();
            if (float.IsNaN(size.x) || float.IsNaN(size.y) || float.IsInfinity(size.x) || float.IsInfinity(size.y) || size.x <= 0 || size.y <= 0) return;

            if (_viewport.x <= 0 || _viewport.y <= 0)
            {
                var windowSize = size * (2f / 3f);

                _bounds = new Rect(CenteredWindowPosition(size, windowSize), windowSize);
                _floatingPosition = new Vector2(size.x - FloatingSize.x, size.y * 0.5f);
                _dockEdge = 2;
            }
            else
            {
                var ratio = new Vector2(size.x / _viewport.x, size.y / _viewport.y);

                _bounds = new Rect(Vector2.Scale(_bounds.position, ratio), Vector2.Scale(_bounds.size, ratio));
                _floatingPosition = Vector2.Scale(_floatingPosition, ratio);
            }

            _viewport = size;
            ResizeWindow(_bounds.size);
            ApplyFloating();
        }

        // 主窗口自由移动, 仅最小化浮标受视口边界和停靠约束.
        private void MoveWindow(Vector2 position)
        {
            _bounds.position = position;
            ApplyWindow();
        }

        // 以主窗口本体居中, 左侧页签和悬停详情不参与计算.
        private static Vector2 CenteredWindowPosition(Vector2 viewport, Vector2 windowSize) => (viewport - windowSize) * .5f;

        // 双击窗眉按当前尺寸居中, 不写入配置.
        private void ResetWindowPosition()
        {
            if (_disposed || !_visible || IsMinimized) return;

            CancelPointers();
            UpdateViewport();
            if (_viewport.x <= 0 || _viewport.y <= 0) return;

            MoveWindow(CenteredWindowPosition(_viewport, _bounds.size));
        }

        // 保留当前位置, 尺寸限制不依赖窗口是否出界.
        private void ResizeWindow(Vector2 size)
        {
            _bounds.size = ClampWindowSize(size);
            ApplyWindow();
        }

        private Vector2 ClampWindowSize(Vector2 size)
        {
            return new Vector2(Mathf.Clamp(size.x, _viewport.x * .25f, _viewport.x), Mathf.Clamp(size.y, _viewport.y * .25f, _viewport.y));
        }

        // 只有有效拖动才显示预览, 点击缩放角不会修改窗口.
        private void BeginResize()
        {
            _resizeBounds = _bounds;
            _isResizing = true;
            _resizePreviewDirty = true;
        }

        // 指针事件只保存候选尺寸, 不触发日志列表和页面重排.
        private void PreviewResize(Vector2 size)
        {
            UpdateViewport();
            if (!_isResizing) return;

            var clamped = ClampWindowSize(size);

            if (clamped == _resizeBounds.size) return;

            _resizeBounds.size = clamped;
            _resizePreviewDirty = true;
        }

        // 所有 Move 合并到每帧一次, 边框不包含任何页面内容.
        private void UpdateResizePreview()
        {
            if (!_isResizing || !_resizePreviewDirty || _resizePreviewFrame == Time.frameCount) return;

            _resizePreviewFrame = Time.frameCount;
            _resizePreviewDirty = false;
            var bounds = PixelBounds(_resizeBounds);

            _resizePreview.style.width = bounds.width;
            _resizePreview.style.height = bounds.height;
            _resizePreview.style.translate = new Translate(bounds.x, bounds.y, 0);
            _resizePreview.RemoveFromClassList("is-hidden");
        }

        private void CommitResize()
        {
            UpdateViewport();
            if (!_isResizing) return;

            if (_bounds.size != _resizeBounds.size)
            {
                ResizeWindow(_resizeBounds.size);
            }

            CancelResize();
        }

        private void CancelResize()
        {
            _isResizing = false;
            _resizePreviewDirty = false;
            _resizePreview.AddToClassList("is-hidden");
        }

        private void ApplyWindow()
        {
            var bounds = PixelBounds(_bounds);

            _window.style.width = bounds.width;
            _window.style.height = bounds.height;
            _window.style.translate = new Translate(bounds.x, bounds.y, 0);
            _window.EnableInClassList("compact-window", _bounds.width < 760f);
            _window.EnableInClassList("narrow-window", _bounds.width < 540f);
            _rail.Apply(bounds, _viewport);
        }

        // 逻辑拖动保留小数, 主窗口与预览共用物理像素边界, 避免缩放后各自舍入.
        private Rect PixelBounds(Rect bounds)
        {
            if (_root.panel == null) return bounds;

            var origin = _root.WorldToLocal(RuntimePanelUtils.ScreenToPanel(_root.panel, Vector2.zero));
            var next = _root.WorldToLocal(RuntimePanelUtils.ScreenToPanel(_root.panel, Vector2.one));
            var step = new Vector2(Mathf.Abs(next.x - origin.x), Mathf.Abs(next.y - origin.y));

            if (step.x <= 0 || step.y <= 0 || float.IsNaN(step.sqrMagnitude) || float.IsInfinity(step.sqrMagnitude)) return bounds;

            var min = bounds.min - origin;
            var max = bounds.max - origin;

            min = new Vector2(Mathf.Round(min.x / step.x) * step.x, Mathf.Round(min.y / step.y) * step.y);
            max = new Vector2(Mathf.Round(max.x / step.x) * step.x, Mathf.Round(max.y / step.y) * step.y);
            return Rect.MinMaxRect(origin.x + min.x, origin.y + min.y, origin.x + max.x, origin.y + max.y);
        }

        private void MoveFloating(Vector2 position)
        {
            _dockEdge = 0;
            _floatingPosition = position;
            ApplyFloating();
        }

        private void DockFloating()
        {
            var remaining = Vector2.Max(Vector2.zero, _viewport - FloatingSize);
            var distances = new[]
            { _floatingPosition.x, remaining.x - _floatingPosition.x, _floatingPosition.y - FloatingMinimumY, remaining.y - _floatingPosition.y };
            var nearest = SNAP_DISTANCE;

            for (var i = 0; i < distances.Length; i++)
            {
                if (distances[i] <= nearest)
                {
                    nearest = distances[i];
                    _dockEdge = i + 1;
                }
            }

            ApplyFloating();
        }

        private void ApplyFloating()
        {
            var size = FloatingSize;
            var remaining = Vector2.Max(Vector2.zero, _viewport - size);

            _floatingPosition = new Vector2(Mathf.Clamp(_floatingPosition.x, 0, remaining.x), Mathf.Clamp(_floatingPosition.y, FloatingMinimumY, remaining.y));
            if (_dockEdge == 1)
            {
                _floatingPosition.x = 0;
            }

            if (_dockEdge == 2)
            {
                _floatingPosition.x = remaining.x;
            }

            if (_dockEdge == 3)
            {
                _floatingPosition.y = FloatingMinimumY;
            }

            if (_dockEdge == 4)
            {
                _floatingPosition.y = remaining.y;
            }

            _floating.style.width = size.x;
            _floating.style.height = size.y;
            _floating.style.translate = new Translate(_floatingPosition.x, _floatingPosition.y, 0);
            _floating.EnableInClassList("docked", _dockEdge != 0);
            _floatingPreview.UpdateGeometry(FloatingBounds, _viewport, _dockEdge);
        }

        // 浮标弹窗拥有独立的编辑状态, 不改变主窗口最小化状态.
        private void OnFloatingSettingsChanged(bool open) => e_onFloatingSettingsChanged?.Invoke(open);

        private void OnShortcutLayoutChanged()
        {
            if (_viewport.x > 0 && _viewport.y > 0) ApplyFloating();
        }

        private void UpdateVisibility()
        {
            _window.EnableInClassList("is-hidden", !_visible || IsMinimized);
            _rail.SetVisible(_visible && !IsMinimized);
            _floating.EnableInClassList("is-hidden", !_visible || !IsMinimized);
            _floatingPreview.SetVisible(_visible && IsMinimized);
        }

        private void CancelPointers()
        {
            _drag.Cancel();
            _scale.Cancel();
            CancelResize();
            _floatDrag.Cancel();
        }
    }
}

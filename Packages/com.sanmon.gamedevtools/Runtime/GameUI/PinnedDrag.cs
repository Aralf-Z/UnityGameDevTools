using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> 置顶行和网格共用拖拽, 捕获位于稳定宿主以免虚拟化回收中断提交. </summary>
    internal sealed class PinnedDrag : IDisposable
    {
        private readonly VisualElement _host;

        private readonly bool _macros;

        private readonly Dictionary<VisualElement, Binding> _bindings = new(); // 仅可见项参与命中.

        private readonly ScrollView _scroll;

        private readonly IVisualElementScheduledItem _scrollTask; // 仅拖动期间启用.

        private readonly TemplateContainer _preview; // 挂到文档顶层, 避免被列表和网格裁剪.

        private readonly Label _previewName; // 按下时的名称快照, 行回收不改变提示.

        private string _source;

        private VisualElement _sourceItem; // 仅用于来源外观, 不参与持久化和拖动身份.

        private VisualElement _target;

        private Vector2 _origin;

        private Vector2 _position;

        private bool _dragged;

        private bool _after; // 插入在目标之前或之后.

        private int _pointer = -1;

        /// <summary> 捕获宿主必须不随列表行回收而销毁. </summary>
        internal PinnedDrag(VisualElement host, bool macros)
        {
            _host = host;
            _macros = macros;
            _scroll = host as ScrollView ?? host.Q<ScrollView>();
            _preview = Factory.InstantiateTemplate("PinnedDragPreview");
            _preview.pickingMode = PickingMode.Ignore;
            _preview.usageHints = UsageHints.DynamicTransform;
            _preview.AddToClassList("pinned-drag-preview");
            _previewName = View.Require<Label>(_preview, "pinnedDragPreviewName");
            _scrollTask = host.schedule.Execute(AutoScroll)
                .Every(16);
            _scrollTask.Pause();
            host.RegisterCallback<PointerMoveEvent>(Move);
            host.RegisterCallback<PointerUpEvent>(Up);
            host.RegisterCallback<PointerCancelEvent>(CancelPointer);
            host.RegisterCallback<PointerCaptureOutEvent>(CaptureOut);
            host.RegisterCallback<KeyDownEvent>(KeyDown);
            host.RegisterCallback<DetachFromPanelEvent>(HostDetached);
        }

        internal void Attach(VisualElement item, VisualElement handle, Func<string> getId, Func<string> getName)
        {
            EventCallback<PointerDownEvent> down = evt =>
            {
                var id = getId();

                if (evt.button != 0 || id == null || !Config.GetPins(_macros)
                    .Contains(id)) return;

                Cancel();
                _source = id;
                _sourceItem = item;
                _previewName.text = getName() ?? id;
                _origin = evt.position;
                _position = _origin;
                _pointer = evt.pointerId;
                _host.CapturePointer(_pointer);
                _scrollTask.Resume();
                evt.StopImmediatePropagation();
            };

            handle.RegisterCallback(down);
            _bindings.Add(item, new Binding { id = getId, handle = handle, down = down });
        }

        /// <summary> 行回收只清除过期目标, 来源标识和捕获保留在稳定宿主上. </summary>
        internal void Recycle(VisualElement item)
        {
            if (_target == item)
            {
                ClearTarget();
            }

            if (_sourceItem == item)
            {
                ClearSource();
            }
        }

        internal void Detach(VisualElement item)
        {
            Recycle(item);
            if (!_bindings.TryGetValue(item, out var binding)) return;

            binding.handle.UnregisterCallback(binding.down);
            _bindings.Remove(item);
        }

        internal void Cancel()
        {
            var pointer = _pointer;

            _pointer = -1;
            _source = null;
            _dragged = false;
            _scrollTask.Pause();
            _preview.parent?.UnregisterCallback<KeyDownEvent>(KeyDown, TrickleDown.TrickleDown);
            _preview.RemoveFromHierarchy();
            ClearSource();
            ClearTarget();
            if (pointer >= 0 && _host.HasPointerCapture(pointer))
            {
                _host.ReleasePointer(pointer);
            }
        }

        public void Dispose()
        {
            Cancel();
            foreach (var item in _bindings.Keys.ToArray())
            {
                Detach(item);
            }

            _host.UnregisterCallback<PointerMoveEvent>(Move);
            _host.UnregisterCallback<PointerUpEvent>(Up);
            _host.UnregisterCallback<PointerCancelEvent>(CancelPointer);
            _host.UnregisterCallback<PointerCaptureOutEvent>(CaptureOut);
            _host.UnregisterCallback<KeyDownEvent>(KeyDown);
            _host.UnregisterCallback<DetachFromPanelEvent>(HostDetached);
        }

        private void Move(PointerMoveEvent evt)
        {
            if (evt.pointerId != _pointer) return;

            _position = evt.position;
            if (!_dragged && ((Vector2)evt.position - _origin).sqrMagnitude <= 16f) return;

            _dragged = true;
            UpdatePreview();
            UpdateTarget();
            evt.StopPropagation();
        }

        private void UpdateTarget()
        {
            ClearTarget();
            if (!_host.worldBound.Contains(_position)) return;

            foreach (var pair in _bindings)
            {
                var item = pair.Key;
                var id = pair.Value.id();

                if (item.panel == null || !item.visible || item.resolvedStyle.display == DisplayStyle.None || id == null || id == _source || !Config.GetPins(_macros)
                    .Contains(id) || !item.worldBound.Contains(_position))
                {
                    continue;
                }

                _target = item;
                _after = _macros
                    ? _position.x > item.worldBound.center.x
                    : _position.y > item.worldBound.center.y;
                if (_macros)
                {
                    item.AddToClassList(_after
                        ? "drop-right"
                        : "drop-left");
                }
                else
                {
                    item.AddToClassList(_after
                        ? "drop-bottom"
                        : "drop-top");
                }

                break;
            }
        }

        // 指针停在边缘也能跨越可视范围排序, 来源行回收不取消稳定捕获.
        private void AutoScroll()
        {
            if (!Application.isFocused || _host.panel == null)
            {
                Cancel();
                return;
            }

            if (_dragged)
            {
                UpdatePreview();
            }

            if (!_dragged || _scroll == null) return;

            var maximum = _scroll.verticalScroller.highValue;

            if (float.IsNaN(maximum) || float.IsInfinity(maximum)) return;

            maximum = Mathf.Max(0, maximum);
            var rect = _scroll.contentViewport.worldBound;
            var offset = _scroll.scrollOffset;
            var next = float.IsNaN(offset.y) || float.IsInfinity(offset.y)
                ? 0
                : Mathf.Clamp(offset.y, 0, maximum);

            if (maximum > 0 && rect.Contains(_position))
            {
                var edge = Mathf.Min(24f, rect.height * .25f);
                var delta = 0;
                if (_position.y < rect.yMin + edge)
                {
                    delta = -8;
                }
                else if (_position.y > rect.yMax - edge)
                {
                    delta = 8;
                }

                next = Mathf.Clamp(next + delta, 0, maximum);
            }

            if (next != offset.y)
            {
                _scroll.scrollOffset = new Vector2(offset.x, next);
            }

            UpdateTarget();
        }

        private void Up(PointerUpEvent evt)
        {
            if (evt.pointerId != _pointer || evt.button != 0) return;

            _position = evt.position;
            if (_dragged)
            {
                UpdateTarget();
            }

            var source = _source;
            var target = _target != null && _bindings.TryGetValue(_target, out var binding)
                ? binding.id()
                : null;
            var after = _after;
            var commit = _dragged && target != null && _host.worldBound.Contains(evt.position);

            Cancel();
            evt.StopImmediatePropagation();
            if (commit)
            {
                Config.MovePinned(source, target, _macros, after);
            }
        }

        private void ClearTarget()
        {
            if (_target == null) return;

            foreach (var name in new[] { "drop-left", "drop-right", "drop-top", "drop-bottom" })
            {
                _target.RemoveFromClassList(name);
            }

            _target = null;
        }

        private void UpdatePreview()
        {
            if (_host.panel == null) return;

            if (_preview.parent == null)
            {
                var desktop = _host.panel.visualTree.Q<VisualElement>("desktop") ?? _host.panel.visualTree;

                desktop.Add(_preview);
                desktop.RegisterCallback<KeyDownEvent>(KeyDown, TrickleDown.TrickleDown);
                _preview.BringToFront();
            }

            if (_sourceItem != null)
            {
                if (_bindings.TryGetValue(_sourceItem, out var binding) && binding.id() == _source)
                {
                    _sourceItem.AddToClassList("pin-drag-source");
                }
                else
                {
                    ClearSource();
                }
            }

            var parent = _preview.parent;
            var point = parent.WorldToLocal(_position);
            var size = _preview.layout.size;

            if (float.IsNaN(size.x) || size.x <= 0)
            {
                size.x = 220f;
            }

            if (float.IsNaN(size.y) || size.y <= 0)
            {
                size.y = 34f;
            }

            var bounds = parent.contentRect;
            var x = point.x + 14f;
            var y = point.y + 14f;

            if (x + size.x > bounds.xMax)
            {
                x = point.x - size.x - 14f;
            }

            if (y + size.y > bounds.yMax)
            {
                y = point.y - size.y - 14f;
            }

            x = Mathf.Clamp(x, bounds.xMin, Mathf.Max(bounds.xMin, bounds.xMax - size.x));
            y = Mathf.Clamp(y, bounds.yMin, Mathf.Max(bounds.yMin, bounds.yMax - size.y));
            _preview.style.translate = new Translate(x, y, 0);
        }

        private void ClearSource()
        {
            _sourceItem?.RemoveFromClassList("pin-drag-source");
            _sourceItem = null;
        }

        private void CancelPointer(PointerCancelEvent evt)
        {
            if (evt.pointerId == _pointer)
            {
                Cancel();
            }
        }

        private void CaptureOut(PointerCaptureOutEvent evt)
        {
            if (evt.pointerId == _pointer)
            {
                Cancel();
            }
        }

        private void KeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Escape && _pointer >= 0)
            {
                Cancel();
                evt.StopImmediatePropagation();
            }
        }

        private void HostDetached(DetachFromPanelEvent evt)
        {
            if (evt.target == _host)
            {
                Cancel();
            }
        }

        private sealed class Binding
        {
            internal Func<string> id;

            internal VisualElement handle;

            internal EventCallback<PointerDownEvent> down;
        }
    }
}

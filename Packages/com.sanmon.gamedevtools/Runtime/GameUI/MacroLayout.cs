using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> 宏编辑保持三栏, 窄窗口横向滚动, 中央编辑器占据剩余空间. </summary>
    internal sealed class MacroLayout : IDisposable
    {
        private const float LEFT_WIDTH = 180f;

        private const float RIGHT_WIDTH = 240f;

        private const float EDITOR_MIN = 280f;

        private const float GAP_WIDTH = 24f;

        private static bool ValidSize(float value) => value > 0 && !float.IsNaN(value) && !float.IsInfinity(value);

        private readonly VisualElement _root;

        private readonly ScrollView _scroll;

        private readonly VisualElement _columns;

        private bool _dirty = true;

        private bool _visible;

        private int _appearanceVersion = -1;

        internal MacroLayout(VisualElement root)
        {
            _root = View.Require<VisualElement>(root, "macroContent");
            _scroll = View.Require<ScrollView>(root, "macroColumnsScroll");
            _columns = View.Require<VisualElement>(root, "macroColumns");
            _scroll.contentViewport.RegisterCallback<GeometryChangedEvent>(Geometry);
            _root.RegisterCallback<AttachToPanelEvent>(Attached);
        }

        internal void Tick()
        {
            if (!_visible || _root.panel == null) return;

            if (_appearanceVersion != Factory.AppearanceVersion)
            {
                _appearanceVersion = Factory.AppearanceVersion;
                _dirty = true;
            }

            if (!_dirty) return;

            var size = _scroll.contentViewport.contentRect.size;

            if (!ValidSize(size.x) || !ValidSize(size.y)) return;

            // 保留编辑器最小宽度, 不隐藏或搬动右侧语法面板.
            _columns.style.width = Mathf.Max(size.x, LEFT_WIDTH + RIGHT_WIDTH + EDITOR_MIN + GAP_WIDTH * 2);
            _columns.style.height = size.y;
            _dirty = false;
        }

        internal void SetVisible(bool visible)
        {
            _visible = visible;
            if (visible)
            {
                _dirty = true;
            }
        }

        public void Dispose()
        {
            _scroll.contentViewport.UnregisterCallback<GeometryChangedEvent>(Geometry);
            _root.UnregisterCallback<AttachToPanelEvent>(Attached);
        }

        private void Attached(AttachToPanelEvent evt) => _dirty = true;

        private void Geometry(GeometryChangedEvent evt)
        {
            if (evt.oldRect.size != evt.newRect.size)
            {
                _dirty = true;
            }
        }
    }
}

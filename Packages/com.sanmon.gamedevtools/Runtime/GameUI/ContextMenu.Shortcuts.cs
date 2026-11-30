using System.Linq;
using Sanmon.GameDevTools.Extension;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sanmon.GameDevTools.GameUI
{
    internal sealed partial class ContextMenu
    {
        private const float HINT_GAP = 8f;

        private TemplateContainer _shortcutHint;

        private Label _shortcutHintText;

        private VisualElement _shortcutHintAnchor;

        private Vector2 _shortcutHintSize;

        private Vector2 _shortcutHintInset; // 框体样式延迟解析或变化时重新测量.

        private int _shortcutHintFontKey;

        private float _shortcutHintViewportWidth;

        private void AddMacroShortcuts(GenericDropdownMenu menu, VisualElement target, Binding binding, int revision, Macro macro)
        {
            if (macro == null || (!macro.IsBuiltIn && !Config.IsSavedMacro(macro.Id))) return;

            for (var index = 0; index < Config.FLOATING_MACRO_SHORTCUT_COUNT; index++)
            {
                var slot = index;
                var title = Localization.Format("macro.shortcut.slot", ("slot", slot + 1));

                menu.AddItem(title, false, () => Queue(target, binding, revision, () => Config.SetFloatingMacroShortcut(slot, macro.Id)));
                var row = menu.contentContainer[menu.contentContainer.childCount - 1];

                row.RegisterCallback<PointerEnterEvent>(evt => ShowShortcutHint(row, slot));
                row.RegisterCallback<PointerLeaveEvent>(evt => HideShortcutHint());
            }
        }

        private void ShowShortcutHint(VisualElement row, int slot)
        {
            var id = Config.GetFloatingMacroShortcutId(slot);
            var assigned = _macroSystem?.Macros.FirstOrDefault(macro => macro.Id == id);

            if (assigned == null || _menuRoot?.panel == null)
            {
                HideShortcutHint();
                return;
            }

            if (_shortcutHint == null)
            {
                _shortcutHint = Factory.InstantiateTemplate("MacroShortcutHint");
                _shortcutHint.AddToClassList("macro-shortcut-hint-layer");
                _shortcutHint.pickingMode = PickingMode.Ignore;
                _shortcutHintText = View.Require<Label>(_shortcutHint, "macroShortcutHintText");
                _shortcutHintText.parseEscapeSequences = false;
                _menuRoot.Add(_shortcutHint);
                TextOpacity.Track(_shortcutHint);
                _shortcutHint.schedule.Execute(PositionShortcutHint).Every(16);
            }

            _shortcutHintAnchor = row;
            _shortcutHintText.text = Localization.Format("macro.shortcut.overwrite", ("name", assigned.name));
            _shortcutHintSize = Vector2.zero;
            _shortcutHint.RemoveFromClassList("is-hidden");
            _shortcutHint.BringToFront();
            _shortcutHint.schedule.Execute(PositionShortcutHint);
        }

        private void HideShortcutHint()
        {
            _shortcutHintAnchor = null;
            _shortcutHint?.AddToClassList("is-hidden");
        }

        private void PositionShortcutHint()
        {
            if (_shortcutHintAnchor?.panel == null || _shortcutHint?.panel == null) return;

            var size = MeasureShortcutHint();
            var width = size.x;
            var height = Mathf.Min(_menuRoot.contentRect.height, size.y);
            var anchor = _menuRoot.WorldToLocal(_shortcutHintAnchor.worldBound);
            var x = anchor.xMax + HINT_GAP;

            if (x + width > _menuRoot.contentRect.width) x = anchor.xMin - HINT_GAP - width;

            _shortcutHint.style.width = width;
            _shortcutHint.style.height = height;
            _shortcutHint.style.left = Mathf.Clamp(x, 0f, Mathf.Max(0f, _menuRoot.contentRect.width - width));
            _shortcutHint.style.top = Mathf.Clamp(anchor.yMin, 0f, Mathf.Max(0f, _menuRoot.contentRect.height - height));
        }

        private Vector2 MeasureShortcutHint()
        {
            var fontKey = FontMetrics.GetKey(_shortcutHintText);
            var viewportWidth = _menuRoot.contentRect.width;
            var frame = _shortcutHintText.parent.resolvedStyle;
            var horizontalInset = frame.paddingLeft + frame.paddingRight + frame.borderLeftWidth + frame.borderRightWidth;
            var verticalInset = frame.paddingTop + frame.paddingBottom + frame.borderTopWidth + frame.borderBottomWidth;
            var inset = new Vector2(horizontalInset, verticalInset);

            if (_shortcutHintSize.x > 0f && _shortcutHintFontKey == fontKey && _shortcutHintViewportWidth == viewportWidth && _shortcutHintInset == inset) return _shortcutHintSize;

            var natural = _shortcutHintText.MeasureTextSize(_shortcutHintText.text, 0, VisualElement.MeasureMode.Undefined, 0, VisualElement.MeasureMode.Undefined);
            var width = Mathf.Min(viewportWidth, Mathf.Clamp(natural.x + horizontalInset, 140f, 280f));
            var wrapped = _shortcutHintText.MeasureTextSize(_shortcutHintText.text, Mathf.Max(0f, width - horizontalInset), VisualElement.MeasureMode.Exactly, 0, VisualElement.MeasureMode.Undefined);

            _shortcutHintFontKey = fontKey;
            _shortcutHintViewportWidth = viewportWidth;
            _shortcutHintInset = inset;
            _shortcutHintSize = new Vector2(width, wrapped.y + verticalInset);
            return _shortcutHintSize;
        }

        private void ReleaseShortcutHint()
        {
            _shortcutHintAnchor = null;
            _shortcutHint = null;
            _shortcutHintText = null;
        }
    }
}

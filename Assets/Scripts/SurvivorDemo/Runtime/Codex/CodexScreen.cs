using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sanmon.SurvivorDemo
{
    /// <summary> 图鉴界面负责导航和展示, 不修改对局对象或技能状态. </summary>
    public sealed class CodexScreen : IDisposable
    {
        private static readonly string[] _categoryNames = { "角色", "敌人", "玩家技能", "敌人技能" };

        public bool IsOpen { get; private set; }
        public CodexCategory Category { get; private set; }
        public int SelectedIndex { get; private set; }

        private readonly Arena _arena;
        private readonly VisualElement _root;
        private readonly ScrollView _scrEntries;
        private readonly ScrollView _scrDetails;
        private readonly Image _imgPreview;
        private readonly Label _txtCounter;
        private readonly Button _btnPrevious;
        private readonly Button _btnNext;
        private readonly Button[] _btnCategories = new Button[4];
        private readonly List<Button> _entryButtons = new();
        private readonly int[] _selections = new int[4];
        private List<CodexEntry> _entries = new();
        private CodexPreview _preview;
        private VisualElement _returnFocus;
        private Vector2 _dragStart, _scrollStart;
        private int _pointerId = -1;
        private bool _dragged;

        public CodexScreen(VisualElement parent, Arena arena, Action close)
        {
            _arena = arena;
            var template = Resources.Load<VisualTreeAsset>("SurvivorDemo/Codex");
            if (template == null) throw new InvalidOperationException("Missing SurvivorDemo/Codex UI template.");
            var styleSheet = Resources.Load<StyleSheet>("SurvivorDemo/CodexStyles");
            if (styleSheet == null) throw new InvalidOperationException("Missing SurvivorDemo/CodexStyles stylesheet.");
            var tree = template.CloneTree();
            _root = tree.Q("codexScreen");
            _root.RemoveFromHierarchy();
            _root.styleSheets.Add(styleSheet);
            parent.Add(_root);
            _scrEntries = _root.Q<ScrollView>("codexEntries");
            _scrDetails = _root.Q<ScrollView>("codexDetails");
            _imgPreview = _root.Q<Image>("codexPreview");
            _imgPreview.scaleMode = ScaleMode.ScaleToFit;
            _txtCounter = _root.Q<Label>("codexCounter");
            _btnPrevious = _root.Q<Button>("codexPrevious");
            _btnNext = _root.Q<Button>("codexNext");
            _btnPrevious.clicked += () => MoveSelection(-1);
            _btnNext.clicked += () => MoveSelection(1);
            _root.Q<Button>("closeCodex").clicked += close;
            BuildCategories();
            BindScrolling();
            _root.RegisterCallback<KeyDownEvent>(OnKeyDown);
            _root.RegisterCallback<GeometryChangedEvent>(OnGeometryChanged);
            _imgPreview.RegisterCallback<GeometryChangedEvent>(_ => ResizePreview());
            _root.style.display = DisplayStyle.None;
        }

        public void Open()
        {
            _returnFocus = _root.panel?.focusController.focusedElement as VisualElement;
            IsOpen = true;
            _root.style.display = DisplayStyle.Flex;
            _root.BringToFront();
            _preview ??= new CodexPreview();
            SelectCategory(Category);
            _root.Focus();
        }

        public void Hide()
        {
            if (!IsOpen) return;
            IsOpen = false;
            EndDrag();
            _root.style.display = DisplayStyle.None;
            _preview?.SetVisible(false);
            var focus = _returnFocus;
            focus?.schedule.Execute(() => focus.Focus());
        }

        public void SelectCategory(CodexCategory category)
        {
            if (!Enum.IsDefined(typeof(CodexCategory), category)) return;
            Category = category;
            _entries = CodexCatalog.Build(_arena, category);
            _scrEntries.Clear();
            _entryButtons.Clear();
            for (var i = 0; i < _btnCategories.Length; i++) _btnCategories[i].EnableInClassList("is-selected", i == (int)category);
            for (var i = 0; i < _entries.Count; i++) AddEntryButton(i);
            _scrEntries.scrollOffset = Vector2.zero;
            SelectEntry(Mathf.Clamp(_selections[(int)category], 0, Mathf.Max(0, _entries.Count - 1)));
        }

        public void SelectEntry(int index)
        {
            if (_entries.Count == 0)
            {
                ShowEmpty();
                return;
            }
            SelectedIndex = Mathf.Clamp(index, 0, _entries.Count - 1);
            _selections[(int)Category] = SelectedIndex;
            var entry = _entries[SelectedIndex];
            for (var i = 0; i < _entryButtons.Count; i++) _entryButtons[i].EnableInClassList("is-selected", i == SelectedIndex);
            _root.Q<Label>("codexId").text = _categoryNames[(int)Category] + " / " + entry.id;
            _root.Q<Label>("codexTitle").text = entry.title;
            _root.Q<Label>("codexTitle").style.color = entry.color;
            _root.Q<Label>("codexDescription").text = entry.description;
            _root.Q<Label>("codexPreviewCaption").text = "基础形态 / " + entry.title;
            BuildValues(entry);
            _scrDetails.scrollOffset = Vector2.zero;
            _txtCounter.text = (SelectedIndex + 1).ToString("00") + " / " + _entries.Count.ToString("00");
            _btnPrevious.SetEnabled(_entries.Count > 1);
            _btnNext.SetEnabled(_entries.Count > 1);
            if (IsOpen) _preview.Show(entry);
            ResizePreview();
            var button = _entryButtons[SelectedIndex];
            _scrEntries.schedule.Execute(() => { if (button.parent != null) _scrEntries.ScrollTo(button); });
        }

        public void MoveSelection(int direction)
        {
            if (_entries.Count == 0) return;
            var next = (SelectedIndex + direction) % _entries.Count;
            SelectEntry(next < 0 ? next + _entries.Count : next);
        }

        public void Tick(float deltaTime)
        {
            if (IsOpen) _preview?.Tick(deltaTime);
        }

        private void BuildCategories()
        {
            var tabs = _root.Q<ScrollView>("codexCategories");
            for (var i = 0; i < _categoryNames.Length; i++)
            {
                var category = (CodexCategory)i;
                var button = new Button(() => SelectCategory(category)) { text = _categoryNames[i], name = "codexCategory" + i };
                button.AddToClassList("codex-button");
                button.AddToClassList("codex-category");
                tabs.Add(button);
                _btnCategories[i] = button;
            }
        }

        private void AddEntryButton(int index)
        {
            var entry = _entries[index];
            var button = new Button(() => { if (!_dragged) SelectEntry(index); }) { text = entry.title, name = "codexEntry" + index, tooltip = entry.title };
            button.AddToClassList("codex-button");
            button.AddToClassList("codex-entry");
            _scrEntries.Add(button);
            _entryButtons.Add(button);
        }

        private void BuildValues(CodexEntry entry)
        {
            var values = _root.Q("codexValues");
            values.Clear();
            for (var i = 0; i < entry.values.Count; i++)
            {
                var value = entry.values[i];
                var row = new VisualElement();
                row.AddToClassList("codex-value");
                row.EnableInClassList("codex-value-alt", i % 2 == 0);
                var label = new Label(value.Key);
                label.AddToClassList("codex-value-label");
                var text = new Label(value.Value);
                text.AddToClassList("codex-value-text");
                row.Add(label);
                row.Add(text);
                values.Add(row);
            }
        }

        private void ShowEmpty()
        {
            SelectedIndex = 0;
            _root.Q<Label>("codexId").text = _categoryNames[(int)Category];
            _root.Q<Label>("codexTitle").text = "暂无条目";
            _root.Q<Label>("codexDescription").text = "此分类尚未配置对象。";
            _root.Q("codexValues").Clear();
            _txtCounter.text = "00 / 00";
            _btnPrevious.SetEnabled(false);
            _btnNext.SetEnabled(false);
            _preview?.SetVisible(false);
            _imgPreview.image = null;
        }

        private void ResizePreview()
        {
            if (!IsOpen || _preview == null || _entries.Count == 0) return;
            _preview.Resize(_imgPreview.contentRect.size);
            _imgPreview.image = _preview.Texture;
        }

        private void OnGeometryChanged(GeometryChangedEvent evt)
        {
            _root.EnableInClassList("is-compact", evt.newRect.width < 1100 || evt.newRect.height < 700);
        }

        private void OnKeyDown(KeyDownEvent evt)
        {
            if (evt.keyCode != KeyCode.LeftArrow && evt.keyCode != KeyCode.RightArrow) return;
            MoveSelection(evt.keyCode == KeyCode.LeftArrow ? -1 : 1);
            evt.StopPropagation();
            evt.PreventDefault();
        }

        private void BindScrolling()
        {
            _scrEntries.RegisterCallback<WheelEvent>(evt =>
            {
                var amount = Mathf.Abs(evt.delta.x) > Mathf.Abs(evt.delta.y) ? evt.delta.x : evt.delta.y;
                _scrEntries.scrollOffset += new Vector2(amount * 36, 0);
                evt.StopPropagation();
            }, TrickleDown.TrickleDown);
            _scrEntries.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.button != 0) return;
                _dragStart = evt.position;
                _scrollStart = _scrEntries.scrollOffset;
                _pointerId = evt.pointerId;
                _dragged = false;
            }, TrickleDown.TrickleDown);
            _scrEntries.RegisterCallback<PointerMoveEvent>(OnPointerMove, TrickleDown.TrickleDown);
            _scrEntries.RegisterCallback<PointerUpEvent>(_ => EndDrag(), TrickleDown.TrickleDown);
            _scrEntries.RegisterCallback<PointerCancelEvent>(_ => EndDrag());
            _scrEntries.RegisterCallback<PointerCaptureOutEvent>(_ => _pointerId = -1);
        }

        private void OnPointerMove(PointerMoveEvent evt)
        {
            if (_pointerId != evt.pointerId || (evt.pressedButtons & 1) == 0) return;
            var delta = evt.position.x - _dragStart.x;
            if (!_dragged && Mathf.Abs(delta) < 8) return;
            _dragged = true;
            _scrEntries.CapturePointer(evt.pointerId);
            _scrEntries.scrollOffset = _scrollStart - new Vector2(delta, 0);
            evt.StopPropagation();
        }

        private void EndDrag()
        {
            if (_pointerId >= 0 && _scrEntries.HasPointerCapture(_pointerId)) _scrEntries.ReleasePointer(_pointerId);
            _pointerId = -1;
        }

        public void Dispose()
        {
            Hide();
            _imgPreview.image = null;
            _preview?.Dispose();
            _preview = null;
            _root.RemoveFromHierarchy();
        }
    }
}

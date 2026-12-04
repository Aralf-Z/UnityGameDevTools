using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sanmon.GameDevTools.GameUI
{
    public sealed partial class ConsoleRenderer
    {
        public bool IsInputFieldFocus => IsVisible && !InputSuppressed && _input.panel?.focusController.focusedElement is VisualElement focus && (focus == _input || _input.Contains(focus));

        /// <summary> 通过普通 ChangeEvent 保留控制器的补全和历史处理. </summary>
        public string InputText
        {
            get => _input.value ?? string.Empty;
            set
            {
                value ??= string.Empty;
                if (_input.value == value)
                {
                    _textChanged?.Invoke(value);
                }
                else
                {
                    _input.value = value;
                }
            }
        }

        /// <summary> 光标左侧文本, 补全时保留右侧文本. </summary>
        public string InputTextToCursor
        {
            get => InputText[..Mathf.Clamp(_requestedCursor >= 0 ? _requestedCursor : _input.cursorIndex, 0, InputText.Length)];
            set
            {
                var cursor = InputTextToCursor.Length;

                InputText = value + InputText[cursor..];
            }
        }

        public bool IsAlternativeOptionsActive
        {
            get => _suggestionsVisible;
            set
            {
                _suggestionsVisible = value;
                _suggestions.EnableInClassList("is-hidden", !value);
            }
        }

        public List<string> AlternativeOptions
        {
            set
            {
                _alternatives.Clear();
                if (value != null)
                {
                    _alternatives.AddRange(value);
                }

                _suggestions.Rebuild();
            }
        }

        public int AlternativeOptionsIndex
        {
            set
            {
                _alternativeIndex = value;
                _suggestions.RefreshItems();
                if (value >= 0 && value < _alternatives.Count)
                {
                    _suggestions.ScrollToItem(value);
                }
            }
        }

        /// <summary> 仅 Console 可见时允许命令提交重新聚焦. </summary>
        public void ActivateInput()
        {
            if (!IsVisible || _disposed || InputSuppressed) return;

            _focusRequested = true;
        }

        public void Focus() => ActivateInput();

        public void QuitFocus()
        {
            _requestedCursor = -1;
            _focusRequested = false;
            _input.panel?.focusController.focusedElement?.Blur();
        }

        /// <summary> 同步光标和选择末端, 不保留历史文本选区. </summary>
        public void SetInputCursorPosition(int pos)
        {
            _requestedCursor = Mathf.Clamp(pos, 0, InputText.Length);
            _input.SelectRange(_requestedCursor, _requestedCursor);
        }

        public void BindOnSubmit(Action<string> callback) => _submit += callback;

        public void BindOnTextChanged(Action<string> callback) => _textChanged += callback;

        private void BindSuggestions(VisualTreeAsset itemTemplate)
        {
            _suggestions.itemsSource = _alternatives;
            _suggestions.makeItem = () =>
            {
                var item = Factory.InstantiateTemplate(itemTemplate);

                _text.Track(View.Require<Label>(item, "itemText"));
                return item;
            };
            _suggestions.destroyItem = element => _text.Untrack(View.Require<Label>(element, "itemText"));
            _suggestions.bindItem = (element, index) =>
            {
                _text.SetText(View.Require<Label>(element, "itemText"), _alternatives[index]);
                element.EnableInClassList("suggestion-selected", index == _alternativeIndex);
            };
        }

        private void RegisterInputCallbacks()
        {
            _input.RegisterValueChangedCallback(OnTextChanged);
            _input.RegisterCallback<KeyDownEvent>(OnKeyDown, TrickleDown.TrickleDown);
            _input.RegisterCallback<PointerDownEvent>(OnPointerDown, TrickleDown.TrickleDown);
            _input.RegisterCallback<NavigationMoveEvent>(OnNavigationMove, TrickleDown.TrickleDown);
            _input.RegisterCallback<NavigationSubmitEvent>(OnNavigationSubmit, TrickleDown.TrickleDown);
            _input.RegisterCallback<NavigationCancelEvent>(OnNavigationCancel, TrickleDown.TrickleDown);
        }

        // 等输入框布局完成后再恢复焦点和光标.
        private void UpdateInputFocus()
        {
            if (!InputSuppressed && _focusRequested && Time.frameCount > _visibleFrame)
            {
                _focusRequested = false;
                _input.Focus();
                SetInputCursorPosition(InputText.Length);
            }

            if (_requestedCursor >= 0)
            {
                _input.SelectRange(_requestedCursor, _requestedCursor);
                if (_input.cursorIndex == _requestedCursor)
                {
                    _requestedCursor = -1;
                }
            }
        }

        private void OpenInputHistory()
        {
            _focusRequested = false;
            IsAlternativeOptionsActive = false;
            if (_inputHistory.IsOpen)
            {
                _inputHistory.Close(true);
            }
            else
            {
                _inputHistory.Show();
            }
        }

        private void SelectInputHistory(string command)
        {
            InputText = command;
            IsAlternativeOptionsActive = false;
            SetInputCursorPosition(command.Length);
        }

        private void OnTextChanged(ChangeEvent<string> evt)
        {
            _requestedCursor = -1;
            _textChanged?.Invoke(evt.newValue);
        }

        private void OnPointerDown(PointerDownEvent evt)
        {
            _requestedCursor = -1;
            _focusRequested = false;
        }

        // 在 TextField 内部默认处理之前截获控制台快捷键.
        private void OnKeyDown(KeyDownEvent evt)
        {
            if (InputSuppressed)
            {
                evt.StopImmediatePropagation();
                return;
            }

            if (!IsVisible) return;

            if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter)
            {
                evt.StopImmediatePropagation();
                if (string.IsNullOrEmpty(UnityEngine.Input.compositionString))
                {
                    _submit?.Invoke(InputText);
                }
            }
            else if (evt.keyCode == KeyCode.Escape)
            {
                // TextField 的默认取消动作会撤销编辑并释放焦点.
                evt.PreventDefault();
                evt.StopImmediatePropagation();
            }
            else if (evt.keyCode == KeyCode.UpArrow || evt.keyCode == KeyCode.DownArrow || ToolShortcut.Matches(evt.keyCode, evt.ctrlKey, evt.altKey, evt.shiftKey, evt.commandKey))
            {
                evt.StopImmediatePropagation();
            }
            else if (evt.keyCode == KeyCode.LeftArrow || evt.keyCode == KeyCode.RightArrow || evt.keyCode == KeyCode.Home || evt.keyCode == KeyCode.End)
            {
                _requestedCursor = -1;
            }
        }

        private void OnNavigationMove(NavigationMoveEvent evt) => evt.StopImmediatePropagation();

        // 回车提交由 KeyDownEvent 处理, 不重复消费导航提交事件.
        private void OnNavigationSubmit(NavigationSubmitEvent evt) => evt.StopImmediatePropagation();

        private void OnNavigationCancel(NavigationCancelEvent evt) => evt.StopImmediatePropagation();
    }
}

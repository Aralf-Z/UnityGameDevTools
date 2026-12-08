using System;
using UnityEngine.UIElements;

namespace Sanmon.GameDevTools.GameUI
{
    internal static partial class MixedText
    {
        private sealed class Binding : IDisposable
        {
            internal TextElement Element { get; }

            internal bool RichText { get; }

            internal string Source { get; private set; } = string.Empty;

            internal string Rendered { get; private set; } = string.Empty;

            internal bool IsDisposed { get; private set; }

            internal bool IsControl { get; private set; }

            private MixedTextMode _mode;

            private VisualElement _controlOwner;

            private string _ownerClass;

            internal Binding(TextElement element)
            {
                Element = element;
                RichText = element.enableRichText;
            }

            internal void SetText(string source, MixedTextMode mode)
            {
                Source = source;
                _mode = mode;
                Apply();
            }

            internal void Refresh()
            {
                if (Element.text != Rendered)
                {
                    Unbind(Element);
                    return;
                }

                Apply();
            }

            private void Apply()
            {
                var owner = FindControl(Element);
                var indicator = Element.ClassListContains(INDICATOR_CLASS);
                IsControl = IsSingleIcon(Source) && _mode != MixedTextMode.Inline && (_mode == MixedTextMode.Control || owner != null || indicator);
                RemoveOwnerClass();
                if (IsControl)
                {
                    _controlOwner = owner ?? Element;
                    var className = owner != null
                        ? CONTROL_CLASS
                        : INDICATOR_CLASS;
                    if (!_controlOwner.ClassListContains(className))
                    {
                        _ownerClass = className;
                        _controlOwner.AddToClassList(className);
                    }
                }

                Rendered = Format(Source, RichText, IsControl);
                Element.enableRichText = true;
                Element.text = Rendered;
            }

            private void RemoveOwnerClass()
            {
                if (_controlOwner != null && _ownerClass != null)
                {
                    _controlOwner.RemoveFromClassList(_ownerClass);
                }

                _controlOwner = null;
                _ownerClass = null;
            }

            public void Dispose()
            {
                IsDisposed = true;
                RemoveOwnerClass();
                Element.enableRichText = RichText;
            }
        }
    }
}

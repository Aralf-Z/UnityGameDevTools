using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.UIElements.Experimental;

namespace Sanmon.GameDevTools.GameUI
{
    internal sealed partial class HelpWindow
    {
        private const int MAX_HISTORY_COUNT = 64;

        private static readonly CustomStyleProperty<Color> _linkAccent = new("--help-link-color");

        private readonly List<HelpPosition> _history = new();

        private HelpPosition? _requestedPosition;

        private string _pageLanguage;

        private string _pressedLink;

        private Vector3 _linkDownPosition;

        private Color _linkColor;

        private void InitializeLinks()
        {
            UpdateBackVisibility();
            _body.RegisterCallback<PointerDownLinkTagEvent>(LinkDown);
            _body.RegisterCallback<PointerUpLinkTagEvent>(LinkUp);
            _body.RegisterCallback<PointerCancelEvent>(LinkCancel);
            _unbind.Add(() =>
            {
                _body.UnregisterCallback<PointerDownLinkTagEvent>(LinkDown);
                _body.UnregisterCallback<PointerUpLinkTagEvent>(LinkUp);
                _body.UnregisterCallback<PointerCancelEvent>(LinkCancel);
            });
        }

        private HelpPosition CurrentPosition()
        {
            if (_requestedPosition.HasValue) return _requestedPosition.Value;

            var feature = _requestedFeature >= 0 ? _requestedFeature : SelectedFeature;

            if (_requestedFeature < 0 && _pages.Count > 0)
            {
                var page = _pages[_pageIndex];

                return new HelpPosition(_topic, feature, page.Offset, page.PartIndex, _pageLanguage);
            }

            return new HelpPosition(_topic, feature, 0);
        }

        private void NavigateTopic(HelpTopic topic, int featureIndex)
        {
            if (!IsOpen) return;

            var current = CurrentPosition();

            if (current.topic != topic || current.featureIndex != featureIndex)
            {
                ClearHistory();
            }

            ShowPosition(new HelpPosition(topic, featureIndex, 0));
        }

        private void NavigateLink(HelpPosition target)
        {
            if (!IsOpen || target.featureIndex >= HelpContents.Get(target.topic).Features.Count) return;

            var source = CurrentPosition();

            if (source.SameAs(target)) return;

            if (_history.Count == MAX_HISTORY_COUNT)
            {
                _history.RemoveAt(0);
            }

            _history.Add(source);
            UpdateBackVisibility();
            ShowPosition(target);
        }

        private void ShowPosition(HelpPosition position)
        {
            _pressedLink = null;
            _requestedPosition = position;
            SelectTopic(position.topic, position.featureIndex);
        }

        private void GoBack()
        {
            if (_history.Count == 0) return;

            var index = _history.Count - 1;
            var position = _history[index];

            _history.RemoveAt(index);
            UpdateBackVisibility();
            ShowPosition(position);
        }

        private void ClearHistory()
        {
            _history.Clear();
            _requestedPosition = null;
            _pressedLink = null;
            UpdateBackVisibility();
        }

        private void UpdateBackVisibility() => _btnBack.EnableInClassList("is-hidden", _history.Count == 0);

        private void LinkDown(PointerDownLinkTagEvent evt)
        {
            if (evt.button != 0) return;

            _pressedLink = evt.linkID;
            _linkDownPosition = evt.position;
        }

        private void LinkUp(PointerUpLinkTagEvent evt)
        {
            var id = _pressedLink;

            _pressedLink = null;
            if (evt.button != 0 || id != evt.linkID || Vector3.Distance(_linkDownPosition, evt.position) > 5f) return;

            // 原生链接点击也可能改变选区, 只用指针位移区分点击与拖选.
            if (!HelpLinks.TryGetTarget(id, out var target)) return;

            NavigateLink(target);
            evt.StopPropagation();
        }

        private void LinkCancel(PointerCancelEvent evt) => _pressedLink = null;

        // 使用正文实际透明度, 避免富文本颜色绕过整体透明度设置.
        private void RefreshLinkColor()
        {
            var color = _body.resolvedStyle.color;
            var alpha = color.a;

            if (_body.customStyle.TryGetValue(_linkAccent, out var accent))
            {
                color = accent;
            }

            color.a = alpha;
            if (_linkColor == color) return;

            _linkColor = color;
            if (_pages.Count > 0)
            {
                ShowBody(_pages[_pageIndex]);
            }
        }
    }
}

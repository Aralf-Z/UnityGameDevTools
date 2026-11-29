using System;
using System.Linq;
using UnityEngine.UIElements;

namespace Sanmon.GameDevTools.GameUI
{
    public sealed partial class OptionsPanel
    {
        private DropdownPopup _languageMenu;

        internal void RefreshLanguage()
        {
            foreach (var refresh in _refresh)
            {
                refresh();
            }

            _floatingSettings.RefreshLanguage();
        }

        private void BindLanguage(VisualElement root)
        {
            var field = View.Require<Button>(root, "uiLanguage");
            var title = View.Require<Label>(root, "uiLanguageName");

            _text.Track(field.parent.Q<Label>(className: "unity-base-field__label"));
            _text.Track(title);
            Action refresh = () => _text.SetText(title, Localization.Languages.First(entry => entry.code == Localization.ActiveLanguage).name);

            refresh();
            _refresh.Add(refresh);
            Action click = () =>
            {
                if (_appearance.IsChanging) return;

                if (_languageMenu?.IsOpen == true)
                {
                    _languageMenu.Close(true);
                    return;
                }

                _languageMenu ??= new DropdownPopup(field, field, Config.SELECTOR_VISIBLE_ITEMS);
                CloseSelectionMenus();
                var languages = Localization.Languages;

                _languageMenu.Show(languages.Select(entry => entry.name).ToArray(), index =>
                {
                    if (_visible && !_appearance.IsChanging)
                    {
                        _appearance.RequestLanguage(languages[index].code);
                    }
                });
            };

            field.clicked += click;
            _unbind.Add(() => field.clicked -= click);
        }
    }
}

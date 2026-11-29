using System.Collections.Generic;
using UnityEngine.UIElements;

namespace Sanmon.GameDevTools.GameUI
{
    public static partial class Factory
    {
        private static readonly Dictionary<VisualElement, TextOpacity> _menuOpacity = new();

        private static void ApplyMenuOpacity(VisualElement root)
        {
            if (root == null || _menuOpacity.ContainsKey(root)) return;

            _menuOpacity.Add(root, new TextOpacity(root));
        }

        private static void ReleaseMenuOpacity(VisualElement root)
        {
            if (!_menuOpacity.TryGetValue(root, out var opacity)) return;

            _menuOpacity.Remove(root);
            opacity.Dispose();
        }
    }
}

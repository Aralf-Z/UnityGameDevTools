using System;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> 使用导入阶段生成的主题图集, 运行时不拼接纹理或修改全局文字设置. </summary>
    internal static class NativeSprites
    {
        private static SpriteAsset _current;

        internal static string ResourcePath(string style)
        {
            var folder = style.StartsWith("UIStyle/", StringComparison.Ordinal)
                ? style.Substring("UIStyle/".Length)
                : style;
            return "Icon/" + folder + "/NativeIcons";
        }

        internal static SpriteAsset Require(string style)
        {
            var path = ResourcePath(style);
            var asset = ResourceLoader.Load<SpriteAsset>(path);
            if (asset == null)
            {
                throw new InvalidOperationException("Missing native text sprites: " + path + ". Let the GameDevTools icon importer finish before entering Play Mode or building.");
            }

            return asset;
        }

        internal static PanelTextSettings CreateSettings(PanelTextSettings source, SpriteAsset sprites)
        {
            var settings = source != null
                ? UnityEngine.Object.Instantiate(source)
                : ScriptableObject.CreateInstance<PanelTextSettings>();
            settings.hideFlags = HideFlags.DontSave;
            settings.defaultSpriteAsset = sprites;
            Use(sprites);
            return settings;
        }

        internal static void Use(SpriteAsset sprites) => _current = sprites;

        internal static bool Contains(string key) => _current != null && _current.GetSpriteIndexFromName(key) >= 0;
    }
}

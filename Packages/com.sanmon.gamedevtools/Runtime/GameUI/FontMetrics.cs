using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> 使用已解析字体样式识别测量变化, 不依赖配置通知与布局更新的先后顺序. </summary>
    internal static class FontMetrics
    {
        internal static int GetKey(VisualElement element)
        {
            var style = element.resolvedStyle;

            var font = HashCode.Combine(Factory.AppearanceVersion, Localization.Version, style.unityFontDefinition, style.unityFont, style.unityFontStyleAndWeight, style.fontSize, style.letterSpacing, style.wordSpacing);
            var transform = element.worldTransform;
            var scale = HashCode.Combine(Screen.width, Screen.height, Screen.dpi);
            var text = element as TextElement;
            return HashCode.Combine(font, style.unityParagraphSpacing, style.whiteSpace, text?.enableRichText, text?.parseEscapeSequences, transform.m00, transform.m11, scale);
        }
    }
}

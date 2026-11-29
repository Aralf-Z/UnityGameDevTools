using System;
using UnityEngine.UIElements;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> 使用已解析字体样式识别测量变化, 不依赖配置通知与布局更新的先后顺序. </summary>
    internal static class FontMetrics
    {
        internal static int GetKey(VisualElement element)
        {
            var style = element.resolvedStyle;

            return HashCode.Combine(Factory.AppearanceVersion, Localization.Version, style.unityFontDefinition, style.unityFont, style.unityFontStyleAndWeight, style.fontSize, style.letterSpacing, style.wordSpacing);
        }
    }
}

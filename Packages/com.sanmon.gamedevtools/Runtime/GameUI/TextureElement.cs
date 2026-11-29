using UnityEngine;
using UnityEngine.Scripting;
using UnityEngine.UIElements;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> 公共纹理槽位, 统一源图切片与显示厚度, 不参与布局和指针命中. </summary>
    [Preserve]
    public sealed class TextureElement : VisualElement
    {
        private const float SLICE_RATIO = .25f;

        private static readonly CustomStyleProperty<Texture2D> IMAGE_PROPERTY = new("--image");

        private static readonly CustomStyleProperty<float> BORDER_PROPERTY = new("--image-border-size");

        /// <summary> 先解析 none, 避免 Unity 2022.3 把关闭标记作为图片读取并产生警告. </summary>
        internal static Texture2D ReadImage(ICustomStyle custom, CustomStyleProperty<Texture2D> property)
        {
            var keyword = new CustomStyleProperty<string>(property.name);
            if (custom.TryGetValue(keyword, out var value) && value == "none") return null;

            return custom.TryGetValue(property, out var image)
                ? image
                : null;
        }

        private Texture2D _image;

        [Preserve]
        public TextureElement()
        {
            pickingMode = PickingMode.Ignore;
            RegisterCallback<CustomStyleResolvedEvent>(OnStyle);
            RegisterCallback<AttachToPanelEvent>(OnAttach);
        }

        // 边框统一取源图四边各 25%, 厚度为面板单位, 不依赖源图像素尺寸.
        private void OnStyle(CustomStyleResolvedEvent evt)
        {
            _image = ReadImage(evt.customStyle, IMAGE_PROPERTY);
            var border = 0f;
            if (evt.customStyle.TryGetValue(BORDER_PROPERTY, out var value) && !float.IsNaN(value) && !float.IsInfinity(value))
            {
                border = Mathf.Max(0f, value);
            }

            var slice = _image != null && border > 0f
                ? Mathf.Max(1, Mathf.RoundToInt(Mathf.Min(_image.width, _image.height) * SLICE_RATIO))
                : 0;
            style.backgroundImage = _image != null
                ? new StyleBackground(_image)
                : new StyleBackground(StyleKeyword.None);
            style.unitySliceLeft = slice;
            style.unitySliceRight = slice;
            style.unitySliceTop = slice;
            style.unitySliceBottom = slice;
            style.unitySliceScale = slice > 0 ? border / slice : 1f;
            RefreshFallback();
            MarkDirtyRepaint();
        }

        private void OnAttach(AttachToPanelEvent evt) => RefreshFallback();

        // 图片移除或切换到无素材风格时, 自动恢复浮标的公共矢量外观.
        private void RefreshFallback()
        {
            if (ClassListContains("texture-floating-badge"))
            {
                parent?.EnableInClassList("has-floating-badge-texture", _image != null);
            }
        }

        /// <summary> 使用 Unity 2022.3 的 UXML 工厂注册方式. </summary>
        [Preserve]
        public new class UxmlFactory : UxmlFactory<TextureElement, UxmlTraits>
        {
        }
    }
}

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting;
using UnityEngine.UIElements;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> 标题栏中间的平铺纹样, 两端透明渐隐, 不覆盖标题和窗口按钮. </summary>
    [Preserve]
    public sealed class HeaderPattern : VisualElement
    {
        private const int FADE_SEGMENTS = 8;

        private static readonly CustomStyleProperty<Texture2D> IMAGE_PROPERTY = new("--header-pattern-image");

        private static readonly CustomStyleProperty<Texture2D> DECORATION_PROPERTY = new("--header-decoration-image");

        private static readonly CustomStyleProperty<float> WIDTH_PROPERTY = new("--header-tile-width"); // 单次平铺宽度, 面板单位.

        private static readonly CustomStyleProperty<float> HEIGHT_PROPERTY = new("--header-tile-height");

        private static readonly CustomStyleProperty<float> FADE_PROPERTY = new("--header-fade"); // 左右端各自渐隐宽度, 面板单位.

        private readonly List<float> _edges = new(64);

        private Texture2D _image;

        private float _tileWidth = 256f;

        private float _tileHeight = 64f;

        private float _fadeWidth = 32f; // 窄空间自动缩短过渡, 避免两侧越界.

        [Preserve]
        public HeaderPattern()
        {
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            RegisterCallback<CustomStyleResolvedEvent>(OnStyle);
            RegisterCallback<GeometryChangedEvent>(OnGeometry);
        }

        private void OnStyle(CustomStyleResolvedEvent evt)
        {
            var custom = evt.customStyle;

            _image = TextureElement.ReadImage(custom, IMAGE_PROPERTY);
            if (TextureElement.ReadImage(custom, DECORATION_PROPERTY) != null)
            {
                _image = null;
            }

            _tileWidth = ReadSize(custom, WIDTH_PROPERTY, 256f);
            _tileHeight = ReadSize(custom, HEIGHT_PROPERTY, 64f);
            _fadeWidth = ReadSize(custom, FADE_PROPERTY, 32f);
            MarkDirtyRepaint();
        }

        private void OnGeometry(GeometryChangedEvent evt)
        {
            if (evt.oldRect.size != evt.newRect.size)
            {
                MarkDirtyRepaint();
            }
        }

        private void Draw(MeshGenerationContext context)
        {
            var rect = contentRect;

            if (_image == null || rect.width < .01f || rect.height < .01f || float.IsNaN(rect.width) || float.IsInfinity(rect.width)) return;

            var fade = Mathf.Min(_fadeWidth, rect.width * .5f);

            _edges.Clear();
            _edges.Add(0f);
            _edges.Add(rect.width);
            for (var x = _tileWidth; x < rect.width; x += _tileWidth)
            {
                _edges.Add(x);
            }

            for (var step = 1; step <= FADE_SEGMENTS; step++)
            {
                var x = fade * step / FADE_SEGMENTS;

                _edges.Add(x);
                _edges.Add(rect.width - x);
            }

            _edges.Sort();
            for (var index = _edges.Count - 1; index > 0; index--)
            {
                if (_edges[index] - _edges[index - 1] < .001f)
                {
                    _edges.RemoveAt(index);
                }
            }

            var mesh = context.Allocate((_edges.Count - 1) * 4, (_edges.Count - 1) * 6, _image);
            var uv = mesh.uvRegion;
            var imageTop = (rect.height - _tileHeight) * .5f;
            var top = Mathf.Max(0f, imageTop);
            var bottom = Mathf.Min(rect.height, imageTop + _tileHeight);
            var vTop = uv.yMin + (1f - (top - imageTop) / _tileHeight) * uv.height;
            var vBottom = uv.yMin + (1f - (bottom - imageTop) / _tileHeight) * uv.height;
            var tint = resolvedStyle.unityBackgroundImageTintColor;

            for (var index = 0; index < _edges.Count - 1; index++)
            {
                var left = _edges[index];
                var right = _edges[index + 1];
                var tileStart = Mathf.Floor((left + right) * .5f / _tileWidth) * _tileWidth;
                var uLeft = uv.xMin + Mathf.Clamp01((left - tileStart) / _tileWidth) * uv.width;
                var uRight = uv.xMin + Mathf.Clamp01((right - tileStart) / _tileWidth) * uv.width;
                var leftTint = FadeTint(tint, left, rect.width, fade);
                var rightTint = FadeTint(tint, right, rect.width, fade);

                mesh.SetNextVertex(MakeVertex(rect.xMin + left, rect.yMin + bottom, uLeft, vBottom, leftTint));
                mesh.SetNextVertex(MakeVertex(rect.xMin + left, rect.yMin + top, uLeft, vTop, leftTint));
                mesh.SetNextVertex(MakeVertex(rect.xMin + right, rect.yMin + top, uRight, vTop, rightTint));
                mesh.SetNextVertex(MakeVertex(rect.xMin + right, rect.yMin + bottom, uRight, vBottom, rightTint));
                var first = (ushort)(index * 4);

                mesh.SetNextIndex(first);
                mesh.SetNextIndex((ushort)(first + 1));
                mesh.SetNextIndex((ushort)(first + 2));
                mesh.SetNextIndex((ushort)(first + 2));
                mesh.SetNextIndex((ushort)(first + 3));
                mesh.SetNextIndex(first);
            }
        }

        private static Color32 FadeTint(Color tint, float x, float width, float fade)
        {
            tint.a *= Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(Mathf.Min(x, width - x) / fade));
            return tint;
        }

        // UV 映射到 Unity 分配的图集区域, 避免平铺采样到其他 UI 图片.
        private static Vertex MakeVertex(float x, float y, float u, float v, Color32 tint) => new()
        { position = new Vector3(x, y, Vertex.nearZ), uv = new Vector2(u, v), tint = tint };

        // 无效尺寸使用内置默认值, 不产生零除或无限平铺.
        private static float ReadSize(ICustomStyle custom, CustomStyleProperty<float> property, float fallback)
        {
            return custom.TryGetValue(property, out var value) && !float.IsNaN(value) && !float.IsInfinity(value) && value >= 1f
                ? value
                : fallback;
        }

        /// <summary> 使用 Unity 2022.3 的 UXML 工厂注册方式. </summary>
        [Preserve]
        public new class UxmlFactory : UxmlFactory<HeaderPattern, UxmlTraits>
        {
        }
    }
}

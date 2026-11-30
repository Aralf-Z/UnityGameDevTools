using UnityEngine.Scripting;
using UnityEngine.UIElements;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> 整数及预设索引滑条共用的控件, 点击后始终将滑块对齐到实际刻度. </summary>
    [Preserve]
    public sealed class SnappingSliderInt : SliderInt
    {
        public override int value
        {
            get => base.value;
            set
            {
                var previousValue = base.value;

                base.value = value;
                // Unity 点击轨道时先移动滑块, 同一刻度内的点击也需要刷新位置.
                if (base.value == previousValue)
                {
                    SetValueWithoutNotify(base.value);
                }
            }
        }

        [Preserve]
        public SnappingSliderInt()
        {
        }

        public SnappingSliderInt(string label, int start, int end) : base(label, start, end)
        {
        }

        /// <summary> 使用 Unity 2022.3 的 UXML 工厂注册方式. </summary>
        [Preserve]
        public new class UxmlFactory : UxmlFactory<SnappingSliderInt, SliderInt.UxmlTraits>
        {
        }
    }
}

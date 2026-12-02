using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> 控制台正文的整数刻度字号设置, 共用日志重排及配置持久化. </summary>
    internal sealed class ConsoleFontSize : IDisposable
    {
        private readonly SliderInt _field;

        private readonly ConsoleViewport _viewport;

        private readonly VisualElement _stack;

        private readonly VisualElement _ticks;

        private int _fontSize = -1;

        private bool _savePending;

        private float _saveAfter;

        internal ConsoleFontSize(VisualElement root, ConsoleViewport viewport)
        {
            _field = View.Require<SnappingSliderInt>(root, "consoleFontSize");
            _viewport = viewport;
            _stack = View.Require<VisualElement>(root, "consoleLogStack");
            _field.lowValue = Config.MIN_CONSOLE_FONT_SIZE;
            _field.highValue = Config.MAX_CONSOLE_FONT_SIZE;
            _field.pageSize = 0;
            _ticks = CreateTicks();
            _field.RegisterValueChangedCallback(OnChanged);
            Config.e_onChanged += Refresh;
            Refresh();
        }

        internal void Tick()
        {
            if (_fontSize != Config.ConsoleFontSize) Refresh();

            if (_savePending && Time.unscaledTime >= _saveAfter) Save();
        }

        internal void Refresh()
        {
            var size = Config.ConsoleFontSize;

            _field.SetValueWithoutNotify(size);
            if (_fontSize != size)
            {
                _fontSize = size;
                _viewport.SetFontSize(size);
                _stack.style.fontSize = size;
            }

            _field.tooltip = Localization.Format("console.fontSize.tooltip", ("value", size), ("min", Config.MIN_CONSOLE_FONT_SIZE), ("max", Config.MAX_CONSOLE_FONT_SIZE), ("default", Config.DEFAULT_CONSOLE_FONT_SIZE));
        }

        internal void Save()
        {
            if (!_savePending) return;

            if (Config.Save())
            {
                _savePending = false;
            }
            else
            {
                _saveAfter = Time.unscaledTime + Config.CONFIG_SAVE_RETRY_DELAY;
            }
        }

        public void Dispose()
        {
            Config.e_onChanged -= Refresh;
            _field.UnregisterValueChangedCallback(OnChanged);
            Save();
            _ticks.RemoveFromHierarchy();
        }

        private void OnChanged(ChangeEvent<int> evt)
        {
            if (evt.target != _field) return;

            Config.ConsoleFontSize = evt.newValue;
            _savePending = true;
            _saveAfter = Time.unscaledTime + Config.CONFIG_SAVE_DELAY;
            Refresh();
        }

        private VisualElement CreateTicks()
        {
            var ticks = new VisualElement { name = "consoleFontSizeTicks", pickingMode = PickingMode.Ignore };
            var drag = _field.Q(className: "unity-base-slider__drag-container");

            ticks.AddToClassList("console-font-size-ticks");
            drag.Insert(0, ticks);
            for (var size = Config.MIN_CONSOLE_FONT_SIZE; size <= Config.MAX_CONSOLE_FONT_SIZE; size++)
            {
                var tick = new VisualElement { pickingMode = PickingMode.Ignore };
                var position = (size - Config.MIN_CONSOLE_FONT_SIZE) / (float)(Config.MAX_CONSOLE_FONT_SIZE - Config.MIN_CONSOLE_FONT_SIZE);

                tick.AddToClassList("console-font-size-tick");
                tick.EnableInClassList("is-default", size == Config.DEFAULT_CONSOLE_FONT_SIZE);
                tick.style.left = Length.Percent(position * 100f);
                ticks.Add(tick);
            }

            TextOpacity.Track(ticks);
            return ticks;
        }
    }
}

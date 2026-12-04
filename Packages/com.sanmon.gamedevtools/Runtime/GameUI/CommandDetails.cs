using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;
using Sanmon.GameDevTools.Extension;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> 在主窗口外侧统一显示命令, 参数预设与宏的字段信息, 缓存图标解析结果. </summary>
    internal sealed class CommandDetails
    {
        internal static string DisplayName(ParamDefine define) => string.IsNullOrWhiteSpace(define.name)
            ? define.param ?? string.Empty
            : define.name;

        // 参数按声明顺序展示, 优先使用别名.
        private static string FormatCommandFields(CommandWrapper command)
        {
            var name = command.Command.name;
            var tags = command.Command.tag;
            var description = command.Command.description;
            var parameterNames = command.ParameterInfos.Select(info => string.IsNullOrWhiteSpace(info.alias)
                ? info.name
                : info.alias);
            var parameters = string.Join(", ", parameterNames);

            return FormatFields(("ui.CommandDetails.field.command", name), ("ui.CommandDetails.field.tags", tags), ("ui.CommandDetails.field.description", description), ("ui.CommandDetails.field.parameters", parameters));
        }

        // 空白字段使用占位文案, 其他内容保留原始换行和空格.
        private static string FormatFields(params (string labelKey, string value)[] fields)
        {
            var empty = Localization.Get("ui.CommandDetails.field.empty");
            var lines = fields.Select(field =>
            {
                var label = Localization.Get(field.labelKey);
                var value = string.IsNullOrWhiteSpace(field.value)
                    ? empty
                    : field.value;

                return Localization.Format("ui.CommandDetails.field.format", ("label", label), ("value", value));
            });

            return string.Join("\n", lines);
        }

        private readonly VisualElement _root;

        private readonly DetailsLayout _layout;

        private readonly Image _imgIcon;

        private readonly Label _name;

        private readonly Label _kind;

        private readonly Label _body;

        private readonly Dictionary<ParamDefine, Sprite> _icons = new(); // 成功和失败结果均缓存到工具销毁.

        private Func<string, Sprite> _iconLoader;

        private CommandWrapper _selected;

        private object _hovered; // 防止旧按钮退出事件覆盖新按钮的详情.

        private bool _visible; // 仅 Cheat 页面可见时显示.

        internal CommandDetails(VisualElement root)
        {
            _root = View.Require<VisualElement>(root, "commandHoverDetails");
            _imgIcon = View.Require<Image>(root, "hoverDetailIcon");
            _name = View.Require<Label>(root, "hoverDetailName");
            _kind = View.Require<Label>(root, "hoverDetailKind");
            _body = View.Require<Label>(root, "hoverDetailBody");
            _layout = new DetailsLayout(root);
        }

        internal void SetIconLoader(Func<string, Sprite> iconLoader)
        {
            _iconLoader = iconLoader;
            _icons.Clear();
        }

        internal void SetVisible(bool visible)
        {
            _visible = visible;
            _hovered = null;
            _root.EnableInClassList("is-hidden", !visible);
            RenderCommand(_selected);
        }

        internal void Select(CommandWrapper command)
        {
            _selected = command;
            _hovered = null;
            RenderCommand(command);
        }

        internal void Hover(CommandWrapper command)
        {
            if (!_visible || command == null || ReferenceEquals(_hovered, command)) return;

            _hovered = command;
            RenderCommand(command);
        }

        internal void Hover(ParamDefine define)
        {
            if (!_visible || define == null || ReferenceEquals(_hovered, define)) return;

            _hovered = define;
            _name.text = DisplayName(define);
            _kind.text = Localization.Get("ui.CommandDetails.Hover");
            _body.text = FormatFields(("ui.CommandDetails.field.parameters", define.param), ("ui.CommandDetails.field.tags", define.tag), ("ui.CommandDetails.field.description", define.desc));
            _imgIcon.sprite = ResolveIcon(define);
            _imgIcon.EnableInClassList("is-hidden", _imgIcon.sprite == null);
            _layout.SetText(_name.text, _kind.text, _body.text);
        }

        internal void Hover(Macro macro)
        {
            if (!_visible || macro == null || ReferenceEquals(_hovered, macro)) return;

            _hovered = macro;
            _imgIcon.sprite = null;
            _imgIcon.AddToClassList("is-hidden");
            _name.text = macro.name;
            _kind.text = macro.IsBuiltIn
                ? Localization.Get("ui.CommandDetails.Hover.4")
                : Localization.Get("ui.CommandDetails.Hover.5");
            _body.text = FormatFields(("ui.CommandDetails.field.description", macro.desc), ("ui.CommandDetails.field.body", macro.macro));
            _layout.SetText(_name.text, _kind.text, _body.text);
        }

        /// <summary> 仅当前悬停来源退出或回收时恢复默认详情. </summary>
        internal void Restore(object source)
        {
            if (source == null || !ReferenceEquals(_hovered, source)) return;

            _hovered = null;
            RenderCommand(_selected);
        }

        /// <summary> 尊重自定义加载器, 不存在的图标回退到文字且不会反复尝试. </summary>
        internal Sprite ResolveIcon(ParamDefine define)
        {
            if (_icons.TryGetValue(define, out var sprite)) return sprite;

            try
            {
                if (!string.IsNullOrWhiteSpace(define.iconAsset))
                {
                    if (define.iconLoader != null)
                    {
                        sprite = define.Icon;
                    }
                    else
                    {
                        sprite = _iconLoader != null
                            ? _iconLoader(define.iconAsset)
                            : Resources.Load<Sprite>(define.iconAsset);
                    }
                }
            }
            catch (Exception)
            {
                sprite = null;
            }

            _icons[define] = sprite;
            return sprite;
        }

        /// <summary> 加载器保留图标所有权, 此处只释放引用. </summary>
        internal void Clear()
        {
            SetVisible(false);
            _selected = null;
            _imgIcon.sprite = null;
            _icons.Clear();
        }

        /// <summary> 可见时仅在内容和几何变化后更新详情高度. </summary>
        internal void Tick()
        {
            if (_visible)
            {
                _layout.Tick();
            }
        }

        /// <summary> 按原悬停来源更新文案, 不改变所选命令或参数. </summary>
        internal void RefreshLanguage()
        {
            var source = _hovered;

            _hovered = null;
            if (source is ParamDefine preset)
            {
                Hover(preset);
            }
            else if (source is Macro macro)
            {
                Hover(macro);
            }
            else if (source is CommandWrapper command)
            {
                Hover(command);
            }
            else
            {
                RenderCommand(_selected);
            }
        }

        private void RenderCommand(CommandWrapper command)
        {
            _imgIcon.sprite = null;
            _imgIcon.AddToClassList("is-hidden");
            _name.text = command?.Alias ?? Localization.Get("ui.CommandDetails.RenderCommand");
            _kind.text = command == null
                ? Localization.Get("ui.CommandDetails.RenderCommand.2")
                : Localization.Get("ui.CommandDetails.RenderCommand.3");
            _body.text = command == null
                ? string.Empty
                : FormatCommandFields(command);
            _layout.SetText(_name.text, _kind.text, _body.text);
        }
    }
}

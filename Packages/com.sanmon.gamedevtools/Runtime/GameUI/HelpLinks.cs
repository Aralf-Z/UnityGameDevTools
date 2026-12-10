using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace Sanmon.GameDevTools.GameUI
{
    /// <summary> 帮助正文中的内部链接, 分页使用去除标记后的文本位置. </summary>
    internal static class HelpLinks
    {
        private static readonly Regex _markup = new(@"\[([^\]\r\n]+)\]\(help:([A-Za-z]+\.[1-9][0-9]*)\)", RegexOptions.Compiled);

        internal static HelpFeature Parse(string title, string source)
        {
            var text = new StringBuilder();
            var links = new List<HelpLink>();
            var offset = 0;

            foreach (Match match in _markup.Matches(source))
            {
                text.Append(source, offset, match.Index - offset);
                offset = match.Index + match.Length;
                if (TryGetTarget(match.Groups[2].Value, out var target))
                {
                    if (text.Length == 0 || !char.IsWhiteSpace(text[text.Length - 1]))
                    {
                        text.Append(' ');
                    }

                    links.Add(new HelpLink(text.Length, match.Groups[1].Length, target));
                    text.Append(match.Groups[1].Value);
                    if (offset == source.Length || !char.IsWhiteSpace(source[offset]))
                    {
                        text.Append(' ');
                    }
                }
                else
                {
                    text.Append(match.Groups[1].Value);
                }
            }

            text.Append(source, offset, source.Length - offset);
            return new HelpFeature(title, text.ToString(), links);
        }

        internal static bool TryGetTarget(string id, out HelpPosition target)
        {
            target = default;
            var parts = id.Split('.');

            if (parts.Length != 2 || !Enum.TryParse<HelpTopic>(parts[0], out var topic) || !int.TryParse(parts[1], out var feature) || feature < 1) return false;

            target = new HelpPosition(topic, feature - 1, 0);
            return true;
        }

        /// <summary> 普通正文保留代码字面量, 内嵌图标交给原生 Sprite 排版. </summary>
        internal static string Escape(string text) => MixedText.Escape(text);

        /// <summary> 跨页关键词在每页分别生成有效链接, 不把标记计入测量或返回位置. </summary>
        internal static string Format(string text, IReadOnlyList<HelpLink> links, int offset, Color color)
        {
            var result = new StringBuilder();
            var cursor = 0;
            var htmlColor = ColorUtility.ToHtmlStringRGBA(color);

            foreach (var link in links)
            {
                var start = Math.Max(0, link.start - offset);
                var end = Math.Min(text.Length, link.start + link.length - offset);

                if (end <= start) continue;

                result.Append(Escape(text.Substring(cursor, start - cursor)));
                result.Append("<link=\"").Append(link.target.Id).Append("\"><color=#").Append(htmlColor).Append('>');
                result.Append(Escape(text.Substring(start, end - start)));
                result.Append("</color></link>");
                cursor = end;
            }

            result.Append(Escape(text.Substring(cursor)));
            return result.ToString();
        }
    }

    internal readonly struct HelpLink
    {
        internal readonly int start;

        internal readonly int length;

        internal readonly HelpPosition target;

        internal HelpLink(int start, int length, HelpPosition target)
        {
            this.start = start;
            this.length = length;
            this.target = target;
        }
    }

    /// <summary> 同语言使用正文位置, 跨语言使用条目内页码. </summary>
    internal readonly struct HelpPosition
    {
        internal readonly HelpTopic topic;

        internal readonly int featureIndex;

        internal readonly int offset;

        internal readonly int partIndex;

        internal readonly string language;

        internal string Id => topic + "." + (featureIndex + 1);

        internal HelpPosition(HelpTopic topic, int featureIndex, int offset) : this(topic, featureIndex, offset, 1, null) { }

        internal HelpPosition(HelpTopic topic, int featureIndex, int offset, int partIndex, string language)
        {
            this.topic = topic;
            this.featureIndex = featureIndex;
            this.offset = offset;
            this.partIndex = partIndex;
            this.language = language;
        }

        internal bool SameAs(HelpPosition other) => topic == other.topic && featureIndex == other.featureIndex && offset == other.offset && partIndex == other.partIndex;
    }
}

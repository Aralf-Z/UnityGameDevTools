using NUnit.Framework;
using UnityEngine;
using UnityEngine.TextCore;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;
using Sanmon.GameDevTools.GameUI;

namespace Sanmon.GameDevTools.Tests
{
    public sealed class NativeTextTests
    {
        private SpriteAsset _sprites;

        [SetUp]
        public void SetUp()
        {
            _sprites = ScriptableObject.CreateInstance<SpriteAsset>();
            var metrics = new GlyphMetrics(64, 64, 0, 56, 64);
            var rectangle = new GlyphRect(0, 0, 64, 64);
            var glyph = new SpriteGlyph(0, metrics, rectangle, 1, 0);
            var character = new SpriteCharacter(0xE000, _sprites, glyph) { name = "copy" };

            _sprites.spriteGlyphTable.Add(glyph);
            _sprites.spriteCharacterTable.Add(character);
            _sprites.UpdateLookupTables();
            NativeSprites.Use(_sprites);
        }

        [TearDown]
        public void TearDown()
        {
            MixedText.Reset();
            NativeSprites.Use(null);
            Object.DestroyImmediate(_sprites);
        }

        [Test]
        public void PlainTextWithIconPreservesLiteralMarkup()
        {
            var label = new Label { enableRichText = false };
            const string SOURCE = "Task<T> <icon=copy>";

            MixedText.SetText(label, SOURCE);

            Assert.That(label.text, Is.EqualTo("Task<noparse><</noparse>T> <sprite name=\"copy\" tint=0>"));
            Assert.That(MixedText.GetText(label), Is.EqualTo(SOURCE));
            Assert.That(label.childCount, Is.Zero);
        }

        [Test]
        public void RichTextAndIconUseOneNativeTextElement()
        {
            var label = new Label { enableRichText = true };

            MixedText.SetText(label, "<color=red>消息</color><icon=copy>");

            Assert.That(label.text, Is.EqualTo("<color=red>消息</color><sprite name=\"copy\" tint=0>"));
            Assert.That(label.childCount, Is.Zero);
        }

        [Test]
        public void NoParseRegionKeepsItsOriginalLiteralIconToken()
        {
            var label = new Label { enableRichText = true };
            const string SOURCE = "<noparse><icon=copy></noparse> <icon=copy>";

            MixedText.SetText(label, SOURCE);

            Assert.That(label.text, Is.EqualTo("<noparse><icon=copy></noparse> <sprite name=\"copy\" tint=0>"));
        }

        [Test]
        public void SwitchingToPlainTextRestoresRichTextAndControlState()
        {
            var button = new Button { enableRichText = false };

            MixedText.SetText(button, "<icon=copy>");
            Assert.That(button.ClassListContains("icon-control"), Is.True);
            Assert.That(button.text, Does.Contain("<size=24>"));

            MixedText.SetText(button, "<literal>");

            Assert.That(button.text, Is.EqualTo("<literal>"));
            Assert.That(button.enableRichText, Is.False);
            Assert.That(button.ClassListContains("icon-control"), Is.False);
        }

        [Test]
        public void MissingIconCanRecoverAfterChangingTheme()
        {
            var label = new Label { enableRichText = false };

            NativeSprites.Use(null);
            MixedText.SetText(label, "<icon=copy>");
            Assert.That(label.text, Is.EqualTo("copy"));

            NativeSprites.Use(_sprites);
            MixedText.RefreshAll();

            Assert.That(label.text, Is.EqualTo("<sprite name=\"copy\" tint=0>"));
            Assert.That(MixedText.GetText(label), Is.EqualTo("<icon=copy>"));
        }

        [Test]
        public void NativeDisplayKeepsFullSourceAndChangesWrappingWithoutTruncation()
        {
            var label = new Label { enableRichText = false };
            using var display = new TextDisplay();
            display.Track(label);

            display.SetText(label, "完整的很长按钮名称");
            display.SetWrapping(label, true);
            display.Tick();

            Assert.That(label.text, Is.EqualTo("完整的很长按钮名称"));
            Assert.That(label.ClassListContains("native-ellipsis"), Is.True);
            Assert.That(label.ClassListContains("native-wrap"), Is.True);

            display.SetText(label, "ABC...");
            display.SetWrapping(label, false);
            display.Tick();

            Assert.That(label.text, Is.EqualTo("ABC..."));
            Assert.That(label.ClassListContains("native-wrap"), Is.False);
        }
    }
}

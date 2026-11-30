using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        public const int CombatTextCapacity = 96;
        private readonly CombatText[] _combatText = new CombatText[CombatTextCapacity];
        private int _combatTextWrite;
        private VisualElement _combatTextLayer;

        private sealed class CombatText
        {
            public Label label;
            public Enemy owner;
            public Vector3 position;
            public double amount;
            public float age, mergeUntil;
            public int kind;
            public bool active, dirty;
        }

        private void BuildCombatText(VisualElement parent)
        {
            _combatTextLayer = new VisualElement { name = "combatTextLayer", pickingMode = PickingMode.Ignore };
            _combatTextLayer.style.position = Position.Absolute;
            _combatTextLayer.style.left = _combatTextLayer.style.right = _combatTextLayer.style.top = _combatTextLayer.style.bottom = 0;
            _combatTextLayer.style.overflow = Overflow.Hidden;
            parent.Add(_combatTextLayer);
            for (var i = 0; i < _combatText.Length; i++)
            {
                var label = new Label { name = "combatText" + i, pickingMode = PickingMode.Ignore, focusable = false, enableRichText = false };
                label.style.position = Position.Absolute;
                label.style.left = label.style.top = 0;
                label.style.width = 180; label.style.height = 40;
                label.style.unityTextAlign = TextAnchor.MiddleCenter;
                label.style.unityFontStyleAndWeight = FontStyle.Bold;
                label.style.unityTextOutlineColor = Palette.Shadow;
                label.style.unityTextOutlineWidth = 1.5f;
                label.style.display = DisplayStyle.None;
                _combatTextLayer.Add(label);
                _combatText[i] = new CombatText { label = label };
            }
        }

        private void EmitEnemyDamage(Enemy enemy, float amount)
        {
            if (amount <= 0 || _combatTextLayer == null) return;
            var index = enemy.combatTextIndex;
            if (index >= 0)
            {
                var previous = _combatText[index];
                if (previous.active && ReferenceEquals(previous.owner, enemy) && previous.kind == 0 && Stats.Elapsed <= previous.mergeUntil)
                {
                    previous.amount += amount;
                    previous.dirty = true;
                    return;
                }
            }
            enemy.combatTextIndex = EmitCombatText(enemy.root.position + Vector3.up * (enemy.healthBar.localPosition.y + 0.3f), amount, 0, enemy);
        }

        private int EmitCombatText(Vector3 position, double amount, int kind, Enemy owner = null)
        {
            if (_combatTextLayer == null || amount <= 0) return -1;
            var index = _combatTextWrite++ % CombatTextCapacity;
            if (_combatTextWrite >= CombatTextCapacity) _combatTextWrite = 0;
            var item = _combatText[index];
            item.owner = owner; item.position = position; item.amount = amount; item.age = 0;
            item.mergeUntil = Stats.Elapsed + 0.08f; item.kind = kind; item.active = item.dirty = true;
            item.label.style.display = DisplayStyle.Flex;
            item.label.style.visibility = Visibility.Hidden;
            item.label.style.color = kind == 1 ? Palette.Gold : kind == 2 ? Palette.Enemy : Palette.Text;
            item.label.style.fontSize = kind == 1 ? 20 : 24;
            return index;
        }

        private void TickCombatText(float deltaTime)
        {
            if (_combatTextLayer == null || _camera == null) return;
            var width = _combatTextLayer.layout.width; var height = _combatTextLayer.layout.height;
            for (var i = 0; i < _combatText.Length; i++)
            {
                var item = _combatText[i];
                if (!item.active) continue;
                item.age += deltaTime;
                if (item.age >= 0.8f)
                {
                    item.active = false; item.owner = null; item.label.style.display = DisplayStyle.None; continue;
                }
                if (item.dirty)
                {
                    item.label.text = (item.kind == 1 ? "+" : item.kind == 2 ? "−" : string.Empty) + Math.Ceiling(item.amount).ToString("N0");
                    item.dirty = false;
                }
                var point = _camera.WorldToViewportPoint(item.position);
                var visible = point.z > 0 && point.x >= -0.05f && point.x <= 1.05f && point.y >= -0.05f && point.y <= 1.05f;
                item.label.style.visibility = visible ? Visibility.Visible : Visibility.Hidden;
                if (!visible) continue;
                var drift = (i % 3 - 1) * item.age * 18;
                item.label.style.translate = new Translate(point.x * width - 90 + drift, (1 - point.y) * height - 20 - item.age * 48 - (item.kind == 1 ? 24 : 0), 0);
                item.label.style.opacity = Mathf.Clamp01((0.8f - item.age) / 0.25f);
            }
        }

        private void ClearCombatText()
        {
            foreach (var item in _combatText)
            {
                if (item == null) continue;
                item.active = false; item.owner = null; item.label.style.display = DisplayStyle.None;
            }
            _combatTextWrite = 0;
        }
    }
}

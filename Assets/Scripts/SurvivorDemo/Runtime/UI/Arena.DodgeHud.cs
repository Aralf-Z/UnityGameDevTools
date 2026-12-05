using UnityEngine;
using UnityEngine.UIElements;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        private const float DODGE_HUD_WIDTH = 92;
        private const float DODGE_HUD_HEIGHT = 46;

        private DodgeChargeView _dodgeChargeHud, _shieldChargeHud;
        private Label _txtDodgeCharge, _txtShieldCharge;

        private void BuildDodgeChargeHud(VisualElement parent)
        {
            _dodgeChargeHud = BuildChargeView(parent, "dodgeChargeHud", false);
            _txtDodgeCharge = BuildChargeStatus(_dodgeChargeHud, "dodgeChargeStatus");
            _shieldChargeHud = BuildChargeView(parent, "shieldChargeHud", true);
            _txtShieldCharge = BuildChargeStatus(_shieldChargeHud, "shieldChargeStatus");
            _txtShieldCharge.style.left = _txtShieldCharge.style.right = 12;
        }

        private DodgeChargeView BuildChargeView(VisualElement parent, string name, bool shield)
        {
            var view = new DodgeChargeView(shield) { name = name };
            view.style.position = Position.Absolute;
            view.style.left = view.style.top = 0;
            view.style.width = DODGE_HUD_WIDTH;
            view.style.height = DODGE_HUD_HEIGHT;
            view.style.display = DisplayStyle.None;
            parent.Add(view);
            return view;
        }

        private Label BuildChargeStatus(VisualElement parent, string name)
        {
            var label = Text(parent, string.Empty, 14, Palette.Player);
            label.name = name;
            label.style.position = Position.Absolute;
            label.style.left = label.style.right = 20;
            label.style.top = 25;
            label.style.height = 20;
            label.style.marginTop = label.style.marginBottom = 0;
            label.style.paddingTop = label.style.paddingBottom = 0;
            label.style.backgroundColor = Palette.Alpha(Palette.Shadow, 0.92f);
            label.style.borderTopLeftRadius = label.style.borderTopRightRadius = 4;
            label.style.borderBottomLeftRadius = label.style.borderBottomRightRadius = 4;
            label.style.unityTextAlign = TextAnchor.MiddleCenter;
            return label;
        }

        private void RefreshDodgeChargeHud()
        {
            var cooldown = DodgeCooldown;
            _dodgeChargeHud.SetCharge(1 - Mathf.Clamp01(cooldown / SkillInterval(SkillKind.Dash)));
            _txtDodgeCharge.text = cooldown <= 0
                ? "空格"
                : cooldown.ToString("0.0") + "s";
            _txtDodgeCharge.style.color = cooldown <= 0 ? Palette.Player : Palette.Gold;
            _shieldChargeHud.SetCharge(1 - Mathf.Clamp01(ShieldCooldown / 10));
            _txtShieldCharge.text = "盾 " + ShieldCooldown.ToString("0.0") + "s";
            _txtShieldCharge.style.color = Palette.Gold;
        }

        private void TickDodgeChargeHud()
        {
            if (_dodgeChargeHud == null) return;
            var point = _camera.WorldToViewportPoint(PlayerPosition);
            var visible = !IsInMainMenu && !IsPaused && !IsChoosingReward && !IsCodexOpen && !IsLeaderboardOpen && !HasEnded;
            visible &= point.z > 0 && point.x >= 0 && point.x <= 1 && point.y >= 0 && point.y <= 1;
            _dodgeChargeHud.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            var shield = visible && Character == CharacterKind.Fighter;
            _shieldChargeHud.style.display = shield ? DisplayStyle.Flex : DisplayStyle.None;
            if (!visible) return;

            // 相机跟随更新后投影, 两个充能标记共同围绕人物脚底居中.
            var x = point.x * _gameHud.layout.width - DODGE_HUD_WIDTH * 0.5f;
            var y = (1 - point.y) * _gameHud.layout.height + 3;
            _dodgeChargeHud.style.translate = new Translate(x - (shield ? 37 : 0), y, 0);
            _shieldChargeHud.style.translate = new Translate(x + 37, y, 0);
        }

        private sealed class DodgeChargeView : VisualElement
        {
            private static void EllipsePath(Painter2D painter, Vector2 center, float progress)
            {
                var segments = Mathf.Max(1, Mathf.CeilToInt(progress * 64));
                painter.BeginPath();
                for (var i = 0; i <= segments; i++)
                {
                    var angle = -Mathf.PI * 0.5f + i / (float)segments * progress * Mathf.PI * 2;
                    var point = center + new Vector2(Mathf.Cos(angle) * 34, Mathf.Sin(angle) * 9);
                    if (i == 0) painter.MoveTo(point);
                    else painter.LineTo(point);
                }
            }

            private float _charge = 1;
            private readonly bool _shield;

            public DodgeChargeView(bool shield)
            {
                _shield = shield;
                pickingMode = PickingMode.Ignore;
                generateVisualContent += Draw;
            }

            public void SetCharge(float charge)
            {
                if (Mathf.Approximately(_charge, charge)) return;
                _charge = charge;
                MarkDirtyRepaint();
            }

            private void Draw(MeshGenerationContext context)
            {
                if (contentRect.width < 1 || contentRect.height < 1) return;
                var painter = context.painter2D;
                var center = new Vector2(contentRect.center.x, 13);
                painter.lineWidth = 6;
                painter.strokeColor = Palette.Shadow;
                painter.fillColor = Palette.Alpha(Palette.Shadow, 0.75f);
                EllipsePath(painter, center, 1);
                painter.ClosePath();
                painter.Fill();
                painter.Stroke();
                painter.lineWidth = 3;
                painter.strokeColor = Palette.Stone;
                EllipsePath(painter, center, 1);
                painter.Stroke();
                DrawCharge(painter, center);
            }

            private void DrawCharge(Painter2D painter, Vector2 center)
            {
                var color = _charge >= 1
                    ? Palette.Player
                    : Palette.Gold;
                painter.strokeColor = color;
                if (_charge > 0)
                {
                    EllipsePath(painter, center, _charge);
                    painter.Stroke();
                }
                painter.lineWidth = 2;
                if (_shield)
                {
                    DrawShield(painter, center);
                    return;
                }
                for (var i = 0; i < 2; i++)
                {
                    var start = center + new Vector2(-9 + i * 9, -3);
                    painter.BeginPath();
                    painter.MoveTo(start);
                    painter.LineTo(start + new Vector2(5, 3));
                    painter.LineTo(start + new Vector2(0, 6));
                    painter.Stroke();
                }
            }

            private void DrawShield(Painter2D painter, Vector2 center)
            {
                painter.BeginPath();
                painter.MoveTo(center + new Vector2(-5, -4));
                painter.LineTo(center + new Vector2(5, -4));
                painter.LineTo(center + new Vector2(5, 1));
                painter.LineTo(center + new Vector2(0, 5));
                painter.LineTo(center + new Vector2(-5, 1));
                painter.ClosePath();
                painter.Stroke();
            }

        }
    }
}

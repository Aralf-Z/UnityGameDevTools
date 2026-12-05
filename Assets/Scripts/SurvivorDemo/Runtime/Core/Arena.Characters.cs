using System;
using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        public CharacterKind SelectedCharacter { get; private set; } = CharacterKind.Ranger;
        public CharacterKind Character { get; private set; } = CharacterKind.Ranger;
        public float CooldownMultiplier => Character == CharacterKind.FireMage ? 0.7f : 1;
        public float RegenerationMultiplier => Character == CharacterKind.Fighter ? 2 : 1;
        public float ShieldRemaining => Mathf.Max(0, _shieldExpiresAt - Stats.Elapsed);
        public float ShieldCooldown => Mathf.Max(0, _nextShieldAt - Stats.Elapsed);

        private float _nextShieldAt = 10;
        private float _shieldExpiresAt;
        private RingEffect _fighterShieldRing;

        /// <summary> 选择下一局的角色, 不改变可继续的对局. </summary>
        public bool SelectCharacter(CharacterKind character)
        {
            if (!IsInMainMenu || !Enum.IsDefined(typeof(CharacterKind), character)) return false;
            if (!_skills.Get(Characters.StartingSkill(character)).enabled) return false;
            SelectedCharacter = character;
            RefreshCharacterSelection();
            return true;
        }

        private void ResetCharacter()
        {
            Character = SelectedCharacter;
            _nextShieldAt = 10;
            _shieldExpiresAt = 0;
            _fighterShieldRing = null;
            _dodgeTraits = 0;
            _enemyVisuals.ApplyPlayer(_playerBody.GetComponent<MeshRenderer>(), Character);
            _player.name = "Player / " + Characters.Name(Character);
        }

        private void TickCharacter()
        {
            if (Character != CharacterKind.Fighter) return;
            if (Stats.Shield > 0 && Stats.Elapsed >= _shieldExpiresAt) ClearShield();
            if (Stats.Elapsed >= _nextShieldAt)
            {
                // 只发放当前周期的护盾, 跳过已结束的窗口, 不叠加或延长旧护盾.
                var periodStart = Mathf.Floor(Stats.Elapsed / 10) * 10;
                _nextShieldAt = periodStart + 10;
                _shieldExpiresAt = periodStart + 5;
                if (Stats.Elapsed < _shieldExpiresAt)
                {
                    ClearShield();
                    Stats.Shield = Stats.MaxHealth * 0.2f;
                    _fighterShieldRing = Burst(PlayerPosition, 1.25f, Palette.Gold, _shieldExpiresAt - Stats.Elapsed, true);
                }
            }
            if (_fighterShieldRing != null) _fighterShieldRing.line.transform.position = PlayerPosition + Vector3.up * 0.25f;
        }

        private void ClearShield()
        {
            Stats.Shield = 0;
            RecycleRing(_fighterShieldRing);
            _fighterShieldRing = null;
        }
    }
}

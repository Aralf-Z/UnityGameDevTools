using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class CodexPreview
    {
        private void BuildModel(CodexEntry entry)
        {
            switch (entry.category)
            {
                case CodexCategory.Character: AddPlayer(Vector3.zero, entry.character); break;
                case CodexCategory.Enemy: AddEnemy(entry.enemy); break;
                case CodexCategory.Skill: AddSkill(entry); break;
                case CodexCategory.EnemySkill: AddEnemySkill(entry.enemySkill); break;
            }
        }

        private void AddPlayer(Vector3 position, CharacterKind kind = CharacterKind.Ranger)
        {
            var body = _enemyVisuals.CreatePlayer(_model, PREVIEW_LAYER);
            _enemyVisuals.ApplyPlayer(body, kind);
            body.transform.localPosition = position;
            body.transform.localRotation = Quaternion.Euler(0, 145, 0);
            AddShape("Player marker", PrimitiveType.Cylinder, _model, position + Vector3.up * 0.035f, new Vector3(1.25f, 0.025f, 1.25f), Palette.Shadow);
        }

        private void AddEnemy(EnemyDefinition enemy)
        {
            var body = _enemyVisuals.Create(_model, PREVIEW_LAYER);
            _enemyVisuals.Apply(body, enemy, EnemyVisuals.ModelScale(enemy, 0.5f));
            body.transform.localRotation = Quaternion.Euler(0, 145, 0);
        }

        private void AddSkill(CodexEntry entry)
        {
            _playerSkillPreview = new Arena.SkillExhibit(_model, entry.skill, entry.skillStats, _enemyVisuals, PREVIEW_LAYER);
        }
        private void AddEnemySkill(EnemySkillDefinition skill)
        {
            _enemySkillPreview = new EnemySkillVisuals(_model, PREVIEW_LAYER);
            var origin = _model.position;
            var mark = _enemySkillPreview.Telegraph(skill, origin, origin + Vector3.back * 4, 0.6f, _previewTime, exhibit: true);
            if (mark != null) mark.preview = true;
            if (skill.behavior != "Projectile" && skill.behavior != "Volley") return;
            for (var i = 0; i < Mathf.Min(skill.projectileCount, 7); i++)
            {
                var bolt = _enemyVisuals.CreateProjectile(_model, PREVIEW_LAYER, skill).transform;
                bolt.localRotation = Quaternion.Euler(0, 180 + (i - (skill.projectileCount - 1) * 0.5f) * skill.projectileSpread, 0);
                bolt.localPosition = bolt.localRotation * Vector3.forward * 2 + Vector3.up * 0.6f;
                bolt.localScale = Vector3.one * 0.6f;
            }
        }
    }
}

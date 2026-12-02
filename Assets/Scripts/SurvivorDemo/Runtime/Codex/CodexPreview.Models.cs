using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class CodexPreview
    {
        private void BuildModel(CodexEntry entry)
        {
            switch (entry.category)
            {
                case CodexCategory.Character: AddPlayer(Vector3.zero); break;
                case CodexCategory.Enemy: AddEnemy(entry.enemy); break;
                case CodexCategory.Skill: AddSkill(entry); break;
                case CodexCategory.EnemySkill: AddEnemySkill(entry.enemySkill); break;
            }
        }

        private void AddPlayer(Vector3 position)
        {
            var body = _enemyVisuals.CreatePlayer(_model, PREVIEW_LAYER);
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
            var stats = entry.skillStats;
            var color = stats.color;
            switch (entry.skill)
            {
                case SkillKind.Bolt: AddProjectiles(stats.projectileCount, color, false); break;
                case SkillKind.Orbit: AddOrbiters(stats); break;
                case SkillKind.Nova:
                    AddPlayer(Vector3.zero);
                    AddRing(_model, 2.1f, color);
                    AddRing(_model, 1.5f, color);
                    break;
                case SkillKind.Frost: AddField(color, true); break;
                case SkillKind.Lightning: AddLightning(color); break;
                case SkillKind.Flame: AddField(color, false); break;
                case SkillKind.Missile: AddProjectiles(stats.projectileCount, color, true); break;
                case SkillKind.Venom: AddVenom(color); break;
                case SkillKind.Dash: AddDash(color); break;
            }
        }

        private void AddProjectiles(int count, Color color, bool missile)
        {
            count = Mathf.Clamp(count, 1, 24);
            for (var i = 0; i < count; i++)
            {
                var x = (i - (count - 1) * 0.5f) * 0.65f;
                var shape = missile ? PrimitiveType.Capsule : PrimitiveType.Sphere;
                var scale = missile ? new Vector3(0.27f, 0.6f, 0.27f) : Vector3.one * 0.45f;
                var body = AddShape("Projectile", shape, _model, new Vector3(x, 1, 0), scale, color);
                body.transform.localRotation = Quaternion.Euler(90, 0, 0);
                AddShape("Trail", PrimitiveType.Cube, _model, new Vector3(x, 1, -0.9f), new Vector3(0.08f, 0.08f, 1), color);
            }
        }

        private void AddOrbiters(SkillStats stats)
        {
            AddPlayer(Vector3.zero);
            AddRing(_model, 1.9f, Palette.Grid);
            var count = Mathf.Clamp(stats.orbiterCount, 1, 24);
            for (var i = 0; i < count; i++)
            {
                var angle = i * Mathf.PI * 2 / count;
                var position = new Vector3(Mathf.Cos(angle) * 1.9f, stats.orbitHeight, Mathf.Sin(angle) * 1.9f);
                AddShape("Orbit blade", PrimitiveType.Cube, _model, position, new Vector3(0.22f, 0.12f, 0.85f), stats.color);
            }
        }

        private void AddField(Color color, bool frost)
        {
            AddRing(_model, 2, color);
            for (var i = 0; i < 9; i++)
            {
                var angle = i * 2.39996f;
                var radius = i % 3 * 0.55f;
                var position = new Vector3(Mathf.Cos(angle) * radius, 0.55f, Mathf.Sin(angle) * radius);
                var scale = new Vector3(0.22f, 0.5f + (i % 3) * 0.2f, 0.22f);
                var shape = frost ? PrimitiveType.Cube : PrimitiveType.Capsule;
                var body = AddShape(frost ? "Ice crystal" : "Flame", shape, _model, position, scale, color);
                body.transform.localRotation = Quaternion.Euler(0, i * 35, (i % 3 - 1) * 18);
            }
        }

        private void AddLightning(Color color)
        {
            var points = new[] { new Vector3(0.3f, 3.4f, 0), new Vector3(-0.5f, 2.2f, 0), new Vector3(0.5f, 2.2f, 0), new Vector3(-0.25f, 0.15f, 0) };
            for (var i = 1; i < points.Length; i++)
            {
                var vector = points[i] - points[i - 1];
                var body = AddShape("Lightning", PrimitiveType.Cube, _model, (points[i] + points[i - 1]) * 0.5f, new Vector3(0.18f, 0.18f, vector.magnitude), color);
                body.transform.localRotation = Quaternion.LookRotation(vector);
            }
            AddRing(_model, 1.25f, color);
        }

        private void AddVenom(Color color)
        {
            AddRing(_model, 2, color);
            for (var i = 0; i < 7; i++)
            {
                var angle = i * 2.39996f;
                var position = new Vector3(Mathf.Cos(angle) * 1.2f, 0.2f + (i % 3) * 0.35f, Mathf.Sin(angle) * 1.2f);
                AddShape("Venom bubble", PrimitiveType.Sphere, _model, position, Vector3.one * (0.25f + i * 0.04f), color);
            }
        }

        private void AddDash(Color color)
        {
            AddPlayer(new Vector3(0, 0, 0.8f));
            for (var i = 1; i <= 3; i++)
                AddShape("Dash trail", PrimitiveType.Cube, _model, new Vector3((i - 2) * 0.35f, 0.8f, -0.8f), new Vector3(0.08f, 0.08f, 1.8f - i * 0.2f), color);
        }

        private void AddEnemySkill(EnemySkillDefinition skill)
        {
            _enemySkillPreview = new EnemySkillVisuals(_model, PREVIEW_LAYER);
            var origin = _model.position;
            var mark = _enemySkillPreview.Telegraph(skill, origin, origin + Vector3.back * 4, 0.6f, _previewTime);
            if (mark != null) mark.preview = true;
            if (skill.behavior != "Projectile" && skill.behavior != "Volley") return;
            for (var i = 0; i < Mathf.Min(skill.projectileCount, 7); i++)
            {
                var bolt = _enemyVisuals.CreateProjectile(_model, PREVIEW_LAYER).transform;
                bolt.localRotation = Quaternion.Euler(0, 180 + (i - (skill.projectileCount - 1) * 0.5f) * skill.projectileSpread, 0);
                bolt.localPosition = bolt.localRotation * Vector3.forward * 2 + Vector3.up * 0.6f;
                bolt.localScale = Vector3.one * 0.6f;
            }
        }
    }
}

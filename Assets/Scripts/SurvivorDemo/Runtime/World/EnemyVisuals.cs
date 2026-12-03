using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    /// <summary>玩家与怪物的固定低面数造型；战斗和图鉴共用网格。</summary>
    internal sealed class EnemyVisuals : IDisposable
    {
        private const float PIECE_BASE_HEIGHT = 0.12f;
        internal static string FormName(EnemyDefinition enemy)
        {
            var rank = Mathf.Clamp(enemy.strength, 1, 3) - 1;
            return enemy.archetype switch
            {
                "Tank" => new[] { "矮身岩拳", "塔盾铁卫", "石柱巨像" }[rank],
                "Warrior" => new[] { "双角斥刃", "宽肩双镰", "披甲重斧" }[rank],
                "Agile" => new[] { "四足迅兽", "低伏刺客", "展翼影兽" }[rank],
                _ => new[] { "长弓游魂", "持杖咒师", "矮身魔炮" }[rank]
            };
        }
        private readonly Dictionary<(string, int), Mesh> _meshes = new();
        private readonly Dictionary<Color, Material> _materials = new();
        private readonly Shader _shader;

        public EnemyVisuals()
        {
            _shader = Resources.Load<Shader>("SurvivorDemo/EnemySurface");
            if (_shader == null) throw new InvalidOperationException("Missing SurvivorDemo/EnemySurface shader.");
        }

        public MeshRenderer Create(Transform parent, int layer = 0)
        {
            var body = new GameObject("Enemy Form", typeof(MeshFilter), typeof(MeshRenderer));
            body.layer = layer;
            body.transform.SetParent(parent, false);
            return body.GetComponent<MeshRenderer>();
        }

        public MeshRenderer CreatePlayer(Transform parent, int layer = 0)
        {
            var body = Create(parent, layer);
            body.name = "Player / Masked Ranger";
            if (!_meshes.TryGetValue(("Player", 0), out var mesh))
            {
                var form = new Form();
                form.Player();
                _meshes.Add(("Player", 0), mesh = form.Build("Player Ranger"));
            }
            body.GetComponent<MeshFilter>().sharedMesh = mesh;
            body.sharedMaterial = MaterialFor(Palette.Player);
            body.transform.localScale = new Vector3(1, 2, 1);
            return body;
        }

        public MeshRenderer CreateProjectile(Transform parent, int layer = 0, EnemySkillDefinition skill = null)
        {
            var body = Create(parent, layer);
            body.name = "Hostile Barbed Bolt";
            ApplyProjectile(body, skill);
            return body;
        }

        public void ApplyProjectile(Renderer body, EnemySkillDefinition skill)
        {
            var style = skill == null ? EnemySkillVisuals.Appearance.Arrow : EnemySkillVisuals.Look(skill);
            var key = ("Projectile", (int)style);
            if (!_meshes.TryGetValue(key, out var mesh))
            {
                var form = new Form();
                form.Projectile(style);
                _meshes.Add(key, mesh = form.Build("Hostile Barbed Bolt / " + style));
            }
            body.GetComponent<MeshFilter>().sharedMesh = mesh;
            body.sharedMaterial = MaterialFor(Palette.Danger);
        }

        private Material MaterialFor(Color color)
        {
            if (_materials.TryGetValue(color, out var material)) return material;
            material = new Material(_shader) { name = "Character " + ColorUtility.ToHtmlStringRGB(color), color = color, enableInstancing = true };
            _materials.Add(color, material);
            return material;
        }

        public void Apply(Renderer renderer, EnemyDefinition enemy, Vector3 scale)
        {
            var key = (enemy.archetype, enemy.strength);
            if (!_meshes.TryGetValue(key, out var mesh))
            {
                var builder = new Form();
                switch (enemy.archetype)
                {
                    case "Tank": builder.Tank(enemy.strength); break;
                    case "Agile": builder.Agile(enemy.strength); break;
                    case "Ranged": builder.Ranged(enemy.strength); break;
                    default: builder.Warrior(enemy.strength); break;
                }
                builder.Differentiate(enemy.archetype, enemy.strength);
                mesh = builder.Build(enemy.archetype + " " + enemy.strength);
                _meshes.Add(key, mesh);
            }
            renderer.GetComponent<MeshFilter>().sharedMesh = mesh;
            renderer.sharedMaterial = MaterialFor(enemy.color);
            renderer.transform.localScale = scale;
            renderer.transform.localPosition = Vector3.up * (PIECE_BASE_HEIGHT - mesh.bounds.min.y * scale.y);
            ApplyPieceBase(renderer.transform.parent, renderer.gameObject.layer, enemy.color, Mathf.Max(scale.x, scale.z) * 0.72f);
        }

        private void ApplyPieceBase(Transform parent, int layer, Color color, float radius)
        {
            // 底座是棋子根节点的子物体，身体的朝向和悬浮不会带动底座离地。
            var root = parent.Find("Enemy Chess Base");
            if (root == null)
            {
                var body = new GameObject("Enemy Chess Base", typeof(MeshFilter), typeof(MeshRenderer));
                body.layer = layer;
                root = body.transform;
                root.SetParent(parent, false);
            }
            if (!_meshes.TryGetValue(("Chess Base", 0), out var mesh))
            {
                var form = new Form();
                form.PieceBase();
                _meshes.Add(("Chess Base", 0), mesh = form.Build("Chess Base"));
            }
            root.GetComponent<MeshFilter>().sharedMesh = mesh;
            root.GetComponent<MeshRenderer>().sharedMaterial = MaterialFor(color);
            root.localScale = new Vector3(radius, 1, radius);
        }

        // 统一以脚底为原点；Scale 仍表示个体大小，不暴露模型形状参数。
        public static Vector3 ModelScale(EnemyDefinition enemy, float sample)
        {
            var scale = Vector3.Lerp(enemy.scaleMin, enemy.scaleMax, sample);
            var height = enemy.archetype == "Tank" ? (enemy.strength == 3 ? 2 : 1) :
                enemy.archetype == "Ranged" && enemy.strength > 1 ? 1 : 2;
            return new Vector3(scale.x, scale.y * height, scale.z);
        }

        public void Dispose()
        {
            foreach (var mesh in _meshes.Values) UnityEngine.Object.Destroy(mesh);
            foreach (var material in _materials.Values) UnityEngine.Object.Destroy(material);
            _meshes.Clear();
            _materials.Clear();
        }

        private sealed class Form
        {
            private readonly List<Vector3> _vertices = new();
            private readonly List<Color> _colors = new();
            private readonly List<int> _triangles = new();
            private static readonly Color Shell = Color.white;
            private static readonly Color Plate = new(0.66f, 0.70f, 0.76f, 1);
            private static readonly Color Dark = new(0.26f, 0.31f, 0.38f, 1);
            private static readonly Color Mask = Palette.Alpha(Palette.Shadow, 0);
            private static readonly Color Bone = Palette.Alpha(Color.Lerp(Palette.Stone, Palette.Text, 0.70f), 0);
            private static readonly Color Eye = Palette.Alpha(Palette.Gold, 0);

            public void PieceBase()
            {
                // 矮圆台、上下倒角和系别色细边；所有怪物共享一份网格。
                const int sides = 16;
                Loft(new[] { Vector3.up * 0.012f, Vector3.up * 0.035f, Vector3.up * 0.085f },
                    new[] { Vector2.one * 0.94f, Vector2.one, Vector2.one }, sides, Mask);
                Loft(new[] { Vector3.up * 0.085f, Vector3.up * 0.105f },
                    new[] { Vector2.one, Vector2.one * 0.96f }, sides, Plate);
                Loft(new[] { Vector3.up * 0.105f, Vector3.up * PIECE_BASE_HEIGHT },
                    new[] { Vector2.one * 0.96f, Vector2.one * 0.91f }, sides, Mask);
            }

            public void Player()
            {
                // 短披风、浅色面罩和不对称护肩；脚底原点和单网格也供冲刺残影使用。
                Loft(new[] { new Vector3(0, 0.27f, -0.14f), new Vector3(0, 0.51f, -0.11f), new Vector3(0, 0.67f, -0.04f) },
                    new[] { new Vector2(0.41f, 0.16f), new Vector2(0.28f, 0.12f), new Vector2(0.23f, 0.10f) }, 7, Dark, true);
                Blob(new Vector3(0, 0.49f, 0), new Vector3(0.48f, 0.40f, 0.34f), Shell);
                Blob(new Vector3(0, 0.78f, 0.03f), new Vector3(0.55f, 0.36f, 0.43f), Bone);
                Blob(new Vector3(0, 0.78f, 0.24f), new Vector3(0.43f, 0.15f, 0.065f), Mask);
                var visor = Palette.Alpha(Palette.Player, 0);
                Triangle(new Vector3(-0.17f, 0.80f, 0.283f), new Vector3(-0.13f, 0.755f, 0.283f), new Vector3(0.17f, 0.80f, 0.283f), visor);
                Triangle(new Vector3(-0.13f, 0.755f, 0.283f), new Vector3(0.13f, 0.755f, 0.283f), new Vector3(0.17f, 0.80f, 0.283f), visor);
                Blob(new Vector3(0, 0.64f, 0.02f), new Vector3(0.57f, 0.11f, 0.38f), Shell);
                Horn(new Vector3(-0.14f, 0.65f, -0.12f), new Vector3(-0.46f, 0.47f, -0.45f), 0.095f, Bone);
                Gem(new Vector3(0, 0.49f, 0.19f), new Vector3(0.105f, 0.12f, 0.07f), Eye);
                for (var side = -1; side <= 1; side += 2)
                {
                    Limb(new Vector3(side * 0.14f, 0.31f, 0), new Vector3(side * 0.17f, 0.07f, 0.025f), 0.085f, Dark);
                    Blob(new Vector3(side * 0.17f, 0.06f, 0.10f), new Vector3(0.20f, 0.12f, 0.29f), Plate);
                    Limb(new Vector3(side * 0.27f, 0.59f, 0), new Vector3(side * 0.33f, 0.36f, 0.08f), 0.085f, Shell);
                }
                Blob(new Vector3(-0.29f, 0.61f, 0), new Vector3(0.26f, 0.16f, 0.30f), Bone);
                Horn(new Vector3(0.34f, 0.37f, 0.11f), new Vector3(0.39f, 0.11f, 0.34f), 0.065f, Bone);
            }

            public void Projectile(EnemySkillVisuals.Appearance style)
            {
                if (style == EnemySkillVisuals.Appearance.Rock)
                {
                    Blob(Vector3.zero, new Vector3(0.86f, 0.78f, 1), Dark, 6);
                    Gem(new Vector3(0, 0.18f, 0.34f), new Vector3(0.38f, 0.34f, 0.34f), Shell);
                    return;
                }
                if (style == EnemySkillVisuals.Appearance.Fire)
                {
                    Blob(Vector3.zero, new Vector3(0.72f, 0.72f, 0.9f), Shell, 6);
                    for (var side = -1; side <= 1; side += 2)
                        Horn(new Vector3(side * 0.20f, 0, -0.2f), new Vector3(side * 0.36f, 0.15f, -0.85f), 0.17f, Shell);
                    Gem(new Vector3(0, 0.27f, 0.12f), new Vector3(0.3f, 0.18f, 0.36f), Palette.Alpha(Palette.DangerHot, 0));
                    return;
                }
                Tube(new[] { new Vector3(0, 0, -0.62f), Vector3.zero, new Vector3(0, 0, 0.85f) }, new[] { 0.025f, 0.34f, 0.002f }, Shell);
                for (var side = -1; side <= 1; side += 2)
                    Horn(new Vector3(side * 0.16f, 0, -0.10f), new Vector3(side * 0.48f, 0, -0.62f), 0.12f, Dark);
                Tube(new[] { new Vector3(0, 0.08f, -0.16f), new Vector3(0, 0.08f, 0.48f) }, new[] { 0.11f, 0.002f }, Palette.Alpha(Palette.DangerHot, 0));
                if (style == EnemySkillVisuals.Appearance.Knives)
                    for (var side = -1; side <= 1; side += 2)
                        Horn(new Vector3(side * 0.15f, 0, 0.2f), new Vector3(side * 0.78f, 0, -0.13f), 0.18f, Shell);
                if (style == EnemySkillVisuals.Appearance.HeavyBolt)
                    for (var side = -1; side <= 1; side += 2)
                        Limb(new Vector3(side * 0.34f, 0, -0.60f), new Vector3(side * 0.34f, 0, 0.50f), 0.09f, Dark);
            }

            public void Differentiate(string archetype, int rank)
            {
                // 改变整副身架，避免同系只靠颜色和几根附加尖刺区分。
                var proportions = Vector3.one;
                if (archetype == "Tank") proportions = rank == 1 ? new Vector3(1.22f, 0.82f, 1.1f) : rank == 2 ? new Vector3(0.86f, 1.1f, 0.9f) : new Vector3(0.86f, 1.22f, 0.9f);
                if (archetype == "Warrior") proportions = rank == 1 ? new Vector3(0.85f, 1.05f, 0.9f) : rank == 2 ? new Vector3(1.38f, 0.84f, 1.15f) : new Vector3(0.92f, 1.2f, 1);
                if (archetype == "Agile") proportions = rank == 1 ? new Vector3(0.9f, 0.78f, 1.3f) : rank == 2 ? new Vector3(1.1f, 0.88f, 1.1f) : new Vector3(1.18f, 1.08f, 1);
                if (archetype == "Ranged") proportions = rank == 1 ? new Vector3(0.78f, 1.18f, 0.9f) : rank == 2 ? new Vector3(1.12f, 0.93f, 1) : new Vector3(1.55f, 0.72f, 1.25f);
                for (var i = 0; i < _vertices.Count; i++) _vertices[i] = Vector3.Scale(_vertices[i], proportions);
                if (archetype == "Tank" && rank == 2)
                {
                    Blob(new Vector3(-0.47f, 0.53f, 0.43f), new Vector3(0.67f, 0.94f, 0.15f), Dark, 6);
                    Gem(new Vector3(-0.47f, 0.55f, 0.53f), new Vector3(0.16f, 0.37f, 0.08f), Eye);
                }
                if (archetype == "Tank" && rank == 3)
                    for (var side = -1; side <= 1; side += 2)
                        Horn(new Vector3(side * 0.3f, 0.82f, -0.2f), new Vector3(side * 0.42f, 1.43f, -0.3f), 0.16f, Plate);
                if (archetype == "Warrior" && rank == 3)
                    Horn(new Vector3(0.47f, 0.86f, 0.15f), new Vector3(0.86f, 0.95f, 0.35f), 0.28f, Bone);
                if (archetype == "Agile" && rank == 1)
                    for (var side = -1; side <= 1; side += 2)
                        Limb(new Vector3(side * 0.16f, 0.30f, 0.34f), new Vector3(side * 0.28f, 0.045f, 0.56f), 0.06f, Dark);
                if (archetype == "Agile" && rank == 3)
                    for (var side = -1; side <= 1; side += 2)
                    {
                        var a = new Vector3(side * 0.17f, 0.65f, -0.12f);
                        var b = new Vector3(side * 1.18f, 0.98f, -0.22f);
                        var c = new Vector3(side * 0.73f, 0.26f, -0.44f);
                        Triangle(a, b, c, Dark); Triangle(c, b, a, Dark);
                    }
                if (archetype == "Ranged" && rank == 2)
                {
                    Limb(new Vector3(0.58f, 0.2f, 0.06f), new Vector3(0.58f, 1.25f, 0.06f), 0.035f, Dark);
                    Gem(new Vector3(0.58f, 1.31f, 0.06f), new Vector3(0.27f, 0.30f, 0.24f), Eye);
                }
                if (archetype == "Ranged" && rank == 3)
                {
                    Tube(new[] { new Vector3(0, 0.37f, 0.39f), new Vector3(0, 0.37f, 0.90f) }, new[] { 0.22f, 0.17f }, Dark);
                    Gem(new Vector3(0, 0.37f, 0.96f), new Vector3(0.22f, 0.22f, 0.12f), Eye);
                }
            }

            public void Tank(int rank)
            {
                Blob(new Vector3(0, 0.48f, -0.03f), new Vector3(0.86f, 0.68f, 0.67f), Plate);
                Blob(new Vector3(0, 0.63f, 0.22f), new Vector3(0.55f, 0.42f, 0.32f), Shell);
                Blob(new Vector3(0, 0.70f, 0.39f), new Vector3(0.39f, 0.18f, 0.075f), Mask);
                Eyes(0.70f, 0.435f, 0.10f, 0.07f);
                for (var side = -1; side <= 1; side += 2)
                {
                    Blob(new Vector3(side * 0.26f, 0.13f, 0.08f), new Vector3(0.32f, 0.26f, 0.40f), Dark);
                    Blob(new Vector3(side * 0.48f, 0.60f, -0.02f), new Vector3(0.39f, 0.41f, 0.49f), Shell);
                    Blob(new Vector3(side * 0.50f, 0.27f, 0.15f), new Vector3(0.28f, 0.37f, 0.32f), Plate);
                    Horn(new Vector3(side * 0.37f, 0.76f, -0.14f), new Vector3(side * 0.56f, 0.95f, -0.21f), 0.12f, Shell);
                    if (rank > 1) Horn(new Vector3(side * 0.46f, 0.64f, -0.22f), new Vector3(side * 0.75f, 0.79f, -0.35f), 0.12f, Plate);
                    if (rank > 2) Horn(new Vector3(side * 0.17f, 0.78f, -0.18f), new Vector3(side * 0.23f, 1.07f, -0.28f), 0.10f, Bone);
                }
                Gem(new Vector3(0, 0.41f, 0.34f), new Vector3(0.13f, 0.20f, 0.08f), Eye);
                if (rank == 2)
                {
                    // 铁盾卫：宽阔单侧盾臂，与双拳石甲和背冠巨像区分。
                    Blob(new Vector3(-0.55f, 0.42f, 0.33f), new Vector3(0.56f, 0.67f, 0.16f), Dark, 6);
                    Blob(new Vector3(-0.55f, 0.43f, 0.43f), new Vector3(0.42f, 0.53f, 0.08f), Plate, 6);
                    Gem(new Vector3(-0.55f, 0.44f, 0.48f), new Vector3(0.14f, 0.22f, 0.07f), Eye);
                }
                if (rank == 3)
                {
                    Blob(new Vector3(0, 0.72f, -0.24f), new Vector3(0.65f, 0.47f, 0.34f), Dark);
                    Blob(new Vector3(0.55f, 0.23f, 0.17f), new Vector3(0.48f, 0.39f, 0.46f), Shell);
                }
            }

            public void Warrior(int rank)
            {
                Blob(new Vector3(0, 0.48f, -0.02f), new Vector3(0.67f, 0.54f, 0.43f), Shell);
                Blob(new Vector3(0, 0.43f, 0.20f), new Vector3(0.38f, 0.36f, 0.10f), Dark);
                Blob(new Vector3(0, 0.75f, 0.06f), new Vector3(0.53f, 0.35f, 0.42f), Shell);
                Blob(new Vector3(0, 0.74f, 0.27f), new Vector3(0.39f, 0.17f, 0.055f), Mask);
                Eyes(0.76f, 0.31f, 0.105f, 0.065f);
                for (var side = -1; side <= 1; side += 2)
                {
                    Limb(new Vector3(side * 0.18f, 0.32f, 0), new Vector3(side * 0.23f, 0.08f, 0.07f), 0.115f, Dark);
                    Blob(new Vector3(side * 0.24f, 0.07f, 0.16f), new Vector3(0.26f, 0.14f, 0.36f), Plate);
                    Limb(new Vector3(side * 0.31f, 0.60f, 0), new Vector3(side * 0.46f, 0.32f, 0.10f), 0.13f, Shell);
                    Horn(new Vector3(side * 0.46f, 0.39f, 0.15f), new Vector3(side * 0.40f, 0.16f, 0.48f), 0.105f, Bone);
                    Horn(new Vector3(side * 0.19f, 0.84f, 0), new Vector3(side * (0.37f + rank * 0.035f), 1.02f, -0.10f), 0.10f, Plate);
                    if (rank > 1) Horn(new Vector3(side * 0.29f, 0.62f, -0.04f), new Vector3(side * 0.52f, 0.81f, -0.12f), 0.11f, Plate);
                }
                if (rank > 2) Horn(new Vector3(0, 0.83f, -0.08f), new Vector3(0, 1.10f, -0.16f), 0.105f, Bone);
                if (rank == 2)
                {
                    Horn(new Vector3(-0.47f, 0.34f, 0.13f), new Vector3(-0.70f, 0.17f, 0.51f), 0.17f, Bone);
                    Horn(new Vector3(0.47f, 0.34f, 0.13f), new Vector3(0.70f, 0.17f, 0.51f), 0.17f, Bone);
                }
                if (rank == 3)
                {
                    Blob(new Vector3(-0.35f, 0.61f, 0.03f), new Vector3(0.40f, 0.30f, 0.38f), Dark);
                    Limb(new Vector3(0.50f, 0.26f, 0.12f), new Vector3(0.50f, 0.73f, 0.17f), 0.045f, Dark);
                    Horn(new Vector3(0.50f, 0.72f, 0.17f), new Vector3(0.68f, 0.89f, 0.30f), 0.20f, Bone);
                    Loft(new[] { new Vector3(0, 0.22f, -0.22f), new Vector3(0, 0.65f, -0.18f) },
                        new[] { new Vector2(0.38f, 0.10f), new Vector2(0.24f, 0.08f) }, 6, Dark, true);
                }
            }

            public void Agile(int rank)
            {
                Blob(new Vector3(0, 0.43f, -0.03f), new Vector3(0.43f, 0.40f, 0.62f), Shell);
                Blob(new Vector3(0, 0.63f, 0.24f), new Vector3(0.48f, 0.29f, 0.43f), Shell);
                Blob(new Vector3(0, 0.63f, 0.46f), new Vector3(0.36f, 0.14f, 0.075f), Mask);
                Eyes(0.65f, 0.51f, 0.10f, 0.06f);
                for (var side = -1; side <= 1; side += 2)
                {
                    Limb(new Vector3(side * 0.17f, 0.37f, -0.14f), new Vector3(side * 0.35f, 0.20f, -0.30f), 0.10f, Plate);
                    Limb(new Vector3(side * 0.35f, 0.20f, -0.30f), new Vector3(side * 0.29f, 0.05f, 0.18f), 0.065f, Dark);
                    Horn(new Vector3(side * 0.28f, 0.06f, 0.12f), new Vector3(side * 0.32f, 0.035f, 0.40f), 0.075f, Bone);
                    Horn(new Vector3(side * 0.17f, 0.72f, 0.16f), new Vector3(side * 0.37f, 1.0f, -0.15f), 0.10f, Dark);
                    Horn(new Vector3(side * 0.21f, 0.47f, -0.08f), new Vector3(side * (0.56f + rank * 0.06f), 0.64f, -0.50f), 0.13f, Plate);
                    if (rank > 1) Horn(new Vector3(side * 0.19f, 0.44f, -0.19f), new Vector3(side * 0.51f, 0.38f, -0.62f), 0.095f, Dark);
                }
                Horn(new Vector3(0, 0.38f, -0.28f), new Vector3(0, 0.53f, -0.76f), 0.09f, Shell);
                if (rank > 2) Gem(new Vector3(0, 0.76f, 0.30f), new Vector3(0.095f, 0.16f, 0.08f), Bone);
                if (rank == 2)
                {
                    // 刺客：低伏、短耳、前置匕首；不再只是跑兽多一对刺。
                    for (var i = 0; i < _vertices.Count; i++)
                    {
                        var point = _vertices[i];
                        point.z += point.y * 0.18f;
                        point.y *= 0.78f;
                        if (point.y > 0.60f) point.y = 0.60f + (point.y - 0.60f) * 0.4f;
                        _vertices[i] = point;
                    }
                    for (var side = -1; side <= 1; side += 2)
                        Horn(new Vector3(side * 0.24f, 0.30f, 0.30f), new Vector3(side * 0.42f, 0.22f, 0.78f), 0.08f, Bone);
                }
                if (rank == 3)
                {
                    for (var side = -1; side <= 1; side += 2)
                        Horn(new Vector3(side * 0.21f, 0.49f, -0.13f), new Vector3(side * 0.91f, 0.81f, -0.30f), 0.19f, Dark);
                }
            }

            public void Ranged(int rank)
            {
                // 锯齿下摆和展开的侧翼形成悬浮斗篷轮廓。
                Loft(new[] { new Vector3(0, 0.16f, -0.04f), new Vector3(0, 0.43f, 0), new Vector3(0, 0.70f, 0), new Vector3(0, 0.91f, -0.04f) },
                    new[] { new Vector2(0.34f, 0.24f), new Vector2(0.23f, 0.19f), new Vector2(0.31f, 0.24f), new Vector2(0.015f, 0.015f) }, 8, Shell, true);
                Blob(new Vector3(0, 0.68f, 0.22f), new Vector3(0.38f, 0.35f, 0.10f), Mask);
                Gem(new Vector3(0, 0.69f, 0.28f), new Vector3(0.25f, 0.26f, 0.055f), Bone);
                Eyes(0.71f, 0.32f, 0.068f, 0.035f, true);
                Gem(new Vector3(0, 0.43f, 0.21f), new Vector3(0.095f, 0.15f, 0.06f), Eye);
                for (var side = -1; side <= 1; side += 2)
                {
                    Horn(new Vector3(side * 0.23f, 0.61f, -0.02f), new Vector3(side * 0.53f, 0.30f, -0.05f), 0.12f, Plate);
                    Gem(new Vector3(side * 0.47f, 0.40f, 0.18f), new Vector3(0.12f, 0.19f, 0.12f), Eye);
                    if (rank > 1) Horn(new Vector3(side * 0.22f, 0.76f, -0.10f), new Vector3(side * 0.43f, 1.01f, -0.23f), 0.085f, Plate);
                    if (rank > 2) Horn(new Vector3(side * 0.30f, 0.56f, -0.12f), new Vector3(side * 0.67f, 0.75f, -0.28f), 0.10f, Bone);
                }
                if (rank == 1)
                {
                    Tube(new[] { new Vector3(-0.50f, 0.22f, 0.23f), new Vector3(-0.68f, 0.47f, 0.26f), new Vector3(-0.50f, 0.73f, 0.23f) }, new[] { 0.035f, 0.05f, 0.035f }, Bone);
                    Limb(new Vector3(-0.50f, 0.22f, 0.23f), new Vector3(-0.50f, 0.73f, 0.23f), 0.012f, Eye);
                }
                if (rank == 2)
                {
                    Limb(new Vector3(0.52f, 0.12f, 0.08f), new Vector3(0.52f, 0.93f, 0.08f), 0.035f, Dark);
                    Gem(new Vector3(0.52f, 0.99f, 0.08f), new Vector3(0.23f, 0.27f, 0.20f), Eye);
                }
                if (rank == 3)
                {
                    Blob(new Vector3(0, 0.46f, 0.35f), new Vector3(0.55f, 0.25f, 0.34f), Dark);
                    Gem(new Vector3(0, 0.47f, 0.55f), new Vector3(0.22f, 0.20f, 0.18f), Eye);
                }
            }

            private void Eyes(float y, float z, float spacing, float width, bool dark = false)
            {
                var color = dark ? Mask : Eye;
                for (var side = -1; side <= 1; side += 2)
                {
                    var center = new Vector3(side * spacing, y, z);
                    var a = center + new Vector3(-width, side * 0.012f, 0);
                    var b = center + new Vector3(width, -side * 0.012f, 0);
                    Triangle(a + Vector3.up * 0.018f, a - Vector3.up * 0.018f, b - Vector3.up * 0.013f, color);
                    Triangle(a + Vector3.up * 0.018f, b - Vector3.up * 0.013f, b + Vector3.up * 0.013f, color);
                }
            }

            private void Blob(Vector3 center, Vector3 size, Color color, int sides = 7)
            {
                Loft(new[] { center - Vector3.up * size.y * 0.5f, center - Vector3.up * size.y * 0.27f, center + Vector3.up * size.y * 0.21f, center + Vector3.up * size.y * 0.5f },
                    new[] { new Vector2(size.x, size.z) * 0.29f, new Vector2(size.x, size.z) * 0.5f, new Vector2(size.x, size.z) * 0.46f, new Vector2(size.x, size.z) * 0.23f }, sides, color);
            }

            private void Gem(Vector3 center, Vector3 size, Color color) => Blob(center, size, color, 4);

            private void Horn(Vector3 start, Vector3 end, float radius, Color color)
                => Tube(new[] { start, Vector3.Lerp(start, end, 0.55f) + Vector3.back * radius * 0.4f, end }, new[] { radius, radius * 0.63f, 0.002f }, color);

            private void Limb(Vector3 start, Vector3 end, float radius, Color color)
                => Tube(new[] { start, Vector3.Lerp(start, end, 0.65f), end }, new[] { radius, radius * 0.85f, radius * 0.65f }, color);

            private void Tube(Vector3[] centers, float[] radii, Color color)
            {
                const int sides = 5;
                var rings = new Vector3[centers.Length, sides];
                for (var row = 0; row < centers.Length; row++)
                {
                    var direction = centers[Mathf.Min(row + 1, centers.Length - 1)] - centers[Mathf.Max(0, row - 1)];
                    var rotation = Quaternion.FromToRotation(Vector3.up, direction.normalized);
                    for (var col = 0; col < sides; col++)
                    {
                        var angle = col * Mathf.PI * 2 / sides;
                        rings[row, col] = centers[row] + rotation * new Vector3(Mathf.Cos(angle) * radii[row], 0, Mathf.Sin(angle) * radii[row]);
                    }
                }
                Join(rings, centers, color);
            }

            private void Loft(Vector3[] centers, Vector2[] radii, int sides, Color color, bool ragged = false)
            {
                var rings = new Vector3[centers.Length, sides];
                for (var row = 0; row < centers.Length; row++)
                    for (var col = 0; col < sides; col++)
                    {
                        var angle = (col + 0.25f) * Mathf.PI * 2 / sides;
                        var point = new Vector3(Mathf.Cos(angle) * radii[row].x, 0, Mathf.Sin(angle) * radii[row].y);
                        if (ragged && row == 0) point.y += col % 2 == 0 ? -0.10f : 0.035f;
                        rings[row, col] = centers[row] + point;
                    }
                Join(rings, centers, color);
            }

            private void Join(Vector3[,] rings, Vector3[] centers, Color color)
            {
                var rows = rings.GetLength(0);
                var sides = rings.GetLength(1);
                for (var col = 0; col < sides; col++)
                {
                    var next = (col + 1) % sides;
                    Triangle(centers[0], rings[0, col], rings[0, next], color);
                    Triangle(centers[rows - 1], rings[rows - 1, next], rings[rows - 1, col], color);
                    for (var row = 0; row < rows - 1; row++)
                    {
                        Triangle(rings[row, col], rings[row + 1, col], rings[row + 1, next], color);
                        Triangle(rings[row, col], rings[row + 1, next], rings[row, next], color);
                    }
                }
            }

            private void Triangle(Vector3 a, Vector3 b, Vector3 c, Color color)
            {
                var index = _vertices.Count;
                _vertices.Add(a); _vertices.Add(b); _vertices.Add(c);
                _colors.Add(color); _colors.Add(color); _colors.Add(color);
                _triangles.Add(index); _triangles.Add(index + 1); _triangles.Add(index + 2);
            }

            public Mesh Build(string name)
            {
                var mesh = new Mesh { name = "Fixed Enemy / " + name };
                mesh.SetVertices(_vertices);
                mesh.SetColors(_colors);
                mesh.SetTriangles(_triangles, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                return mesh;
            }
        }
    }
}

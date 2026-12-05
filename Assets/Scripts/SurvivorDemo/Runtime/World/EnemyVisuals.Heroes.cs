using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    internal sealed partial class EnemyVisuals
    {
        public void ApplyPlayer(MeshRenderer body, CharacterKind kind)
        {
            var key = ("Hero", (int)kind);
            if (!_meshes.TryGetValue(key, out var mesh))
            {
                var form = new Form();
                form.Hero(kind);
                _meshes.Add(key, mesh = form.Build("Hero / " + kind));
            }
            body.name = "Hero / " + kind;
            body.GetComponent<MeshFilter>().sharedMesh = mesh;
            body.sharedMaterial = MaterialFor(Characters.Color(kind));
        }

        private sealed partial class Form
        {
            private static readonly Color HERO_SKIN = new(1, 0.81f, 0.63f, 0);
            private static readonly Color HERO_HAIR = new(0.30f, 0.18f, 0.12f, 0);
            private static readonly Color HERO_EYES = new(0.10f, 0.16f, 0.19f, 0);
            private static readonly Color HERO_CREAM = new(1, 0.92f, 0.73f, 0);

            public void Hero(CharacterKind kind)
            {
                HeroFace();
                switch (kind)
                {
                    case CharacterKind.FireMage: FireMage(); break;
                    case CharacterKind.Fighter: Fighter(); break;
                    default: Ranger(); break;
                }
            }

            private void HeroFace()
            {
                // 露出暖色圆脸, 圆眼和上扬嘴角, 俯视与图鉴共用同一张友善面孔.
                Blob(new Vector3(0, 0.77f, 0.015f), new Vector3(0.53f, 0.37f, 0.43f), HERO_SKIN, 12);
                Blob(new Vector3(0, 0.925f, -0.02f), new Vector3(0.53f, 0.13f, 0.40f), HERO_HAIR, 10);
                for (var side = -1; side <= 1; side += 2)
                {
                    Blob(new Vector3(side * 0.27f, 0.775f, 0.02f), new Vector3(0.09f, 0.12f, 0.09f), HERO_SKIN, 8);
                    Blob(new Vector3(side * 0.088f, 0.805f, 0.225f), new Vector3(0.041f, 0.045f, 0.026f), HERO_EYES, 8);
                    Blob(new Vector3(side * 0.13f, 0.757f, 0.214f), new Vector3(0.07f, 0.033f, 0.019f), new Color(1, 0.59f, 0.47f, 0), 8);
                }
                Tube(new[] { new Vector3(-0.065f, 0.747f, 0.234f), new Vector3(0, 0.729f, 0.247f), new Vector3(0.065f, 0.747f, 0.234f) }, new[] { 0.009f, 0.011f, 0.009f }, HERO_EYES);
            }

            private void HeroBoots(float spacing)
            {
                for (var side = -1; side <= 1; side += 2)
                {
                    Limb(new Vector3(side * spacing, 0.33f, 0), new Vector3(side * spacing, 0.10f, 0), 0.09f, Dark);
                    Blob(new Vector3(side * spacing, 0.075f, 0.065f), new Vector3(0.22f, 0.15f, 0.30f), HERO_HAIR, 8);
                }
            }

            private void Ranger()
            {
                HeroBoots(0.13f);
                Loft(new[] { new Vector3(0, 0.24f, -0.14f), new Vector3(0, 0.52f, -0.12f), new Vector3(0, 0.66f, -0.06f) }, new[] { new Vector2(0.35f, 0.13f), new Vector2(0.29f, 0.11f), new Vector2(0.20f, 0.07f) }, 10, Shell);
                Blob(new Vector3(0, 0.48f, 0.02f), new Vector3(0.45f, 0.38f, 0.31f), Plate, 8);
                Blob(new Vector3(0, 0.64f, 0.015f), new Vector3(0.55f, 0.12f, 0.40f), Shell, 10);
                Gem(new Vector3(0, 0.60f, 0.22f), new Vector3(0.10f, 0.12f, 0.04f), Eye);
                Blob(new Vector3(0, 0.96f, 0), new Vector3(0.75f, 0.055f, 0.54f), Shell, 12);
                Blob(new Vector3(0, 1.015f, -0.03f), new Vector3(0.50f, 0.15f, 0.38f), Shell, 10);
                Blob(new Vector3(-0.24f, 1.10f, -0.04f), new Vector3(0.10f, 0.28f, 0.07f), HERO_CREAM, 8);
                Tube(new[] { new Vector3(-0.22f, 0.34f, -0.22f), new Vector3(-0.22f, 0.69f, -0.22f) }, new[] { 0.075f, 0.10f }, HERO_HAIR);
                for (var i = 0; i < 3; i++)
                {
                    var arrowTop = new Vector3(-0.28f + i * 0.055f, 0.87f + (i % 2) * 0.04f, -0.22f);
                    Tube(new[] { arrowTop - Vector3.up * 0.25f, arrowTop }, new[] { 0.011f, 0.011f }, HERO_HAIR);
                    Blob(arrowTop, new Vector3(0.05f, 0.12f, 0.035f), HERO_CREAM, 4);
                }
                for (var side = -1; side <= 1; side += 2)
                {
                    Limb(new Vector3(side * 0.25f, 0.59f, 0), new Vector3(side * 0.32f, 0.38f, 0.08f), 0.08f, Shell);
                    Blob(new Vector3(side * 0.32f, 0.35f, 0.09f), Vector3.one * 0.13f, HERO_SKIN, 8);
                }
                Tube(new[] { new Vector3(0.43f, 0.16f, 0.10f), new Vector3(0.57f, 0.39f, 0.10f), new Vector3(0.43f, 0.63f, 0.10f) }, new[] { 0.024f, 0.035f, 0.024f }, HERO_HAIR);
                Tube(new[] { new Vector3(0.43f, 0.16f, 0.10f), new Vector3(0.43f, 0.63f, 0.10f) }, new[] { 0.007f, 0.007f }, HERO_CREAM);
            }

            private void FireMage()
            {
                HeroBoots(0.12f);
                Loft(new[] { new Vector3(0, 0.14f, 0), new Vector3(0, 0.39f, 0), new Vector3(0, 0.65f, 0) }, new[] { new Vector2(0.34f, 0.25f), new Vector2(0.26f, 0.20f), new Vector2(0.20f, 0.16f) }, 12, Shell);
                Blob(new Vector3(0, 0.64f, 0.03f), new Vector3(0.46f, 0.10f, 0.36f), HERO_CREAM, 10);
                Blob(new Vector3(0, 0.965f, 0), new Vector3(0.84f, 0.085f, 0.67f), Shell, 12);
                Loft(new[] { new Vector3(0, 0.99f, 0), new Vector3(-0.03f, 1.16f, -0.02f), new Vector3(-0.18f, 1.27f, 0) }, new[] { new Vector2(0.25f, 0.21f), new Vector2(0.14f, 0.12f), new Vector2(0.035f, 0.035f) }, 10, Shell);
                Blob(new Vector3(0, 1.005f, 0), new Vector3(0.52f, 0.045f, 0.43f), HERO_CREAM, 12);
                for (var side = -1; side <= 1; side += 2)
                {
                    Blob(new Vector3(side * 0.29f, 0.49f, 0.02f), new Vector3(0.23f, 0.27f, 0.28f), Shell, 8);
                    Blob(new Vector3(side * 0.34f, 0.40f, 0.13f), Vector3.one * 0.13f, HERO_SKIN, 8);
                }
                Tube(new[] { new Vector3(0.43f, 0.08f, 0.13f), new Vector3(0.43f, 0.98f, 0.13f) }, new[] { 0.026f, 0.033f }, HERO_HAIR);
                Blob(new Vector3(0.43f, 1.04f, 0.13f), new Vector3(0.17f, 0.24f, 0.17f), new Color(1, 0.62f, 0.18f, 0), 8);
                Blob(new Vector3(0.43f, 1.07f, 0.19f), new Vector3(0.08f, 0.13f, 0.07f), HERO_CREAM, 8);
            }

            private void Fighter()
            {
                HeroBoots(0.18f);
                Blob(new Vector3(0, 0.46f, 0), new Vector3(0.61f, 0.43f, 0.39f), Shell, 10);
                Blob(new Vector3(0, 0.40f, 0.195f), new Vector3(0.46f, 0.11f, 0.07f), HERO_CREAM, 8);
                Gem(new Vector3(0, 0.55f, 0.22f), new Vector3(0.17f, 0.16f, 0.06f), HERO_CREAM);
                Blob(new Vector3(0, 0.895f, 0.07f), new Vector3(0.54f, 0.07f, 0.43f), Shell, 12);
                for (var side = -1; side <= 1; side += 2)
                {
                    Blob(new Vector3(side * 0.34f, 0.61f, 0), new Vector3(0.30f, 0.24f, 0.38f), Plate, 10);
                    Limb(new Vector3(side * 0.34f, 0.53f, 0), new Vector3(side * 0.40f, 0.39f, 0.10f), 0.105f, HERO_SKIN);
                    Blob(new Vector3(side * 0.41f, 0.36f, 0.16f), new Vector3(0.31f, 0.25f, 0.31f), Shell, 10);
                    Blob(new Vector3(side * 0.41f, 0.43f, 0.12f), new Vector3(0.29f, 0.065f, 0.27f), HERO_CREAM, 10);
                }
            }
        }
    }
}

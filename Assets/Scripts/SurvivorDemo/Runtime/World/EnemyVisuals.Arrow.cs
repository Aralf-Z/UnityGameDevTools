using UnityEngine;

namespace Sanmon.SurvivorDemo
{
    internal sealed partial class EnemyVisuals
    {
        public MeshRenderer CreateArrow(Transform parent, int layer = 0)
        {
            var body = Create(parent, layer);
            body.name = "Hero Arrow / Shaft, Head and Fletching";
            var key = ("HeroArrow", 0);
            if (!_meshes.TryGetValue(key, out var mesh))
            {
                var form = new Form();
                form.HeroArrow();
                _meshes.Add(key, mesh = form.Build("Hero Arrow"));
            }
            body.GetComponent<MeshFilter>().sharedMesh = mesh;
            TintArrow(body, Palette.Gold);
            return body;
        }

        public void TintArrow(Renderer body, Color color) => body.sharedMaterial = MaterialFor(color);

        private sealed partial class Form
        {
            public void HeroArrow()
            {
                // 箭头朝本地 +Z, 箭杆与箭羽共用一份网格, 战斗和图鉴保持一致.
                Tube(new[] { Vector3.back * 0.48f, Vector3.forward * 0.32f }, new[] { 0.025f, 0.025f }, HERO_HAIR);
                var tip = Vector3.forward * 0.65f;
                var left = new Vector3(-0.14f, 0, 0.30f);
                var right = new Vector3(0.14f, 0, 0.30f);
                var upper = new Vector3(0, 0.045f, 0.35f);
                var lower = new Vector3(0, -0.045f, 0.35f);
                Triangle(tip, left, upper, HERO_CREAM);
                Triangle(tip, upper, right, HERO_CREAM);
                Triangle(tip, lower, left, HERO_CREAM);
                Triangle(tip, right, lower, HERO_CREAM);
                Triangle(left, lower, upper, HERO_CREAM);
                Triangle(right, upper, lower, HERO_CREAM);
                Blob(new Vector3(0, 0, -0.30f), new Vector3(0.27f, 0.035f, 0.32f), Shell, 4);
                Blob(new Vector3(0, 0, -0.30f), new Vector3(0.035f, 0.23f, 0.32f), Shell, 4);
            }
        }
    }
}

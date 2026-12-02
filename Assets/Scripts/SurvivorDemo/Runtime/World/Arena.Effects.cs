using UnityEngine;
using UnityEngine.Rendering;

namespace Sanmon.SurvivorDemo
{
    public sealed partial class Arena
    {
        private Material EffectMaterial()
        {
            if (_effectMaterial != null) return _effectMaterial;
            var shader = Shader.Find("Sprites/Default");
            _effectMaterial = new Material(shader != null ? shader : _surfacePrototype.shader) { name = "Survivor Effects", color = Color.white };
            _materials.Add(_effectMaterial);
            return _effectMaterial;
        }

        private RingEffect Burst(Vector3 position, float radius, Color color, float duration = 0.45f, bool persistent = false)
        {
            if (_effects.Count >= 256) return null;
            RingEffect effect;
            if (_effectPool.Count > 0) effect = _effectPool.Pop();
            else
            {
                var root = new GameObject("Skill Ring");
                root.transform.SetParent(_world, false);
                var line = root.AddComponent<LineRenderer>();
                line.useWorldSpace = false;
                line.loop = true;
                line.positionCount = 48;
                line.shadowCastingMode = ShadowCastingMode.Off;
                line.receiveShadows = false;
                line.alignment = LineAlignment.View;
                for (var i = 0; i < 48; i++) { var angle = i * Mathf.PI * 2 / 48; line.SetPosition(i, new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle))); }
                effect = new RingEffect { line = line };
            }
            effect.generation++;
            effect.line.sharedMaterial = EffectMaterial();
            effect.line.transform.position = position + Vector3.up * 0.12f;
            effect.line.transform.localScale = persistent ? new Vector3(radius, 1, radius) : Vector3.one * 0.1f;
            effect.line.startColor = effect.line.endColor = color;
            effect.line.startWidth = effect.line.endWidth = persistent ? 0.08f : 0.24f;
            effect.line.gameObject.SetActive(true);
            effect.life = effect.duration = duration;
            effect.expiresAt = Stats.Elapsed + duration;
            effect.radius = radius;
            effect.color = color;
            effect.persistent = persistent;
            _effects.Add(effect);
            return effect;
        }

        private void RecycleRing(RingEffect effect)
        {
            if (effect == null || !_effects.Remove(effect)) return;
            effect.line.gameObject.SetActive(false);
            _effectPool.Push(effect);
        }

        private void EmitSkillParticles(Vector3 position, float radius, Color color, bool frost)
        {
            if (_particleEffects.Count >= 12) return;
            var effect = _particlePool.Count > 0 ? _particlePool.Pop() : CreateParticleEffect();
            var system = effect.system;
            system.gameObject.SetActive(true);
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.gravityModifier = frost ? 0.12f : 0.55f;
            system.Play();
            for (var i = 0; i < 48; i++)
            {
                var angle = i * 2.399963f + Stats.Elapsed;
                var spread = (i % 11) / 10f;
                var radial = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                var particle = new ParticleSystem.EmitParams
                {
                    position = position + Vector3.up * 0.18f + radial * radius * spread * (frost ? 0.9f : 0.25f),
                    velocity = radial * (frost ? 0.8f + spread : 3 + spread * 5) + Vector3.up * (frost ? 1.5f : 2.5f),
                    startColor = color,
                    startLifetime = 0.4f + spread * 0.4f,
                    startSize = frost ? 0.08f + spread * 0.14f : 0.16f + spread * 0.2f,
                    rotation = angle * Mathf.Rad2Deg
                };
                system.Emit(particle, 1);
            }
            effect.life = 1;
            _particleEffects.Add(effect);
        }

        private ParticleEffect CreateParticleEffect()
        {
            var root = new GameObject("Skill Fragments");
            root.transform.SetParent(_world, false);
            var system = root.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1;
            main.maxParticles = 64;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate;
            var emission = system.emission;
            emission.enabled = false;
            var shape = system.shape;
            shape.enabled = false;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) });
            var colors = system.colorOverLifetime;
            colors.enabled = true;
            colors.color = new ParticleSystem.MinMaxGradient(fade);
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 0));
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = EffectMaterial();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return new ParticleEffect { system = system };
        }

        private void TickEffects(float dt)
        {
            TickSkillVisuals();
            _enemySkillVisuals.Tick(Stats.Elapsed);
            for (var i = _effects.Count - 1; i >= 0; i--)
            {
                var effect = _effects[i];
                effect.life = effect.expiresAt - Stats.Elapsed;
                var progress = Mathf.Clamp01(1 - effect.life / effect.duration);
                var radius = effect.persistent ? effect.radius : Mathf.Lerp(0.15f, effect.radius, 1 - Mathf.Pow(1 - progress, 3));
                effect.line.transform.localScale = new Vector3(radius, 1, radius);
                effect.line.startWidth = effect.line.endWidth = effect.persistent ? 0.08f + Mathf.Sin(Stats.Elapsed * 5) * 0.015f : Mathf.Lerp(0.24f, 0.005f, progress);
                var fade = effect.persistent ? Mathf.Clamp01((effect.duration - effect.life) / 0.2f) * Mathf.Clamp01(effect.life / 0.4f) : 1 - progress;
                effect.line.startColor = effect.line.endColor = Palette.Alpha(effect.color, effect.color.a * fade);
                if (effect.life > 0) continue;
                effect.line.gameObject.SetActive(false);
                _effectPool.Push(effect);
                _effects.RemoveAt(i);
            }
            for (var i = _particleEffects.Count - 1; i >= 0; i--)
            {
                var effect = _particleEffects[i];
                effect.life -= dt;
                if (effect.life > 0) continue;
                effect.system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                effect.system.gameObject.SetActive(false);
                _particlePool.Push(effect);
                _particleEffects.RemoveAt(i);
            }
        }

        private void ClearEffects()
        {
            ClearSkillVisuals();
            _enemySkillVisuals.Clear();
            foreach (var effect in _effects) { effect.line.gameObject.SetActive(false); _effectPool.Push(effect); }
            _effects.Clear();
            foreach (var effect in _particleEffects)
            {
                effect.system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                effect.system.gameObject.SetActive(false);
                _particlePool.Push(effect);
            }
            _particleEffects.Clear();
            _frostZones.Clear();
        }

    }
}

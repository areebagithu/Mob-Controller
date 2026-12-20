using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Soft drifting particles over the battlefield so each stage feels alive:
    /// pollen (meadow), mist motes (river), embers (factory), smog sparks (boss core).
    /// Low particle counts keep it cheap on mobile and WebGL.
    /// </summary>
    public class AmbientMotes : MonoBehaviour
    {
        public void Build(int levelIndex, Material fallbackTemplate)
        {
            Color a, b;
            float speedY, size;
            switch (levelIndex)
            {
                case 3: a = new Color(0.75f, 0.95f, 1f, 0.8f); b = new Color(1f, 1f, 0.7f, 0.9f); speedY = 0.15f; size = 0.12f; break;
                case 4: a = new Color(1f, 0.55f, 0.18f, 0.9f); b = new Color(1f, 0.85f, 0.3f, 0.9f); speedY = 0.6f; size = 0.09f; break;
                case 5: a = new Color(0.75f, 0.35f, 1f, 0.85f); b = new Color(0.45f, 1f, 0.6f, 0.8f); speedY = 0.35f; size = 0.11f; break;
                default: a = new Color(1f, 0.95f, 0.55f, 0.85f); b = new Color(0.65f, 0.95f, 0.45f, 0.85f); speedY = 0.2f; size = 0.1f; break;
            }

            var ps = gameObject.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.duration = 5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.05f, 0.25f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.4f);
            main.startColor = new ParticleSystem.MinMaxGradient(a, b);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 90;
            main.gravityModifier = levelIndex == 4 ? -0.02f : 0f;

            var emission = ps.emission;
            emission.rateOverTime = 12f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(12f, 2.5f, 24f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.World;
            vel.x = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
            vel.y = new ParticleSystem.MinMaxCurve(speedY * 0.5f, speedY);
            vel.z = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);

            var noise = ps.noise;
            noise.enabled = true;
            noise.strength = 0.25f;
            noise.frequency = 0.35f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            var rend = GetComponent<ParticleSystemRenderer>();
            rend.renderMode = ParticleSystemRenderMode.Billboard;
            rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rend.receiveShadows = false;
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            rend.sharedMaterial = sh != null ? new Material(sh) : RuntimeMaterials.Get(a, fallbackTemplate, 1f);

            ps.Play();
        }
    }
}

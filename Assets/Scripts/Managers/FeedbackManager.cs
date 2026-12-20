using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

namespace EcoSwarm
{
    /// <summary>
    /// Coordinates AudioMixer routing, procedural background music, 9 SFX clips,
    /// pooled floating popups, particle bursts, and camera shake.
    /// </summary>
    public class FeedbackManager : MonoBehaviour
    {
        [Header("Configuration & Mixer")]
        [SerializeField] private EcoSwarmConfig config;
        [SerializeField] private AudioMixer audioMixer;
        [SerializeField] private AudioMixerGroup musicGroup;
        [SerializeField] private AudioMixerGroup sfxGroup;

        [Header("Scene Components")]
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource sfxSource;
        [SerializeField] private ParticleSystem burstParticles;
        [SerializeField] private ObjectPool popupPool;
        [SerializeField] private Camera targetCamera;

        private AudioClip _bgmClip;
        private AudioClip _spawnClip;
        private AudioClip _gateClip;
        private AudioClip _clashClip;
        private AudioClip _restoreStepClip;
        private AudioClip _restoreWinClip;
        private AudioClip _hitClip;
        private AudioClip _winClip;
        private AudioClip _failClip;
        private AudioClip _uiClickClip;
        private AudioClip _upgradeClip;
        private AudioClip _woodBreakClip;
        private AudioClip _stoneBreakClip;
        private AudioClip _spikeClip;
        private AudioClip _bridgeBuildClip;
        private AudioClip _championClip;

        private Vector3 _cameraRestLocalPos;
        private Coroutine _shakeRoutine;
        private float _lastSpawnSfxTime = -1f;
        private float _lastClashSfxTime = -1f;
        private float _lastGateSfxTime = -1f;
        private float _lastLootSfxTime = -1f;

        private const float MinSpawnSfxInterval = 0.045f;
        private const float MinClashSfxInterval = 0.05f;
        private const float MinGateSfxInterval = 0.055f;

        private void Awake()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }

            if (targetCamera != null)
            {
                _cameraRestLocalPos = targetCamera.transform.localPosition;
            }

            EnsureAudioSources();
            EnsureBurstParticleSystem();
            BuildProceduralClips();
        }

        private void Start()
        {
            ApplySavedVolumes();
            StartMusic();
        }

        public void ApplySavedVolumes()
        {
            SaveData data = SaveSystem.Data;
            SetMixerVolume("MasterVolume", data.masterVolume);
            SetMixerVolume("MusicVolume", data.musicEnabled ? data.musicVolume : 0f);
            SetMixerVolume("SFXVolume", data.sfxEnabled ? data.sfxVolume : 0f);
            UIAudioManager.Instance?.ApplySavedAudioSettings();
        }

        public static void TriggerVibration()
        {
            if (!SaveSystem.Data.vibrationEnabled) return;
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }

        public void SetMixerVolume(string exposedParam, float linearValue)
        {
            if (audioMixer == null)
            {
                return;
            }

            float clamped = Mathf.Clamp(linearValue, 0.0001f, 1f);
            float dB = Mathf.Log10(clamped) * 20f;
            audioMixer.SetFloat(exposedParam, dB);
        }

        public void StartMusic()
        {
            if (UIAudioManager.Instance != null && UIAudioManager.Instance.HasDedicatedMusic)
            {
                UIAudioManager.Instance.EnsureMusicPlaying();
                if (musicSource != null && musicSource.isPlaying) musicSource.Stop();
                return;
            }

            if (musicSource == null || _bgmClip == null)
            {
                return;
            }

            if (!musicSource.isPlaying)
            {
                musicSource.clip = _bgmClip;
                musicSource.loop = true;
                musicSource.Play();
            }
        }

        public void PlayUiClick()
        {
            if (UIAudioManager.Instance != null) UIAudioManager.Instance.PlayClick();
            else PlayClip(_uiClickClip, 0.5f);
        }

        public void PlayUpgradePurchase()
        {
            if (UIAudioManager.Instance != null) UIAudioManager.Instance.PlayUpgrade();
            else PlayClip(_upgradeClip, 0.8f);
        }

        public void OnGuardianSpawned(Vector3 pos, bool isChampion = false)
        {
            // Two-tone eco spawn puff (aqua blue + fresh green leaf motes)
            EmitBurst(pos, isChampion ? new Color(1f, 0.85f, 0.2f) : new Color(0.20f, 0.82f, 1f), isChampion ? 14 : 5);
            EmitBurst(pos + Vector3.forward * 0.15f, new Color(0.30f, 0.94f, 0.48f), isChampion ? 8 : 3);
            if (isChampion)
            {
                PlayClip(_championClip, 0.72f);
                TriggerShake(0.09f, 0.08f);
                return;
            }
            if (Time.unscaledTime - _lastSpawnSfxTime >= MinSpawnSfxInterval)
            {
                _lastSpawnSfxTime = Time.unscaledTime;
                PlayClip(_spawnClip, 0.30f);
            }
        }

        public void OnGateTriggered(Vector3 pos, string label)
        {
            EmitBurst(pos, new Color(0.25f, 0.95f, 0.45f), 8);
            SpawnPopup(pos, label, new Color(0.25f, 1f, 0.55f));
            if (Time.unscaledTime - _lastGateSfxTime >= MinGateSfxInterval)
            {
                _lastGateSfxTime = Time.unscaledTime;
                PlayClip(_gateClip, 0.52f);
            }
        }

        public void OnUnitClash(Vector3 pos)
        {
            Vector3 impactPos = pos + Vector3.up * 0.45f;
            EmitBurst(impactPos, new Color(0.32f, 0.92f, 0.65f), 5);
            EmitBurst(impactPos, new Color(1f, 0.52f, 0.22f), 5);
            if (Time.unscaledTime - _lastClashSfxTime >= MinClashSfxInterval)
            {
                _lastClashSfxTime = Time.unscaledTime;
                PlayClip(_clashClip, 0.30f);
            }
        }

        public void OnWaterSplash(Vector3 pos)
        {
            Vector3 fxPos = pos + Vector3.up * 0.45f;
            EmitBurst(fxPos, new Color(0.18f, 0.85f, 1.0f), 14);
            EmitBurst(fxPos, Color.white, 6);
            SpawnPopup(fxPos, "SPLASH!", new Color(0.35f, 0.92f, 1f));
            PlayClip(_gateClip, 0.48f);
        }

        public void OnRockSmash(Vector3 pos)
        {
            Vector3 fxPos = pos + Vector3.up * 0.5f;
            EmitBurst(fxPos, new Color(0.62f, 0.58f, 0.52f), 12);
            SpawnPopup(fxPos, "SMASH!", new Color(0.95f, 0.82f, 0.35f));
            PlayClip(_hitClip, 0.55f);
            TriggerShake(0.10f, 0.12f);
        }

        public void OnVineSnare(Vector3 pos)
        {
            Vector3 fxPos = pos + Vector3.up * 0.45f;
            EmitBurst(fxPos, new Color(0.24f, 0.90f, 0.36f), 10);
            SpawnPopup(fxPos, "SNARED!", new Color(0.45f, 0.98f, 0.48f));
        }

        public void OnObstacleDestroyed(Vector3 pos, BlockerObstacle.ObstacleCategory category)
        {
            Vector3 fxPos = pos + Vector3.up * 0.65f;
            switch (category)
            {
                case BlockerObstacle.ObstacleCategory.WoodenBarricade:
                case BlockerObstacle.ObstacleCategory.DestructibleCrateBarricade:
                    EmitBurst(fxPos, new Color(0.76f, 0.50f, 0.24f), 22);
                    EmitBurst(fxPos, new Color(0.95f, 0.82f, 0.45f), 10);
                    SpawnPopup(fxPos, "SMASHED!", new Color(1f, 0.82f, 0.35f));
                    PlayClip(_woodBreakClip, 0.78f);
                    TriggerShake(0.12f, 0.13f);
                    break;

                case BlockerObstacle.ObstacleCategory.EnemyDefensiveStructure:
                    EmitBurst(fxPos, new Color(1f, 0.42f, 0.18f), 26);
                    EmitBurst(fxPos, new Color(0.55f, 0.38f, 0.22f), 16);
                    SpawnPopup(fxPos, "TOWER DOWN!", new Color(1f, 0.62f, 0.25f));
                    PlayClip(_stoneBreakClip, 0.85f);
                    TriggerShake(0.18f, 0.18f);
                    break;

                case BlockerObstacle.ObstacleCategory.SmallPollutionObstacle:
                    EmitBurst(fxPos, new Color(0.24f, 0.90f, 1f), 20);
                    EmitBurst(fxPos, new Color(0.32f, 0.96f, 0.48f), 14);
                    SpawnPopup(fxPos, "CLEANSED!", new Color(0.35f, 1f, 0.78f));
                    PlayClip(_gateClip, 0.65f);
                    break;

                case BlockerObstacle.ObstacleCategory.StoneWall:
                case BlockerObstacle.ObstacleCategory.LargeRock:
                case BlockerObstacle.ObstacleCategory.WeakRockObstacle:
                    EmitBurst(fxPos, new Color(0.68f, 0.70f, 0.74f), 24);
                    EmitBurst(fxPos, new Color(0.45f, 0.92f, 1f), 10);
                    SpawnPopup(fxPos, "SHATTERED!", new Color(0.55f, 0.96f, 1f));
                    PlayClip(_stoneBreakClip, 0.80f);
                    TriggerShake(0.15f, 0.15f);
                    break;

                default:
                    EmitBurst(fxPos, new Color(0.85f, 0.85f, 0.9f), 16);
                    PlayClip(_hitClip, 0.6f);
                    break;
            }
        }

        public void OnWoodHit(Vector3 pos, bool destroyed)
        {
            Vector3 fxPos = pos + Vector3.up * 0.55f;
            EmitBurst(fxPos, new Color(0.62f, 0.40f, 0.20f), destroyed ? 18 : 6);
            if (!destroyed)
            {
                PlayClip(_hitClip, 0.36f);
            }
        }

        public void OnStoneBreach(Vector3 pos, bool breached, int requiredCrowd)
        {
            Vector3 fxPos = pos + Vector3.up * 0.65f;
            EmitBurst(fxPos, new Color(0.72f, 0.74f, 0.78f), breached ? 24 : 5);
            if (breached)
            {
                SpawnPopup(fxPos, "BREACHED!", new Color(0.45f, 0.95f, 1f));
                PlayClip(_hitClip, 0.85f);
                TriggerShake(0.18f, 0.18f);
            }
            else
            {
                SpawnPopup(fxPos, $"NEED {requiredCrowd}+!", new Color(1f, 0.62f, 0.32f));
            }
        }

        public void OnSpikeTrap(Vector3 pos)
        {
            Vector3 fxPos = pos + Vector3.up * 0.45f;
            EmitBurst(fxPos, new Color(0.95f, 0.30f, 0.22f), 8);
            PlayClip(_spikeClip, 0.45f);
        }

        public void OnBridgeRepaired(Vector3 pos)
        {
            Vector3 fxPos = pos + Vector3.up * 0.65f;
            EmitBurst(fxPos, new Color(0.32f, 0.95f, 0.52f), 22);
            SpawnPopup(fxPos, "BRIDGE OPEN!", new Color(0.45f, 1f, 0.58f));
            PlayClip(_bridgeBuildClip, 0.80f);
            TriggerShake(0.14f, 0.12f);
        }

        public void OnRestoreProgress(Vector3 pos, int current, int required)
        {
            EmitBurst(pos, new Color(0.35f, 0.95f, 0.45f), 7);
            SpawnPopup(pos, $"{current}/{required}", new Color(0.95f, 0.85f, 0.25f));
            PlayClip(_restoreStepClip, 0.5f);
        }

        public void OnPatchRestored(Vector3 pos, int bonusEnergy)
        {
            EmitBurst(pos, new Color(0.2f, 1f, 0.35f), 28);
            SpawnPopup(pos, $"RESTORED! +{bonusEnergy}", new Color(0.35f, 1f, 0.45f));
            PlayClip(_restoreWinClip, 0.85f);
            TriggerShake(0.18f, 0.16f);
        }

        public void OnEnemyBaseHit(Vector3 pos, int damage, bool shielded = false)
        {
            EmitBurst(pos, shielded ? new Color(0.6f, 0.6f, 0.7f) : new Color(1f, 0.45f, 0.2f), 10);
            SpawnPopup(pos, shielded ? "SHIELDED!" : $"-{damage}", shielded ? Color.gray : new Color(1f, 0.78f, 0.25f));
            PlayClip(_hitClip, 0.45f);
            TriggerShake(
                config != null ? config.cameraShakeDuration * 0.7f : 0.1f,
                config != null ? config.cameraShakeIntensity * 0.65f : 0.1f);
        }

        public void OnOutpostDestroyed(Vector3 pos, int bonusEnergy)
        {
            Vector3 fxPos = pos + Vector3.up * 1.1f;
            EmitBurst(fxPos, new Color(1f, 0.50f, 0.20f), 26);
            EmitBurst(fxPos, new Color(1f, 0.88f, 0.28f), 16);
            SpawnPopup(fxPos, bonusEnergy > 0 ? $"OUTPOST! +{bonusEnergy}" : "OUTPOST DOWN!", new Color(1f, 0.85f, 0.25f));
            PlayClip(_stoneBreakClip, 0.88f);
            TriggerShake(0.20f, 0.18f);
        }

        public void OnLootRushExtracted(Vector3 pos, int energyGain)
        {
            Vector3 fxPos = pos + Vector3.up * 1.1f;
            EmitBurst(fxPos, new Color(1f, 0.88f, 0.22f), 8);
            SpawnPopup(fxPos + new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0f, 0.4f), 0f), $"+{energyGain}", new Color(1f, 0.90f, 0.28f));
            if (Time.unscaledTime - _lastLootSfxTime >= 0.07f)
            {
                _lastLootSfxTime = Time.unscaledTime;
                PlayClip(_gateClip, 0.48f);
            }
        }

        public void OnPlayerDefenseHit(Vector3 pos, int damage)
        {
            EmitBurst(pos, new Color(1f, 0.2f, 0.2f), 14);
            SpawnPopup(pos, $"-{damage} HP!", new Color(1f, 0.25f, 0.25f));
            PlayClip(_hitClip, 0.75f);
            TriggerShake(
                config != null ? config.cameraShakeDuration : 0.14f,
                config != null ? config.cameraShakeIntensity * 1.4f : 0.22f);
        }

        public void OnVictory(Vector3 pos)
        {
            EmitBurst(pos, new Color(0.25f, 1f, 0.45f), 45);
            if (UIAudioManager.Instance != null) UIAudioManager.Instance.PlayVictory();
            else PlayClip(_winClip, 0.9f);
            TriggerShake(0.28f, 0.25f);
        }

        public void OnDefeat(Vector3 pos)
        {
            EmitBurst(pos, new Color(1f, 0.2f, 0.2f), 30);
            if (UIAudioManager.Instance != null) UIAudioManager.Instance.PlayDefeat();
            else PlayClip(_failClip, 0.9f);
            TriggerShake(0.28f, 0.25f);
        }

        /// <summary>
        /// Generic world-space callout (wave warnings, boss alerts, hazard tips).
        /// </summary>
        public void ShowWorldPopup(Vector3 pos, string text, Color color)
        {
            SpawnPopup(pos, text, color);
        }

        public void OnPipeEntered(Vector3 pos)
        {
            EmitBurst(pos + Vector3.up * 0.6f, new Color(0.45f, 1f, 0.55f), 3);
            if (Time.unscaledTime - _lastGateSfxTime >= MinGateSfxInterval)
            {
                _lastGateSfxTime = Time.unscaledTime;
                PlayClip(_spawnClip, 0.28f);
            }
        }

        public void OnPipeExited(Vector3 pos, int multiplier)
        {
            EmitBurst(pos + Vector3.up * 0.6f, new Color(0.45f, 1f, 0.55f), 6);
            EmitBurst(pos + Vector3.up * 0.6f, Color.white, 3);
            if (Time.unscaledTime - _lastSpawnSfxTime >= MinSpawnSfxInterval)
            {
                _lastSpawnSfxTime = Time.unscaledTime;
                PlayClip(_gateClip, 0.36f);
            }
        }

        public void OnHazardSlam(Vector3 pos)
        {
            EmitBurst(pos + Vector3.up * 0.3f, new Color(0.55f, 0.55f, 0.6f), 16);
            PlayClip(_stoneBreakClip, 0.6f);
            TriggerShake(0.12f, 0.12f);
        }

        private void EmitBurst(Vector3 pos, Color color, int count)
        {
            if (burstParticles == null) return;

            var emitParams = new ParticleSystem.EmitParams
            {
                position = pos,
                startColor = color,
                applyShapeToPosition = true
            };
            burstParticles.Emit(emitParams, count);
        }

        private void SpawnPopup(Vector3 pos, string text, Color color)
        {
            if (popupPool != null && popupPool.Prefab != null)
            {
                GameObject popupObj = popupPool.Get(pos, Quaternion.identity);
                if (popupObj.TryGetComponent<FloatingPopup>(out var pooled))
                {
                    pooled.Setup(text, color, popupPool, targetCamera);
                }
                return;
            }

            var fallback = new GameObject("FloatingPopup");
            fallback.transform.position = pos;
            var p = fallback.AddComponent<FloatingPopup>();
            p.Setup(text, color, null, targetCamera);
        }

        private void TriggerShake(float duration, float intensity)
        {
            if (targetCamera == null || !gameObject.activeInHierarchy) return;

            if (_shakeRoutine != null)
            {
                StopCoroutine(_shakeRoutine);
                targetCamera.transform.localPosition = _cameraRestLocalPos;
            }
            _shakeRoutine = StartCoroutine(ShakeRoutine(duration, intensity));
        }

        private IEnumerator ShakeRoutine(float duration, float intensity)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float damper = 1f - Mathf.Clamp01(elapsed / duration);
                targetCamera.transform.localPosition = _cameraRestLocalPos + Random.insideUnitSphere * (intensity * damper);
                yield return null;
            }
            targetCamera.transform.localPosition = _cameraRestLocalPos;
            _shakeRoutine = null;
        }

        private void PlayClip(AudioClip clip, float scale)
        {
            if (sfxSource == null || clip == null) return;
            float vol = config != null ? config.audioVolume : 0.6f;
            sfxSource.PlayOneShot(clip, vol * scale);
        }

        private void EnsureAudioSources()
        {
            if (musicSource == null)
            {
                var musicObj = new GameObject("MusicSource");
                musicObj.transform.SetParent(transform, false);
                musicSource = musicObj.AddComponent<AudioSource>();
            }
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.volume = 0.25f;
            if (musicGroup != null) musicSource.outputAudioMixerGroup = musicGroup;

            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
            }
            sfxSource.playOnAwake = false;
            if (sfxGroup != null) sfxSource.outputAudioMixerGroup = sfxGroup;
        }

        private void EnsureBurstParticleSystem()
        {
            if (burstParticles != null) return;

            var psObj = new GameObject("FeedbackParticles");
            psObj.transform.SetParent(transform, false);
            burstParticles = psObj.AddComponent<ParticleSystem>();

            var main = burstParticles.main;
            main.playOnAwake = false;
            main.loop = false;
            main.maxParticles = 300;
            main.startLifetime = 0.40f;
            main.startSpeed = 4.2f;
            main.startSize = 0.22f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = 0.6f;

            var emission = burstParticles.emission;
            emission.enabled = false;

            var shape = burstParticles.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;

            var renderer = psObj.GetComponent<ParticleSystemRenderer>();
            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (particleShader == null) particleShader = Shader.Find("Particles/Standard Unlit");
            if (particleShader != null) renderer.sharedMaterial = new Material(particleShader);
        }

        private void BuildProceduralClips()
        {
            _bgmClip = CreateAmbientLoopClip();
            _spawnClip = CreateToneClip("SFX_Spawn", 520f, 680f, 0.06f);
            _gateClip = CreateToneClip("SFX_Gate", 640f, 960f, 0.11f);
            _clashClip = CreateToneClip("SFX_Clash", 220f, 110f, 0.08f);
            _restoreStepClip = CreateToneClip("SFX_RestoreStep", 480f, 720f, 0.09f);
            _restoreWinClip = CreateToneClip("SFX_RestoreWin", 520f, 1040f, 0.28f);
            _hitClip = CreateToneClip("SFX_BaseHit", 190f, 95f, 0.10f);
            _winClip = CreateToneClip("SFX_Win", 440f, 880f, 0.35f);
            _failClip = CreateToneClip("SFX_Fail", 320f, 130f, 0.35f);
            _uiClickClip = CreateToneClip("SFX_UIClick", 760f, 900f, 0.04f);
            _upgradeClip = CreateToneClip("SFX_Upgrade", 587f, 1174f, 0.20f);
            _woodBreakClip = CreateToneClip("SFX_WoodBreak", 280f, 90f, 0.14f);
            _stoneBreakClip = CreateToneClip("SFX_StoneBreak", 160f, 52f, 0.20f);
            _spikeClip = CreateToneClip("SFX_Spike", 880f, 340f, 0.07f);
            _bridgeBuildClip = CreateToneClip("SFX_BridgeBuild", 390f, 780f, 0.22f);
            _championClip = CreateToneClip("SFX_Champion", 340f, 680f, 0.24f);
        }

        private static AudioClip CreateToneClip(string clipName, float startFreq, float endFreq, float duration)
        {
            const int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[samples];

            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += 2f * Mathf.PI * freq / sampleRate;
                float envelope = (1f - t) * Mathf.Clamp01(t * 20f);
                data[i] = Mathf.Sin(phase) * envelope * 0.4f;
            }

            AudioClip clip = AudioClip.Create(clipName, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateAmbientLoopClip()
        {
            const int sampleRate = 22050;
            const float loopDuration = 8f;
            int samples = Mathf.RoundToInt(sampleRate * loopDuration);
            float[] data = new float[samples];

            // Gentle 4-bar nature-synth chord progression (C - G - Am - F)
            float[] roots = { 261.63f, 196.00f, 220.00f, 174.61f };
            float barLength = loopDuration / roots.Length;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                int bar = Mathf.Min(roots.Length - 1, Mathf.FloorToInt(t / barLength));
                float localT = (t - bar * barLength) / barLength;
                float env = Mathf.Sin(localT * Mathf.PI);

                float root = roots[bar];
                float fifth = root * 1.498f;
                float pulse = Mathf.Sin(2f * Mathf.PI * (root * 2f) * t) * Mathf.Max(0f, Mathf.Sin(localT * Mathf.PI * 4f)) * 0.12f;
                float pad = (Mathf.Sin(2f * Mathf.PI * root * t) + 0.6f * Mathf.Sin(2f * Mathf.PI * fifth * t)) * 0.14f;

                data[i] = (pad * env) + pulse;
            }

            AudioClip clip = AudioClip.Create("BGM_EcoSwarm", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}

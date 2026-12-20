using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace EcoSwarm
{
    public enum UISoundKind
    {
        None,
        ButtonPress,
        ButtonRelease,
        ButtonClick,
        Back,
        PanelOpen,
        PanelClose,
        NavTab,
        LevelSelect,
        CoinTick,
        CoinCollect,
        UpgradeSuccess,
        Milestone,
        StarPop,
        RewardReveal,
        RewardConfirm,
        LevelStart,
        LevelComplete,
        Victory,
        Defeat,
        Locked
    }

    /// <summary>
    /// Centralized, reusable UI & Game-State audio manager with AudioMixer routing,
    /// per-sound spam cooldowns, subtle musical pitch variation, and Resources/Inspector clip binding.
    /// </summary>
    [DisallowMultipleComponent]
    public class UIAudioManager : MonoBehaviour
    {
        public static UIAudioManager Instance { get; private set; }

        [Header("Mixer Routing")]
        [SerializeField] private AudioMixer audioMixer;
        [SerializeField] private AudioMixerGroup musicGroup;
        [SerializeField] private AudioMixerGroup sfxGroup;

        [Header("Music Track")]
        [SerializeField] private AudioClip bgmThemeClip;

        [Header("UI Interaction Clips")]
        [SerializeField] private AudioClip buttonPressClip;
        [SerializeField] private AudioClip buttonReleaseClip;
        [SerializeField] private AudioClip buttonClickClip;
        [SerializeField] private AudioClip buttonBackClip;
        [SerializeField] private AudioClip panelOpenClip;
        [SerializeField] private AudioClip panelCloseClip;
        [SerializeField] private AudioClip navTabClip;
        [SerializeField] private AudioClip levelSelectClip;

        [Header("Currency, Reward & State Clips")]
        [SerializeField] private AudioClip coinTickClip;
        [SerializeField] private AudioClip coinCollectClip;
        [SerializeField] private AudioClip upgradeSuccessClip;
        [SerializeField] private AudioClip milestoneClip;
        [SerializeField] private AudioClip starPopClip;
        [SerializeField] private AudioClip rewardRevealClip;
        [SerializeField] private AudioClip rewardConfirmClip;
        [SerializeField] private AudioClip levelStartClip;
        [SerializeField] private AudioClip levelCompleteClip;
        [SerializeField] private AudioClip victoryFanfareClip;
        [SerializeField] private AudioClip defeatStingerClip;
        [SerializeField] private AudioClip lockedClip;

        private AudioSource _uiOneShotSource;
        private AudioSource _pitchedUiSource;
        private AudioSource _musicSource;
        private readonly Dictionary<UISoundKind, float> _lastPlayedTime = new Dictionary<UISoundKind, float>();

        public static UIAudioManager EnsureInstance()
        {
            if (Instance != null) return Instance;
            var existing = FindFirstObjectByType<UIAudioManager>();
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }
            var go = new GameObject("UIAudioManager");
            return go.AddComponent<UIAudioManager>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            EnsureSources();
            ApplySavedAudioSettings();
        }

        private void Start()
        {
            ApplySavedAudioSettings();
            EnsureMusicPlaying();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void EnsureSources()
        {
            if (_uiOneShotSource == null)
            {
                _uiOneShotSource = gameObject.AddComponent<AudioSource>();
                _uiOneShotSource.playOnAwake = false;
                if (sfxGroup != null) _uiOneShotSource.outputAudioMixerGroup = sfxGroup;
            }
            if (_pitchedUiSource == null)
            {
                var pGo = new GameObject("PitchedUISource");
                pGo.transform.SetParent(transform, false);
                _pitchedUiSource = pGo.AddComponent<AudioSource>();
                _pitchedUiSource.playOnAwake = false;
                if (sfxGroup != null) _pitchedUiSource.outputAudioMixerGroup = sfxGroup;
            }
            if (_musicSource == null)
            {
                var mGo = new GameObject("UIMusicSource");
                mGo.transform.SetParent(transform, false);
                _musicSource = mGo.AddComponent<AudioSource>();
                _musicSource.playOnAwake = false;
                _musicSource.loop = true;
                _musicSource.volume = 0.28f;
                if (musicGroup != null) _musicSource.outputAudioMixerGroup = musicGroup;
            }
        }

        public void ApplySavedAudioSettings()
        {
            SaveData data = SaveSystem.Data;
            SetMixerLinear("MasterVolume", data.masterVolume);
            SetMixerLinear("MusicVolume", data.musicEnabled ? data.musicVolume : 0f);
            SetMixerLinear("SFXVolume", data.sfxEnabled ? data.sfxVolume : 0f);
        }

        public void SetMixerLinear(string param, float linear)
        {
            if (audioMixer == null) return;
            float clamped = Mathf.Clamp(linear, 0.0001f, 1f);
            audioMixer.SetFloat(param, Mathf.Log10(clamped) * 20f);
        }

        public void EnsureMusicPlaying()
        {
            if (_musicSource == null || bgmThemeClip == null) return;
            if (!_musicSource.isPlaying)
            {
                _musicSource.clip = bgmThemeClip;
                _musicSource.loop = true;
                _musicSource.Play();
            }
        }

        public bool HasDedicatedMusic => bgmThemeClip != null;

        public void Play(UISoundKind kind, float pitchOverride = 1f)
        {
            if (kind == UISoundKind.None || !SaveSystem.Data.sfxEnabled) return;

            float minInterval = GetMinCooldown(kind);
            float now = Time.unscaledTime;
            if (_lastPlayedTime.TryGetValue(kind, out float last) && (now - last) < minInterval)
            {
                return;
            }

            (AudioClip clip, float volume, float jitter) = ResolveClip(kind);
            if (clip == null) return;

            _lastPlayedTime[kind] = now;
            EnsureSources();

            if (Mathf.Abs(pitchOverride - 1f) > 0.001f || jitter > 0.001f)
            {
                _pitchedUiSource.pitch = Mathf.Clamp(pitchOverride + Random.Range(-jitter, jitter), 0.72f, 1.48f);
                _pitchedUiSource.PlayOneShot(clip, volume);
            }
            else
            {
                _uiOneShotSource.PlayOneShot(clip, volume);
            }
        }

        public void PlayPress() => Play(UISoundKind.ButtonPress);
        public void PlayRelease() => Play(UISoundKind.ButtonRelease);
        public void PlayClick() => Play(UISoundKind.ButtonClick);
        public void PlayBack() => Play(UISoundKind.Back);
        public void PlayPanelOpen() => Play(UISoundKind.PanelOpen);
        public void PlayPanelClose() => Play(UISoundKind.PanelClose);
        public void PlayNav() => Play(UISoundKind.NavTab);
        public void PlayLevelSelect() => Play(UISoundKind.LevelSelect);
        public void PlayCoinTick() => Play(UISoundKind.CoinTick);
        public void PlayCoinCollect() => Play(UISoundKind.CoinCollect);
        public void PlayUpgrade() => Play(UISoundKind.UpgradeSuccess);
        public void PlayMilestone() => Play(UISoundKind.Milestone);
        public void PlayStarPop(int starIndex) => Play(UISoundKind.StarPop, 1f + starIndex * 0.12f);
        public void PlayRewardReveal() => Play(UISoundKind.RewardReveal);
        public void PlayRewardConfirm() => Play(UISoundKind.RewardConfirm);
        public void PlayLevelStart() => Play(UISoundKind.LevelStart);
        public void PlayLevelComplete() => Play(UISoundKind.LevelComplete);
        public void PlayVictory() => Play(UISoundKind.Victory);
        public void PlayDefeat() => Play(UISoundKind.Defeat);
        public void PlayLocked() => Play(UISoundKind.Locked);

        private (AudioClip clip, float volume, float pitchJitter) ResolveClip(UISoundKind kind) => kind switch
        {
            UISoundKind.ButtonPress => (buttonPressClip, 0.42f, 0.04f),
            UISoundKind.ButtonRelease => (buttonReleaseClip, 0.36f, 0.04f),
            UISoundKind.ButtonClick => (buttonClickClip, 0.62f, 0.03f),
            UISoundKind.Back => (buttonBackClip, 0.56f, 0.02f),
            UISoundKind.PanelOpen => (panelOpenClip, 0.48f, 0.02f),
            UISoundKind.PanelClose => (panelCloseClip, 0.45f, 0.02f),
            UISoundKind.NavTab => (navTabClip, 0.55f, 0.03f),
            UISoundKind.LevelSelect => (levelSelectClip, 0.66f, 0.02f),
            UISoundKind.CoinTick => (coinTickClip, 0.34f, 0.06f),
            UISoundKind.CoinCollect => (coinCollectClip, 0.62f, 0.04f),
            UISoundKind.UpgradeSuccess => (upgradeSuccessClip, 0.72f, 0f),
            UISoundKind.Milestone => (milestoneClip, 0.64f, 0f),
            UISoundKind.StarPop => (starPopClip, 0.68f, 0f),
            UISoundKind.RewardReveal => (rewardRevealClip, 0.72f, 0f),
            UISoundKind.RewardConfirm => (rewardConfirmClip, 0.74f, 0f),
            UISoundKind.LevelStart => (levelStartClip, 0.72f, 0f),
            UISoundKind.LevelComplete => (levelCompleteClip, 0.72f, 0f),
            UISoundKind.Victory => (victoryFanfareClip, 0.80f, 0f),
            UISoundKind.Defeat => (defeatStingerClip, 0.74f, 0f),
            UISoundKind.Locked => (lockedClip, 0.52f, 0.02f),
            _ => (null, 0f, 0f)
        };

        private static float GetMinCooldown(UISoundKind kind) => kind switch
        {
            UISoundKind.CoinTick => 0.055f,
            UISoundKind.ButtonPress or UISoundKind.ButtonRelease => 0.035f,
            UISoundKind.PanelOpen or UISoundKind.PanelClose => 0.07f,
            UISoundKind.StarPop => 0.08f,
            UISoundKind.Victory or UISoundKind.Defeat or UISoundKind.LevelStart or UISoundKind.LevelComplete => 0.25f,
            _ => 0.045f
        };
    }
}

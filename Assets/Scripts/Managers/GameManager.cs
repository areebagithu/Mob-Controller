using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EcoSwarm
{
    /// <summary>
    /// Central Gameplay Coordinator (Figure 4.1): manages GameState (Playing, Paused, Won, Lost),
    /// HUD, Pause & inline Settings, SaveSystem persistence, and optional 3s Mock Rewarded Ad.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public enum GameState
        {
            Playing,
            VictorySurge,
            Paused,
            Won,
            Lost
        }

        [Header("Configuration & Managers")]
        [SerializeField] private EcoSwarmConfig config;
        [SerializeField] private UpgradeData defenseUpgrade;
        [SerializeField] private LevelManager levelManager;
        [SerializeField] private ObjectPool friendlyPool;
        [SerializeField] private ObjectPool[] extraFriendlyPools;
        [SerializeField] private ObjectPool enemyPool;
        [SerializeField] private EnemyBase enemyBase;
        [SerializeField] private CannonController cannonController;
        [SerializeField] private CrowdFormationManager crowdManager;
        [SerializeField] private FeedbackManager feedbackManager;

        [Header("HUD UI")]
        [SerializeField] private TMP_Text levelTitleText;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private Slider enemyHpSlider;
        [SerializeField] private Slider levelProgressSlider;
        [SerializeField] private TMP_Text enemyHpText;
        [SerializeField] private GameObject bossShieldBanner;
        [SerializeField] private Slider playerHpSlider;
        [SerializeField] private TMP_Text playerHpText;
        [SerializeField] private TMP_Text energyText;
        [SerializeField] private UIAnimatedCounter energyCounter;
        [SerializeField] private TMP_Text restoredText;
        [SerializeField] private TMP_Text crowdCountText;
        [SerializeField] private RectTransform crowdIconToPunch;
        [SerializeField] private Button formationButton;
        [SerializeField] private TMP_Text formationButtonText;
        [SerializeField] private Button championButton;
        [SerializeField] private Slider championChargeSlider;
        [SerializeField] private TMP_Text championChargeText;
        [SerializeField] private TMP_Text hintText;
        [SerializeField] private Button pauseButton;

        [Header("Pause & Inline Settings UI")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseRestartButton;
        [SerializeField] private Button pauseSettingsButton;
        [SerializeField] private Button pauseMenuButton;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Toggle musicToggle;
        [SerializeField] private Toggle sfxToggle;
        [SerializeField] private Toggle vibrationToggle;
        [SerializeField] private Button settingsBackButton;

        [Header("Result Overlay, Victory/Defeat Cards & Mock Rewarded Ad")]
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private GameObject victoryCardRoot;
        [SerializeField] private GameObject defeatCardRoot;
        [SerializeField] private Image[] victoryStarImages;
        [SerializeField] private Sprite starGoldSprite;
        [SerializeField] private Sprite starEmptySprite;
        [SerializeField] private UIAnimatedCounter victoryRewardCounter;
        [SerializeField] private UICoinBurstEffect victoryCoinBurst;
        [SerializeField] private RectTransform victoryBurstOrigin;
        [SerializeField] private RectTransform hudEnergyTarget;
        [SerializeField] private TMP_Text resultTitleText;
        [SerializeField] private TMP_Text resultStarsText;
        [SerializeField] private TMP_Text resultStatsText;
        [SerializeField] private TMP_Text defeatStatsText;
        [SerializeField] private Button watchAdButton;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private Button shopButton;
        [SerializeField] private Button menuButton;
        [SerializeField] private Button defeatRetryButton;
        [SerializeField] private Button defeatMenuButton;
        [SerializeField] private Button defeatReviveButton;

        [Header("Mock 3-Second Rewarded Ad Modal")]
        [SerializeField] private GameObject mockAdPanel;
        [SerializeField] private TMP_Text mockAdTimerText;
        [SerializeField] private Button mockAdCloseButton;

        private GameState _state = GameState.Playing;
        private int _playerBaseHP;
        private int _playerBaseMaxHP;
        private int _runEnergy;
        private int _patchesRestored;
        private int _guardiansSpawned;
        private int _enemiesDefeated;
        private int _lootRushEnergy;
        private float _elapsedSeconds;
        private bool _hasSeenInput;
        private bool _adClaimed;
        private bool _adRunning;
        private int _friendlyUnitsLost;
        private bool _hasRevivedThisRun;
        private bool _addedConsolation;
        private int _energyAlreadyBanked;
        private Coroutine _adCoroutine;
        private Coroutine _victorySurgeCoroutine;
        private float _targetProgress01;
        private float _targetEnemyHpRatio = 1f;
        private int _lastCrowdCount;
        private bool _titanReadyNotified;
        private float _crowdPunchTimer;
        private Vector3 _crowdIconBaseScale = Vector3.one;
        private string _defaultShieldBannerText;

        public GameState CurrentState => _state;
        public bool IsPlaying => _state == GameState.Playing;
        public bool IsVictorySurge => _state == GameState.VictorySurge;

        private void Awake()
        {
            Application.runInBackground = true;
            Time.timeScale = 1f;
            SaveSystem.Load();
            if (crowdManager == null) crowdManager = FindFirstObjectByType<CrowdFormationManager>();
            if (crowdManager != null) crowdManager.OnCrowdStateChanged += HandleCrowdStateChanged;
            if (cannonController != null) cannonController.OnChampionChargeChanged += HandleChampionChargeChanged;

            WireButtons();
        }

        private void OnDestroy()
        {
            if (crowdManager != null) crowdManager.OnCrowdStateChanged -= HandleCrowdStateChanged;
            if (cannonController != null) cannonController.OnChampionChargeChanged -= HandleChampionChargeChanged;
        }

        private void Start()
        {
            _state = GameState.Playing;
            _elapsedSeconds = 0f;
            _runEnergy = 0;
            _patchesRestored = 0;
            _guardiansSpawned = 0;
            _enemiesDefeated = 0;
            _lootRushEnergy = 0;
            _adClaimed = false;
            _friendlyUnitsLost = 0;
            _hasRevivedThisRun = false;
            _addedConsolation = false;
            _energyAlreadyBanked = 0;
            if (bossShieldBanner != null)
            {
                var bannerTxt = bossShieldBanner.GetComponentInChildren<TMP_Text>(true);
                if (bannerTxt != null)
                {
                    if (string.IsNullOrEmpty(_defaultShieldBannerText)) _defaultShieldBannerText = bannerTxt.text;
                    else bannerTxt.text = _defaultShieldBannerText;
                }
            }

            int defLv = SaveSystem.Data.upgradeLevels[3];
            int bonusHp = defenseUpgrade != null ? Mathf.RoundToInt(defenseUpgrade.ValueAt(defLv)) : defLv;
            _playerBaseMaxHP = (config != null ? config.playerBaseMaxHP : 5) + bonusHp;
            _playerBaseHP = _playerBaseMaxHP;

            LevelData activeLevel = levelManager != null ? levelManager.ActiveLevel : null;
            if (levelTitleText != null)
            {
                levelTitleText.text = activeLevel != null
                    ? $"Lv {activeLevel.levelIndex}: {activeLevel.levelName}"
                    : "Lv 1: Dry Meadow";
            }

            if (pausePanel != null) pausePanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (resultPanel != null) resultPanel.SetActive(false);
            if (mockAdPanel != null) mockAdPanel.SetActive(false);
            if (bossShieldBanner != null) bossShieldBanner.SetActive(false);
            if (hintText != null)
            {
                hintText.transform.parent.gameObject.SetActive(true);
                if (activeLevel == null || activeLevel.levelIndex == 1)
                {
                    hintText.text = "HOLD & DRAG TO SHOOT! Aim x2 & stop enemies!";
                }
            }

            SyncVolumeSliders();
            UpdatePlayerHpUI();
            UpdateEnergyUI();
            UpdateTimerUI();
            HandleChampionChargeChanged(cannonController != null ? cannonController.ChampionCharge01 : 0f);
            if (crowdManager != null)
            {
                HandleCrowdStateChanged(crowdManager.ActiveCount, crowdManager.MaxCrowdSize, crowdManager.CurrentFormation);
            }
            if (crowdIconToPunch != null) _crowdIconBaseScale = crowdIconToPunch.localScale;
            UIAudioManager.Instance?.PlayLevelStart();
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) && (_state == GameState.Playing || _state == GameState.Paused))
            {
                if (settingsPanel != null && settingsPanel.activeSelf)
                {
                    CloseSettings();
                }
                else
                {
                    TogglePause();
                }
            }

            if (!IsPlaying)
            {
                SmoothProgressBars();
                return;
            }

            _elapsedSeconds += Time.deltaTime;
            UpdateTimerUI();
            SmoothProgressBars();
        }

        private void SmoothProgressBars()
        {
            if (_crowdPunchTimer > 0f && crowdIconToPunch != null)
            {
                _crowdPunchTimer = Mathf.Max(0f, _crowdPunchTimer - Time.unscaledDeltaTime * 5.5f);
                crowdIconToPunch.localScale = _crowdIconBaseScale * (1f + Mathf.Sin(_crowdPunchTimer * Mathf.PI) * 0.22f);
                if (_crowdPunchTimer <= 0f) crowdIconToPunch.localScale = _crowdIconBaseScale;
            }
            if (levelProgressSlider != null)
            {
                levelProgressSlider.value = Mathf.MoveTowards(levelProgressSlider.value, _targetProgress01, Time.unscaledDeltaTime * 2.4f);
            }
            if (enemyHpSlider != null && enemyHpSlider.maxValue > 0f)
            {
                float targetVal = _targetEnemyHpRatio * enemyHpSlider.maxValue;
                enemyHpSlider.value = Mathf.MoveTowards(enemyHpSlider.value, targetVal, enemyHpSlider.maxValue * Time.unscaledDeltaTime * 2.4f);
            }
        }

        public void NotifyFirstInput()
        {
            if (_hasSeenInput) return;
            _hasSeenInput = true;
            if (hintText != null) hintText.transform.parent.gameObject.SetActive(false);
        }

        public void RegisterGuardianSpawned() => _guardiansSpawned++;

        public void RegisterFriendlyLost() => _friendlyUnitsLost++;

        public void RegisterEnemyDefeated()
        {
            _enemiesDefeated++;
            int reward = config != null ? config.energyPerEnemyDefeated : 2;
            _runEnergy += reward;
            UpdateEnergyUI();
        }

        public void RegisterPatchRestored(int bonusEnergy)
        {
            _patchesRestored++;
            _runEnergy += bonusEnergy;
            UpdateEnergyUI();
        }

        public void AddRunBonusEnergy(int bonusEnergy)
        {
            if (bonusEnergy <= 0) return;
            _runEnergy += bonusEnergy;
            if (_state == GameState.VictorySurge) _lootRushEnergy += bonusEnergy;
            UpdateEnergyUI();
        }

        public void RegisterLootExtraction(int bonusEnergy, Vector3 worldPos)
        {
            if (bonusEnergy <= 0) return;
            _runEnergy += bonusEnergy;
            _lootRushEnergy += bonusEnergy;
            UpdateEnergyUI();
            feedbackManager?.OnLootRushExtracted(worldPos, bonusEnergy);
        }

        public void NotifyEnemyBaseHpChanged(int currentHP, int maxHP)
        {
            int clampedMax = Mathf.Max(1, maxHP);
            _targetEnemyHpRatio = Mathf.Clamp01((float)currentHP / clampedMax);
            _targetProgress01 = 1f - _targetEnemyHpRatio;
            if (enemyHpSlider != null)
            {
                enemyHpSlider.maxValue = clampedMax;
                if (_elapsedSeconds < 0.05f) enemyHpSlider.value = currentHP;
            }
            if (levelProgressSlider != null && _elapsedSeconds < 0.05f)
            {
                levelProgressSlider.value = _targetProgress01;
            }
            if (enemyHpText != null)
            {
                enemyHpText.text = $"Base: {currentHP}/{clampedMax}";
            }
        }

        public void NotifyBossShieldChanged(bool active)
        {
            if (bossShieldBanner != null)
            {
                bossShieldBanner.SetActive(active);
            }
        }

        public void DamagePlayerBase(int amount)
        {
            if (!IsPlaying) return;

            _playerBaseHP = Mathf.Max(0, _playerBaseHP - amount);
            UpdatePlayerHpUI();

            if (_playerBaseHP <= 0)
            {
                TriggerFail();
            }
        }

        public void HealPlayerBase(int amount)
        {
            if (!IsPlaying || amount <= 0) return;
            _playerBaseHP = Mathf.Min(_playerBaseMaxHP, _playerBaseHP + amount);
            UpdatePlayerHpUI();
        }

        public void TogglePause()
        {
            if (_state == GameState.Playing) PauseGame();
            else if (_state == GameState.Paused) ResumeGame();
        }

        public void PauseGame()
        {
            if (_state != GameState.Playing) return;
            _state = GameState.Paused;
            Time.timeScale = 0f;
            if (pausePanel != null) pausePanel.SetActive(true);
            UIAudioManager.Instance?.PlayPanelOpen();
        }

        public void ResumeGame()
        {
            if (_state != GameState.Paused) return;
            Time.timeScale = 1f;
            _state = GameState.Playing;
            if (pausePanel != null) pausePanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            UIAudioManager.Instance?.PlayPanelClose();
        }

        public void TriggerWin()
        {
            if (!IsPlaying) return;
            _state = GameState.VictorySurge;
            UIAudioManager.Instance?.PlayLevelComplete();

            if (hintText != null) hintText.transform.parent.gameObject.SetActive(false);

            // Clear defenders & outposts cleanly so surviving guardians charge into the collapsing factory
            CombatCoordinator.Instance?.ClearAll();
            enemyPool?.ReturnAllActive();
            var outposts = FindObjectsByType<EnemyOutpost>(FindObjectsSortMode.None);
            for (int i = 0; i < outposts.Length; i++)
            {
                outposts[i]?.DestroyForVictorySurge();
            }

            if (bossShieldBanner != null)
            {
                bossShieldBanner.SetActive(true);
                var bannerTxt = bossShieldBanner.GetComponentInChildren<TMP_Text>(true);
                if (bannerTxt != null)
                {
                    if (string.IsNullOrEmpty(_defaultShieldBannerText)) _defaultShieldBannerText = bannerTxt.text;
                    bannerTxt.text = "VICTORY SURGE! LOOTING BONUS ENERGY...";
                }
            }

            enemyBase?.StartCollapseSequence(2.5f);
            if (_victorySurgeCoroutine != null) StopCoroutine(_victorySurgeCoroutine);
            _victorySurgeCoroutine = StartCoroutine(VictorySurgeRoutine(2.5f));
        }

        private IEnumerator VictorySurgeRoutine(float duration)
        {
            yield return new WaitForSeconds(duration);
            FinalizeVictory();
        }

        private void FinalizeVictory()
        {
            if (_state != GameState.VictorySurge) return;
            _state = GameState.Won;
            enemyBase?.StopCollapseSequence();
            if (bossShieldBanner != null) bossShieldBanner.SetActive(false);

            LevelData lvl = levelManager != null ? levelManager.ActiveLevel : null;
            int winBonus = lvl != null ? lvl.winEnergyReward : (config != null ? config.energyPerWin : 60);
            _runEnergy += winBonus;
            UpdateEnergyUI();

            int stars = ComputeStars(lvl);
            int score = Mathf.RoundToInt((_runEnergy * 10) + (_patchesRestored * 250) + Mathf.Max(0, 120 - _elapsedSeconds) * 5);

            SaveRunProgress(lvl != null ? lvl.levelIndex : GameSession.SelectedLevelIndex, stars, score, true);
            EndMatchCleanup();

            Vector3 burstPos = enemyBase != null ? enemyBase.transform.position + Vector3.up * 1.5f : Vector3.zero;
            feedbackManager?.OnVictory(burstPos);

            ShowResult(
                true,
                stars,
                "VICTORY — ZONE RESTORED!",
                $"Run Energy: +{_runEnergy} (Loot Rush +{_lootRushEnergy})\nTotal Energy: {SaveSystem.Data.totalEnergy}  |  Patches: {_patchesRestored}\nTime: {_elapsedSeconds:F1}s  |  Score: {score}");
        }

        public void TriggerFail()
        {
            if (!IsPlaying) return;
            _state = GameState.Lost;

            LevelData lvl = levelManager != null ? levelManager.ActiveLevel : null;
            if (!_addedConsolation)
            {
                int consolation = lvl != null ? lvl.loseParticipationEnergy : 10;
                _runEnergy += consolation;
                _addedConsolation = true;
                UpdateEnergyUI();
            }

            SaveRunProgress(lvl != null ? lvl.levelIndex : GameSession.SelectedLevelIndex, 0, _runEnergy * 5, false);
            EndMatchCleanup();

            Vector3 burstPos = cannonController != null ? cannonController.transform.position + Vector3.up * 1.2f : Vector3.zero;
            feedbackManager?.OnDefeat(burstPos);

            ShowResult(
                false,
                0,
                "OVERRUN — TRY AGAIN!",
                $"Run Energy: +{_runEnergy}  |  Total: {SaveSystem.Data.totalEnergy}\nPatches Restored: {_patchesRestored}  |  Time: {_elapsedSeconds:F1}s\nTip: Upgrade Cannon or Route x2/x3!");

            if (defeatReviveButton != null)
            {
                defeatReviveButton.gameObject.SetActive(!_hasRevivedThisRun);
            }
        }

        public void ReviveMatch()
        {
            if (_hasRevivedThisRun || _state != GameState.Lost) return;
            _hasRevivedThisRun = true;
            Time.timeScale = 1f;
            _playerBaseHP = Mathf.Max(3, _playerBaseMaxHP / 2);
            _state = GameState.Playing;
            if (resultPanel != null) resultPanel.SetActive(false);
            if (defeatCardRoot != null) defeatCardRoot.SetActive(false);
            UpdatePlayerHpUI();
            UpdateEnergyUI();
            Vector3 cannonPos = cannonController != null ? cannonController.transform.position + Vector3.up * 1.4f : Vector3.zero;
            feedbackManager?.OnGateTriggered(cannonPos, "REVIVED! HOLD THE LINE!");
            feedbackManager?.PlayUiClick();
        }

        private int ComputeStars(LevelData lvl)
        {
            if (lvl == null) return 3;
            bool fastEnough = _elapsedSeconds <= lvl.threeStarTimeSeconds;
            bool extraRuleOk;
            if (lvl.levelIndex == 2)
            {
                extraRuleOk = _friendlyUnitsLost < 35;
            }
            else if (lvl.restorationGates.Count >= 2)
            {
                extraRuleOk = _patchesRestored >= 2;
            }
            else
            {
                extraRuleOk = lvl.restorationGates.Count == 0 || _patchesRestored >= 1;
            }
            if (fastEnough && extraRuleOk) return 3;
            if (_elapsedSeconds <= lvl.targetTimeSeconds) return 2;
            return 1;
        }

        private void SaveRunProgress(int levelIndex, int stars, int score, bool won)
        {
            SaveData data = SaveSystem.Data;
            int deltaEnergy = Mathf.Max(0, _runEnergy - _energyAlreadyBanked);
            data.totalEnergy += deltaEnergy;
            _energyAlreadyBanked = _runEnergy;

            int arrIdx = Mathf.Clamp(levelIndex - 1, 0, data.levelStars.Length - 1);
            if (stars > data.levelStars[arrIdx]) data.levelStars[arrIdx] = stars;
            if (score > data.levelBestScores[arrIdx]) data.levelBestScores[arrIdx] = score;

            int maxLevelCount = Mathf.Max(5, GameSession.TotalLevels);
            SaveSystem.EnsureLevelCapacity(maxLevelCount);
            if (won && levelIndex >= data.highestUnlockedLevel && levelIndex < maxLevelCount)
            {
                data.highestUnlockedLevel = levelIndex + 1;
            }

            SaveSystem.Save();
        }

        // --- Navigation (ALWAYS reset Time.timeScale = 1f before loading any scene!) ---

        public void RestartLevel()
        {
            Time.timeScale = 1f;
            feedbackManager?.PlayUiClick();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void LoadNextLevel()
        {
            Time.timeScale = 1f;
            feedbackManager?.PlayUiClick();
            int next = Mathf.Min(Mathf.Max(5, GameSession.TotalLevels), GameSession.SelectedLevelIndex + 1);
            GameSession.SelectedLevelIndex = next;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void OpenShopInMenu()
        {
            Time.timeScale = 1f;
            feedbackManager?.PlayUiClick();
            GameSession.OpenShopOnMenuLoad = true;
            GameSession.SkipSplashOnMenuLoad = true;
            SceneManager.LoadScene("MainMenu");
        }

        public void GoToMainMenu()
        {
            Time.timeScale = 1f;
            feedbackManager?.PlayUiClick();
            GameSession.OpenShopOnMenuLoad = false;
            GameSession.SkipSplashOnMenuLoad = true;
            SceneManager.LoadScene("MainMenu");
        }

        // --- Mock 3-Second Rewarded Ad (Ethics: Always optional, closeable, reward only after completion) ---

        public void StartMockRewardedAd()
        {
            if (_adClaimed || _adRunning || _runEnergy <= 0) return;
            feedbackManager?.PlayUiClick();
            if (mockAdPanel != null) mockAdPanel.SetActive(true);
            _adCoroutine = StartCoroutine(MockAdCountdownRoutine());
        }

        public void CancelMockRewardedAd()
        {
            if (_adCoroutine != null)
            {
                StopCoroutine(_adCoroutine);
                _adCoroutine = null;
            }
            _adRunning = false;
            if (mockAdPanel != null) mockAdPanel.SetActive(false);
            feedbackManager?.PlayUiClick();
        }

        private IEnumerator MockAdCountdownRoutine()
        {
            _adRunning = true;
            float remaining = 3.0f;

            while (remaining > 0f)
            {
                if (mockAdTimerText != null)
                {
                    mockAdTimerText.text = $"ECO PARTNER MESSAGE\n2x Energy Reward in {Mathf.CeilToInt(remaining)}s...";
                }
                yield return new WaitForSecondsRealtime(0.25f);
                remaining -= 0.25f;
            }

            _adRunning = false;
            _adClaimed = true;
            if (mockAdPanel != null) mockAdPanel.SetActive(false);

            // Grant +runEnergy (2x total for this run) and save immediately
            SaveSystem.Data.totalEnergy += _runEnergy;
            SaveSystem.Save();
            _runEnergy *= 2;

            UpdateEnergyUI();
            if (victoryRewardCounter != null) victoryRewardCounter.SetValue(_runEnergy, "+", " COINS", instant: false);
            UIAudioManager.Instance?.PlayRewardConfirm();
            if (victoryCoinBurst != null && victoryBurstOrigin != null)
            {
                Vector2 localOrigin = victoryCoinBurst.transform.InverseTransformPoint(victoryBurstOrigin.position);
                victoryCoinBurst.BurstConfetti(localOrigin, 22);
                if (hudEnergyTarget != null) victoryCoinBurst.FlyCoinsToTarget(victoryBurstOrigin, hudEnergyTarget, 10);
            }

            if (watchAdButton != null) watchAdButton.interactable = false;
            if (resultStatsText != null)
            {
                resultStatsText.text = $"2x REWARD CLAIMED!\nRun Energy: +{_runEnergy}  |  Total: {SaveSystem.Data.totalEnergy}\nPatches Restored: {_patchesRestored}  |  Time: {_elapsedSeconds:F1}s";
            }
        }

        private void OpenSettingsFromPause()
        {
            UIAudioManager.Instance?.PlayNav();
            if (settingsPanel != null) settingsPanel.SetActive(true);
        }

        private void CloseSettings()
        {
            UIAudioManager.Instance?.PlayBack();
            if (settingsPanel != null) settingsPanel.SetActive(false);
        }

        private void SyncVolumeSliders()
        {
            SaveData data = SaveSystem.Data;
            if (masterSlider != null)
            {
                masterSlider.SetValueWithoutNotify(data.masterVolume);
                masterSlider.onValueChanged.AddListener(v =>
                {
                    SaveSystem.Data.masterVolume = v;
                    feedbackManager?.SetMixerVolume("MasterVolume", v);
                    UIAudioManager.Instance?.ApplySavedAudioSettings();
                    SaveSystem.Save();
                });
            }
            if (musicSlider != null)
            {
                musicSlider.SetValueWithoutNotify(data.musicVolume);
                musicSlider.onValueChanged.AddListener(v =>
                {
                    SaveSystem.Data.musicVolume = v;
                    feedbackManager?.ApplySavedVolumes();
                    UIAudioManager.Instance?.ApplySavedAudioSettings();
                    SaveSystem.Save();
                });
            }
            if (sfxSlider != null)
            {
                sfxSlider.SetValueWithoutNotify(data.sfxVolume);
                sfxSlider.onValueChanged.AddListener(v =>
                {
                    SaveSystem.Data.sfxVolume = v;
                    feedbackManager?.ApplySavedVolumes();
                    UIAudioManager.Instance?.ApplySavedAudioSettings();
                    SaveSystem.Save();
                });
            }
            if (musicToggle != null)
            {
                musicToggle.SetIsOnWithoutNotify(data.musicEnabled);
                musicToggle.onValueChanged.AddListener(isOn =>
                {
                    SaveSystem.Data.musicEnabled = isOn;
                    feedbackManager?.ApplySavedVolumes();
                    feedbackManager?.PlayUiClick();
                    SaveSystem.Save();
                });
            }
            if (sfxToggle != null)
            {
                sfxToggle.SetIsOnWithoutNotify(data.sfxEnabled);
                sfxToggle.onValueChanged.AddListener(isOn =>
                {
                    SaveSystem.Data.sfxEnabled = isOn;
                    feedbackManager?.ApplySavedVolumes();
                    if (isOn) feedbackManager?.PlayUiClick();
                    SaveSystem.Save();
                });
            }
            if (vibrationToggle != null)
            {
                vibrationToggle.SetIsOnWithoutNotify(data.vibrationEnabled);
                vibrationToggle.onValueChanged.AddListener(isOn =>
                {
                    SaveSystem.Data.vibrationEnabled = isOn;
                    feedbackManager?.PlayUiClick();
                    if (isOn) FeedbackManager.TriggerVibration();
                    SaveSystem.Save();
                });
            }
        }

        private void WireButtons()
        {
            if (pauseButton != null) pauseButton.onClick.AddListener(TogglePause);
            if (formationButton != null) formationButton.onClick.AddListener(() => { crowdManager?.CycleFormation(); feedbackManager?.PlayUiClick(); });
            if (championButton != null) championButton.onClick.AddListener(() => { cannonController?.TryReleaseChampionShot(); });
            if (resumeButton != null) resumeButton.onClick.AddListener(ResumeGame);
            if (pauseRestartButton != null) pauseRestartButton.onClick.AddListener(RestartLevel);
            if (pauseSettingsButton != null) pauseSettingsButton.onClick.AddListener(OpenSettingsFromPause);
            if (pauseMenuButton != null) pauseMenuButton.onClick.AddListener(GoToMainMenu);
            if (settingsBackButton != null) settingsBackButton.onClick.AddListener(CloseSettings);

            if (watchAdButton != null) watchAdButton.onClick.AddListener(StartMockRewardedAd);
            if (mockAdCloseButton != null) mockAdCloseButton.onClick.AddListener(CancelMockRewardedAd);
            if (retryButton != null) retryButton.onClick.AddListener(RestartLevel);
            if (nextLevelButton != null) nextLevelButton.onClick.AddListener(LoadNextLevel);
            if (shopButton != null) shopButton.onClick.AddListener(OpenShopInMenu);
            if (menuButton != null) menuButton.onClick.AddListener(GoToMainMenu);
            if (defeatRetryButton != null) defeatRetryButton.onClick.AddListener(RestartLevel);
            if (defeatMenuButton != null) defeatMenuButton.onClick.AddListener(GoToMainMenu);
            if (defeatReviveButton != null) defeatReviveButton.onClick.AddListener(ReviveMatch);
        }

        private void EndMatchCleanup()
        {
            CombatCoordinator.Instance?.ClearAll();
            crowdManager?.ClearAll();
            PoolRegistry.ReturnAllActivePools();
            friendlyPool?.ReturnAllActive();
            if (extraFriendlyPools != null)
            {
                for (int i = 0; i < extraFriendlyPools.Length; i++)
                {
                    extraFriendlyPools[i]?.ReturnAllActive();
                }
            }
            enemyPool?.ReturnAllActive();
        }

        private void ShowResult(bool won, int stars, string title, string stats)
        {
            if (hintText != null) hintText.transform.parent.gameObject.SetActive(false);
            if (resultPanel != null) resultPanel.SetActive(true);
            if (victoryCardRoot != null) victoryCardRoot.SetActive(won);
            if (defeatCardRoot != null) defeatCardRoot.SetActive(!won);

            if (resultTitleText != null)
            {
                resultTitleText.text = title;
                resultTitleText.color = won ? new Color(0.24f, 0.54f, 0.20f) : new Color(1f, 0.42f, 0.35f);
            }
            if (resultStarsText != null)
            {
                resultStarsText.text = won ? $"EARNED: {stars} / 3 STARS" : "0 / 3 STARS";
            }
            if (resultStatsText != null) resultStatsText.text = stats;
            if (defeatStatsText != null) defeatStatsText.text = stats;

            if (victoryRewardCounter != null && won)
            {
                victoryRewardCounter.SetValue(0, "+", " COINS", instant: true);
                victoryRewardCounter.SetValue(_runEnergy, "+", " COINS", instant: false);
                UIAudioManager.Instance?.PlayRewardReveal();
            }

            if (won && victoryCoinBurst != null && victoryBurstOrigin != null)
            {
                Vector2 localOrigin = victoryCoinBurst.transform.InverseTransformPoint(victoryBurstOrigin.position);
                victoryCoinBurst.BurstConfetti(localOrigin, 20);
                if (hudEnergyTarget != null) victoryCoinBurst.FlyCoinsToTarget(victoryBurstOrigin, hudEnergyTarget, 8);
            }

            if (victoryStarImages != null && victoryStarImages.Length > 0)
            {
                for (int i = 0; i < victoryStarImages.Length; i++)
                {
                    if (victoryStarImages[i] == null) continue;
                    bool earned = won && i < stars;
                    if (starGoldSprite != null && starEmptySprite != null)
                    {
                        victoryStarImages[i].sprite = earned ? starGoldSprite : starEmptySprite;
                    }
                    victoryStarImages[i].color = earned ? Color.white : new Color(0.85f, 0.82f, 0.76f, 0.85f);
                }
                if (won) StartCoroutine(AnimateVictoryStarsRoutine(stars));
            }

            if (watchAdButton != null)
            {
                watchAdButton.gameObject.SetActive(won && _runEnergy > 0);
                watchAdButton.interactable = !_adClaimed;
            }

            if (nextLevelButton != null)
            {
                int currentIdx = GameSession.SelectedLevelIndex;
                nextLevelButton.gameObject.SetActive(won && currentIdx < Mathf.Max(5, GameSession.TotalLevels));
            }
        }

        private IEnumerator AnimateVictoryStarsRoutine(int earnedStars)
        {
            if (victoryStarImages == null) yield break;
            for (int i = 0; i < victoryStarImages.Length; i++)
            {
                if (victoryStarImages[i] != null) victoryStarImages[i].transform.localScale = Vector3.one * 0.2f;
            }

            for (int i = 0; i < victoryStarImages.Length; i++)
            {
                Image starImg = victoryStarImages[i];
                if (starImg == null) continue;
                bool earned = i < earnedStars;
                if (earned) UIAudioManager.Instance?.PlayStarPop(i);
                float targetScale = earned ? 1.12f : 0.86f;
                float t = 0f;
                while (t < 0.16f)
                {
                    t += Time.unscaledDeltaTime;
                    float k = Mathf.Clamp01(t / 0.16f);
                    float pop = Mathf.Lerp(0.2f, targetScale, k) + Mathf.Sin(k * Mathf.PI) * (earned ? 0.22f : 0f);
                    starImg.transform.localScale = Vector3.one * pop;
                    yield return null;
                }
                starImg.transform.localScale = Vector3.one * (earned ? 1f : 0.86f);
                yield return new WaitForSecondsRealtime(0.09f);
            }
        }

        private void UpdatePlayerHpUI()
        {
            if (playerHpSlider != null)
            {
                playerHpSlider.maxValue = _playerBaseMaxHP;
                playerHpSlider.value = _playerBaseHP;
            }
            if (playerHpText != null) playerHpText.text = $"DEF {_playerBaseHP}/{_playerBaseMaxHP}";
        }

        private void UpdateEnergyUI()
        {
            if (energyCounter != null) energyCounter.SetValue(_runEnergy, "+");
            else if (energyText != null) energyText.text = $"+{_runEnergy}";
            if (restoredText != null) restoredText.text = $"PATCH {_patchesRestored}";
        }

        private void HandleCrowdStateChanged(int count, int maxCount, CrowdFormationManager.FormationMode mode)
        {
            if (count > _lastCrowdCount && crowdIconToPunch != null)
            {
                _crowdPunchTimer = 1f;
            }
            _lastCrowdCount = count;
            if (crowdCountText != null)
            {
                crowdCountText.text = $"{count} / {maxCount}";
            }
            if (formationButtonText != null)
            {
                formationButtonText.text = $"{mode.ToString().ToUpper()}";
            }
        }

        private void HandleChampionChargeChanged(float charge01)
        {
            if (championChargeSlider != null)
            {
                championChargeSlider.maxValue = 1f;
                championChargeSlider.value = charge01;
            }
            bool ready = charge01 >= 0.999f;
            if (ready && !_titanReadyNotified)
            {
                _titanReadyNotified = true;
                UIAudioManager.Instance?.PlayMilestone();
            }
            else if (!ready)
            {
                _titanReadyNotified = false;
            }
            if (championButton != null) championButton.interactable = ready;
            if (championChargeText != null)
            {
                championChargeText.text = ready ? "TITAN READY! (TAP)" : $"TITAN {Mathf.RoundToInt(charge01 * 100f)}%";
            }
        }

        private void UpdateTimerUI()
        {
            if (timerText == null) return;
            int mins = Mathf.FloorToInt(_elapsedSeconds / 60f);
            int secs = Mathf.FloorToInt(_elapsedSeconds % 60f);
            timerText.text = $"{mins:00}:{secs:00}";
        }
    }
}

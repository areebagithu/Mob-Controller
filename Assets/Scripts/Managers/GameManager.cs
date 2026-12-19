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
        [SerializeField] private TMP_Text enemyHpText;
        [SerializeField] private GameObject bossShieldBanner;
        [SerializeField] private Slider playerHpSlider;
        [SerializeField] private TMP_Text playerHpText;
        [SerializeField] private TMP_Text energyText;
        [SerializeField] private TMP_Text restoredText;
        [SerializeField] private TMP_Text crowdCountText;
        [SerializeField] private Button formationButton;
        [SerializeField] private TMP_Text formationButtonText;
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
        [SerializeField] private Button settingsBackButton;

        [Header("Result Overlay & Mock Rewarded Ad")]
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private TMP_Text resultTitleText;
        [SerializeField] private TMP_Text resultStarsText;
        [SerializeField] private TMP_Text resultStatsText;
        [SerializeField] private Button watchAdButton;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button nextLevelButton;
        [SerializeField] private Button shopButton;
        [SerializeField] private Button menuButton;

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
        private float _elapsedSeconds;
        private bool _hasSeenInput;
        private bool _adClaimed;
        private bool _adRunning;
        private Coroutine _adCoroutine;

        public GameState CurrentState => _state;
        public bool IsPlaying => _state == GameState.Playing;

        private void Awake()
        {
            Application.runInBackground = true;
            Time.timeScale = 1f;
            SaveSystem.Load();
            if (crowdManager == null) crowdManager = FindFirstObjectByType<CrowdFormationManager>();
            if (crowdManager != null) crowdManager.OnCrowdStateChanged += HandleCrowdStateChanged;

            WireButtons();
        }

        private void OnDestroy()
        {
            if (crowdManager != null) crowdManager.OnCrowdStateChanged -= HandleCrowdStateChanged;
        }

        private void Start()
        {
            _state = GameState.Playing;
            _elapsedSeconds = 0f;
            _runEnergy = 0;
            _patchesRestored = 0;
            _guardiansSpawned = 0;
            _enemiesDefeated = 0;
            _adClaimed = false;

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
            if (hintText != null) hintText.transform.parent.gameObject.SetActive(true);

            SyncVolumeSliders();
            UpdatePlayerHpUI();
            UpdateEnergyUI();
            UpdateTimerUI();
            if (crowdManager != null)
            {
                HandleCrowdStateChanged(crowdManager.ActiveCount, crowdManager.MaxCrowdSize, crowdManager.CurrentFormation);
            }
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

            if (!IsPlaying) return;

            _elapsedSeconds += Time.deltaTime;
            UpdateTimerUI();
        }

        public void NotifyFirstInput()
        {
            if (_hasSeenInput) return;
            _hasSeenInput = true;
            if (hintText != null) hintText.transform.parent.gameObject.SetActive(false);
        }

        public void RegisterGuardianSpawned() => _guardiansSpawned++;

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

        public void NotifyEnemyBaseHpChanged(int currentHP, int maxHP)
        {
            if (enemyHpSlider != null)
            {
                enemyHpSlider.maxValue = maxHP;
                enemyHpSlider.value = currentHP;
            }
            if (enemyHpText != null)
            {
                enemyHpText.text = $"Polluter Base: {currentHP}/{maxHP}";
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
            feedbackManager?.PlayUiClick();
        }

        public void ResumeGame()
        {
            if (_state != GameState.Paused) return;
            Time.timeScale = 1f;
            _state = GameState.Playing;
            if (pausePanel != null) pausePanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            feedbackManager?.PlayUiClick();
        }

        public void TriggerWin()
        {
            if (!IsPlaying) return;
            _state = GameState.Won;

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
                $"Run Energy: +{_runEnergy}  |  Total: {SaveSystem.Data.totalEnergy}\nPatches Restored: {_patchesRestored}  |  Time: {_elapsedSeconds:F1}s\nScore: {score}");
        }

        public void TriggerFail()
        {
            if (!IsPlaying) return;
            _state = GameState.Lost;

            LevelData lvl = levelManager != null ? levelManager.ActiveLevel : null;
            int consolation = lvl != null ? lvl.loseParticipationEnergy : 10;
            _runEnergy += consolation;
            UpdateEnergyUI();

            SaveRunProgress(lvl != null ? lvl.levelIndex : GameSession.SelectedLevelIndex, 0, _runEnergy * 5, false);
            EndMatchCleanup();

            Vector3 burstPos = cannonController != null ? cannonController.transform.position + Vector3.up * 1.2f : Vector3.zero;
            feedbackManager?.OnDefeat(burstPos);

            ShowResult(
                false,
                0,
                "OVERRUN — TRY AGAIN!",
                $"Run Energy: +{_runEnergy}  |  Total: {SaveSystem.Data.totalEnergy}\nPatches Restored: {_patchesRestored}  |  Time: {_elapsedSeconds:F1}s\nTip: Upgrade Cannon or Route x2/x3!");
        }

        private int ComputeStars(LevelData lvl)
        {
            if (lvl == null) return 3;
            bool fastEnough = _elapsedSeconds <= lvl.threeStarTimeSeconds;
            bool restoredRequired = lvl.restorationGates.Count == 0 || _patchesRestored >= 1;
            if (fastEnough && restoredRequired) return 3;
            if (_elapsedSeconds <= lvl.targetTimeSeconds) return 2;
            return 1;
        }

        private void SaveRunProgress(int levelIndex, int stars, int score, bool won)
        {
            SaveData data = SaveSystem.Data;
            data.totalEnergy += _runEnergy;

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
            feedbackManager?.PlayUpgradePurchase();

            if (watchAdButton != null) watchAdButton.interactable = false;
            if (resultStatsText != null)
            {
                resultStatsText.text = $"2x REWARD CLAIMED!\nRun Energy: +{_runEnergy}  |  Total: {SaveSystem.Data.totalEnergy}\nPatches Restored: {_patchesRestored}  |  Time: {_elapsedSeconds:F1}s";
            }
        }

        private void OpenSettingsFromPause()
        {
            feedbackManager?.PlayUiClick();
            if (settingsPanel != null) settingsPanel.SetActive(true);
        }

        private void CloseSettings()
        {
            feedbackManager?.PlayUiClick();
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
                    SaveSystem.Save();
                });
            }
            if (musicSlider != null)
            {
                musicSlider.SetValueWithoutNotify(data.musicVolume);
                musicSlider.onValueChanged.AddListener(v =>
                {
                    SaveSystem.Data.musicVolume = v;
                    feedbackManager?.SetMixerVolume("MusicVolume", v);
                    SaveSystem.Save();
                });
            }
            if (sfxSlider != null)
            {
                sfxSlider.SetValueWithoutNotify(data.sfxVolume);
                sfxSlider.onValueChanged.AddListener(v =>
                {
                    SaveSystem.Data.sfxVolume = v;
                    feedbackManager?.SetMixerVolume("SFXVolume", v);
                    SaveSystem.Save();
                });
            }
        }

        private void WireButtons()
        {
            if (pauseButton != null) pauseButton.onClick.AddListener(TogglePause);
            if (formationButton != null) formationButton.onClick.AddListener(() => { crowdManager?.CycleFormation(); feedbackManager?.PlayUiClick(); });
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
            if (resultTitleText != null)
            {
                resultTitleText.text = title;
                resultTitleText.color = won ? new Color(0.35f, 0.96f, 0.48f) : new Color(1f, 0.42f, 0.35f);
            }
            if (resultStarsText != null)
            {
                resultStarsText.text = won ? $"EARNED: {stars} / 3 STARS" : "0 / 3 STARS";
            }
            if (resultStatsText != null) resultStatsText.text = stats;

            if (watchAdButton != null)
            {
                watchAdButton.gameObject.SetActive(_runEnergy > 0);
                watchAdButton.interactable = !_adClaimed;
            }

            if (nextLevelButton != null)
            {
                int currentIdx = GameSession.SelectedLevelIndex;
                nextLevelButton.gameObject.SetActive(won && currentIdx < Mathf.Max(5, GameSession.TotalLevels));
            }
        }

        private void UpdatePlayerHpUI()
        {
            if (playerHpSlider != null)
            {
                playerHpSlider.maxValue = _playerBaseMaxHP;
                playerHpSlider.value = _playerBaseHP;
            }
            if (playerHpText != null) playerHpText.text = $"Defense: {_playerBaseHP}/{_playerBaseMaxHP}";
        }

        private void UpdateEnergyUI()
        {
            if (energyText != null) energyText.text = $"Energy: +{_runEnergy}";
            if (restoredText != null) restoredText.text = $"Restored: {_patchesRestored}";
        }

        private void HandleCrowdStateChanged(int count, int maxCount, CrowdFormationManager.FormationMode mode)
        {
            if (crowdCountText != null)
            {
                crowdCountText.text = $"Crowd: {count} / {maxCount}";
            }
            if (formationButtonText != null)
            {
                formationButtonText.text = $"FORMATION: {mode.ToString().ToUpper()} [TAB]";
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

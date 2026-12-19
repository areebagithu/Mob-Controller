using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EcoSwarm
{
    /// <summary>
    /// Controls the front-end UI flow (Splash -> Main Menu -> Level Select / Shop / Settings)
    /// and live 3D Cannon Evolution showcase in MainMenu.unity.
    /// </summary>
    public class MenuManager : MonoBehaviour
    {
        [Header("Data Assets")]
        [SerializeField] private UpgradeData[] upgrades;
        [SerializeField] private LevelData[] levels;

        [Header("Audio & 3D Preview")]
        [SerializeField] private FeedbackManager feedbackManager;
        [SerializeField] private GameObject previewStageRoot;
        [SerializeField] private CannonEvolution previewCannon;
        [SerializeField] private float previewRotateSpeed = 30f;

        [Header("Panels (Figure 4.3 Flow)")]
        [SerializeField] private GameObject splashPanel;
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject levelSelectPanel;
        [SerializeField] private GameObject shopPanel;
        [SerializeField] private GameObject settingsPanel;

        [Header("Splash UI")]
        [SerializeField] private Button splashContinueButton;

        [Header("Main Menu UI")]
        [SerializeField] private TMP_Text menuEnergyText;
        [SerializeField] private TMP_Text menuTierText;
        [SerializeField] private Button playLevelsButton;
        [SerializeField] private Button quickPlayButton;
        [SerializeField] private Button openShopButton;
        [SerializeField] private Button openSettingsButton;

        [Header("Level Select UI (5 Slots)")]
        [SerializeField] private Button[] levelButtons;
        [SerializeField] private TMP_Text[] levelButtonLabels;
        [SerializeField] private Button levelSelectBackButton;

        [Header("Shop UI (4 Upgrade Slots)")]
        [SerializeField] private TMP_Text shopEnergyText;
        [SerializeField] private TMP_Text shopEvolutionText;
        [SerializeField] private TMP_Text[] upgradeTitleTexts;
        [SerializeField] private TMP_Text[] upgradeDetailTexts;
        [SerializeField] private Button[] upgradeBuyButtons;
        [SerializeField] private TMP_Text[] upgradeCostTexts;
        [SerializeField] private Button shopBackButton;

        [Header("Settings UI")]
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Button resetSaveButton;
        [SerializeField] private Button settingsBackButton;

        private void Awake()
        {
            Time.timeScale = 1f;
            Application.runInBackground = true;
            if (levels != null && levels.Length > 0)
            {
                GameSession.TotalLevels = levels.Length;
                SaveSystem.EnsureLevelCapacity(levels.Length);
            }
            if (upgrades != null && upgrades.Length > 0)
            {
                SaveSystem.EnsureUpgradeCapacity(upgrades.Length);
            }
            SaveSystem.Load();
            WireButtons();
        }

        private void Start()
        {
            RefreshAllUI();

            if (GameSession.OpenShopOnMenuLoad)
            {
                GameSession.OpenShopOnMenuLoad = false;
                ShowShop();
                return;
            }

            if (GameSession.SkipSplashOnMenuLoad)
            {
                GameSession.SkipSplashOnMenuLoad = false;
                ShowMainMenu();
                return;
            }

            ShowSplash();
            StartCoroutine(AutoAdvanceSplash());
        }

        private void Update()
        {
            if (previewCannon != null && previewStageRoot != null && previewStageRoot.activeSelf)
            {
                previewCannon.transform.Rotate(Vector3.up, previewRotateSpeed * Time.deltaTime, Space.World);
            }
        }

        private IEnumerator AutoAdvanceSplash()
        {
            yield return new WaitForSeconds(1.4f);
            if (splashPanel != null && splashPanel.activeSelf)
            {
                ShowMainMenu();
            }
        }

        public void ShowSplash()
        {
            SetActivePanel(splashPanel, false);
        }

        public void ShowMainMenu()
        {
            feedbackManager?.PlayUiClick();
            RefreshAllUI();
            SetPreviewPosition(new Vector3(0f, 1.95f, 0f));
            SetActivePanel(mainMenuPanel, true);
        }

        public void ShowLevelSelect()
        {
            feedbackManager?.PlayUiClick();
            RefreshLevelSelectUI();
            SetActivePanel(levelSelectPanel, false);
        }

        public void ShowShop()
        {
            feedbackManager?.PlayUiClick();
            RefreshShopUI();
            SetPreviewPosition(new Vector3(0f, 2.55f, 0f));
            SetActivePanel(shopPanel, true);
        }

        public void ShowSettings()
        {
            feedbackManager?.PlayUiClick();
            SyncSettingsSliders();
            SetActivePanel(settingsPanel, false);
        }

        public void LaunchLevel(int levelIndex)
        {
            Time.timeScale = 1f;
            feedbackManager?.PlayUiClick();
            int maxLvl = levels != null && levels.Length > 0 ? levels.Length : Mathf.Max(5, GameSession.TotalLevels);
            GameSession.SelectedLevelIndex = Mathf.Clamp(levelIndex, 1, maxLvl);
            SceneManager.LoadScene("Gameplay");
        }

        public void QuickPlay()
        {
            LaunchLevel(SaveSystem.Data.highestUnlockedLevel);
        }

        public void BuyUpgrade(int slotIndex)
        {
            if (upgrades == null || slotIndex < 0 || slotIndex >= upgrades.Length) return;

            UpgradeData upg = upgrades[slotIndex];
            SaveData data = SaveSystem.Data;
            int currentLv = data.upgradeLevels[slotIndex];

            if (currentLv >= upg.maxLevel) return;
            int cost = upg.CostAt(currentLv);
            if (data.totalEnergy < cost) return;

            data.totalEnergy -= cost;
            data.upgradeLevels[slotIndex] = currentLv + 1;
            SaveSystem.Save();

            feedbackManager?.PlayUpgradePurchase();
            RefreshAllUI();
        }

        public void ResetSaveData()
        {
            SaveSystem.ResetAll();
            feedbackManager?.ApplySavedVolumes();
            feedbackManager?.PlayUiClick();
            SyncSettingsSliders();
            RefreshAllUI();
        }

        private void SetPreviewPosition(Vector3 pos)
        {
            if (previewStageRoot != null)
            {
                previewStageRoot.transform.position = pos;
            }
        }

        private void RefreshAllUI()
        {
            SaveData data = SaveSystem.Data;
            int totalLv = SaveSystem.GetTotalUpgradeLevel();

            if (previewCannon != null)
            {
                previewCannon.ApplyEvolution(totalLv);
            }

            string tierName = previewCannon != null
                ? previewCannon.GetTierDisplayName(totalLv)
                : $"Upgrade Total: {totalLv}";

            if (menuEnergyText != null) menuEnergyText.text = $"ENERGY: {data.totalEnergy}";
            if (menuTierText != null) menuTierText.text = tierName;

            RefreshLevelSelectUI();
            RefreshShopUI();
        }

        private void RefreshLevelSelectUI()
        {
            if (levelButtons == null || levels == null) return;
            SaveData data = SaveSystem.Data;

            for (int i = 0; i < levelButtons.Length; i++)
            {
                bool hasData = i < levels.Length && levels[i] != null;
                int levelNum = hasData ? levels[i].levelIndex : (i + 1);
                bool unlocked = levelNum <= data.highestUnlockedLevel;
                int stars = data.levelStars[Mathf.Clamp(levelNum - 1, 0, data.levelStars.Length - 1)];
                int bestScore = data.levelBestScores[Mathf.Clamp(levelNum - 1, 0, data.levelBestScores.Length - 1)];

                if (levelButtons[i] != null)
                {
                    levelButtons[i].interactable = unlocked;
                }

                if (levelButtonLabels != null && i < levelButtonLabels.Length && levelButtonLabels[i] != null)
                {
                    string title = hasData ? levels[i].levelName : $"Level {levelNum}";
                    string goal = hasData ? levels[i].goalSummary : "";
                    string starLabel = $"STARS: {stars}/3";
                    levelButtonLabels[i].text = unlocked
                        ? $"LEVEL {levelNum}: {title}\n{goal}\n{starLabel}   |   BEST: {bestScore}"
                        : $"LEVEL {levelNum}: {title}  [LOCKED]\nComplete Level {levelNum - 1} to unlock";
                }
            }
        }

        private void RefreshShopUI()
        {
            SaveData data = SaveSystem.Data;
            int totalLv = SaveSystem.GetTotalUpgradeLevel();

            if (shopEnergyText != null) shopEnergyText.text = $"ENERGY: {data.totalEnergy}";
            if (shopEvolutionText != null && previewCannon != null)
            {
                shopEvolutionText.text = $"{previewCannon.GetTierDisplayName(totalLv)}  (Total Lv {totalLv})";
            }

            if (upgrades == null || upgradeBuyButtons == null) return;

            for (int i = 0; i < upgrades.Length && i < upgradeBuyButtons.Length; i++)
            {
                UpgradeData upg = upgrades[i];
                int lv = data.upgradeLevels[i];
                bool maxed = lv >= upg.maxLevel;
                int cost = upg.CostAt(lv);
                bool canAfford = !maxed && data.totalEnergy >= cost;

                if (upgradeTitleTexts != null && i < upgradeTitleTexts.Length && upgradeTitleTexts[i] != null)
                {
                    upgradeTitleTexts[i].text = $"{upg.upgradeName}  [Lv {lv}/{upg.maxLevel}]";
                }
                if (upgradeDetailTexts != null && i < upgradeDetailTexts.Length && upgradeDetailTexts[i] != null)
                {
                    upgradeDetailTexts[i].text = $"{upg.description}  (Current: +{upg.ValueAt(lv):0.#})";
                }
                if (upgradeCostTexts != null && i < upgradeCostTexts.Length && upgradeCostTexts[i] != null)
                {
                    upgradeCostTexts[i].text = maxed ? "MAXED" : $"BUY\n{cost}";
                }
                if (upgradeBuyButtons[i] != null)
                {
                    upgradeBuyButtons[i].interactable = canAfford;
                }
            }
        }

        private void SyncSettingsSliders()
        {
            SaveData data = SaveSystem.Data;
            if (masterSlider != null) masterSlider.SetValueWithoutNotify(data.masterVolume);
            if (musicSlider != null) musicSlider.SetValueWithoutNotify(data.musicVolume);
            if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(data.sfxVolume);
        }

        private void SetActivePanel(GameObject target, bool show3DPreview)
        {
            if (splashPanel != null) splashPanel.SetActive(target == splashPanel);
            if (mainMenuPanel != null) mainMenuPanel.SetActive(target == mainMenuPanel);
            if (levelSelectPanel != null) levelSelectPanel.SetActive(target == levelSelectPanel);
            if (shopPanel != null) shopPanel.SetActive(target == shopPanel);
            if (settingsPanel != null) settingsPanel.SetActive(target == settingsPanel);
            if (previewStageRoot != null) previewStageRoot.SetActive(show3DPreview);
        }

        private void WireButtons()
        {
            if (splashContinueButton != null) splashContinueButton.onClick.AddListener(ShowMainMenu);
            if (playLevelsButton != null) playLevelsButton.onClick.AddListener(ShowLevelSelect);
            if (quickPlayButton != null) quickPlayButton.onClick.AddListener(QuickPlay);
            if (openShopButton != null) openShopButton.onClick.AddListener(ShowShop);
            if (openSettingsButton != null) openSettingsButton.onClick.AddListener(ShowSettings);
            if (levelSelectBackButton != null) levelSelectBackButton.onClick.AddListener(ShowMainMenu);
            if (shopBackButton != null) shopBackButton.onClick.AddListener(ShowMainMenu);
            if (settingsBackButton != null) settingsBackButton.onClick.AddListener(ShowMainMenu);
            if (resetSaveButton != null) resetSaveButton.onClick.AddListener(ResetSaveData);

            if (levelButtons != null)
            {
                for (int i = 0; i < levelButtons.Length; i++)
                {
                    int lvl = i + 1;
                    if (levelButtons[i] != null) levelButtons[i].onClick.AddListener(() => LaunchLevel(lvl));
                }
            }

            if (upgradeBuyButtons != null)
            {
                for (int i = 0; i < upgradeBuyButtons.Length; i++)
                {
                    int slot = i;
                    if (upgradeBuyButtons[i] != null) upgradeBuyButtons[i].onClick.AddListener(() => BuyUpgrade(slot));
                }
            }

            if (masterSlider != null)
            {
                masterSlider.onValueChanged.AddListener(v =>
                {
                    SaveSystem.Data.masterVolume = v;
                    feedbackManager?.SetMixerVolume("MasterVolume", v);
                    SaveSystem.Save();
                });
            }
            if (musicSlider != null)
            {
                musicSlider.onValueChanged.AddListener(v =>
                {
                    SaveSystem.Data.musicVolume = v;
                    feedbackManager?.SetMixerVolume("MusicVolume", v);
                    SaveSystem.Save();
                });
            }
            if (sfxSlider != null)
            {
                sfxSlider.onValueChanged.AddListener(v =>
                {
                    SaveSystem.Data.sfxVolume = v;
                    feedbackManager?.SetMixerVolume("SFXVolume", v);
                    SaveSystem.Save();
                });
            }
        }
    }
}

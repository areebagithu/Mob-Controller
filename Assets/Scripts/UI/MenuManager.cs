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
        [SerializeField] private Slider splashProgressSlider;

        [Header("Main Menu & Star Chest UI")]
        [SerializeField] private TMP_Text menuEnergyText;
        [SerializeField] private UIAnimatedCounter menuEnergyCounter;
        [SerializeField] private TMP_Text menuStarsText;
        [SerializeField] private TMP_Text menuTierText;
        [SerializeField] private TMP_Text currentLevelBadgeText;
        [SerializeField] private Button playLevelsButton;
        [SerializeField] private Button quickPlayButton;
        [SerializeField] private Button openShopButton;
        [SerializeField] private Button dailyRewardsButton;
        [SerializeField] private Button titanButton;
        [SerializeField] private GameObject shopBadgeDot;
        [SerializeField] private Button openSettingsButton;
        [SerializeField] private Button starChestButton;
        [SerializeField] private Slider starChestSlider;
        [SerializeField] private TMP_Text starChestText;

        [Header("Level Select UI (5 Slots)")]
        [SerializeField] private TMP_Text levelSelectEnergyText;
        [SerializeField] private UIAnimatedCounter levelSelectEnergyCounter;
        [SerializeField] private TMP_Text levelSelectTotalStarsText;
        [SerializeField] private Button[] levelButtons;
        [SerializeField] private TMP_Text[] levelButtonLabels;
        [SerializeField] private TMP_Text[] levelBadgeTexts;
        [SerializeField] private TMP_Text[] levelSubTexts;
        [SerializeField] private TMP_Text[] levelBestTexts;
        [SerializeField] private Image[] levelCardStarImages;
        [SerializeField] private Sprite starGoldSprite;
        [SerializeField] private Sprite starEmptySprite;
        [SerializeField] private GameObject[] levelLockIcons;
        [SerializeField] private GameObject[] levelPlayBadges;
        [SerializeField] private Button levelSelectBackButton;

        [Header("Shop UI (4 Upgrade Slots)")]
        [SerializeField] private TMP_Text shopEnergyText;
        [SerializeField] private UIAnimatedCounter shopEnergyCounter;
        [SerializeField] private TMP_Text shopEvolutionText;
        [SerializeField] private TMP_Text[] upgradeTitleTexts;
        [SerializeField] private TMP_Text[] upgradeDetailTexts;
        [SerializeField] private Slider[] upgradeProgressSliders;
        [SerializeField] private Button[] upgradeBuyButtons;
        [SerializeField] private TMP_Text[] upgradeCostTexts;
        [SerializeField] private Button shopBackButton;

        [Header("Celebration & Coin Effects")]
        [SerializeField] private UICoinBurstEffect menuCoinBurst;
        [SerializeField] private RectTransform menuCurrencyTarget;
        [SerializeField] private UICoinBurstEffect shopCoinBurst;
        [SerializeField] private RectTransform shopCurrencyTarget;

        [Header("Settings UI")]
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Toggle musicToggle;
        [SerializeField] private Toggle sfxToggle;
        [SerializeField] private Toggle vibrationToggle;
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
            const float splashDuration = 1.4f;
            float elapsed = 0f;
            while (elapsed < splashDuration)
            {
                elapsed += Time.deltaTime;
                if (splashProgressSlider != null)
                {
                    splashProgressSlider.value = Mathf.Clamp01(elapsed / splashDuration);
                }
                yield return null;
            }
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
            UIAudioManager.Instance?.PlayNav();
            RefreshAllUI();
            SetActivePanel(mainMenuPanel, false);
        }

        public void ShowLevelSelect()
        {
            UIAudioManager.Instance?.PlayNav();
            RefreshLevelSelectUI();
            SetActivePanel(levelSelectPanel, false);
        }

        public void ShowShop()
        {
            UIAudioManager.Instance?.PlayNav();
            RefreshShopUI();
            SetPreviewPosition(new Vector3(0f, 3.05f, 0f));
            SetActivePanel(shopPanel, true);
        }

        public void ShowSettings()
        {
            UIAudioManager.Instance?.PlayNav();
            SyncSettingsSliders();
            SetActivePanel(settingsPanel, false);
        }

        public void LaunchLevel(int levelIndex)
        {
            Time.timeScale = 1f;
            UIAudioManager.Instance?.PlayLevelSelect();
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
            if (data.totalEnergy < cost)
            {
                UIAudioManager.Instance?.PlayLocked();
                return;
            }

            data.totalEnergy -= cost;
            data.upgradeLevels[slotIndex] = currentLv + 1;
            SaveSystem.Save();

            if (UIAudioManager.Instance != null) UIAudioManager.Instance.PlayUpgrade();
            else feedbackManager?.PlayUpgradePurchase();

            if (shopCoinBurst != null && upgradeBuyButtons != null && slotIndex < upgradeBuyButtons.Length && upgradeBuyButtons[slotIndex] != null)
            {
                Vector2 localPos = shopCoinBurst.transform.InverseTransformPoint(upgradeBuyButtons[slotIndex].transform.position);
                shopCoinBurst.BurstConfetti(localPos, 14);
            }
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

            if (menuEnergyCounter != null) menuEnergyCounter.SetValue(data.totalEnergy);
            else if (menuEnergyText != null) menuEnergyText.text = $"{data.totalEnergy:N0}";
            if (menuStarsText != null)
            {
                menuStarsText.text = SaveSystem.GetTotalStars().ToString();
            }
            if (menuTierText != null) menuTierText.text = tierName;
            if (currentLevelBadgeText != null)
            {
                int nextIdx = Mathf.Clamp(data.highestUnlockedLevel, 1, levels != null && levels.Length > 0 ? levels.Length : 5);
                string nextTitle = (levels != null && nextIdx - 1 < levels.Length && levels[nextIdx - 1] != null)
                    ? levels[nextIdx - 1].levelName
                    : $"Stage {nextIdx}";
                currentLevelBadgeText.text = $"STAGE {nextIdx}: {nextTitle.ToUpper()}";
            }
            RefreshStarChestUI();

            RefreshLevelSelectUI();
            RefreshShopUI();
        }

        private void RefreshStarChestUI()
        {
            int stars = SaveSystem.GetTotalStars();
            int nextThreshold = SaveSystem.GetNextStarChestThreshold();
            bool canClaim = SaveSystem.CanClaimStarChest();

            if (starChestButton != null) starChestButton.interactable = canClaim;

            if (nextThreshold < 0)
            {
                if (starChestSlider != null) { starChestSlider.maxValue = 15; starChestSlider.value = stars; }
                if (starChestText != null) starChestText.text = $"ALL CHESTS OPENED ({stars}/15 ★)";
                return;
            }

            int prevThreshold = Mathf.Max(0, nextThreshold - 3);
            if (starChestSlider != null)
            {
                starChestSlider.minValue = prevThreshold;
                starChestSlider.maxValue = nextThreshold;
                starChestSlider.value = Mathf.Clamp(stars, prevThreshold, nextThreshold);
            }
            if (starChestText != null)
            {
                int reward = SaveSystem.GetNextStarChestReward();
                starChestText.text = canClaim
                    ? $"TAP STAR CHEST! (+{reward} COINS)"
                    : $"STAR CHEST {stars}/{nextThreshold}  •  +{reward} COINS";
            }
        }

        public void ClaimStarChest()
        {
            int reward = SaveSystem.TryClaimStarChest();
            if (reward <= 0) return;
            UIAudioManager.Instance?.PlayRewardConfirm();
            if (menuCoinBurst != null && starChestButton != null && menuCurrencyTarget != null)
            {
                menuCoinBurst.FlyCoinsToTarget(starChestButton.GetComponent<RectTransform>(), menuCurrencyTarget, 10);
            }
            RefreshAllUI();
        }

        public void ClaimDailyOrStart()
        {
            int starReward = SaveSystem.TryClaimStarChest();
            if (starReward > 0)
            {
                UIAudioManager.Instance?.PlayRewardConfirm();
                if (menuCoinBurst != null && dailyRewardsButton != null && menuCurrencyTarget != null)
                {
                    menuCoinBurst.FlyCoinsToTarget(dailyRewardsButton.GetComponent<RectTransform>(), menuCurrencyTarget, 10);
                }
                RefreshAllUI();
                return;
            }

            if (!SaveSystem.Data.dailyBonusClaimed)
            {
                SaveSystem.Data.dailyBonusClaimed = true;
                SaveSystem.Data.totalEnergy += 100;
                SaveSystem.Save();
                UIAudioManager.Instance?.PlayRewardConfirm();
                if (menuCoinBurst != null && dailyRewardsButton != null && menuCurrencyTarget != null)
                {
                    menuCoinBurst.FlyCoinsToTarget(dailyRewardsButton.GetComponent<RectTransform>(), menuCurrencyTarget, 10);
                }
                RefreshAllUI();
                return;
            }

            QuickPlay();
        }

        private void RefreshLevelSelectUI()
        {
            SaveData data = SaveSystem.Data;
            int maxStars = (levels != null && levels.Length > 0 ? levels.Length : 5) * 3;
            if (levelSelectEnergyCounter != null) levelSelectEnergyCounter.SetValue(data.totalEnergy);
            else if (levelSelectEnergyText != null) levelSelectEnergyText.text = $"{data.totalEnergy:N0}";
            if (levelSelectTotalStarsText != null) levelSelectTotalStarsText.text = $"{SaveSystem.GetTotalStars()} / {maxStars}";

            if (levelButtons == null || levels == null) return;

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

                string title = hasData ? levels[i].levelName : $"Level {levelNum}";
                string goal = hasData ? levels[i].goalSummary : "";

                if (levelBadgeTexts != null && i < levelBadgeTexts.Length && levelBadgeTexts[i] != null)
                {
                    levelBadgeTexts[i].text = levelNum == 5 ? "BOSS" : levelNum.ToString();
                }

                bool hasStructuredSub = levelSubTexts != null && i < levelSubTexts.Length && levelSubTexts[i] != null;
                if (levelButtonLabels != null && i < levelButtonLabels.Length && levelButtonLabels[i] != null)
                {
                    levelButtonLabels[i].text = hasStructuredSub
                        ? $"STAGE {levelNum}: {title.ToUpper()}"
                        : (unlocked
                            ? $"LEVEL {levelNum}: {title}\n{goal}\nSTARS: {stars}/3   |   BEST: {bestScore}"
                            : $"LEVEL {levelNum}: {title}  [LOCKED]\nComplete Level {levelNum - 1} to unlock");
                }

                if (hasStructuredSub)
                {
                    levelSubTexts[i].text = unlocked ? goal : $"Clear Stage {levelNum - 1} to unlock";
                }

                if (levelBestTexts != null && i < levelBestTexts.Length && levelBestTexts[i] != null)
                {
                    levelBestTexts[i].text = unlocked ? (bestScore > 0 ? $"BEST {bestScore:N0}" : "READY") : "LOCKED";
                }

                if (levelCardStarImages != null && levelCardStarImages.Length >= (i + 1) * 3)
                {
                    for (int s = 0; s < 3; s++)
                    {
                        var img = levelCardStarImages[i * 3 + s];
                        if (img == null) continue;
                        bool earned = unlocked && s < stars;
                        if (starGoldSprite != null && starEmptySprite != null)
                        {
                            img.sprite = earned ? starGoldSprite : starEmptySprite;
                        }
                        img.color = unlocked
                            ? (earned ? Color.white : new Color(0.75f, 0.78f, 0.84f, 0.65f))
                            : new Color(0.45f, 0.48f, 0.54f, 0.45f);
                    }
                }

                if (levelLockIcons != null && i < levelLockIcons.Length && levelLockIcons[i] != null)
                {
                    levelLockIcons[i].SetActive(!unlocked);
                }
                if (levelPlayBadges != null && i < levelPlayBadges.Length && levelPlayBadges[i] != null)
                {
                    levelPlayBadges[i].SetActive(unlocked);
                }
            }
        }

        private void RefreshShopUI()
        {
            SaveData data = SaveSystem.Data;
            int totalLv = SaveSystem.GetTotalUpgradeLevel();

            if (shopEnergyCounter != null) shopEnergyCounter.SetValue(data.totalEnergy);
            else if (shopEnergyText != null) shopEnergyText.text = $"{data.totalEnergy:N0}";
            if (shopEvolutionText != null && previewCannon != null)
            {
                shopEvolutionText.text = $"{previewCannon.GetTierDisplayName(totalLv)}  •  Total Lv {totalLv}";
            }

            bool anyAffordable = false;
            if (upgrades != null && upgradeBuyButtons != null)
            {
                for (int i = 0; i < upgrades.Length && i < upgradeBuyButtons.Length; i++)
                {
                    UpgradeData upg = upgrades[i];
                    int lv = data.upgradeLevels[i];
                    bool maxed = lv >= upg.maxLevel;
                    int cost = upg.CostAt(lv);
                    bool canAfford = !maxed && data.totalEnergy >= cost;
                    if (canAfford) anyAffordable = true;

                    if (upgradeTitleTexts != null && i < upgradeTitleTexts.Length && upgradeTitleTexts[i] != null)
                    {
                        upgradeTitleTexts[i].text = upg.upgradeName.ToUpper();
                    }
                    if (upgradeDetailTexts != null && i < upgradeDetailTexts.Length && upgradeDetailTexts[i] != null)
                    {
                        string statPreview = maxed
                            ? $"MAXED: +{upg.ValueAt(lv):0.#}"
                            : $"Lv {lv}/{upg.maxLevel}  •  +{upg.ValueAt(lv):0.#} -> +{upg.ValueAt(lv + 1):0.#}";
                        upgradeDetailTexts[i].text = $"{upg.description}\n<color=#8FF7A8>{statPreview}</color>";
                    }
                    if (upgradeProgressSliders != null && i < upgradeProgressSliders.Length && upgradeProgressSliders[i] != null)
                    {
                        upgradeProgressSliders[i].maxValue = Mathf.Max(1, upg.maxLevel);
                        upgradeProgressSliders[i].value = lv;
                    }
                    if (upgradeCostTexts != null && i < upgradeCostTexts.Length && upgradeCostTexts[i] != null)
                    {
                        upgradeCostTexts[i].text = maxed ? "MAXED" : $"{cost:N0}";
                    }
                    if (upgradeBuyButtons[i] != null)
                    {
                        upgradeBuyButtons[i].interactable = canAfford;
                    }
                }
            }

            if (shopBadgeDot != null)
            {
                shopBadgeDot.SetActive(anyAffordable);
            }
        }

        private void SyncSettingsSliders()
        {
            SaveData data = SaveSystem.Data;
            if (masterSlider != null) masterSlider.SetValueWithoutNotify(data.masterVolume);
            if (musicSlider != null) musicSlider.SetValueWithoutNotify(data.musicVolume);
            if (sfxSlider != null) sfxSlider.SetValueWithoutNotify(data.sfxVolume);
            if (musicToggle != null) musicToggle.SetIsOnWithoutNotify(data.musicEnabled);
            if (sfxToggle != null) sfxToggle.SetIsOnWithoutNotify(data.sfxEnabled);
            if (vibrationToggle != null) vibrationToggle.SetIsOnWithoutNotify(data.vibrationEnabled);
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
            if (dailyRewardsButton != null) dailyRewardsButton.onClick.AddListener(ClaimDailyOrStart);
            if (titanButton != null) titanButton.onClick.AddListener(ShowShop);
            if (openSettingsButton != null) openSettingsButton.onClick.AddListener(ShowSettings);
            if (levelSelectBackButton != null) levelSelectBackButton.onClick.AddListener(ShowMainMenu);
            if (shopBackButton != null) shopBackButton.onClick.AddListener(ShowMainMenu);
            if (settingsBackButton != null) settingsBackButton.onClick.AddListener(ShowMainMenu);
            if (resetSaveButton != null) resetSaveButton.onClick.AddListener(ResetSaveData);
            if (starChestButton != null) starChestButton.onClick.AddListener(ClaimStarChest);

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
                    UIAudioManager.Instance?.ApplySavedAudioSettings();
                    SaveSystem.Save();
                });
            }
            if (musicSlider != null)
            {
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
                vibrationToggle.onValueChanged.AddListener(isOn =>
                {
                    SaveSystem.Data.vibrationEnabled = isOn;
                    feedbackManager?.PlayUiClick();
                    if (isOn) FeedbackManager.TriggerVibration();
                    SaveSystem.Save();
                });
            }
        }
    }
}

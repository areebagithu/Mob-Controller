using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSwarm.EditorTools
{
    /// <summary>
    /// Upgrades both Gameplay.unity and MainMenu.unity into a polished Portrait 9:16 (1080x1920)
    /// mobile layout inspired by modern Mob Control pill HUDs, Armory stat cards, and Star Chests.
    /// </summary>
    public static class PortraitMobileUiBuilder
    {
        private static Sprite _uiSprite;
        private static Sprite _knobSprite;
        private static TMP_FontAsset _font;

        public static string BuildAll()
        {
            _uiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            _knobSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

            string gpMsg = BuildGameplayPortrait();
            string mmMsg = BuildMainMenuPortrait();

            // Leave Gameplay.unity open & ready
            EditorSceneManager.OpenScene("Assets/Scenes/Gameplay.unity", OpenSceneMode.Single);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return $"{gpMsg}\n{mmMsg}";
        }

        private static string BuildGameplayPortrait()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Gameplay.unity", OpenSceneMode.Single);
            ResolveFontFromScene();

            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(0f, 22.8f, -24.5f);
                cam.transform.rotation = Quaternion.Euler(45f, 0f, 0f);
                var adapter = cam.GetComponent<PortraitCameraAdapter>() ?? cam.gameObject.AddComponent<PortraitCameraAdapter>();
                adapter.ApplyFraming();
                EditorUtility.SetDirty(cam.gameObject);
            }

            var canvasGo = GameObject.Find("GameHUD");
            if (canvasGo == null) return "ERROR: GameHUD missing in Gameplay.unity";

            ConfigurePortraitScaler(canvasGo);

            var gm = Object.FindFirstObjectByType<GameManager>();
            if (gm == null) return "ERROR: GameManager missing in Gameplay.unity";

            // Remove old TopHUD & ControlsHint & any previous SafeAreaRoot cleanly (keep modal Pause/Settings/Result/MockAd panels)
            DestroyIfExists(canvasGo.transform, "TopHUD");
            DestroyIfExists(canvasGo.transform, "ControlsHint");
            DestroyIfExists(canvasGo.transform, "SafeAreaRoot");
            DestroyIfExists(canvasGo.transform, "BossShieldBanner");

            // Reposition modal cards cleanly inside 1080x1920 Portrait frame
            RefitModalCard(canvasGo.transform, "PausePanel/PauseCard", new Vector2(820f, 680f));
            RefitModalCard(canvasGo.transform, "SettingsPanel/SettingsCard", new Vector2(840f, 680f));
            RefitModalCard(canvasGo.transform, "ResultPanel/ResultCard", new Vector2(860f, 820f));
            RefitModalCard(canvasGo.transform, "MockAdPanel/MockAdCard", new Vector2(800f, 440f));

            var safeGo = new GameObject("SafeAreaRoot", typeof(RectTransform));
            safeGo.transform.SetParent(canvasGo.transform, false);
            safeGo.transform.SetAsFirstSibling();
            StretchFull(safeGo.GetComponent<RectTransform>());
            safeGo.AddComponent<SafeAreaContainer>();

            // --- TOP-LEFT FLOATING PILLS (Coins/Energy, Crowd, Patches Restored) ---
            var energyPill = CreatePill(safeGo.transform, "EnergyPill", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(165f, -56f), new Vector2(276f, 60f), new Color(0.08f, 0.14f, 0.18f, 0.86f), new Color(1f, 0.82f, 0.25f, 0.7f));
            CreateDotBadge(energyPill.transform, new Vector2(-104f, 0f), 34f, new Color(1f, 0.82f, 0.20f));
            var energyTxt = CreateTmp(energyPill.transform, "EnergyText", "+0", 28f, new Vector2(22f, 0f), new Vector2(190f, 46f), new Color(1f, 0.88f, 0.36f), TextAlignmentOptions.Left);

            var crowdPill = CreatePill(safeGo.transform, "CrowdPill", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(165f, -124f), new Vector2(276f, 56f), new Color(0.08f, 0.14f, 0.18f, 0.86f), new Color(0.32f, 0.86f, 1f, 0.65f));
            CreateDotBadge(crowdPill.transform, new Vector2(-104f, 0f), 32f, new Color(0.28f, 0.86f, 1f));
            var crowdTxt = CreateTmp(crowdPill.transform, "CrowdCountText", "0 / 120", 24f, new Vector2(22f, 0f), new Vector2(190f, 42f), Color.white, TextAlignmentOptions.Left);

            var restorePill = CreatePill(safeGo.transform, "RestoredPill", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(165f, -188f), new Vector2(276f, 50f), new Color(0.08f, 0.14f, 0.18f, 0.82f), new Color(0.30f, 0.90f, 0.48f, 0.60f));
            CreateDotBadge(restorePill.transform, new Vector2(-104f, 0f), 28f, new Color(0.28f, 0.90f, 0.48f));
            var restoredTxt = CreateTmp(restorePill.transform, "RestoredText", "PATCH 0", 20f, new Vector2(22f, 0f), new Vector2(190f, 38f), new Color(0.65f, 1f, 0.74f), TextAlignmentOptions.Left);

            // --- TOP-CENTER COMPACT BATTLE PILL (Level, Timer, Base HP & Defense Shield) ---
            var topBattle = CreatePill(safeGo.transform, "TopBattlePill", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(20f, -96f), new Vector2(410f, 146f), new Color(0.08f, 0.14f, 0.18f, 0.86f), new Color(1f, 1f, 1f, 0.28f));
            var lvlTxt = CreateTmp(topBattle.transform, "LevelTitleText", "Lv 1: Dry Meadow", 22f, new Vector2(-46f, 48f), new Vector2(290f, 30f), new Color(0.58f, 0.98f, 0.68f), TextAlignmentOptions.Left);
            var timerTxt = CreateTmp(topBattle.transform, "TimerText", "00:00", 20f, new Vector2(142f, 48f), new Vector2(96f, 30f), new Color(1f, 0.90f, 0.45f), TextAlignmentOptions.Right);

            var enemySlider = CreatePillSlider(topBattle.transform, "EnemyHpSlider", new Vector2(0f, 8f), new Vector2(368f, 32f), new Color(0.92f, 0.24f, 0.24f));
            var enemyTxt = CreateTmp(enemySlider.transform, "EnemyHpText", "Polluter Base: 35/35", 18f, Vector2.zero, new Vector2(350f, 28f), Color.white, TextAlignmentOptions.Center);

            var defSlider = CreatePillSlider(topBattle.transform, "PlayerHpSlider", new Vector2(0f, -34f), new Vector2(368f, 28f), new Color(0.18f, 0.66f, 0.98f));
            var defTxt = CreateTmp(defSlider.transform, "PlayerHpText", "DEF 5/5", 17f, Vector2.zero, new Vector2(340f, 24f), Color.white, TextAlignmentOptions.Center);

            // --- TOP-RIGHT CIRCULAR PAUSE BUTTON ---
            var pauseGo = CreateCircleButton(safeGo.transform, "PauseButton", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-78f, -72f), 96f, new Color(0.14f, 0.56f, 0.92f, 0.96f), "II", 36f);
            var pauseBtn = pauseGo.GetComponent<Button>();

            // --- BOSS SHIELD BANNER (Float cleanly beneath TopBattlePill when active) ---
            var shieldBanner = CreatePill(safeGo.transform, "BossShieldBanner", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -206f), new Vector2(540f, 48f), new Color(0.56f, 0.14f, 0.24f, 0.94f), new Color(1f, 0.6f, 0.2f, 0.8f));
            CreateTmp(shieldBanner.transform, "Label", "SMOG SHIELD ACTIVE! HIT RESTORE GATES!", 19f, Vector2.zero, new Vector2(510f, 38f), Color.white, TextAlignmentOptions.Center);
            shieldBanner.SetActive(false);

            // --- BOTTOM BAR: FORMATION TOGGLE + TITAN SUPERCHARGE GAUGE ---
            var formGo = CreatePill(safeGo.transform, "FormationButton", new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(158f, 66f), new Vector2(248f, 80f), new Color(0.12f, 0.42f, 0.52f, 0.94f), new Color(0.45f, 0.90f, 1f, 0.7f));
            var formBtn = formGo.AddComponent<Button>();
            formBtn.targetGraphic = formGo.GetComponent<Image>();
            var formTxt = CreateTmp(formGo.transform, "Label", "COMPACT", 24f, Vector2.zero, new Vector2(226f, 52f), Color.white, TextAlignmentOptions.Center);

            var champGo = CreatePill(safeGo.transform, "ChampionButton", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(125f, 66f), new Vector2(460f, 84f), new Color(0.16f, 0.18f, 0.24f, 0.92f), new Color(1f, 0.80f, 0.18f, 0.85f));
            var champBtn = champGo.AddComponent<Button>();
            champBtn.targetGraphic = champGo.GetComponent<Image>();
            var champSlider = CreatePillSlider(champGo.transform, "ChampionChargeSlider", Vector2.zero, new Vector2(436f, 64f), new Color(0.96f, 0.68f, 0.12f));
            var champTxt = CreateTmp(champGo.transform, "ChampionChargeText", "TITAN 0%", 25f, Vector2.zero, new Vector2(420f, 54f), Color.white, TextAlignmentOptions.Center);

            // --- BOTTOM CONTROLS HINT (Hides automatically on first touch!) ---
            var hintGo = CreatePill(safeGo.transform, "ControlsHint", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 145f), new Vector2(820f, 58f), new Color(0.06f, 0.12f, 0.16f, 0.80f), new Color(0.4f, 0.9f, 0.6f, 0.55f));
            var hintTxt = CreateTmp(hintGo.transform, "HintText", "DRAG BOTTOM TO AIM & FIRE  |  HIT x2 & RESTORE GATES!", 22f, Vector2.zero, new Vector2(790f, 44f), Color.white, TextAlignmentOptions.Center);

            // Re-wire GameManager UI fields
            SetPrivate(gm, "levelTitleText", lvlTxt);
            SetPrivate(gm, "timerText", timerTxt);
            SetPrivate(gm, "enemyHpSlider", enemySlider);
            SetPrivate(gm, "enemyHpText", enemyTxt);
            SetPrivate(gm, "bossShieldBanner", shieldBanner);
            SetPrivate(gm, "playerHpSlider", defSlider);
            SetPrivate(gm, "playerHpText", defTxt);
            SetPrivate(gm, "energyText", energyTxt);
            SetPrivate(gm, "restoredText", restoredTxt);
            SetPrivate(gm, "crowdCountText", crowdTxt);
            SetPrivate(gm, "formationButton", formBtn);
            SetPrivate(gm, "formationButtonText", formTxt);
            SetPrivate(gm, "championButton", champBtn);
            SetPrivate(gm, "championChargeSlider", champSlider);
            SetPrivate(gm, "championChargeText", champTxt);
            SetPrivate(gm, "hintText", hintTxt);
            SetPrivate(gm, "pauseButton", pauseBtn);

            EditorUtility.SetDirty(gm.gameObject);
            EditorUtility.SetDirty(canvasGo);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveOpenScenes();
            return "OK: Upgraded Gameplay.unity to Portrait 9:16 Pill HUD + Titan Supercharge Gauge + SafeArea.";
        }

        private static string BuildMainMenuPortrait()
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity", OpenSceneMode.Single);
            ResolveFontFromScene();

            var cam = Camera.main;
            if (cam != null)
            {
                cam.transform.position = new Vector3(0f, 3.6f, -6.8f);
                cam.transform.rotation = Quaternion.Euler(14f, 0f, 0f);
                cam.fieldOfView = 46f;
                EditorUtility.SetDirty(cam.gameObject);
            }

            var menuMgr = Object.FindFirstObjectByType<MenuManager>();
            var canvasGo = GameObject.Find("MenuCanvas");
            if (menuMgr == null || canvasGo == null) return "ERROR: MenuManager or MenuCanvas missing in MainMenu.unity";

            ConfigurePortraitScaler(canvasGo);

            foreach (string childName in new[] { "SplashPanel", "MainMenuPanel", "LevelSelectPanel", "ShopPanel", "SettingsPanel", "SafeAreaRoot" })
            {
                DestroyIfExists(canvasGo.transform, childName);
            }

            // Shared portrait backdrop wrapper inside SafeArea
            var safeGo = new GameObject("SafeAreaRoot", typeof(RectTransform));
            safeGo.transform.SetParent(canvasGo.transform, false);
            StretchFull(safeGo.GetComponent<RectTransform>());
            safeGo.AddComponent<SafeAreaContainer>();

            // 1. SPLASH PANEL
            var splash = CreateFullPanel(safeGo.transform, "SplashPanel", new Color(0.05f, 0.14f, 0.16f, 0.98f));
            CreateTmp(splash.transform, "Title", "GOO RUNNERS", 92f, new Vector2(0f, 160f), new Vector2(920f, 130f), new Color(0.32f, 0.96f, 0.56f), TextAlignmentOptions.Center);
            CreateTmp(splash.transform, "Subtitle", "SPLASH, MULTIPLY & RESTORE!", 36f, new Vector2(0f, 65f), new Vector2(820f, 60f), new Color(1f, 0.88f, 0.42f), TextAlignmentOptions.Center);
            var splashBtnGo = CreatePill(splash.transform, "SplashContinueButton", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -220f), new Vector2(560f, 118f), new Color(0.18f, 0.72f, 0.36f, 1f), Color.white);
            var splashBtn = splashBtnGo.AddComponent<Button>();
            splashBtn.targetGraphic = splashBtnGo.GetComponent<Image>();
            CreateTmp(splashBtnGo.transform, "Label", "TAP TO PLAY", 34f, Vector2.zero, new Vector2(520f, 70f), Color.white, TextAlignmentOptions.Center);

            // 2. MAIN MENU PORTRAIT HUB (Clean top pills + open 3D Cannon center + Star Chest + bottom Play/Armory/Stages dock)
            var mainPanel = new GameObject("MainMenuPanel", typeof(RectTransform));
            mainPanel.transform.SetParent(safeGo.transform, false);
            StretchFull(mainPanel.GetComponent<RectTransform>());

            var mEnergyPill = CreatePill(mainPanel.transform, "EnergyPill", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(180f, -64f), new Vector2(300f, 68f), new Color(0.08f, 0.14f, 0.18f, 0.88f), new Color(1f, 0.82f, 0.25f, 0.75f));
            CreateDotBadge(mEnergyPill.transform, new Vector2(-112f, 0f), 38f, new Color(1f, 0.82f, 0.20f));
            var menuEnergyTxt = CreateTmp(mEnergyPill.transform, "MenuEnergyText", "0", 30f, new Vector2(24f, 0f), new Vector2(200f, 48f), new Color(1f, 0.88f, 0.36f), TextAlignmentOptions.Left);

            var mSetGo = CreateCircleButton(mainPanel.transform, "OpenSettingsButton", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-80f, -64f), 96f, new Color(0.16f, 0.44f, 0.68f, 0.96f), "SET", 24f);
            var openSetBtn = mSetGo.GetComponent<Button>();

            // Title Header
            CreateTmp(mainPanel.transform, "HubTitle", "GOO RUNNERS", 68f, new Vector2(0f, -155f), new Vector2(920f, 88f), new Color(0.35f, 0.96f, 0.56f), TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            // Star Chest Milestone Bar
            var chestGo = CreatePill(mainPanel.transform, "StarChestButton", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -242f), new Vector2(760f, 76f), new Color(0.10f, 0.18f, 0.24f, 0.90f), new Color(1f, 0.82f, 0.25f, 0.75f));
            var starChestBtn = chestGo.AddComponent<Button>();
            starChestBtn.targetGraphic = chestGo.GetComponent<Image>();
            var starSlider = CreatePillSlider(chestGo.transform, "StarChestSlider", Vector2.zero, new Vector2(732f, 54f), new Color(0.95f, 0.74f, 0.16f));
            var starChestTxt = CreateTmp(chestGo.transform, "StarChestText", "STARS 0/3 -> CHEST (+75E)", 24f, Vector2.zero, new Vector2(710f, 44f), Color.white, TextAlignmentOptions.Center);

            // Tier badge right above bottom action dock (3D rotating cannon shines in the middle!)
            var tierPill = CreatePill(mainPanel.transform, "MenuTierPill", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 420f), new Vector2(620f, 66f), new Color(0.08f, 0.16f, 0.22f, 0.88f), new Color(0.38f, 0.90f, 1f, 0.65f));
            var menuTierTxt = CreateTmp(tierPill.transform, "MenuTierText", "Tier 1: Sprout Launcher", 26f, Vector2.zero, new Vector2(590f, 46f), new Color(0.75f, 0.96f, 1f), TextAlignmentOptions.Center);

            // Bottom 2-Row Portrait Dock
            var quickGo = CreatePill(mainPanel.transform, "QuickPlayButton", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 290f), new Vector2(760f, 132f), new Color(0.14f, 0.74f, 0.36f, 1f), new Color(0.75f, 1f, 0.80f));
            var quickPlayBtn = quickGo.AddComponent<Button>();
            quickPlayBtn.targetGraphic = quickGo.GetComponent<Image>();
            CreateTmp(quickGo.transform, "Label", "BATTLE", 44f, Vector2.zero, new Vector2(700f, 76f), Color.white, TextAlignmentOptions.Center);

            var shopOpenGo = CreatePill(mainPanel.transform, "OpenShopButton", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-192f, 130f), new Vector2(364f, 112f), new Color(0.86f, 0.54f, 0.12f, 1f), new Color(1f, 0.88f, 0.45f));
            var openShopBtn = shopOpenGo.AddComponent<Button>();
            openShopBtn.targetGraphic = shopOpenGo.GetComponent<Image>();
            CreateTmp(shopOpenGo.transform, "Label", "ARMORY", 32f, Vector2.zero, new Vector2(320f, 64f), Color.white, TextAlignmentOptions.Center);

            var levelsOpenGo = CreatePill(mainPanel.transform, "PlayLevelsButton", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(192f, 130f), new Vector2(364f, 112f), new Color(0.14f, 0.54f, 0.88f, 1f), new Color(0.65f, 0.90f, 1f));
            var playLevelsBtn = levelsOpenGo.AddComponent<Button>();
            playLevelsBtn.targetGraphic = levelsOpenGo.GetComponent<Image>();
            CreateTmp(levelsOpenGo.transform, "Label", "STAGES", 32f, Vector2.zero, new Vector2(320f, 64f), Color.white, TextAlignmentOptions.Center);

            // 3. LEVEL SELECT PANEL (5 Portrait Stage Cards)
            var lvlPanel = CreateFullPanel(safeGo.transform, "LevelSelectPanel", new Color(0.05f, 0.11f, 0.15f, 0.96f));
            CreateTmp(lvlPanel.transform, "Header", "SELECT STAGE", 48f, new Vector2(0f, -86f), new Vector2(820f, 70f), new Color(0.35f, 0.96f, 0.56f), TextAlignmentOptions.Center, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));

            var levelBtns = new Button[5];
            var levelLbls = new TMP_Text[5];
            for (int i = 0; i < 5; i++)
            {
                float py = -245f - i * 224f;
                var cardGo = CreatePill(lvlPanel.transform, $"LevelCard_{i + 1}", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, py), new Vector2(920f, 196f), new Color(0.10f, 0.22f, 0.28f, 0.98f), new Color(0.35f, 0.85f, 0.65f, 0.7f));
                levelBtns[i] = cardGo.AddComponent<Button>();
                levelBtns[i].targetGraphic = cardGo.GetComponent<Image>();
                levelLbls[i] = CreateTmp(cardGo.transform, "Label", $"LEVEL {i + 1}", 26f, Vector2.zero, new Vector2(860f, 166f), Color.white, TextAlignmentOptions.Center);
            }
            var lvlBackGo = CreatePill(lvlPanel.transform, "LevelSelectBackButton", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(460f, 100f), new Color(0.68f, 0.22f, 0.24f, 1f), Color.white);
            var lvlBackBtn = lvlBackGo.AddComponent<Button>();
            lvlBackBtn.targetGraphic = lvlBackGo.GetComponent<Image>();
            CreateTmp(lvlBackGo.transform, "Label", "BACK", 32f, Vector2.zero, new Vector2(400f, 60f), Color.white, TextAlignmentOptions.Center);

            // 4. ARMORY / SHOP PANEL (Top 3D Preview Band + 2x2 Armory Upgrade Cards)
            var shopPanel = new GameObject("ShopPanel", typeof(RectTransform));
            shopPanel.transform.SetParent(safeGo.transform, false);
            StretchFull(shopPanel.GetComponent<RectTransform>());

            var sEnergyPill = CreatePill(shopPanel.transform, "ShopEnergyPill", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(180f, -64f), new Vector2(300f, 68f), new Color(0.08f, 0.14f, 0.18f, 0.90f), new Color(1f, 0.82f, 0.25f, 0.75f));
            CreateDotBadge(sEnergyPill.transform, new Vector2(-112f, 0f), 38f, new Color(1f, 0.82f, 0.20f));
            var shopEnergyTxt = CreateTmp(sEnergyPill.transform, "ShopEnergyText", "0", 30f, new Vector2(24f, 0f), new Vector2(200f, 48f), new Color(1f, 0.88f, 0.36f), TextAlignmentOptions.Left);

            CreateTmp(shopPanel.transform, "ArmoryTitle", "ARMORY", 50f, new Vector2(140f, -64f), new Vector2(540f, 68f), new Color(1f, 0.84f, 0.32f), TextAlignmentOptions.Right, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f));
            var shopEvoPill = CreatePill(shopPanel.transform, "ShopEvolutionPill", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -148f), new Vector2(820f, 62f), new Color(0.08f, 0.16f, 0.22f, 0.88f), new Color(0.38f, 0.90f, 1f, 0.65f));
            var shopEvoTxt = CreateTmp(shopEvoPill.transform, "ShopEvolutionText", "Tier 1: Sprout Launcher (Total Lv 0)", 25f, Vector2.zero, new Vector2(780f, 44f), new Color(0.75f, 0.96f, 1f), TextAlignmentOptions.Center);

            var upgTitles = new TMP_Text[4];
            var upgDetails = new TMP_Text[4];
            var upgBtns = new Button[4];
            var upgCosts = new TMP_Text[4];
            Color[] cardAccents =
            {
                new Color(0.18f, 0.64f, 0.92f),
                new Color(0.92f, 0.42f, 0.22f),
                new Color(0.18f, 0.78f, 0.42f),
                new Color(0.62f, 0.42f, 0.92f)
            };

            for (int i = 0; i < 4; i++)
            {
                int col = i % 2;
                int row = i / 2;
                float cx = col == 0 ? -245f : 245f;
                float cy = row == 0 ? 730f : 320f;

                var card = CreatePill(shopPanel.transform, $"ArmoryCard_{i + 1}", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(cx, cy), new Vector2(464f, 380f), new Color(0.09f, 0.15f, 0.21f, 0.96f), cardAccents[i]);
                var hdr = CreatePill(card.transform, "HeaderBar", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -48f), new Vector2(440f, 84f), cardAccents[i], Color.white);
                upgTitles[i] = CreateTmp(hdr.transform, "Title", $"UPGRADE {i + 1}", 23f, Vector2.zero, new Vector2(416f, 74f), Color.white, TextAlignmentOptions.Center);

                upgDetails[i] = CreateTmp(card.transform, "Details", "Stat preview", 22f, new Vector2(0f, -12f), new Vector2(420f, 130f), new Color(0.90f, 0.95f, 0.98f), TextAlignmentOptions.Center);

                var buyGo = CreatePill(card.transform, "BuyButton", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 58f), new Vector2(390f, 86f), new Color(0.16f, 0.72f, 0.36f, 1f), new Color(0.75f, 1f, 0.8f));
                upgBtns[i] = buyGo.AddComponent<Button>();
                upgBtns[i].targetGraphic = buyGo.GetComponent<Image>();
                upgCosts[i] = CreateTmp(buyGo.transform, "CostText", "UPGRADE (50)", 25f, Vector2.zero, new Vector2(360f, 64f), Color.white, TextAlignmentOptions.Center);
            }

            var shopBackGo = CreatePill(shopPanel.transform, "ShopBackButton", new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 76f), new Vector2(460f, 92f), new Color(0.68f, 0.22f, 0.24f, 1f), Color.white);
            var shopBackBtn = shopBackGo.AddComponent<Button>();
            shopBackBtn.targetGraphic = shopBackGo.GetComponent<Image>();
            CreateTmp(shopBackGo.transform, "Label", "BACK", 30f, Vector2.zero, new Vector2(400f, 56f), Color.white, TextAlignmentOptions.Center);

            // 5. SETTINGS PANEL
            var setPanel = CreateFullPanel(safeGo.transform, "SettingsPanel", new Color(0.05f, 0.11f, 0.15f, 0.96f));
            var setCard = CreatePill(setPanel.transform, "SettingsCard", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 840f), new Color(0.09f, 0.17f, 0.23f, 0.98f), new Color(0.35f, 0.82f, 1f, 0.6f));
            CreateTmp(setCard.transform, "Title", "SETTINGS", 48f, new Vector2(0f, 340f), new Vector2(720f, 70f), new Color(0.45f, 0.90f, 1f), TextAlignmentOptions.Center);

            var sMaster = CreateSettingRow(setCard.transform, "MasterVolume", 190f);
            var sMusic = CreateSettingRow(setCard.transform, "MusicVolume", 40f);
            var sSfx = CreateSettingRow(setCard.transform, "SfxVolume", -110f);

            var resetGo = CreatePill(setCard.transform, "ResetSaveButton", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(-190f, -290f), new Vector2(340f, 96f), new Color(0.76f, 0.24f, 0.24f, 1f), Color.white);
            var resetBtn = resetGo.AddComponent<Button>();
            resetBtn.targetGraphic = resetGo.GetComponent<Image>();
            CreateTmp(resetGo.transform, "Label", "RESET SAVE", 26f, Vector2.zero, new Vector2(300f, 56f), Color.white, TextAlignmentOptions.Center);

            var setBackGo = CreatePill(setCard.transform, "SettingsBackButton", new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(190f, -290f), new Vector2(340f, 96f), new Color(0.16f, 0.62f, 0.42f, 1f), Color.white);
            var setBackBtn = setBackGo.AddComponent<Button>();
            setBackBtn.targetGraphic = setBackGo.GetComponent<Image>();
            CreateTmp(setBackGo.transform, "Label", "DONE", 28f, Vector2.zero, new Vector2(300f, 56f), Color.white, TextAlignmentOptions.Center);

            // Wire MenuManager fields
            SetPrivate(menuMgr, "splashPanel", splash);
            SetPrivate(menuMgr, "mainMenuPanel", mainPanel);
            SetPrivate(menuMgr, "levelSelectPanel", lvlPanel);
            SetPrivate(menuMgr, "shopPanel", shopPanel);
            SetPrivate(menuMgr, "settingsPanel", setPanel);
            SetPrivate(menuMgr, "splashContinueButton", splashBtn);
            SetPrivate(menuMgr, "menuEnergyText", menuEnergyTxt);
            SetPrivate(menuMgr, "menuTierText", menuTierTxt);
            SetPrivate(menuMgr, "playLevelsButton", playLevelsBtn);
            SetPrivate(menuMgr, "quickPlayButton", quickPlayBtn);
            SetPrivate(menuMgr, "openShopButton", openShopBtn);
            SetPrivate(menuMgr, "openSettingsButton", openSetBtn);
            SetPrivate(menuMgr, "starChestButton", starChestBtn);
            SetPrivate(menuMgr, "starChestSlider", starSlider);
            SetPrivate(menuMgr, "starChestText", starChestTxt);
            SetPrivate(menuMgr, "levelButtons", levelBtns);
            SetPrivate(menuMgr, "levelButtonLabels", levelLbls);
            SetPrivate(menuMgr, "levelSelectBackButton", lvlBackBtn);
            SetPrivate(menuMgr, "shopEnergyText", shopEnergyTxt);
            SetPrivate(menuMgr, "shopEvolutionText", shopEvoTxt);
            SetPrivate(menuMgr, "upgradeTitleTexts", upgTitles);
            SetPrivate(menuMgr, "upgradeDetailTexts", upgDetails);
            SetPrivate(menuMgr, "upgradeBuyButtons", upgBtns);
            SetPrivate(menuMgr, "upgradeCostTexts", upgCosts);
            SetPrivate(menuMgr, "shopBackButton", shopBackBtn);
            SetPrivate(menuMgr, "masterSlider", sMaster);
            SetPrivate(menuMgr, "musicSlider", sMusic);
            SetPrivate(menuMgr, "sfxSlider", sSfx);
            SetPrivate(menuMgr, "resetSaveButton", resetBtn);
            SetPrivate(menuMgr, "settingsBackButton", setBackBtn);

            EditorUtility.SetDirty(menuMgr.gameObject);
            EditorUtility.SetDirty(canvasGo);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveOpenScenes();
            return "OK: Upgraded MainMenu.unity to Portrait 9:16 Hub + 2x2 Armory Cards + Stage Cards + Star Chest.";
        }

        private static void ConfigurePortraitScaler(GameObject canvasGo)
        {
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            if (scaler == null) scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
        }

        private static void ResolveFontFromScene()
        {
            if (_font != null) return;
            foreach (var t in Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.font != null) { _font = t.font; break; }
            }
        }

        private static void DestroyIfExists(Transform parent, string childName)
        {
            var tr = parent.Find(childName);
            if (tr != null) Object.DestroyImmediate(tr.gameObject);
        }

        private static void RefitModalCard(Transform parent, string path, Vector2 size)
        {
            var tr = parent.Find(path);
            if (tr is RectTransform rt) rt.sizeDelta = size;
        }

        private static void StretchFull(RectTransform r)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero; r.offsetMax = Vector2.zero;
        }

        private static GameObject CreateFullPanel(Transform parent, string name, Color bgColor)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            StretchFull(go.GetComponent<RectTransform>());
            var img = go.AddComponent<Image>();
            img.color = bgColor;
            return go;
        }

        private static GameObject CreatePill(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Color bgColor, Color outlineColor)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var r = go.GetComponent<RectTransform>();
            r.anchorMin = anchorMin; r.anchorMax = anchorMax;
            r.anchoredPosition = pos;
            r.sizeDelta = size;

            var img = go.AddComponent<Image>();
            if (_uiSprite != null) { img.sprite = _uiSprite; img.type = Image.Type.Sliced; }
            img.color = bgColor;

            var ol = go.AddComponent<Outline>();
            ol.effectColor = outlineColor;
            ol.effectDistance = new Vector2(2.5f, 2.5f);

            var sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.45f);
            sh.effectDistance = new Vector2(0f, -4f);
            return go;
        }

        private static GameObject CreateCircleButton(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, float diameter, Color bgColor, string label, float fontSize)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var r = go.GetComponent<RectTransform>();
            r.anchorMin = anchorMin; r.anchorMax = anchorMax;
            r.anchoredPosition = pos;
            r.sizeDelta = new Vector2(diameter, diameter);

            var img = go.AddComponent<Image>();
            if (_knobSprite != null) img.sprite = _knobSprite;
            img.color = bgColor;

            var ol = go.AddComponent<Outline>();
            ol.effectColor = new Color(1f, 1f, 1f, 0.7f);
            ol.effectDistance = new Vector2(2.5f, 2.5f);

            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;
            CreateTmp(go.transform, "Label", label, fontSize, Vector2.zero, new Vector2(diameter - 10f, diameter - 10f), Color.white, TextAlignmentOptions.Center);
            return go;
        }

        private static void CreateDotBadge(Transform parent, Vector2 pos, float size, Color color)
        {
            var go = new GameObject("DotBadge", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var r = go.GetComponent<RectTransform>();
            r.anchoredPosition = pos;
            r.sizeDelta = new Vector2(size, size);
            var img = go.AddComponent<Image>();
            if (_knobSprite != null) img.sprite = _knobSprite;
            img.color = color;
            img.raycastTarget = false;
        }

        private static TMP_Text CreateTmp(Transform parent, string name, string text, float size, Vector2 pos, Vector2 box, Color color, TextAlignmentOptions align, Vector2? aMin = null, Vector2? aMax = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var r = go.GetComponent<RectTransform>();
            if (aMin.HasValue) r.anchorMin = aMin.Value;
            if (aMax.HasValue) r.anchorMax = aMax.Value;
            r.anchoredPosition = pos;
            r.sizeDelta = box;

            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (_font != null) tmp.font = _font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Slider CreatePillSlider(Transform parent, string name, Vector2 pos, Vector2 size, Color fillColor)
        {
            var bg = new GameObject(name, typeof(RectTransform));
            bg.transform.SetParent(parent, false);
            var r = bg.GetComponent<RectTransform>();
            r.anchoredPosition = pos;
            r.sizeDelta = size;
            var bgImg = bg.AddComponent<Image>();
            if (_uiSprite != null) { bgImg.sprite = _uiSprite; bgImg.type = Image.Type.Sliced; }
            bgImg.color = new Color(0.06f, 0.08f, 0.11f, 0.92f);
            bgImg.raycastTarget = false;

            var slider = bg.AddComponent<Slider>();
            slider.interactable = false;

            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(bg.transform, false);
            var faRect = fillArea.GetComponent<RectTransform>();
            StretchFull(faRect);
            faRect.offsetMin = new Vector2(3f, 3f);
            faRect.offsetMax = new Vector2(-3f, -3f);

            var fill = new GameObject("Fill", typeof(RectTransform));
            fill.transform.SetParent(fillArea.transform, false);
            var fRect = fill.GetComponent<RectTransform>();
            StretchFull(fRect);
            var fImg = fill.AddComponent<Image>();
            if (_uiSprite != null) { fImg.sprite = _uiSprite; fImg.type = Image.Type.Sliced; }
            fImg.color = fillColor;
            fImg.raycastTarget = false;

            slider.fillRect = fRect;
            return slider;
        }

        private static Slider CreateSettingRow(Transform parent, string labelTitle, float posY)
        {
            CreateTmp(parent, labelTitle + "Label", labelTitle.ToUpper(), 26f, new Vector2(-210f, posY), new Vector2(300f, 50f), Color.white, TextAlignmentOptions.Left);
            var slGo = new GameObject(labelTitle + "Slider", typeof(RectTransform));
            slGo.transform.SetParent(parent, false);
            var r = slGo.GetComponent<RectTransform>();
            r.anchoredPosition = new Vector2(145f, posY);
            r.sizeDelta = new Vector2(420f, 44f);
            var bgImg = slGo.AddComponent<Image>();
            if (_uiSprite != null) { bgImg.sprite = _uiSprite; bgImg.type = Image.Type.Sliced; }
            bgImg.color = new Color(0.14f, 0.22f, 0.28f);

            var slider = slGo.AddComponent<Slider>();
            slider.minValue = 0f; slider.maxValue = 1f;

            var fa = new GameObject("Fill Area", typeof(RectTransform));
            fa.transform.SetParent(slGo.transform, false);
            StretchFull(fa.GetComponent<RectTransform>());
            var fill = new GameObject("Fill", typeof(RectTransform));
            fill.transform.SetParent(fa.transform, false);
            StretchFull(fill.GetComponent<RectTransform>());
            var fImg = fill.AddComponent<Image>();
            if (_uiSprite != null) { fImg.sprite = _uiSprite; fImg.type = Image.Type.Sliced; }
            fImg.color = new Color(0.24f, 0.82f, 0.46f);
            slider.fillRect = fill.GetComponent<RectTransform>();

            var ha = new GameObject("Handle Slide Area", typeof(RectTransform));
            ha.transform.SetParent(slGo.transform, false);
            StretchFull(ha.GetComponent<RectTransform>());
            var handle = new GameObject("Handle", typeof(RectTransform));
            handle.transform.SetParent(ha.transform, false);
            var hRect = handle.GetComponent<RectTransform>();
            hRect.sizeDelta = new Vector2(44f, 44f);
            var hImg = handle.AddComponent<Image>();
            if (_knobSprite != null) hImg.sprite = _knobSprite;
            hImg.color = Color.white;
            slider.handleRect = hRect;
            slider.targetGraphic = hImg;

            return slider;
        }

        private static void SetPrivate(object target, string field, object val)
        {
            var f = target.GetType().GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            if (f != null) f.SetValue(target, val);
        }
    }
}

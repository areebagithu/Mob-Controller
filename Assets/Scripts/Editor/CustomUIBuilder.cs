using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace EcoSwarm.EditorTools
{
    /// <summary>
    /// Builds modular UI prefabs (Assets/UI/Prefabs/) and assembles the full commercial mobile UI
    /// across MainMenu.unity and Gameplay.unity using the extracted custom sprites from Assets/UI/Sprites/.
    /// Respects mobile safe areas, responsive anchors (1080x1920 Portrait), UIPanelTransition, UIButtonJuice,
    /// UIAnimatedCounter, and Settings Music/SFX/Vibration controls.
    /// </summary>
    public static class CustomUIBuilder
    {
        private const string MainMenuPath = "Assets/Scenes/MainMenu.unity";
        private const string GameplayPath = "Assets/Scenes/Gameplay.unity";
        private const string SpritesDir = "Assets/UI/Sprites/";
        private const string PrefabDir = "Assets/UI/Prefabs/";

        private class SpriteKit
        {
            public Sprite Logo, HeroLogoCrest, GreenBtn, TealBtn, AmberBtn, GoldBar, WoodFrame, VictoryFrame, DefeatFrame;
            public Sprite MainMenuBackground, HeroPlayBtn, HeroLevelsBtn, HeroShopBtn, HeroDailyBtn, HeroTitanBtn;
            public Sprite PillBrownStone, PillGreyStone, CircleGearRef, IconEmerald, IconTopCoin;
            public Sprite UpgIconRate, UpgIconStrength, UpgIconRestore, UpgIconDefense;
            public Sprite DarkBevelPanel, CardBevel, BarTrack, BarFill, RadialGlow;
            public Sprite CirclePause, CircleSettings, CircleSfx, CircleMusic, CircleShop, CircleHome;
            public Sprite IconCoin, IconLeaf, IconSkull, IconShieldBlue, IconShieldDark, StarGold, StarEmpty, CrownBroken;
            public Sprite IconPlayTriangle, IconMapFlag, IconCartWhite;
            public Sprite DefaultUiSprite;
            public TMP_FontAsset Font;
        }

        [MenuItem("EcoSwarm/UI/Build Full Custom Mobile UI (All Screens)")]
        public static string BuildAllScreens()
        {
            SpriteKit kit = LoadSpriteKit();
            CreateReusablePrefabs(kit);
            BuildMainMenuUI(kit);
            BuildGameplayUI(kit);
            AssetDatabase.SaveAssets();
            return "OK: Built commercial UI Prefabs, Audio Wiring, MainMenu.unity, and Gameplay.unity.";
        }

        private static SpriteKit LoadSpriteKit()
        {
            var kit = new SpriteKit
            {
                Logo = LoadSprite("UI_Logo_SludgeBreaker.png"),
                HeroLogoCrest = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/ui ele4 (6).png"),
                MainMenuBackground = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/ui background.jpeg"),
                HeroPlayBtn = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/ui ele4 (5).png"),
                HeroLevelsBtn = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/ui ele4 (4).png"),
                HeroShopBtn = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/ui ele4 (3).png"),
                HeroDailyBtn = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/ui ele4 (2).png"),
                HeroTitanBtn = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/ui ele4 (1).png"),
                PillBrownStone = LoadSprite("UI_Pill_BrownStone.png"),
                PillGreyStone = LoadSprite("UI_Pill_GreyStone.png"),
                CircleGearRef = LoadSprite("UI_Circle_GearRef.png"),
                IconEmerald = LoadSprite("UI_Icon_Emerald.png"),
                IconTopCoin = LoadSprite("UI_Icon_TopCoin.png"),
                UpgIconRate = LoadSprite("UI_Icon_UpgRate.png"),
                UpgIconStrength = LoadSprite("UI_Icon_UpgStrength.png"),
                UpgIconRestore = LoadSprite("UI_Icon_UpgRestore.png"),
                UpgIconDefense = LoadSprite("UI_Icon_UpgDefense.png"),
                GreenBtn = LoadSprite("UI_Btn_GreenPill_Blank.png"),
                TealBtn = LoadSprite("UI_Btn_TealPill_Blank.png"),
                AmberBtn = LoadSprite("UI_Btn_AmberPill_Blank.png"),
                GoldBar = LoadSprite("UI_Bar_GoldPill_Blank.png"),
                WoodFrame = LoadSprite("UI_Panel_WoodFrame.png"),
                DarkBevelPanel = LoadSprite("UI_Panel_DarkBevel.png"),
                CardBevel = LoadSprite("UI_Card_ItemBevel.png"),
                BarTrack = LoadSprite("UI_Bar_TrackBevel.png"),
                BarFill = LoadSprite("UI_Bar_FillBevel.png"),
                RadialGlow = LoadSprite("UI_Glow_Radial.png"),
                VictoryFrame = LoadSprite("UI_Frame_Victory.png"),
                DefeatFrame = LoadSprite("UI_Frame_Defeat.png"),
                CirclePause = LoadSprite("UI_Circle_Pause.png"),
                CircleSettings = LoadSprite("UI_Circle_Settings.png"),
                CircleSfx = LoadSprite("UI_Circle_Sfx.png"),
                CircleMusic = LoadSprite("UI_Circle_Music.png"),
                CircleShop = LoadSprite("UI_Circle_Shop.png"),
                CircleHome = LoadSprite("UI_Circle_Home.png"),
                IconCoin = LoadSprite("UI_Icon_Coin.png"),
                IconLeaf = LoadSprite("UI_Icon_Leaf.png"),
                IconSkull = LoadSprite("UI_Icon_Skull.png"),
                IconShieldBlue = LoadSprite("UI_Icon_ShieldBlue.png"),
                IconShieldDark = LoadSprite("UI_Icon_ShieldDark.png"),
                StarGold = LoadSprite("UI_Star_Gold.png"),
                StarEmpty = LoadSprite("UI_Star_Empty.png"),
                CrownBroken = LoadSprite("UI_Crown_Broken.png"),
                IconPlayTriangle = LoadSprite("UI_Icon_PlayTriangle.png"),
                IconMapFlag = LoadSprite("UI_Icon_MapFlag.png"),
                IconCartWhite = LoadSprite("UI_Icon_CartWhite.png"),
                DefaultUiSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
                Font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset")
            };
            return kit;
        }

        private static Sprite LoadSprite(string fileName) => AssetDatabase.LoadAssetAtPath<Sprite>(SpritesDir + fileName);

        private static void CreateReusablePrefabs(SpriteKit kit)
        {
            LowPolyEnvFactory.EnsureFolder("Assets/UI/Prefabs");

            // 1. PF_ActionButton_Green
            var greenRoot = new GameObject("PF_ActionButton_Green", typeof(RectTransform), typeof(Image), typeof(Button), typeof(UIButtonJuice));
            greenRoot.GetComponent<RectTransform>().sizeDelta = new Vector2(460f, 112f);
            var gImg = greenRoot.GetComponent<Image>();
            gImg.sprite = kit.GreenBtn;
            gImg.type = Image.Type.Sliced;
            CreateTmp(greenRoot.transform, "Label", "ACTION", 38f, FontStyles.Bold, Color.white, kit.Font, Vector2.zero, new Vector2(420f, 90f));
            PrefabUtility.SaveAsPrefabAsset(greenRoot, PrefabDir + "PF_ActionButton_Green.prefab");
            Object.DestroyImmediate(greenRoot);

            // 2. PF_ActionButton_Teal
            var tealRoot = new GameObject("PF_ActionButton_Teal", typeof(RectTransform), typeof(Image), typeof(Button), typeof(UIButtonJuice));
            tealRoot.GetComponent<RectTransform>().sizeDelta = new Vector2(360f, 96f);
            var tImg = tealRoot.GetComponent<Image>();
            tImg.sprite = kit.TealBtn;
            tImg.type = Image.Type.Sliced;
            CreateTmp(tealRoot.transform, "Label", "BUTTON", 30f, FontStyles.Bold, Color.white, kit.Font, Vector2.zero, new Vector2(320f, 80f));
            PrefabUtility.SaveAsPrefabAsset(tealRoot, PrefabDir + "PF_ActionButton_Teal.prefab");
            Object.DestroyImmediate(tealRoot);

            // 3. PF_CurrencyPill
            var pillRoot = new GameObject("PF_CurrencyPill", typeof(RectTransform), typeof(Image));
            pillRoot.GetComponent<RectTransform>().sizeDelta = new Vector2(280f, 76f);
            var pImg = pillRoot.GetComponent<Image>();
            pImg.sprite = kit.AmberBtn;
            pImg.type = Image.Type.Sliced;
            pImg.color = new Color(0.28f, 0.24f, 0.16f, 0.94f);
            AddSpriteIcon(pillRoot.transform, "CoinIcon", kit.IconCoin, new Vector2(-94f, 0f), new Vector2(56f, 56f));
            var txt = CreateTmp(pillRoot.transform, "CountText", "0", 34f, FontStyles.Bold, new Color(1f, 0.90f, 0.35f), kit.Font, new Vector2(26f, 0f), new Vector2(180f, 64f));
            txt.alignment = TextAlignmentOptions.Left;
            pillRoot.AddComponent<UIAnimatedCounter>();
            PrefabUtility.SaveAsPrefabAsset(pillRoot, PrefabDir + "PF_CurrencyPill.prefab");
            Object.DestroyImmediate(pillRoot);

            // 4. PF_CircleButton
            var circRoot = new GameObject("PF_CircleButton", typeof(RectTransform), typeof(Image), typeof(Button), typeof(UIButtonJuice));
            circRoot.GetComponent<RectTransform>().sizeDelta = new Vector2(96f, 96f);
            var cImg = circRoot.GetComponent<Image>();
            cImg.sprite = kit.CircleSettings;
            cImg.preserveAspect = true;
            PrefabUtility.SaveAsPrefabAsset(circRoot, PrefabDir + "PF_CircleButton.prefab");
            Object.DestroyImmediate(circRoot);
        }

        private static void BuildMainMenuUI(SpriteKit kit)
        {
            Scene scene = EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Single);
            var mm = Object.FindFirstObjectByType<MenuManager>();
            var canvasObj = GameObject.Find("MenuCanvas");
            if (mm == null || canvasObj == null) return;

            var scaler = canvasObj.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1080f, 1920f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
            }

            ClearChildren(canvasObj.transform);

            var safeRoot = CreateStretchObj("SafeAreaRoot", canvasObj.transform);
            safeRoot.AddComponent<SafeAreaContainer>();

            // 1. SPLASH SCREEN (Translucent over live 3D rotating Cannon)
            var splash = CreateOverlayPanel("SplashPanel", safeRoot.transform, new Color(0.06f, 0.14f, 0.21f, 0.86f), addTransition: true);
            var splashLogo = AddSpriteIcon(splash.transform, "SplashLogo", kit.HeroLogoCrest != null ? kit.HeroLogoCrest : kit.Logo, new Vector2(0f, 255f), new Vector2(780f, 460f));
            splashLogo.gameObject.AddComponent<UIFloatPulse>();

            var splashTagBanner = CreateAnchoredRect("TagBanner", splash.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -15f), new Vector2(780f, 112f));
            var stbImg = splashTagBanner.AddComponent<Image>();
            stbImg.sprite = kit.WoodFrame != null ? kit.WoodFrame : kit.DefaultUiSprite;
            stbImg.type = Image.Type.Sliced;
            stbImg.pixelsPerUnitMultiplier = 1.45f;
            CreateTmp(splashTagBanner.transform, "Tagline", "NATURE DEFENSE CROWD ARCADE", 28f, FontStyles.Bold, new Color(1f, 0.95f, 0.78f), kit.Font, Vector2.zero, new Vector2(640f, 64f));

            var splashBarGo = CreateAnchoredRect("SplashProgressBar", splash.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -135f), new Vector2(640f, 44f));
            var sbFrame = splashBarGo.AddComponent<Image>();
            sbFrame.sprite = kit.GoldBar;
            sbFrame.type = Image.Type.Sliced;
            var splashProgWrap = CreateStretchObj("FillWrap", splashBarGo.transform, 14f, 10f);
            var splashProgSlider = SetupFillBar(splashProgWrap.transform, kit.BarTrack, kit.BarFill, new Color(0.18f, 0.14f, 0.08f, 0.85f), new Color(0.28f, 0.92f, 0.48f));
            splashProgSlider.maxValue = 1f;
            splashProgSlider.value = 0f;

            var splashBtn = CreateSpriteButton("SplashContinueBtn", splash.transform, kit.GreenBtn, "TAP TO PLAY   ", 34f, new Vector2(0f, -275f), new Vector2(520f, 122f), kit.Font, AnchorPreset.Center, UISoundKind.NavTab);
            if (kit.IconPlayTriangle != null) AddSpriteIcon(splashBtn.transform, "PlayArrow", kit.IconPlayTriangle, new Vector2(180f, 2f), new Vector2(40f, 46f));

            // 2. MAIN MENU HUB (Matches reference layout using imported Assets/UI art & background)
            var hub = CreateStretchObj("MainMenuPanel", safeRoot.transform);
            hub.AddComponent<CanvasGroup>();
            var hubTrans = hub.AddComponent<UIPanelTransition>();
            hubTrans.SetPlayAudio(false);

            // Full-bleed castle/meadow/sludge background image matching UI elements.jpeg
            if (kit.MainMenuBackground != null)
            {
                var bgGo = new GameObject("MainMenuBackdrop", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter));
                bgGo.transform.SetParent(hub.transform, false);
                var bgRt = bgGo.GetComponent<RectTransform>();
                bgRt.anchorMin = Vector2.zero;
                bgRt.anchorMax = Vector2.one;
                bgRt.offsetMin = new Vector2(-140f, -140f);
                bgRt.offsetMax = new Vector2(140f, 140f);
                var bgImg = bgGo.GetComponent<Image>();
                bgImg.sprite = kit.MainMenuBackground;
                bgImg.raycastTarget = false;
                var arf = bgGo.GetComponent<AspectRatioFitter>();
                arf.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                arf.aspectRatio = 1512f / 2688f;
            }

            // Top Resource Bar: Coin Pill (left), Emerald Gem/Star Pill (middle), Settings Gear (right)
            var hubCoinGo = CreateAnchoredRect("CurrencyCounter", hub.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(26f, -32f), new Vector2(288f, 84f), AnchorPreset.TopLeft);
            var hPillBg = CreateAnchoredRect("PillBg", hubCoinGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(14f, 0f), new Vector2(256f, 70f));
            var hPillImg = hPillBg.AddComponent<Image>();
            hPillImg.sprite = kit.PillBrownStone != null ? kit.PillBrownStone : kit.AmberBtn;
            hPillImg.type = Image.Type.Sliced;
            hPillImg.pixelsPerUnitMultiplier = 1.65f;
            var hCoinIcon = AddSpriteIcon(hubCoinGo.transform, "CoinIcon", kit.IconTopCoin != null ? kit.IconTopCoin : kit.IconCoin, new Vector2(-102f, 2f), new Vector2(92f, 92f));
            var menuEnergyTxt = CreateTmp(hPillBg.transform, "AmountText", "0", 32f, FontStyles.Bold, Color.white, kit.Font, new Vector2(20f, 0f), new Vector2(188f, 56f));
            var menuEnergyCounter = menuEnergyTxt.gameObject.AddComponent<UIAnimatedCounter>();
            menuEnergyCounter.SetIconToPunch(hCoinIcon.rectTransform);

            var starCounterPill = CreateAnchoredRect("StarCountPill", hub.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(334f, -32f), new Vector2(210f, 84f), AnchorPreset.TopLeft);
            var gPillBg = CreateAnchoredRect("PillBg", starCounterPill.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(14f, 0f), new Vector2(180f, 70f));
            var gPillImg = gPillBg.AddComponent<Image>();
            gPillImg.sprite = kit.PillGreyStone != null ? kit.PillGreyStone : kit.TealBtn;
            gPillImg.type = Image.Type.Sliced;
            gPillImg.pixelsPerUnitMultiplier = 1.65f;
            AddSpriteIcon(starCounterPill.transform, "EmeraldIcon", kit.IconEmerald != null ? kit.IconEmerald : kit.StarGold, new Vector2(-72f, 2f), new Vector2(78f, 88f));
            var menuStarsTxt = CreateTmp(gPillBg.transform, "StarsAmountText", "0", 32f, FontStyles.Bold, Color.white, kit.Font, new Vector2(16f, 0f), new Vector2(120f, 56f));

            var settingsCircleBtn = CreateCircleSpriteButton("SettingsCircleBtn", hub.transform,
                kit.CircleGearRef != null ? kit.CircleGearRef : kit.CircleSettings,
                AnchorPreset.TopRight, new Vector2(-24f, -22f), 120f, UISoundKind.NavTab);

            // Hero Floating Game Logo (840x840 fits 2048x2048 -> ~775x574 opaque crest in sky)
            var heroLogo = AddSpriteIcon(hub.transform, "GameLogo", kit.HeroLogoCrest != null ? kit.HeroLogoCrest : kit.Logo, new Vector2(0f, -52f), new Vector2(840f, 840f), AnchorPreset.TopCenter);
            var logoPulse = heroLogo.gameObject.AddComponent<UIFloatPulse>();

            // Hidden/subtle refs still kept cleanly wired for stage badge & star chest state
            TMP_Text curLvlText = null;
            TMP_Text tierText = null;
            Button starChestBtn = null;
            Slider scSlider = null;
            TMP_Text starChestTxt = null;

            // Hero PLAY Button (~684px opaque width matching reference column)
            Button quickPlayBtn = CreateArtButton("PlayMainBtn", hub.transform,
                kit.HeroPlayBtn != null ? kit.HeroPlayBtn : kit.GreenBtn,
                new Vector2(0f, 545f), new Vector2(1040f, 260f), AnchorPreset.BottomCenter, UISoundKind.LevelSelect);
            quickPlayBtn.gameObject.AddComponent<UIFloatPulse>();

            // Middle Action Row: LEVELS & SHOP (matched visual size, ~684px total span directly below PLAY)
            Button levelsBtn = CreateArtButton("LevelsBtn", hub.transform,
                kit.HeroLevelsBtn != null ? kit.HeroLevelsBtn : kit.TealBtn,
                new Vector2(-178f, 392f), new Vector2(560f, 165f), AnchorPreset.BottomCenter, UISoundKind.NavTab);

            Button shopBtn = CreateArtButton("ShopBtn", hub.transform,
                kit.HeroShopBtn != null ? kit.HeroShopBtn : kit.AmberBtn,
                new Vector2(178f, 390f), new Vector2(560f, 165f), AnchorPreset.BottomCenter, UISoundKind.NavTab);

            var badgeGo = CreateAnchoredRect("ShopBadgeDot", shopBtn.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-120f, -24f), new Vector2(36f, 36f));
            var bdImg = badgeGo.AddComponent<Image>();
            bdImg.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            bdImg.color = new Color(0.22f, 0.92f, 0.36f);
            CreateTmp(badgeGo.transform, "Bang", "!", 22f, FontStyles.Bold, Color.white, kit.Font, Vector2.zero, new Vector2(32f, 32f));
            badgeGo.AddComponent<UIFloatPulse>();
            badgeGo.SetActive(false);

            // Daily Rewards Wooden Banner ("DAILY REWARDS / TAP TO START", ~690px opaque width)
            Button dailyBtn = CreateArtButton("DailyRewardsBtn", hub.transform,
                kit.HeroDailyBtn != null ? kit.HeroDailyBtn : kit.WoodFrame,
                new Vector2(0f, 182f), new Vector2(720f, 180f), AnchorPreset.BottomCenter, UISoundKind.None);

            // Bottom TITAN Plaque (~667px opaque width, resting flush near bottom margin)
            Button titanBtn = CreateArtButton("TitanBtn", hub.transform,
                kit.HeroTitanBtn != null ? kit.HeroTitanBtn : kit.WoodFrame,
                new Vector2(0f, -18f), new Vector2(880f, 220f), AnchorPreset.BottomCenter, UISoundKind.NavTab);

            var menuBurstGo = CreateStretchObj("MenuCoinBurst", hub.transform);
            var menuBurst = menuBurstGo.AddComponent<UICoinBurstEffect>();
            menuBurst.ConfigureSprites(kit.IconCoin, kit.StarGold);
            hubTrans.SetStaggerItems(new[] { quickPlayBtn.transform, levelsBtn.transform, shopBtn.transform, dailyBtn.transform, titanBtn.transform });

            // 3. LEVEL SELECT PANEL (Frosted modal preserving subtle 3D motion behind + proper Stage Cards with Star Sprites!)
            var lvlPanel = CreateOverlayPanel("LevelSelectPanel", safeRoot.transform, new Color(0.04f, 0.09f, 0.14f, 0.84f), addTransition: true);
            var lvlTrans = lvlPanel.GetComponent<UIPanelTransition>();

            CreateCoinBadge(lvlPanel.transform, "LevelCurrencyPill", kit, AnchorPreset.TopLeft, new Vector2(28f, -24f), new Vector2(256f, 72f), out var lvlEnergyTxt, out var lvlEnergyCounter);
            CreateTmp(lvlPanel.transform, "Header", "SELECT STAGE", 42f, FontStyles.Bold, new Color(0.45f, 0.98f, 0.62f), kit.Font, new Vector2(0f, -135f), new Vector2(760f, 68f), AnchorPreset.TopCenter);
            var lvlTotalStarPill = CreateAnchoredRect("TotalStarsPill", lvlPanel.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -24f), new Vector2(204f, 72f), AnchorPreset.TopRight);
            var ltsImg = lvlTotalStarPill.AddComponent<Image>();
            ltsImg.sprite = kit.AmberBtn;
            ltsImg.type = Image.Type.Sliced;
            ltsImg.color = new Color(0.20f, 0.24f, 0.30f, 0.95f);
            AddSpriteIcon(lvlTotalStarPill.transform, "StarIcon", kit.StarGold, new Vector2(-58f, 0f), new Vector2(46f, 46f));
            var lvlTotalStarsTxt = CreateTmp(lvlTotalStarPill.transform, "TotalStarsText", "0 / 15", 26f, FontStyles.Bold, new Color(1f, 0.92f, 0.42f), kit.Font, new Vector2(26f, 0f), new Vector2(124f, 54f));

            var lvlModal = CreateAnchoredRect("StagesModalFrame", lvlPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -12f), new Vector2(960f, 1250f));
            var lmImg = lvlModal.AddComponent<Image>();
            lmImg.sprite = kit.DarkBevelPanel != null ? kit.DarkBevelPanel : kit.DefaultUiSprite;
            lmImg.type = Image.Type.Sliced;
            lmImg.color = Color.white;

            var levelButtons = new Button[5];
            var levelLabels = new TMP_Text[5];
            var levelBadges = new TMP_Text[5];
            var levelSubs = new TMP_Text[5];
            var levelBests = new TMP_Text[5];
            var levelStars = new Image[15];
            var levelLocks = new GameObject[5];
            var levelPlays = new GameObject[5];
            var levelCardTransforms = new Transform[5];

            for (int i = 0; i < 5; i++)
            {
                float cardY = 472f - i * 236f;
                var cardGo = CreateAnchoredRect($"StageCard_{i + 1}", lvlModal.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, cardY), new Vector2(892f, 212f));
                levelCardTransforms[i] = cardGo.transform;
                var cardImg = cardGo.AddComponent<Image>();
                cardImg.sprite = kit.CardBevel != null ? kit.CardBevel : kit.DefaultUiSprite;
                cardImg.type = Image.Type.Sliced;
                cardImg.color = i == 4 ? new Color(0.28f, 0.14f, 0.28f, 0.96f) : new Color(0.11f, 0.28f, 0.34f, 0.96f);
                var outline = cardGo.AddComponent<Outline>();
                outline.effectColor = i == 4 ? new Color(0.95f, 0.44f, 0.58f, 0.78f) : new Color(0.32f, 0.85f, 0.56f, 0.68f);
                outline.effectDistance = new Vector2(2f, -2f);
                levelButtons[i] = cardGo.AddComponent<Button>();
                cardGo.AddComponent<UIButtonJuice>().ConfigureSound(UISoundKind.LevelSelect);

                // Left Stage Number / Boss Badge
                var badgeBox = CreateAnchoredRect("BadgeBox", cardGo.transform, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(78f, 0f), new Vector2(114f, 114f));
                var bbImg = badgeBox.AddComponent<Image>();
                bbImg.sprite = kit.AmberBtn;
                bbImg.type = Image.Type.Sliced;
                bbImg.color = i == 4 ? new Color(0.84f, 0.24f, 0.36f) : new Color(0.20f, 0.72f, 0.48f);
                levelBadges[i] = CreateTmp(badgeBox.transform, "Num", i == 4 ? "BOSS" : (i + 1).ToString(), i == 4 ? 26f : 44f, FontStyles.Bold, Color.white, kit.Font, Vector2.zero, new Vector2(104f, 80f));

                var lockOverlay = CreateAnchoredRect("LockOverlay", badgeBox.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(116f, 116f));
                var loImg = lockOverlay.AddComponent<Image>();
                loImg.sprite = kit.CardBevel != null ? kit.CardBevel : kit.DefaultUiSprite;
                loImg.type = Image.Type.Sliced;
                loImg.color = new Color(0.10f, 0.12f, 0.16f, 0.94f);
                AddSpriteIcon(lockOverlay.transform, "ShieldLock", kit.IconShieldDark != null ? kit.IconShieldDark : kit.IconShieldBlue, Vector2.zero, new Vector2(68f, 76f));
                lockOverlay.SetActive(false);
                levelLocks[i] = lockOverlay;

                // Center Title, Subtitle & Best Score Pill
                var titleTxt = CreateTmp(cardGo.transform, "Title", $"STAGE {i + 1}", 25f, FontStyles.Bold, Color.white, kit.Font, new Vector2(-34f, 44f), new Vector2(420f, 44f));
                titleTxt.alignment = TextAlignmentOptions.Left;
                levelLabels[i] = titleTxt;

                var subTxt = CreateTmp(cardGo.transform, "Goal", "Goal summary", 20f, FontStyles.Normal, new Color(0.76f, 0.92f, 0.86f), kit.Font, new Vector2(-34f, 0f), new Vector2(420f, 40f));
                subTxt.alignment = TextAlignmentOptions.Left;
                levelSubs[i] = subTxt;

                var bestTxt = CreateTmp(cardGo.transform, "Best", "BEST 0", 20f, FontStyles.Bold, new Color(1f, 0.88f, 0.38f), kit.Font, new Vector2(-34f, -46f), new Vector2(420f, 36f));
                bestTxt.alignment = TextAlignmentOptions.Left;
                levelBests[i] = bestTxt;

                // Right 3 Star Sprites + Play Pill
                for (int s = 0; s < 3; s++)
                {
                    float sx = 285f + (s - 1) * 48f;
                    levelStars[i * 3 + s] = AddSpriteIcon(cardGo.transform, $"Star_{s + 1}", kit.StarGold, new Vector2(sx, 36f), new Vector2(44f, 44f));
                }

                var playTag = CreateAnchoredRect("PlayTag", cardGo.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-118f, -38f), new Vector2(168f, 60f));
                var ptImg = playTag.AddComponent<Image>();
                ptImg.sprite = kit.GreenBtn;
                ptImg.type = Image.Type.Sliced;
                CreateTmp(playTag.transform, "Txt", "PLAY  ", 24f, FontStyles.Bold, Color.white, kit.Font, Vector2.zero, new Vector2(140f, 46f));
                if (kit.IconPlayTriangle != null) AddSpriteIcon(playTag.transform, "Tri", kit.IconPlayTriangle, new Vector2(48f, 1f), new Vector2(22f, 26f));
                levelPlays[i] = playTag;
            }
            lvlTrans.SetStaggerItems(levelCardTransforms);
            var lvlBackBtn = CreateSpriteButton("LevelSelectBackBtn", lvlPanel.transform, kit.TealBtn, "    BACK", 34f, new Vector2(0f, 76f), new Vector2(420f, 108f), kit.Font, AnchorPreset.BottomCenter, UISoundKind.Back);
            AddSpriteIcon(lvlBackBtn.transform, "HomeIcon", kit.CircleHome, new Vector2(-110f, 0f), new Vector2(58f, 58f));

            // 4. SHOP / ARMORY PANEL (Top showcase leaves Live 3D Cannon 100% unobstructed; bottom 2x2 Upgrade Cards cleanly arranged!)
            var shopPanel = CreateStretchObj("ShopPanel", safeRoot.transform);
            shopPanel.AddComponent<CanvasGroup>();
            var shopTrans = shopPanel.AddComponent<UIPanelTransition>();

            var shopCoinGo = CreateCoinBadge(shopPanel.transform, "ShopCurrency", kit, AnchorPreset.TopLeft, new Vector2(28f, -24f), new Vector2(276f, 74f), out var shopEnergyTxt, out var shopEnergyCounter);
            var armoryHeaderBanner = CreateAnchoredRect("ArmoryHeaderBanner", shopPanel.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-28f, -14f), new Vector2(520f, 106f), AnchorPreset.TopRight);
            var ahImg = armoryHeaderBanner.AddComponent<Image>();
            ahImg.sprite = kit.WoodFrame != null ? kit.WoodFrame : kit.DarkBevelPanel;
            ahImg.type = Image.Type.Sliced;
            ahImg.pixelsPerUnitMultiplier = 1.55f;
            CreateTmp(armoryHeaderBanner.transform, "ArmoryHeader", "CANNON ARMORY", 28f, FontStyles.Bold, new Color(1f, 0.92f, 0.42f), kit.Font, Vector2.zero, new Vector2(400f, 56f));

            var shopTierPill = CreateAnchoredRect("ShopTierPill", shopPanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -134f), new Vector2(840f, 54f), AnchorPreset.TopCenter);
            var stpImg = shopTierPill.AddComponent<Image>();
            stpImg.sprite = kit.CardBevel != null ? kit.CardBevel : kit.DefaultUiSprite;
            stpImg.type = Image.Type.Sliced;
            stpImg.color = new Color(0.08f, 0.24f, 0.30f, 0.94f);
            var stpOut = shopTierPill.AddComponent<Outline>();
            stpOut.effectColor = new Color(0.35f, 0.90f, 0.65f, 0.55f);
            stpOut.effectDistance = new Vector2(2f, -2f);
            var shopEvoTxt = CreateTmp(shopTierPill.transform, "ShopEvoText", "Tier 1: Sprout Launcher  •  Total Lv 0", 24f, FontStyles.Bold, Color.white, kit.Font, Vector2.zero, new Vector2(800f, 44f));

            var upgTitle = new TMP_Text[4];
            var upgDetail = new TMP_Text[4];
            var upgSliders = new Slider[4];
            var upgCost = new TMP_Text[4];
            var upgBtns = new Button[4];
            var shopCardTransforms = new Transform[4];
            Color[] cardAccents =
            {
                new Color(0.16f, 0.62f, 0.92f),
                new Color(0.92f, 0.44f, 0.20f),
                new Color(0.20f, 0.78f, 0.42f),
                new Color(0.58f, 0.42f, 0.90f)
            };

            Sprite[] upgIcons = { kit.UpgIconRate, kit.UpgIconStrength, kit.UpgIconRestore, kit.UpgIconDefense };

            for (int i = 0; i < 4; i++)
            {
                int col = i % 2;
                int row = i / 2;
                float cx = col == 0 ? -246f : 246f;
                float cy = row == 0 ? 696f : 362f;

                var cardGo = CreateAnchoredRect($"UpgradeCard_{i + 1}", shopPanel.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(cx, cy), new Vector2(470f, 314f));
                shopCardTransforms[i] = cardGo.transform;
                var cImg = cardGo.AddComponent<Image>();
                cImg.sprite = kit.CardBevel != null ? kit.CardBevel : kit.DefaultUiSprite;
                cImg.type = Image.Type.Sliced;
                cImg.color = new Color(0.08f, 0.14f, 0.19f, 0.95f);
                var cardOutline = cardGo.AddComponent<Outline>();
                cardOutline.effectColor = cardAccents[i];
                cardOutline.effectDistance = new Vector2(2f, -2f);

                var bannerGo = CreateAnchoredRect("Header", cardGo.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(444f, 56f));
                var bImg = bannerGo.AddComponent<Image>();
                bImg.sprite = kit.CardBevel != null ? kit.CardBevel : kit.DefaultUiSprite;
                bImg.type = Image.Type.Sliced;
                bImg.color = cardAccents[i];

                upgTitle[i] = CreateTmp(bannerGo.transform, "Title", $"UPGRADE {i + 1}", 22f, FontStyles.Bold, Color.white, kit.Font, Vector2.zero, new Vector2(420f, 48f));

                if (upgIcons[i] != null)
                {
                    AddSpriteIcon(cardGo.transform, "UpgIcon", upgIcons[i], new Vector2(-162f, 24f), new Vector2(78f, 78f));
                    upgDetail[i] = CreateTmp(cardGo.transform, "Detail", "Effect", 19f, FontStyles.Bold, new Color(0.92f, 0.96f, 0.98f), kit.Font, new Vector2(44f, 26f), new Vector2(318f, 92f));
                    upgDetail[i].alignment = TextAlignmentOptions.Left;
                }
                else
                {
                    upgDetail[i] = CreateTmp(cardGo.transform, "Detail", "Effect", 21f, FontStyles.Bold, new Color(0.92f, 0.96f, 0.98f), kit.Font, new Vector2(0f, 24f), new Vector2(424f, 92f));
                }

                var progGo = CreateAnchoredRect("LevelProgress", cardGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -26f), new Vector2(400f, 20f));
                upgSliders[i] = SetupFillBar(progGo.transform, kit.BarTrack, kit.BarFill, new Color(0.14f, 0.19f, 0.24f), cardAccents[i]);
                upgSliders[i].maxValue = 5f;

                var buyBtn = CreateSpriteButton("BuyBtn", cardGo.transform, kit.GreenBtn, "50", 28f, new Vector2(0f, 48f), new Vector2(414f, 80f), kit.Font, AnchorPreset.BottomCenter, UISoundKind.None);
                AddSpriteIcon(buyBtn.transform, "CostCoin", kit.IconCoin, new Vector2(-125f, 0f), new Vector2(40f, 40f));
                upgBtns[i] = buyBtn;
                upgCost[i] = buyBtn.GetComponentInChildren<TMP_Text>();
            }
            shopTrans.SetStaggerItems(shopCardTransforms);

            var shopBurstGo = CreateStretchObj("ShopCoinBurst", shopPanel.transform);
            var shopBurst = shopBurstGo.AddComponent<UICoinBurstEffect>();
            shopBurst.ConfigureSprites(kit.IconCoin, kit.StarGold);

            var shopBackBtn = CreateSpriteButton("ShopBackBtn", shopPanel.transform, kit.TealBtn, "    BACK", 34f, new Vector2(0f, 54f), new Vector2(420f, 98f), kit.Font, AnchorPreset.BottomCenter, UISoundKind.Back);
            AddSpriteIcon(shopBackBtn.transform, "HomeIcon", kit.CircleHome, new Vector2(-110f, 0f), new Vector2(56f, 56f));

            // 5. SETTINGS PANEL (Sliders + Audio/Vibration Toggles + Reset)
            var settingsPanel = BuildSettingsOverlay(safeRoot.transform, kit, includeResetButton: true,
                out var masterSlider, out var musicSlider, out var sfxSlider,
                out var musicToggle, out var sfxToggle, out var vibToggle,
                out var resetBtn, out var settingsBackBtn);

            // Wire MenuManager fields
            var so = new SerializedObject(mm);
            so.FindProperty("splashPanel").objectReferenceValue = splash;
            so.FindProperty("mainMenuPanel").objectReferenceValue = hub;
            so.FindProperty("levelSelectPanel").objectReferenceValue = lvlPanel;
            so.FindProperty("shopPanel").objectReferenceValue = shopPanel;
            so.FindProperty("settingsPanel").objectReferenceValue = settingsPanel;

            so.FindProperty("splashContinueButton").objectReferenceValue = splashBtn;
            so.FindProperty("splashProgressSlider").objectReferenceValue = splashProgSlider;
            so.FindProperty("menuEnergyText").objectReferenceValue = menuEnergyTxt;
            so.FindProperty("menuEnergyCounter").objectReferenceValue = menuEnergyCounter;
            so.FindProperty("menuStarsText").objectReferenceValue = menuStarsTxt;
            so.FindProperty("menuTierText").objectReferenceValue = tierText;
            so.FindProperty("currentLevelBadgeText").objectReferenceValue = curLvlText;
            so.FindProperty("playLevelsButton").objectReferenceValue = levelsBtn;
            so.FindProperty("quickPlayButton").objectReferenceValue = quickPlayBtn;
            so.FindProperty("openShopButton").objectReferenceValue = shopBtn;
            so.FindProperty("dailyRewardsButton").objectReferenceValue = dailyBtn;
            so.FindProperty("titanButton").objectReferenceValue = titanBtn;
            so.FindProperty("shopBadgeDot").objectReferenceValue = badgeGo;
            so.FindProperty("openSettingsButton").objectReferenceValue = settingsCircleBtn;
            so.FindProperty("starChestButton").objectReferenceValue = starChestBtn;
            so.FindProperty("starChestSlider").objectReferenceValue = scSlider;
            so.FindProperty("starChestText").objectReferenceValue = starChestTxt;

            so.FindProperty("levelSelectEnergyText").objectReferenceValue = lvlEnergyTxt;
            so.FindProperty("levelSelectEnergyCounter").objectReferenceValue = lvlEnergyCounter;
            so.FindProperty("levelSelectTotalStarsText").objectReferenceValue = lvlTotalStarsTxt;
            AssignArray(so.FindProperty("levelButtons"), levelButtons);
            AssignArray(so.FindProperty("levelButtonLabels"), levelLabels);
            AssignArray(so.FindProperty("levelBadgeTexts"), levelBadges);
            AssignArray(so.FindProperty("levelSubTexts"), levelSubs);
            AssignArray(so.FindProperty("levelBestTexts"), levelBests);
            AssignArray(so.FindProperty("levelCardStarImages"), levelStars);
            so.FindProperty("starGoldSprite").objectReferenceValue = kit.StarGold;
            so.FindProperty("starEmptySprite").objectReferenceValue = kit.StarEmpty;
            AssignArray(so.FindProperty("levelLockIcons"), levelLocks);
            AssignArray(so.FindProperty("levelPlayBadges"), levelPlays);
            so.FindProperty("levelSelectBackButton").objectReferenceValue = lvlBackBtn;

            so.FindProperty("shopEnergyText").objectReferenceValue = shopEnergyTxt;
            so.FindProperty("shopEnergyCounter").objectReferenceValue = shopEnergyCounter;
            so.FindProperty("shopEvolutionText").objectReferenceValue = shopEvoTxt;
            AssignArray(so.FindProperty("upgradeTitleTexts"), upgTitle);
            AssignArray(so.FindProperty("upgradeDetailTexts"), upgDetail);
            AssignArray(so.FindProperty("upgradeProgressSliders"), upgSliders);
            AssignArray(so.FindProperty("upgradeBuyButtons"), upgBtns);
            AssignArray(so.FindProperty("upgradeCostTexts"), upgCost);
            so.FindProperty("shopBackButton").objectReferenceValue = shopBackBtn;
            so.FindProperty("menuCoinBurst").objectReferenceValue = menuBurst;
            so.FindProperty("menuCurrencyTarget").objectReferenceValue = hubCoinGo.GetComponent<RectTransform>();
            so.FindProperty("shopCoinBurst").objectReferenceValue = shopBurst;
            so.FindProperty("shopCurrencyTarget").objectReferenceValue = shopCoinGo.GetComponent<RectTransform>();

            so.FindProperty("masterSlider").objectReferenceValue = masterSlider;
            so.FindProperty("musicSlider").objectReferenceValue = musicSlider;
            so.FindProperty("sfxSlider").objectReferenceValue = sfxSlider;
            so.FindProperty("musicToggle").objectReferenceValue = musicToggle;
            so.FindProperty("sfxToggle").objectReferenceValue = sfxToggle;
            so.FindProperty("vibrationToggle").objectReferenceValue = vibToggle;
            so.FindProperty("resetSaveButton").objectReferenceValue = resetBtn;
            so.FindProperty("settingsBackButton").objectReferenceValue = settingsBackBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            EnsureMainMenuAmbientParticles(kit);
            WireOrCreateUIAudioManager();

            splash.SetActive(false);
            hub.SetActive(true);
            lvlPanel.SetActive(false);
            shopPanel.SetActive(false);
            settingsPanel.SetActive(false);
            var previewStage = GameObject.Find("PreviewCannonStage");
            if (previewStage != null) previewStage.SetActive(false);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void BuildGameplayUI(SpriteKit kit)
        {
            Scene scene = EditorSceneManager.OpenScene(GameplayPath, OpenSceneMode.Single);
            var gm = Object.FindFirstObjectByType<GameManager>();
            var canvasObj = GameObject.Find("GameHUD");
            if (gm == null || canvasObj == null) return;

            var scaler = canvasObj.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1080f, 1920f);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
            }

            ClearChildren(canvasObj.transform);

            var safeRoot = CreateStretchObj("SafeAreaRoot", canvasObj.transform);
            safeRoot.AddComponent<SafeAreaContainer>();

            // --- 1. TOP HUD ---
            // Left stacked pills (Coins + Crowd + Patches) — explicit TopLeft pivot so zero clipping
            var hudEnergyGo = CreateCoinBadge(safeRoot.transform, "EnergyPill", kit, AnchorPreset.TopLeft, new Vector2(22f, -18f), new Vector2(246f, 62f), out var energyTxt, out var energyCounter);

            var crowdPill = CreateAnchoredRect("CrowdPill", safeRoot.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -88f), new Vector2(246f, 60f), AnchorPreset.TopLeft);
            var cpImg = crowdPill.AddComponent<Image>();
            cpImg.sprite = kit.TealBtn;
            cpImg.type = Image.Type.Sliced;
            var crowdIconImg = AddSpriteIcon(crowdPill.transform, "LeafIcon", kit.IconLeaf, new Vector2(-80f, 0f), new Vector2(42f, 42f));
            var crowdTxt = CreateTmp(crowdPill.transform, "CrowdText", "0 / 120", 28f, FontStyles.Bold, Color.white, kit.Font, new Vector2(22f, 0f), new Vector2(158f, 50f));

            var patchPill = CreateAnchoredRect("RestoredPill", safeRoot.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -156f), new Vector2(246f, 52f), AnchorPreset.TopLeft);
            var rpImg = patchPill.AddComponent<Image>();
            rpImg.sprite = kit.CardBevel != null ? kit.CardBevel : kit.DefaultUiSprite;
            rpImg.type = Image.Type.Sliced;
            rpImg.color = new Color(0.10f, 0.36f, 0.24f, 0.94f);
            AddSpriteDot(patchPill.transform, "PatchDot", new Color(0.32f, 0.96f, 0.50f), new Vector2(-90f, 0f), 20f);
            var restoredTxt = CreateTmp(patchPill.transform, "RestoredText", "PATCH 0", 22f, FontStyles.Bold, Color.white, kit.Font, new Vector2(16f, 0f), new Vector2(166f, 42f));

            // Center Level Card (Level Name | Timer + Completion Bar + Base HP Bar + Defense Bar) — TopCenter pivot cleanly framed between left pills & right Pause button
            var centerCard = CreateAnchoredRect("TopBattleCard", safeRoot.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(62f, -16f), new Vector2(540f, 174f), AnchorPreset.TopCenter);
            var ccImg = centerCard.AddComponent<Image>();
            ccImg.sprite = kit.DarkBevelPanel != null ? kit.DarkBevelPanel : kit.DefaultUiSprite;
            ccImg.type = Image.Type.Sliced;
            ccImg.color = new Color(0.95f, 0.98f, 1f, 0.94f);

            var lvlTitleTxt = CreateTmp(centerCard.transform, "LevelTitleText", "Lv 1: Dry Meadow", 23f, FontStyles.Bold, new Color(0.54f, 0.96f, 0.62f), kit.Font, new Vector2(-62f, 60f), new Vector2(310f, 34f));
            lvlTitleTxt.alignment = TextAlignmentOptions.Left;
            var timerTxt = CreateTmp(centerCard.transform, "TimerText", "00:00", 23f, FontStyles.Bold, new Color(1f, 0.88f, 0.42f), kit.Font, new Vector2(162f, 60f), new Vector2(105f, 34f));
            timerTxt.alignment = TextAlignmentOptions.Right;

            // Level completion progress bar
            var progObj = CreateAnchoredRect("LevelProgressBar", centerCard.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(425f, 15f));
            var lvlProgSlider = SetupFillBar(progObj.transform, kit.BarTrack, kit.BarFill, new Color(0.16f, 0.20f, 0.26f, 0.95f), new Color(0.32f, 0.95f, 0.56f));
            lvlProgSlider.maxValue = 1f;
            lvlProgSlider.value = 0f;

            // Polluter Base HP bar with Skull icon
            var enemyBarObj = CreateAnchoredRect("EnemyHpBar", centerCard.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(14f, -4f), new Vector2(396f, 32f));
            var enemyHpSlider = SetupFillBar(enemyBarObj.transform, kit.BarTrack, kit.BarFill, new Color(0.24f, 0.12f, 0.14f, 0.96f), new Color(0.92f, 0.24f, 0.26f));
            AddSpriteIcon(centerCard.transform, "SkullIcon", kit.IconSkull, new Vector2(-196f, -4f), new Vector2(42f, 42f));
            var enemyHpTxt = CreateTmp(enemyBarObj.transform, "EnemyHpText", "Base: 35/35", 20f, FontStyles.Bold, Color.white, kit.Font, Vector2.zero, new Vector2(360f, 28f));

            // Defense Line HP bar with Blue Shield icon
            var playerBarObj = CreateAnchoredRect("PlayerHpBar", centerCard.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(14f, -48f), new Vector2(396f, 32f));
            var playerHpSlider = SetupFillBar(playerBarObj.transform, kit.BarTrack, kit.BarFill, new Color(0.12f, 0.18f, 0.26f, 0.96f), new Color(0.22f, 0.66f, 0.98f));
            AddSpriteIcon(centerCard.transform, "ShieldIcon", kit.IconShieldBlue, new Vector2(-196f, -48f), new Vector2(42f, 42f));
            var playerHpTxt = CreateTmp(playerBarObj.transform, "PlayerHpText", "DEF 5/5", 20f, FontStyles.Bold, Color.white, kit.Font, Vector2.zero, new Vector2(360f, 28f));

            // Top-Right Pause Circle Button
            var pauseBtn = CreateCircleSpriteButton("PauseButton", safeRoot.transform, kit.CirclePause, AnchorPreset.TopRight, new Vector2(-24f, -20f), 94f, UISoundKind.None);

            // Boss Shield / Victory Surge Banner
            var bannerGo = CreateAnchoredRect("BossShieldBanner", safeRoot.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -205f), new Vector2(680f, 58f));
            var banImg = bannerGo.AddComponent<Image>();
            banImg.sprite = kit.CardBevel != null ? kit.CardBevel : kit.DefaultUiSprite;
            banImg.type = Image.Type.Sliced;
            banImg.color = new Color(0.70f, 0.14f, 0.24f, 0.96f);
            var banOutline = bannerGo.AddComponent<Outline>();
            banOutline.effectColor = new Color(1f, 0.80f, 0.28f);
            banOutline.effectDistance = new Vector2(2f, -2f);
            CreateTmp(bannerGo.transform, "BannerText", "SMOG SHIELD ACTIVE! HIT RESTORE GATES!", 23f, FontStyles.Bold, Color.white, kit.Font, Vector2.zero, new Vector2(650f, 48f));
            bannerGo.SetActive(false);

            // --- 2. BOTTOM ACTION BAR ---
            var hintGo = CreateAnchoredRect("ControlsHint", safeRoot.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 134f), new Vector2(840f, 52f));
            var hImg = hintGo.AddComponent<Image>();
            hImg.sprite = kit.CardBevel != null ? kit.CardBevel : kit.DefaultUiSprite;
            hImg.type = Image.Type.Sliced;
            hImg.color = new Color(0.08f, 0.30f, 0.24f, 0.92f);
            var hintTxt = CreateTmp(hintGo.transform, "HintText", "DRAG BOTTOM TO AIM & HOLD TO FIRE  |  HIT x2 & RESTORE GATES!", 22f, FontStyles.Bold, Color.white, kit.Font, Vector2.zero, new Vector2(810f, 44f));

            // Formation Toggle Button (Bottom-Left)
            var formBtn = CreateSpriteButton("FormationButton", safeRoot.transform, kit.TealBtn, "COMPACT", 28f, new Vector2(28f, 22f), new Vector2(290f, 94f), kit.Font, AnchorPreset.BottomLeft, UISoundKind.NavTab);
            var formTxt = formBtn.GetComponentInChildren<TMP_Text>();

            // Titan Supercharge Gauge (Bottom-Right) — explicit BottomRight pivot
            var champGo = CreateAnchoredRect("ChampionButton", safeRoot.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 22f), new Vector2(560f, 94f), AnchorPreset.BottomRight);
            var cgImg = champGo.AddComponent<Image>();
            cgImg.sprite = kit.GoldBar;
            cgImg.type = Image.Type.Sliced;
            var champBtn = champGo.AddComponent<Button>();
            champGo.AddComponent<UIButtonJuice>().ConfigureSound(UISoundKind.UpgradeSuccess);
            var champSliderObj = CreateStretchObj("ChampionChargeSlider", champGo.transform, 14f, 14f);
            var champSlider = SetupFillBar(champSliderObj.transform, kit.BarTrack, kit.BarFill, new Color(0.24f, 0.16f, 0.06f, 0.86f), new Color(1f, 0.82f, 0.20f));
            AddSpriteIcon(champGo.transform, "TitanStar", kit.StarGold, new Vector2(-228f, 2f), new Vector2(56f, 56f));
            var champTxt = CreateTmp(champGo.transform, "ChampionText", "TITAN 0%", 28f, FontStyles.Bold, Color.white, kit.Font, new Vector2(18f, 0f), new Vector2(450f, 64f));

            // --- 3. PAUSE PANEL ---
            var pausePanel = CreateOverlayPanel("PausePanel", safeRoot.transform, new Color(0.04f, 0.08f, 0.12f, 0.80f), addTransition: false);
            var pauseBgCg = pausePanel.AddComponent<CanvasGroup>();
            var pauseCard = CreateAnchoredRect("PauseCard", pausePanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(740f, 840f));
            var pcImg = pauseCard.AddComponent<Image>();
            pcImg.sprite = kit.DarkBevelPanel != null ? kit.DarkBevelPanel : kit.DefaultUiSprite;
            pcImg.type = Image.Type.Sliced;
            pcImg.color = Color.white;
            pauseCard.AddComponent<CanvasGroup>();
            var pauseTrans = pauseCard.AddComponent<UIPanelTransition>();
            pauseTrans.SetBackdrop(pauseBgCg);
            pauseTrans.SetPlayAudio(false);

            var pauseTitleBanner = CreateAnchoredRect("PauseBanner", pauseCard.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 305f), new Vector2(560f, 112f));
            var ptbImg = pauseTitleBanner.AddComponent<Image>();
            ptbImg.sprite = kit.WoodFrame != null ? kit.WoodFrame : kit.DarkBevelPanel;
            ptbImg.type = Image.Type.Sliced;
            ptbImg.pixelsPerUnitMultiplier = 1.55f;
            CreateTmp(pauseTitleBanner.transform, "PauseTitle", "GAME PAUSED", 34f, FontStyles.Bold, new Color(1f, 0.95f, 0.78f), kit.Font, Vector2.zero, new Vector2(440f, 70f));

            var resumeBtn = CreateSpriteButton("ResumeButton", pauseCard.transform, kit.GreenBtn, "RESUME", 36f, new Vector2(0f, 145f), new Vector2(500f, 110f), kit.Font, AnchorPreset.Center, UISoundKind.None);
            var pauseRestartBtn = CreateSpriteButton("PauseRestartButton", pauseCard.transform, kit.TealBtn, "RESTART", 34f, new Vector2(0f, 10f), new Vector2(500f, 102f), kit.Font);
            var pauseSettingsBtn = CreateSpriteButton("PauseSettingsButton", pauseCard.transform, kit.AmberBtn, "   SETTINGS", 32f, new Vector2(0f, -125f), new Vector2(500f, 102f), kit.Font, AnchorPreset.Center, UISoundKind.NavTab);
            AddSpriteIcon(pauseSettingsBtn.transform, "GearIcon", kit.CircleSettings, new Vector2(-175f, 0f), new Vector2(62f, 62f));
            var pauseMenuBtn = CreateSpriteButton("PauseMenuButton", pauseCard.transform, kit.TealBtn, "   MAIN MENU", 32f, new Vector2(0f, -260f), new Vector2(500f, 102f), kit.Font, AnchorPreset.Center, UISoundKind.Back);
            AddSpriteIcon(pauseMenuBtn.transform, "HomeIcon", kit.CircleHome, new Vector2(-175f, 0f), new Vector2(62f, 62f));
            pauseTrans.SetStaggerItems(new[] { resumeBtn.transform, pauseRestartBtn.transform, pauseSettingsBtn.transform, pauseMenuBtn.transform });

            // --- 4. INLINE SETTINGS PANEL ---
            var settingsPanel = BuildSettingsOverlay(safeRoot.transform, kit, includeResetButton: false,
                out var masterSlider, out var musicSlider, out var sfxSlider,
                out var musicToggle, out var sfxToggle, out var vibToggle,
                out _, out var settingsBackBtn);

            // --- 5. VICTORY & DEFEAT RESULT PANEL ---
            var resultPanel = CreateOverlayPanel("ResultPanel", safeRoot.transform, new Color(0.03f, 0.06f, 0.09f, 0.82f), addTransition: false);
            var resultBgCg = resultPanel.AddComponent<CanvasGroup>();

            // 5A. VICTORY WOODEN-VINE PARCHMENT CARD
            var victoryCard = CreateAnchoredRect("VictoryCard", resultPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 1040f));
            if (kit.RadialGlow != null)
            {
                var glowImg = AddSpriteIcon(victoryCard.transform, "VictoryRadialGlow", kit.RadialGlow, new Vector2(0f, 240f), new Vector2(620f, 620f));
                glowImg.gameObject.AddComponent<UIFloatPulse>();
            }
            var vcImg = victoryCard.AddComponent<Image>();
            vcImg.sprite = kit.VictoryFrame;
            vcImg.type = Image.Type.Simple;
            vcImg.preserveAspect = true;
            victoryCard.AddComponent<CanvasGroup>();
            var vcTrans = victoryCard.AddComponent<UIPanelTransition>();
            vcTrans.SetBackdrop(resultBgCg);
            vcTrans.SetPlayAudio(false);

            // 3 Animated Stars row cleanly inside upper parchment
            var victoryStars = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                float sx = (i - 1) * 168f;
                float sy = i == 1 ? 265f : 240f;
                float size = i == 1 ? 154f : 132f;
                victoryStars[i] = AddSpriteIcon(victoryCard.transform, $"Star_{i + 1}", kit.StarGold, new Vector2(sx, sy), new Vector2(size, size));
            }
            var resTitleTxt = CreateTmp(victoryCard.transform, "VictoryHeading", "ZONE RESTORED!", 36f, FontStyles.Bold, new Color(0.24f, 0.54f, 0.20f), kit.Font, new Vector2(0f, 130f), new Vector2(680f, 60f));
            resTitleTxt.outlineWidth = 0f;

            // Coin + Leaf animated reward display
            var rewardCoinIcon = AddSpriteIcon(victoryCard.transform, "RewardCoin", kit.IconCoin, new Vector2(-155f, 52f), new Vector2(84f, 84f));
            AddSpriteIcon(victoryCard.transform, "RewardLeaf", kit.IconLeaf, new Vector2(180f, 52f), new Vector2(74f, 74f));
            var rewTxt = CreateTmp(victoryCard.transform, "RewardCounterText", "+0 COINS", 40f, FontStyles.Bold, new Color(0.76f, 0.44f, 0.04f), kit.Font, new Vector2(14f, 52f), new Vector2(360f, 68f));
            var victoryRewardCounter = rewTxt.gameObject.AddComponent<UIAnimatedCounter>();
            victoryRewardCounter.SetIconToPunch(rewardCoinIcon.rectTransform);

            var resStarsTxt = CreateTmp(victoryCard.transform, "ResultStarsText", "EARNED: 3 / 3 STARS", 24f, FontStyles.Bold, new Color(0.42f, 0.28f, 0.14f), kit.Font, new Vector2(0f, -15f), new Vector2(640f, 40f));
            resStarsTxt.outlineWidth = 0f;
            var resStatsTxt = CreateTmp(victoryCard.transform, "ResultStatsText", "Run Energy: +0", 24f, FontStyles.Bold, new Color(0.24f, 0.20f, 0.16f), kit.Font, new Vector2(0f, -85f), new Vector2(680f, 110f));
            resStatsTxt.outlineWidth = 0f;

            var watchAdBtn = CreateSpriteButton("WatchAdBtn", victoryCard.transform, kit.AmberBtn, "WATCH AD FOR 2x COINS (3s)", 24f, new Vector2(0f, -182f), new Vector2(560f, 76f), kit.Font, AnchorPreset.Center, UISoundKind.NavTab);
            var nextLvlBtn = CreateSpriteButton("NextLevelBtn", victoryCard.transform, kit.GreenBtn, "CONTINUE", 34f, new Vector2(148f, -278f), new Vector2(300f, 96f), kit.Font, AnchorPreset.Center, UISoundKind.LevelSelect);
            var replayBtn = CreateSpriteButton("ReplayBtn", victoryCard.transform, kit.TealBtn, "REPLAY", 30f, new Vector2(-148f, -278f), new Vector2(270f, 92f), kit.Font, AnchorPreset.Center, UISoundKind.ButtonClick);
            var vicShopBtn = CreateCircleSpriteButton("VictoryShopBtn", victoryCard.transform, kit.CircleShop, AnchorPreset.Center, new Vector2(-80f, -382f), 84f, UISoundKind.NavTab);
            var vicMenuBtn = CreateCircleSpriteButton("VictoryMenuBtn", victoryCard.transform, kit.CircleHome, AnchorPreset.Center, new Vector2(80f, -382f), 84f, UISoundKind.Back);
            vcTrans.SetStaggerItems(new[] { resTitleTxt.transform, rewTxt.transform, watchAdBtn.transform, replayBtn.transform, nextLvlBtn.transform });

            var victoryBurstOverlay = CreateStretchObj("VictoryCoinBurstOverlay", safeRoot.transform);
            var victoryBurst = victoryBurstOverlay.AddComponent<UICoinBurstEffect>();
            victoryBurst.ConfigureSprites(kit.IconCoin, kit.StarGold);

            // 5B. DEFEAT CRACKED STONE SLUDGE CARD
            var defeatCard = CreateAnchoredRect("DefeatCard", resultPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(880f, 760f));
            var dcImg = defeatCard.AddComponent<Image>();
            dcImg.sprite = kit.DefeatFrame;
            dcImg.type = Image.Type.Simple;
            dcImg.preserveAspect = true;
            defeatCard.AddComponent<CanvasGroup>();
            var dcTrans = defeatCard.AddComponent<UIPanelTransition>();
            dcTrans.SetBackdrop(resultBgCg);
            dcTrans.SetPlayAudio(false);

            AddSpriteIcon(defeatCard.transform, "BrokenCrown", kit.CrownBroken, new Vector2(0f, 95f), new Vector2(240f, 198f));
            var defeatStatsTxt = CreateTmp(defeatCard.transform, "DefeatStatsText", "Line Overrun! Upgrade Cannon or try x2/x3!", 25f, FontStyles.Bold, new Color(0.24f, 0.20f, 0.22f), kit.Font, new Vector2(0f, -55f), new Vector2(660f, 115f));
            defeatStatsTxt.outlineWidth = 0f;

            var defRetryBtn = CreateSpriteButton("DefeatRetryBtn", defeatCard.transform, kit.GreenBtn, "RESTART", 34f, new Vector2(-150f, -205f), new Vector2(290f, 98f), kit.Font, AnchorPreset.Center, UISoundKind.ButtonClick);
            var defMenuBtn = CreateSpriteButton("DefeatMenuBtn", defeatCard.transform, kit.TealBtn, "MAIN MENU", 30f, new Vector2(150f, -205f), new Vector2(290f, 98f), kit.Font, AnchorPreset.Center, UISoundKind.Back);
            dcTrans.SetStaggerItems(new[] { defRetryBtn.transform, defMenuBtn.transform });

            // 6. MOCK 3s AD OVERLAY
            var mockAdPanel = CreateOverlayPanel("MockAdPanel", safeRoot.transform, new Color(0.03f, 0.05f, 0.08f, 0.90f), addTransition: true);
            var adCard = CreateAnchoredRect("AdCard", mockAdPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(780f, 440f));
            var acImg = adCard.AddComponent<Image>();
            acImg.sprite = kit.DarkBevelPanel != null ? kit.DarkBevelPanel : kit.DefaultUiSprite;
            acImg.type = Image.Type.Sliced;
            acImg.color = Color.white;
            var adTxt = CreateTmp(adCard.transform, "MockAdTimerText", "ECO PARTNER MESSAGE\n2x Energy Reward in 3s...", 30f, FontStyles.Bold, new Color(1f, 0.88f, 0.35f), kit.Font, new Vector2(0f, 55f), new Vector2(700f, 160f));
            var adCloseBtn = CreateSpriteButton("MockAdCloseBtn", adCard.transform, kit.TealBtn, "CANCEL", 28f, new Vector2(0f, -125f), new Vector2(320f, 88f), kit.Font, AnchorPreset.Center, UISoundKind.Back);

            // Wire GameManager fields
            var so = new SerializedObject(gm);
            so.FindProperty("levelTitleText").objectReferenceValue = lvlTitleTxt;
            so.FindProperty("timerText").objectReferenceValue = timerTxt;
            so.FindProperty("enemyHpSlider").objectReferenceValue = enemyHpSlider;
            so.FindProperty("levelProgressSlider").objectReferenceValue = lvlProgSlider;
            so.FindProperty("enemyHpText").objectReferenceValue = enemyHpTxt;
            so.FindProperty("bossShieldBanner").objectReferenceValue = bannerGo;
            so.FindProperty("playerHpSlider").objectReferenceValue = playerHpSlider;
            so.FindProperty("playerHpText").objectReferenceValue = playerHpTxt;
            so.FindProperty("energyText").objectReferenceValue = energyTxt;
            so.FindProperty("energyCounter").objectReferenceValue = energyCounter;
            so.FindProperty("restoredText").objectReferenceValue = restoredTxt;
            so.FindProperty("crowdCountText").objectReferenceValue = crowdTxt;
            so.FindProperty("crowdIconToPunch").objectReferenceValue = crowdIconImg.rectTransform;
            so.FindProperty("formationButton").objectReferenceValue = formBtn;
            so.FindProperty("formationButtonText").objectReferenceValue = formTxt;
            so.FindProperty("championButton").objectReferenceValue = champBtn;
            so.FindProperty("championChargeSlider").objectReferenceValue = champSlider;
            so.FindProperty("championChargeText").objectReferenceValue = champTxt;
            so.FindProperty("hintText").objectReferenceValue = hintTxt;
            so.FindProperty("pauseButton").objectReferenceValue = pauseBtn;

            so.FindProperty("pausePanel").objectReferenceValue = pausePanel;
            so.FindProperty("resumeButton").objectReferenceValue = resumeBtn;
            so.FindProperty("pauseRestartButton").objectReferenceValue = pauseRestartBtn;
            so.FindProperty("pauseSettingsButton").objectReferenceValue = pauseSettingsBtn;
            so.FindProperty("pauseMenuButton").objectReferenceValue = pauseMenuBtn;

            so.FindProperty("settingsPanel").objectReferenceValue = settingsPanel;
            so.FindProperty("masterSlider").objectReferenceValue = masterSlider;
            so.FindProperty("musicSlider").objectReferenceValue = musicSlider;
            so.FindProperty("sfxSlider").objectReferenceValue = sfxSlider;
            so.FindProperty("musicToggle").objectReferenceValue = musicToggle;
            so.FindProperty("sfxToggle").objectReferenceValue = sfxToggle;
            so.FindProperty("vibrationToggle").objectReferenceValue = vibToggle;
            so.FindProperty("settingsBackButton").objectReferenceValue = settingsBackBtn;

            so.FindProperty("resultPanel").objectReferenceValue = resultPanel;
            so.FindProperty("victoryCardRoot").objectReferenceValue = victoryCard;
            so.FindProperty("defeatCardRoot").objectReferenceValue = defeatCard;
            AssignArray(so.FindProperty("victoryStarImages"), victoryStars);
            so.FindProperty("starGoldSprite").objectReferenceValue = kit.StarGold;
            so.FindProperty("starEmptySprite").objectReferenceValue = kit.StarEmpty;
            so.FindProperty("victoryRewardCounter").objectReferenceValue = victoryRewardCounter;
            so.FindProperty("victoryCoinBurst").objectReferenceValue = victoryBurst;
            so.FindProperty("victoryBurstOrigin").objectReferenceValue = rewardCoinIcon.rectTransform;
            so.FindProperty("hudEnergyTarget").objectReferenceValue = hudEnergyGo.GetComponent<RectTransform>();
            so.FindProperty("resultTitleText").objectReferenceValue = resTitleTxt;
            so.FindProperty("resultStarsText").objectReferenceValue = resStarsTxt;
            so.FindProperty("resultStatsText").objectReferenceValue = resStatsTxt;
            so.FindProperty("defeatStatsText").objectReferenceValue = defeatStatsTxt;
            so.FindProperty("watchAdButton").objectReferenceValue = watchAdBtn;
            so.FindProperty("retryButton").objectReferenceValue = replayBtn;
            so.FindProperty("nextLevelButton").objectReferenceValue = nextLvlBtn;
            so.FindProperty("shopButton").objectReferenceValue = vicShopBtn;
            so.FindProperty("menuButton").objectReferenceValue = vicMenuBtn;
            so.FindProperty("defeatRetryButton").objectReferenceValue = defRetryBtn;
            so.FindProperty("defeatMenuButton").objectReferenceValue = defMenuBtn;

            so.FindProperty("mockAdPanel").objectReferenceValue = mockAdPanel;
            so.FindProperty("mockAdTimerText").objectReferenceValue = adTxt;
            so.FindProperty("mockAdCloseButton").objectReferenceValue = adCloseBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            WireOrCreateUIAudioManager();

            pausePanel.SetActive(false);
            settingsPanel.SetActive(false);
            resultPanel.SetActive(false);
            mockAdPanel.SetActive(false);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static GameObject BuildSettingsOverlay(
            Transform parent, SpriteKit kit, bool includeResetButton,
            out Slider masterSlider, out Slider musicSlider, out Slider sfxSlider,
            out Toggle musicToggle, out Toggle sfxToggle, out Toggle vibToggle,
            out Button resetBtn, out Button backBtn)
        {
            var panel = CreateOverlayPanel("SettingsPanel", parent, new Color(0.04f, 0.08f, 0.13f, 0.80f), addTransition: false);
            var bgCg = panel.AddComponent<CanvasGroup>();
            var card = CreateAnchoredRect("SettingsCard", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 1080f));
            var cImg = card.AddComponent<Image>();
            cImg.sprite = kit.DarkBevelPanel != null ? kit.DarkBevelPanel : kit.DefaultUiSprite;
            cImg.type = Image.Type.Sliced;
            cImg.color = Color.white;
            card.AddComponent<CanvasGroup>();
            var cardTrans = card.AddComponent<UIPanelTransition>();
            cardTrans.SetBackdrop(bgCg);
            cardTrans.SetPlayAudio(true);

            var titleBanner = CreateAnchoredRect("TitleBanner", card.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 446f), new Vector2(580f, 112f));
            var tbImg = titleBanner.AddComponent<Image>();
            tbImg.sprite = kit.WoodFrame != null ? kit.WoodFrame : kit.DarkBevelPanel;
            tbImg.type = Image.Type.Sliced;
            tbImg.pixelsPerUnitMultiplier = 1.55f;
            CreateTmp(titleBanner.transform, "Title", "SETTINGS", 38f, FontStyles.Bold, new Color(1f, 0.95f, 0.78f), kit.Font, Vector2.zero, new Vector2(440f, 70f));

            masterSlider = CreateLabeledSlider(card.transform, "MasterSlider", "MASTER VOLUME", new Vector2(0f, 310f), kit);
            musicSlider = CreateLabeledSlider(card.transform, "MusicSlider", "MUSIC VOLUME", new Vector2(0f, 180f), kit);
            sfxSlider = CreateLabeledSlider(card.transform, "SfxSlider", "SFX VOLUME", new Vector2(0f, 50f), kit);

            musicToggle = CreateLabeledToggle(card.transform, "MusicToggle", "MUSIC ENABLED", kit.CircleMusic, new Vector2(0f, -80f), kit);
            sfxToggle = CreateLabeledToggle(card.transform, "SfxToggle", "SFX ENABLED", kit.CircleSfx, new Vector2(0f, -185f), kit);
            vibToggle = CreateLabeledToggle(card.transform, "VibrationToggle", "VIBRATION", kit.IconShieldBlue, new Vector2(0f, -290f), kit);

            resetBtn = null;
            if (includeResetButton)
            {
                resetBtn = CreateSpriteButton("ResetSaveBtn", card.transform, kit.AmberBtn, "RESET PROGRESS", 23f, new Vector2(-175f, -425f), new Vector2(320f, 94f), kit.Font, AnchorPreset.Center, UISoundKind.Locked);
                backBtn = CreateSpriteButton("SettingsBackBtn", card.transform, kit.TealBtn, "BACK", 32f, new Vector2(175f, -425f), new Vector2(320f, 94f), kit.Font, AnchorPreset.Center, UISoundKind.Back);
            }
            else
            {
                backBtn = CreateSpriteButton("SettingsBackBtn", card.transform, kit.TealBtn, "BACK", 34f, new Vector2(0f, -425f), new Vector2(400f, 98f), kit.Font, AnchorPreset.Center, UISoundKind.Back);
            }

            return panel;
        }

        private static Slider CreateLabeledSlider(Transform parent, string name, string label, Vector2 pos, SpriteKit kit)
        {
            var row = CreateAnchoredRect(name + "_Row", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(740f, 96f));
            var txt = CreateTmp(row.transform, "Label", label, 26f, FontStyles.Bold, Color.white, kit.Font, new Vector2(0f, 26f), new Vector2(720f, 36f));
            txt.alignment = TextAlignmentOptions.Left;

            var sObj = CreateAnchoredRect(name, row.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(720f, 34f));
            var slider = SetupFillBar(sObj.transform, kit.BarTrack, kit.BarFill, new Color(0.08f, 0.12f, 0.16f), new Color(0.24f, 0.86f, 0.58f));
            slider.minValue = 0.001f;
            slider.maxValue = 1f;
            slider.interactable = true;

            var handleArea = CreateStretchObj("Handle Slide Area", sObj.transform, 10f, 0f);
            var handleObj = CreateAnchoredRect("Handle", handleArea.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(42f, 42f));
            var hImg = handleObj.AddComponent<Image>();
            hImg.sprite = kit.IconCoin != null ? kit.IconCoin : kit.DefaultUiSprite;
            hImg.preserveAspect = true;
            hImg.color = Color.white;
            slider.handleRect = handleObj.GetComponent<RectTransform>();
            return slider;
        }

        private static Toggle CreateLabeledToggle(Transform parent, string name, string label, Sprite iconSprite, Vector2 pos, SpriteKit kit)
        {
            var row = CreateAnchoredRect(name + "_Row", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(740f, 84f));
            var bg = row.AddComponent<Image>();
            bg.sprite = kit.CardBevel != null ? kit.CardBevel : kit.DefaultUiSprite;
            bg.type = Image.Type.Sliced;
            bg.color = new Color(0.08f, 0.16f, 0.21f, 0.94f);

            AddSpriteIcon(row.transform, "Icon", iconSprite, new Vector2(-315f, 0f), new Vector2(56f, 56f));
            var txt = CreateTmp(row.transform, "Label", label, 26f, FontStyles.Bold, Color.white, kit.Font, new Vector2(-45f, 0f), new Vector2(430f, 60f));
            txt.alignment = TextAlignmentOptions.Left;

            var togObj = CreateAnchoredRect(name, row.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-95f, 0f), new Vector2(140f, 56f));
            var toggle = togObj.AddComponent<Toggle>();
            var tBg = togObj.AddComponent<Image>();
            tBg.sprite = kit.BarTrack != null ? kit.BarTrack : kit.DefaultUiSprite;
            tBg.type = Image.Type.Sliced;
            tBg.color = new Color(0.28f, 0.30f, 0.34f);

            var checkObj = CreateStretchObj("Checkmark", togObj.transform, 4f, 4f);
            var checkImg = checkObj.AddComponent<Image>();
            checkImg.sprite = kit.BarFill != null ? kit.BarFill : kit.DefaultUiSprite;
            checkImg.type = Image.Type.Sliced;
            checkImg.color = new Color(0.24f, 0.84f, 0.44f);
            CreateTmp(togObj.transform, "StateText", "ON", 22f, FontStyles.Bold, Color.white, kit.Font, Vector2.zero, new Vector2(130f, 48f));

            toggle.targetGraphic = tBg;
            toggle.graphic = checkImg;
            togObj.AddComponent<UIToggleStateLabel>();
            togObj.AddComponent<UIButtonJuice>().ConfigureSound(UISoundKind.NavTab);
            return toggle;
        }

        private enum AnchorPreset { Center, TopLeft, TopCenter, TopRight, BottomLeft, BottomCenter, BottomRight }

        private static GameObject CreateCoinBadge(Transform parent, string name, SpriteKit kit, AnchorPreset anchor, Vector2 pos, Vector2 size, out TMP_Text countText, out UIAnimatedCounter counter)
        {
            var go = CreateAnchoredRect(name, parent, GetMinMax(anchor).min, GetMinMax(anchor).max, pos, size);
            var rt = go.GetComponent<RectTransform>();
            rt.pivot = GetPivot(anchor);
            var img = go.AddComponent<Image>();
            img.sprite = kit.AmberBtn;
            img.type = Image.Type.Sliced;
            img.color = new Color(0.28f, 0.22f, 0.12f, 0.94f);
            var coinImg = AddSpriteIcon(go.transform, "CoinIcon", kit.IconCoin, new Vector2(-size.x * 0.33f, 0f), new Vector2(size.y * 0.78f, size.y * 0.78f));
            countText = CreateTmp(go.transform, "AmountText", "0", 30f, FontStyles.Bold, new Color(1f, 0.90f, 0.34f), kit.Font, new Vector2(22f, 0f), new Vector2(size.x * 0.62f, size.y * 0.82f));
            counter = countText.gameObject.AddComponent<UIAnimatedCounter>();
            counter.SetIconToPunch(coinImg.rectTransform);
            return go;
        }

        private static Button CreateArtButton(string name, Transform parent, Sprite sprite, Vector2 pos, Vector2 size, AnchorPreset anchor, UISoundKind soundKind)
        {
            var (min, max) = GetMinMax(anchor);
            var go = CreateAnchoredRect(name, parent, min, max, pos, size);
            go.GetComponent<RectTransform>().pivot = GetPivot(anchor);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            var btn = go.AddComponent<Button>();
            go.AddComponent<UIButtonJuice>().ConfigureSound(soundKind);
            return btn;
        }

        private static Button CreateSpriteButton(string name, Transform parent, Sprite sprite, string label, float fontSize, Vector2 pos, Vector2 size, TMP_FontAsset font, AnchorPreset anchor = AnchorPreset.Center, UISoundKind soundKind = UISoundKind.ButtonClick)
        {
            var (min, max) = GetMinMax(anchor);
            var go = CreateAnchoredRect(name, parent, min, max, pos, size);
            go.GetComponent<RectTransform>().pivot = GetPivot(anchor);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            var btn = go.AddComponent<Button>();
            go.AddComponent<UIButtonJuice>().ConfigureSound(soundKind);
            CreateTmp(go.transform, "Label", label, fontSize, FontStyles.Bold, Color.white, font, Vector2.zero, size - new Vector2(24f, 12f));
            return btn;
        }

        private static Button CreateCircleSpriteButton(string name, Transform parent, Sprite sprite, AnchorPreset anchor, Vector2 pos, float size, UISoundKind soundKind = UISoundKind.ButtonClick)
        {
            var (min, max) = GetMinMax(anchor);
            var go = CreateAnchoredRect(name, parent, min, max, pos, new Vector2(size, size));
            go.GetComponent<RectTransform>().pivot = GetPivot(anchor);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            var btn = go.AddComponent<Button>();
            go.AddComponent<UIButtonJuice>().ConfigureSound(soundKind);
            return btn;
        }

        private static Image AddSpriteIcon(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size, AnchorPreset anchor = AnchorPreset.Center)
        {
            var (min, max) = GetMinMax(anchor);
            var go = CreateAnchoredRect(name, parent, min, max, pos, size);
            go.GetComponent<RectTransform>().pivot = GetPivot(anchor);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }

        private static void AddSpriteDot(Transform parent, string name, Color color, Vector2 pos, float size)
        {
            var go = CreateAnchoredRect(name, parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(size, size));
            var img = go.AddComponent<Image>();
            img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            img.color = color;
            img.raycastTarget = false;
        }

        private static TMP_Text CreateTmp(Transform parent, string name, string text, float size, FontStyles style, Color color, TMP_FontAsset font, Vector2 pos, Vector2 boxSize, AnchorPreset anchor = AnchorPreset.Center)
        {
            var (min, max) = GetMinMax(anchor);
            var go = CreateAnchoredRect(name, parent, min, max, pos, boxSize);
            go.GetComponent<RectTransform>().pivot = GetPivot(anchor);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = style;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.outlineWidth = 0.16f;
            tmp.outlineColor = new Color32(14, 18, 24, 225);
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Slider SetupFillBar(Transform parent, Sprite trackSprite, Sprite fillSprite, Color bgColor, Color fillColor)
        {
            var slider = parent.gameObject.AddComponent<Slider>();
            slider.interactable = false;
            var bg = CreateStretchObj("Background", parent, 0f, 0f).AddComponent<Image>();
            bg.sprite = trackSprite; bg.type = Image.Type.Sliced; bg.color = bgColor;
            var fillArea = CreateStretchObj("Fill Area", parent, 3f, 3f);
            var fill = CreateStretchObj("Fill", fillArea.transform, 0f, 0f);
            var fillImg = fill.AddComponent<Image>();
            fillImg.sprite = fillSprite != null ? fillSprite : trackSprite; fillImg.type = Image.Type.Sliced; fillImg.color = fillColor;
            slider.fillRect = fill.GetComponent<RectTransform>();
            return slider;
        }

        private static void WireOrCreateUIAudioManager()
        {
            var mgr = Object.FindFirstObjectByType<UIAudioManager>();
            if (mgr == null)
            {
                var go = new GameObject("UIAudioManager");
                mgr = go.AddComponent<UIAudioManager>();
            }

            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>("Assets/Audio/EcoSwarmMixer.mixer");
            AudioMixerGroup musicGroup = null;
            AudioMixerGroup sfxGroup = null;
            if (mixer != null)
            {
                var mGroups = mixer.FindMatchingGroups("Music");
                if (mGroups != null && mGroups.Length > 0) musicGroup = mGroups[0];
                var sGroups = mixer.FindMatchingGroups("SFX");
                if (sGroups != null && sGroups.Length > 0) sfxGroup = sGroups[0];
            }

            var so = new SerializedObject(mgr);
            so.FindProperty("audioMixer").objectReferenceValue = mixer;
            so.FindProperty("musicGroup").objectReferenceValue = musicGroup;
            so.FindProperty("sfxGroup").objectReferenceValue = sfxGroup;
            so.FindProperty("bgmThemeClip").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Music/BGM_MainTheme.wav");

            so.FindProperty("buttonPressClip").objectReferenceValue = LoadUiClip("UI_Button_Press.wav");
            so.FindProperty("buttonReleaseClip").objectReferenceValue = LoadUiClip("UI_Button_Release.wav");
            so.FindProperty("buttonClickClip").objectReferenceValue = LoadUiClip("UI_Button_Click.wav");
            so.FindProperty("buttonBackClip").objectReferenceValue = LoadUiClip("UI_Button_Back.wav");
            so.FindProperty("panelOpenClip").objectReferenceValue = LoadUiClip("UI_Panel_Open.wav");
            so.FindProperty("panelCloseClip").objectReferenceValue = LoadUiClip("UI_Panel_Close.wav");
            so.FindProperty("navTabClip").objectReferenceValue = LoadUiClip("UI_Nav_Tab.wav");
            so.FindProperty("levelSelectClip").objectReferenceValue = LoadUiClip("UI_Level_Select.wav");
            so.FindProperty("coinTickClip").objectReferenceValue = LoadUiClip("UI_Coin_Tick.wav");
            so.FindProperty("coinCollectClip").objectReferenceValue = LoadUiClip("UI_Coin_Collect.wav");
            so.FindProperty("upgradeSuccessClip").objectReferenceValue = LoadUiClip("UI_Upgrade_Success.wav");
            so.FindProperty("milestoneClip").objectReferenceValue = LoadUiClip("UI_Milestone_Reached.wav");
            so.FindProperty("starPopClip").objectReferenceValue = LoadUiClip("UI_Star_Pop.wav");
            so.FindProperty("rewardRevealClip").objectReferenceValue = LoadUiClip("UI_Reward_Reveal.wav");
            so.FindProperty("rewardConfirmClip").objectReferenceValue = LoadUiClip("UI_Reward_Confirm.wav");
            so.FindProperty("levelStartClip").objectReferenceValue = LoadUiClip("State_Level_Start.wav");
            so.FindProperty("levelCompleteClip").objectReferenceValue = LoadUiClip("State_Level_Complete.wav");
            so.FindProperty("victoryFanfareClip").objectReferenceValue = LoadUiClip("State_Victory_Fanfare.wav");
            so.FindProperty("defeatStingerClip").objectReferenceValue = LoadUiClip("State_Defeat_Stinger.wav");
            so.FindProperty("lockedClip").objectReferenceValue = LoadUiClip("UI_Error_Locked.wav");
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static AudioClip LoadUiClip(string fileName)
        {
            return AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Audio/UI/{fileName}");
        }

        private static void EnsureMainMenuAmbientParticles(SpriteKit kit)
        {
            var stage = GameObject.Find("PreviewCannonStage");
            if (stage == null) return;
            Transform existing = stage.transform.Find("AmbientMenuSparkles");
            if (existing != null) Object.DestroyImmediate(existing.gameObject);

            var psGo = new GameObject("AmbientMenuSparkles");
            psGo.transform.SetParent(stage.transform, false);
            psGo.transform.localPosition = new Vector3(0f, 0.35f, 0.55f);

            var ps = psGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = true;
            main.loop = true;
            main.duration = 4f;
            main.startLifetime = 3.2f;
            main.startSpeed = 0.22f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            main.maxParticles = 28;
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.45f, 0.96f, 0.65f, 0.55f), new Color(1f, 0.92f, 0.48f, 0.55f));

            var emission = ps.emission;
            emission.rateOverTime = 6f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 2.3f;

            var renderer = psGo.GetComponent<ParticleSystemRenderer>();
            Shader particleShader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (particleShader == null) particleShader = Shader.Find("Particles/Standard Unlit");
            if (particleShader != null)
            {
                const string matPath = "Assets/UI/Sprites/GlowSparkleMat.mat";
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (mat == null)
                {
                    mat = new Material(particleShader);
                    AssetDatabase.CreateAsset(mat, matPath);
                }
                else
                {
                    mat.shader = particleShader;
                }
                if (kit.RadialGlow != null)
                {
                    mat.SetTexture("_BaseMap", kit.RadialGlow.texture);
                    mat.mainTexture = kit.RadialGlow.texture;
                }
                // Configure URP Transparent mode
                mat.SetFloat("_Surface", 1f);
                mat.SetFloat("_Blend", 0f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                mat.renderQueue = 3000;
                EditorUtility.SetDirty(mat);
                renderer.sharedMaterial = mat;
            }
        }

        private static GameObject CreateOverlayPanel(string name, Transform parent, Color bgColor, bool addTransition)
        {
            var go = CreateStretchObj(name, parent);
            var img = go.AddComponent<Image>();
            img.color = bgColor;
            if (addTransition)
            {
                go.AddComponent<CanvasGroup>();
                go.AddComponent<UIPanelTransition>();
            }
            return go;
        }

        private static GameObject CreateStretchObj(string name, Transform parent, float padX = 0f, float padY = 0f)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(padX, padY);
            rt.offsetMax = new Vector2(-padX, -padY);
            return go;
        }

        private static GameObject CreateAnchoredRect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, AnchorPreset pivotPreset = AnchorPreset.Center)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = GetPivot(pivotPreset);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return go;
        }

        private static (Vector2 min, Vector2 max) GetMinMax(AnchorPreset a) => a switch
        {
            AnchorPreset.TopLeft => (new Vector2(0f, 1f), new Vector2(0f, 1f)),
            AnchorPreset.TopCenter => (new Vector2(0.5f, 1f), new Vector2(0.5f, 1f)),
            AnchorPreset.TopRight => (new Vector2(1f, 1f), new Vector2(1f, 1f)),
            AnchorPreset.BottomLeft => (new Vector2(0f, 0f), new Vector2(0f, 0f)),
            AnchorPreset.BottomCenter => (new Vector2(0.5f, 0f), new Vector2(0.5f, 0f)),
            AnchorPreset.BottomRight => (new Vector2(1f, 0f), new Vector2(1f, 0f)),
            _ => (new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f))
        };

        private static Vector2 GetPivot(AnchorPreset a) => a switch
        {
            AnchorPreset.TopLeft => new Vector2(0f, 1f),
            AnchorPreset.TopCenter => new Vector2(0.5f, 1f),
            AnchorPreset.TopRight => new Vector2(1f, 1f),
            AnchorPreset.BottomLeft => new Vector2(0f, 0f),
            AnchorPreset.BottomCenter => new Vector2(0.5f, 0f),
            AnchorPreset.BottomRight => new Vector2(1f, 0f),
            _ => new Vector2(0.5f, 0.5f)
        };

        private static void AssignArray<T>(SerializedProperty prop, T[] items) where T : Object
        {
            prop.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
        }

        private static void ClearChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) Object.DestroyImmediate(t.GetChild(i).gameObject);
        }
    }
}

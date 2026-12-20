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
            public Sprite CuteCreamPanel, CuteWhiteCard, CuteBlueBanner, CuteGoldBanner, CuteCoralBanner, CuteGreenBanner;
            public Sprite CuteGoldPill, CuteCyanPill, CuteGem, CuteGiftBox, CuteCrown, CuteBandageCrown;
            public Sprite CuteRateIcon, CutePowerIcon, CuteRestoreIcon, CuteDefenseIcon;
            public Sprite DarkBevelPanel, CardBevel, BarTrack, BarFill, RadialGlow;
            public Sprite CirclePause, CircleSettings, CircleSfx, CircleMusic, CircleShop, CircleHome;
            public Sprite IconCoin, IconLeaf, IconSkull, IconShieldBlue, IconShieldDark, StarGold, StarEmpty, CrownBroken;
            public Sprite IconPlayTriangle, IconMapFlag, IconCartWhite;
            public Sprite MuPlayGreen, MuTealGold, MuRivetsBar, MuPillTeal, MuSettingsOct, MuBackOct;
            public Sprite MuPanelShop, MuCardShopSlot, MuPanelDaily, MuCardDayCream, MuCardDay7;
            public Sprite MuTabActive, MuTabInactive, MuCrestWood;
            public Sprite MuCoinIcon, MuGemIcon, MuCastleIcon, MuCartIcon, MuRewardsTabIcon, MuUpgradesTabIcon;
            public Sprite MuStarGold, MuStarEmpty, MuCheckGreen, MuLockIcon;
            public Sprite MuIllusCoins, MuIllusGems, MuIllusChestGems, MuIllusShield, MuIllusLockedChest, MuIllusDay7Chest;
            public Sprite GrLogo, GrBgRoad;
            public Sprite GrSproutRun1, GrSproutRun2, GrSproutJump, GrSproutWave, GrSproutRun3;
            public Sprite GrGooIdle, GrGooSlide, GrGooJump, GrGooSquish, GrGooWave;
            public Sprite GrArchPortal, GrArchStone, GrArchWood, GrArchRuined;
            public Sprite GrCrystal1, GrCrystal2, GrCrystal3, GrCrystal4;
            public Sprite GrFenceWide, GrFenceMed, GrFencePost;
            public Sprite GrRock1, GrFlowerBush1, GrFlowerBush3, GrFlowerBush4;
            public Sprite GrPuddle1, GrPuddle2, GrPuddle3, GrPuddle4;
            public Sprite DefaultUiSprite;
            public TMP_FontAsset Font;
        }

        [MenuItem("EcoSwarm/UI/Build Full Custom Mobile UI (All Screens)")]
        public static string BuildAllScreens()
        {
            PlayerSettings.productName = "Goo Runners";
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
                CuteCreamPanel = LoadSprite("UI_Panel_CuteCream.png"),
                CuteWhiteCard = LoadSprite("UI_Card_CuteWhite.png"),
                CuteBlueBanner = LoadSprite("UI_Banner_CuteBlue.png"),
                CuteGoldBanner = LoadSprite("UI_Banner_CuteGold.png"),
                CuteCoralBanner = LoadSprite("UI_Banner_CuteCoral.png"),
                CuteGreenBanner = LoadSprite("UI_Banner_CuteGreen.png"),
                CuteGoldPill = LoadSprite("UI_Pill_CuteGold.png"),
                CuteCyanPill = LoadSprite("UI_Pill_CuteCyan.png"),
                CuteGem = LoadSprite("UI_Icon_CuteGem.png"),
                CuteGiftBox = LoadSprite("UI_Icon_GiftBox.png"),
                CuteCrown = LoadSprite("UI_Icon_CuteCrown.png"),
                CuteBandageCrown = LoadSprite("UI_Icon_CuteBandageCrown.png"),
                CuteRateIcon = LoadSprite("UI_Icon_CuteRate.png"),
                CutePowerIcon = LoadSprite("UI_Icon_CutePower.png"),
                CuteRestoreIcon = LoadSprite("UI_Icon_CuteRestore.png"),
                CuteDefenseIcon = LoadSprite("UI_Icon_CuteDefense.png"),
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
                MuPlayGreen = LoadSprite("MU_Btn_PlayGreen.png"),
                MuTealGold = LoadSprite("MU_Btn_TealGold.png"),
                MuRivetsBar = LoadSprite("MU_Bar_TealGoldRivets.png"),
                MuPillTeal = LoadSprite("MU_Pill_TealGold.png"),
                MuSettingsOct = LoadSprite("MU_Btn_SettingsOct.png"),
                MuBackOct = LoadSprite("MU_Btn_BackOct.png"),
                MuPanelShop = LoadSprite("MU_Panel_ShopTealFrame.png"),
                MuCardShopSlot = LoadSprite("MU_Card_ShopMintSlot.png"),
                MuPanelDaily = LoadSprite("MU_Panel_DailyGoldFrame.png"),
                MuCardDayCream = LoadSprite("MU_Card_DayCream.png"),
                MuCardDay7 = LoadSprite("MU_Card_Day7Coral.png"),
                MuTabActive = LoadSprite("MU_Tab_ActiveTeal.png"),
                MuTabInactive = LoadSprite("MU_Tab_InactiveTeal.png"),
                MuCrestWood = LoadSprite("MU_Crest_WoodenShield.png"),
                MuCoinIcon = LoadSprite("MU_Icon_Coin.png"),
                MuGemIcon = LoadSprite("MU_Icon_Gem.png"),
                MuCastleIcon = LoadSprite("MU_Icon_Castle.png"),
                MuCartIcon = LoadSprite("MU_Icon_Cart.png"),
                MuRewardsTabIcon = LoadSprite("MU_Icon_TabRewards.png"),
                MuUpgradesTabIcon = LoadSprite("MU_Icon_TabUpgrades.png"),
                MuStarGold = LoadSprite("MU_Star_Gold.png"),
                MuStarEmpty = LoadSprite("MU_Star_Empty.png"),
                MuCheckGreen = LoadSprite("MU_Icon_CheckGreen.png"),
                MuLockIcon = LoadSprite("MU_Icon_Lock.png"),
                MuIllusCoins = LoadSprite("MU_Illus_CoinsTray.png"),
                MuIllusGems = LoadSprite("MU_Illus_GemCluster.png"),
                MuIllusChestGems = LoadSprite("MU_Illus_ChestGems.png"),
                MuIllusShield = LoadSprite("MU_Illus_SludgeShield.png"),
                MuIllusLockedChest = LoadSprite("MU_Illus_LockedChest.png"),
                MuIllusDay7Chest = LoadSprite("MU_Illus_Day7Chest.png"),
                GrLogo = LoadSprite("GR_Logo_GooRunners.png"),
                GrBgRoad = LoadSprite("GR_Bg_LevelMapRoad.png"),
                GrSproutRun1 = LoadSprite("GR_Sprout_Run1.png"),
                GrSproutRun2 = LoadSprite("GR_Sprout_Run2.png"),
                GrSproutJump = LoadSprite("GR_Sprout_Jump.png"),
                GrSproutWave = LoadSprite("GR_Sprout_Wave.png"),
                GrSproutRun3 = LoadSprite("GR_Sprout_Run3.png"),
                GrGooIdle = LoadSprite("GR_Goo_Idle.png"),
                GrGooSlide = LoadSprite("GR_Goo_Slide.png"),
                GrGooJump = LoadSprite("GR_Goo_Jump.png"),
                GrGooSquish = LoadSprite("GR_Goo_Squish.png"),
                GrGooWave = LoadSprite("GR_Goo_Wave.png"),
                GrArchPortal = LoadSprite("GR_Arch_Portal.png"),
                GrArchStone = LoadSprite("GR_Arch_Stone.png"),
                GrArchWood = LoadSprite("GR_Arch_Wood.png"),
                GrArchRuined = LoadSprite("GR_Arch_Ruined.png"),
                GrCrystal1 = LoadSprite("GR_Crystal_1.png"),
                GrCrystal2 = LoadSprite("GR_Crystal_2.png"),
                GrCrystal3 = LoadSprite("GR_Crystal_3.png"),
                GrCrystal4 = LoadSprite("GR_Crystal_4.png"),
                GrFenceWide = LoadSprite("GR_Fence_Wide.png"),
                GrFenceMed = LoadSprite("GR_Fence_Med.png"),
                GrFencePost = LoadSprite("GR_Fence_Post.png"),
                GrRock1 = LoadSprite("GR_Rock_1.png"),
                GrFlowerBush1 = LoadSprite("GR_FlowerBush_1.png"),
                GrFlowerBush3 = LoadSprite("GR_FlowerBush_3.png"),
                GrFlowerBush4 = LoadSprite("GR_FlowerBush_4.png"),
                GrPuddle1 = LoadSprite("GR_Puddle_1.png"),
                GrPuddle2 = LoadSprite("GR_Puddle_2.png"),
                GrPuddle3 = LoadSprite("GR_Puddle_3.png"),
                GrPuddle4 = LoadSprite("GR_Puddle_4.png"),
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
            var hudCanvas = canvasObj.GetComponent<Canvas>();
            if (hudCanvas != null) hudCanvas.sortingOrder = 10;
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

            EnsureCuteMainMenuDiorama();

            // 1. SPLASH SCREEN
            var splash = CreateOverlayPanel("SplashPanel", safeRoot.transform, new Color(0.08f, 0.22f, 0.25f, 0.90f), addTransition: true);
            if (kit.RadialGlow != null)
            {
                var spGlow = AddSpriteIcon(splash.transform, "SplashGlow", kit.RadialGlow, new Vector2(0f, 340f), new Vector2(780f, 640f));
                spGlow.color = new Color(0.45f, 0.96f, 0.64f, 0.42f);
            }
            var splashLogo = CreateGooRunnersLogo(splash.transform, "SplashLogo", kit, new Vector2(0f, 345f), new Vector2(720f, 500f));
            splashLogo.AddComponent<UIFloatPulse>();
            if (kit.GrSproutJump != null) AddSpriteIcon(splash.transform, "SplashSprout", kit.GrSproutJump, new Vector2(-340f, 155f), new Vector2(180f, 195f)).gameObject.AddComponent<UIFloatPulse>();
            if (kit.GrGooJump != null) AddSpriteIcon(splash.transform, "SplashGoo", kit.GrGooJump, new Vector2(340f, 155f), new Vector2(195f, 175f)).gameObject.AddComponent<UIFloatPulse>();

            var splashTagBanner = CreateAnchoredRect("TagBanner", splash.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -45f), new Vector2(720f, 108f));
            var stbImg = splashTagBanner.AddComponent<Image>();
            stbImg.sprite = kit.MuRivetsBar ?? kit.CuteBlueBanner ?? kit.TealBtn;
            stbImg.type = Image.Type.Sliced;
            CreateTmp(splashTagBanner.transform, "Tagline", "SPLASH, MULTIPLY & RESTORE!", 26f, FontStyles.Bold, Color.white, kit.Font, Vector2.zero, new Vector2(620f, 60f));

            var splashBarGo = CreateAnchoredRect("SplashProgressBar", splash.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -165f), new Vector2(620f, 48f));
            var sbFrame = splashBarGo.AddComponent<Image>();
            sbFrame.sprite = kit.MuPillTeal ?? kit.GoldBar;
            sbFrame.type = Image.Type.Sliced;
            var splashProgWrap = CreateStretchObj("FillWrap", splashBarGo.transform, 14f, 11f);
            var splashProgSlider = SetupFillBar(splashProgWrap.transform, kit.BarTrack, kit.BarFill, new Color(0.06f, 0.14f, 0.16f, 0.90f), new Color(0.28f, 0.90f, 0.48f));
            splashProgSlider.maxValue = 1f;
            splashProgSlider.value = 0f;

            var splashBtn = CreateSpriteButton("SplashContinueBtn", splash.transform, kit.MuPlayGreen ?? kit.GreenBtn, "TAP TO PLAY   ", 36f, new Vector2(0f, -310f), new Vector2(540f, 150f), kit.Font, AnchorPreset.Center, UISoundKind.NavTab);
            if (kit.IconPlayTriangle != null) AddSpriteIcon(splashBtn.transform, "PlayArrow", kit.IconPlayTriangle, new Vector2(180f, 2f), new Vector2(40f, 46f));

            // 2. MAIN MENU HUB (Matches GOO RUNNERS reference — cute Sprouts & Goo Slimes on sunlit lane, zero center cannon pedestal!)
            var hub = CreateStretchObj("MainMenuPanel", safeRoot.transform);
            hub.AddComponent<CanvasGroup>();
            var hubTrans = hub.AddComponent<UIPanelTransition>();
            hubTrans.SetPlayAudio(false);

            // Cute illustrated road characters, arches, fences, crystals & puddles framing the open center path
            if (kit.GrArchWood != null) AddSpriteIcon(hub.transform, "RoadArchL", kit.GrArchWood, new Vector2(-285f, 165f), new Vector2(128f, 145f));
            if (kit.GrArchPortal != null) AddSpriteIcon(hub.transform, "RoadArchR", kit.GrArchPortal, new Vector2(285f, 165f), new Vector2(128f, 145f));
            if (kit.GrCrystal1 != null) AddSpriteIcon(hub.transform, "RoadCrystalL", kit.GrCrystal1, new Vector2(-435f, -55f), new Vector2(145f, 165f));
            if (kit.GrCrystal4 != null) AddSpriteIcon(hub.transform, "RoadCrystalR", kit.GrCrystal4, new Vector2(435f, -55f), new Vector2(135f, 155f));
            if (kit.GrFenceMed != null) AddSpriteIcon(hub.transform, "RoadFenceL", kit.GrFenceMed, new Vector2(-415f, -210f), new Vector2(170f, 125f));
            if (kit.GrFencePost != null) AddSpriteIcon(hub.transform, "RoadFenceR", kit.GrFencePost, new Vector2(445f, -210f), new Vector2(120f, 145f));
            if (kit.GrPuddle1 != null) AddSpriteIcon(hub.transform, "RoadPuddleL", kit.GrPuddle1, new Vector2(-225f, -155f), new Vector2(175f, 92f));
            if (kit.GrPuddle3 != null) AddSpriteIcon(hub.transform, "RoadPuddleR", kit.GrPuddle3, new Vector2(235f, -35f), new Vector2(165f, 88f));
            if (kit.GrPuddle2 != null) AddSpriteIcon(hub.transform, "RoadPuddleBR", kit.GrPuddle2, new Vector2(410f, -430f), new Vector2(220f, 115f));
            if (kit.GrPuddle4 != null) AddSpriteIcon(hub.transform, "RoadPuddleBL", kit.GrPuddle4, new Vector2(-415f, -830f), new Vector2(190f, 100f));

            if (kit.GrSproutRun2 != null) AddSpriteIcon(hub.transform, "LaneSproutBack", kit.GrSproutRun2, new Vector2(-135f, 175f), new Vector2(88f, 98f)).gameObject.AddComponent<UIFloatPulse>();
            if (kit.GrGooIdle != null) AddSpriteIcon(hub.transform, "LaneGooBack", kit.GrGooIdle, new Vector2(120f, 168f), new Vector2(102f, 82f)).gameObject.AddComponent<UIFloatPulse>();
            if (kit.GrSproutWave != null) AddSpriteIcon(hub.transform, "LaneSproutMid", kit.GrSproutWave, new Vector2(68f, 52f), new Vector2(122f, 136f)).gameObject.AddComponent<UIFloatPulse>();
            if (kit.GrGooSlide != null) AddSpriteIcon(hub.transform, "LaneGooMid", kit.GrGooSlide, new Vector2(-180f, 38f), new Vector2(128f, 104f)).gameObject.AddComponent<UIFloatPulse>();
            if (kit.GrSproutRun1 != null) AddSpriteIcon(hub.transform, "LaneSproutFront", kit.GrSproutRun1, new Vector2(-120f, -125f), new Vector2(154f, 172f)).gameObject.AddComponent<UIFloatPulse>();
            if (kit.GrGooWave != null) AddSpriteIcon(hub.transform, "LaneGooFront", kit.GrGooWave, new Vector2(165f, -135f), new Vector2(156f, 132f)).gameObject.AddComponent<UIFloatPulse>();

            var hubCoinGo = CreateCoinBadge(hub.transform, "CurrencyCounter", kit, AnchorPreset.TopLeft, new Vector2(24f, -26f), new Vector2(268f, 78f), out var menuEnergyTxt, out var menuEnergyCounter);
            CreateGemBadge(hub.transform, "GemCounter", kit, AnchorPreset.TopLeft, new Vector2(310f, -26f), new Vector2(226f, 78f), out var menuGemsTxt);

            var settingsCircleBtn = CreateCircleSpriteButton("SettingsCircleBtn", hub.transform,
                kit.MuSettingsOct ?? kit.CircleGearRef ?? kit.CircleSettings,
                AnchorPreset.TopRight, new Vector2(-24f, -20f), 112f, UISoundKind.NavTab);

            var titleCard = CreateGooRunnersLogo(hub.transform, "GameLogo", kit, new Vector2(0f, -118f), new Vector2(700f, 420f), AnchorPreset.TopCenter);
            titleCard.AddComponent<UIFloatPulse>();

            var stageBadge = CreateAnchoredRect("StageRibbon", hub.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -552f), new Vector2(610f, 76f), AnchorPreset.TopCenter);
            var sbImg = stageBadge.AddComponent<Image>();
            sbImg.sprite = kit.MuTealGold ?? kit.TealBtn;
            sbImg.type = Image.Type.Sliced;
            if (kit.GrFlowerBush4 != null)
            {
                AddSpriteIcon(stageBadge.transform, "LeafL", kit.GrFlowerBush4, new Vector2(-264f, 0f), new Vector2(44f, 44f));
                var rLeaf = AddSpriteIcon(stageBadge.transform, "LeafR", kit.GrFlowerBush4, new Vector2(264f, 0f), new Vector2(44f, 44f));
                rLeaf.transform.localScale = new Vector3(-1f, 1f, 1f);
            }
            var curLvlText = CreateTmp(stageBadge.transform, "CurrentStageText", "STAGE 1: GREEN MEADOW", 24f, FontStyles.Bold, Color.white, kit.Font, Vector2.zero, new Vector2(490f, 46f));

            var tierPill = CreateAnchoredRect("TierPill", hub.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -636f), new Vector2(430f, 46f), AnchorPreset.TopCenter);
            var tpImg = tierPill.AddComponent<Image>();
            tpImg.sprite = kit.BarTrack ?? kit.DefaultUiSprite;
            tpImg.type = Image.Type.Sliced;
            tpImg.color = new Color(0.08f, 0.17f, 0.21f, 0.88f);
            var tierText = CreateTmp(tierPill.transform, "CannonTierText", "Tier 1: Sprout Launcher", 20f, FontStyles.Bold, new Color(0.95f, 0.94f, 0.82f), kit.Font, Vector2.zero, new Vector2(400f, 36f));

            Button starChestBtn = null;
            Slider scSlider = null;
            TMP_Text starChestTxt = null;
            TMP_Text menuStarsTxt = null;

            Button quickPlayBtn = CreateSpriteButton("PlayMainBtn", hub.transform, kit.MuPlayGreen ?? kit.GreenBtn, "PLAY   ", 56f, new Vector2(0f, 520f), new Vector2(610f, 196f), kit.Font, AnchorPreset.BottomCenter, UISoundKind.LevelSelect);
            if (kit.IconPlayTriangle != null) AddSpriteIcon(quickPlayBtn.transform, "PlayTri", kit.IconPlayTriangle, new Vector2(142f, 2f), new Vector2(48f, 54f));
            if (kit.GrFlowerBush4 != null)
            {
                AddSpriteIcon(quickPlayBtn.transform, "PlayLeafL", kit.GrFlowerBush4, new Vector2(-240f, -44f), new Vector2(56f, 56f));
                var prLeaf = AddSpriteIcon(quickPlayBtn.transform, "PlayLeafR", kit.GrFlowerBush4, new Vector2(238f, 36f), new Vector2(46f, 46f));
                prLeaf.transform.localScale = new Vector3(-1f, 1f, 1f);
            }
            quickPlayBtn.gameObject.AddComponent<UIFloatPulse>();

            Button levelsBtn = CreateSpriteButton("LevelsBtn", hub.transform, kit.MuTealGold ?? kit.TealBtn, "     LEVELS", 30f, new Vector2(-176f, 368f), new Vector2(328f, 128f), kit.Font, AnchorPreset.BottomCenter, UISoundKind.NavTab);
            AddSpriteIcon(levelsBtn.transform, "MapIcon", kit.MuCastleIcon ?? kit.IconMapFlag, new Vector2(-98f, 2f), new Vector2(64f, 64f));

            Button shopBtn = CreateSpriteButton("ShopBtn", hub.transform, kit.MuTealGold ?? kit.AmberBtn, "     SHOP", 30f, new Vector2(176f, 368f), new Vector2(328f, 128f), kit.Font, AnchorPreset.BottomCenter, UISoundKind.NavTab);
            AddSpriteIcon(shopBtn.transform, "CartIcon", kit.MuCartIcon ?? kit.IconCartWhite, new Vector2(-96f, 2f), new Vector2(64f, 64f));

            var badgeGo = CreateAnchoredRect("ShopBadgeDot", shopBtn.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-18f, -14f), new Vector2(38f, 38f));
            var bdImg = badgeGo.AddComponent<Image>();
            bdImg.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            bdImg.color = new Color(0.22f, 0.92f, 0.36f);
            CreateTmp(badgeGo.transform, "Bang", "!", 24f, FontStyles.Bold, Color.white, kit.Font, Vector2.zero, new Vector2(34f, 34f));
            badgeGo.AddComponent<UIFloatPulse>();
            badgeGo.SetActive(false);

            Button dailyBtn = CreateSpriteButton("DailyRewardsBtn", hub.transform, kit.MuRivetsBar ?? kit.AmberBtn, "DAILY REWARDS", 31f, new Vector2(0f, 232f), new Vector2(656f, 124f), kit.Font, AnchorPreset.BottomCenter, UISoundKind.None);
            Button titanBtn = CreateSpriteButton("TitanBtn", hub.transform, kit.MuRivetsBar ?? kit.TealBtn, "TITAN", 33f, new Vector2(0f, 100f), new Vector2(656f, 124f), kit.Font, AnchorPreset.BottomCenter, UISoundKind.NavTab);

            hubTrans.SetStaggerItems(new[] { titleCard.transform, quickPlayBtn.transform, levelsBtn.transform, shopBtn.transform, dailyBtn.transform, titanBtn.transform });

            // 3. LEVEL SELECT PANEL (Matches GOO RUNNERS Winding Village Road + Portal + Sprouts & Goo Slimes!)
            var lvlPanel = CreateOverlayPanel("LevelSelectPanel", safeRoot.transform, new Color(0.50f, 0.80f, 0.94f, 1f), addTransition: true);
            var lvlTrans = lvlPanel.GetComponent<UIPanelTransition>();

            if (kit.GrBgRoad != null)
            {
                var mapBg = CreateStretchObj("LevelMapRoadBackdrop", lvlPanel.transform, -40f, -60f);
                var mbgImg = mapBg.AddComponent<Image>();
                mbgImg.sprite = kit.GrBgRoad;
                mbgImg.preserveAspect = false;
                mbgImg.raycastTarget = false;
            }

            // World decorations extracted from Desihn ele (1).png
            if (kit.GrArchPortal != null) AddSpriteIcon(lvlPanel.transform, "MapPortalArch", kit.GrArchPortal, new Vector2(-255f, 640f), new Vector2(260f, 295f));
            if (kit.GrCrystal1 != null) AddSpriteIcon(lvlPanel.transform, "MapCrystal_BL", kit.GrCrystal1, new Vector2(-415f, -790f), new Vector2(180f, 200f));
            if (kit.GrCrystal4 != null) AddSpriteIcon(lvlPanel.transform, "MapCrystal_R", kit.GrCrystal4, new Vector2(415f, 65f), new Vector2(150f, 170f));
            if (kit.GrCrystal2 != null) AddSpriteIcon(lvlPanel.transform, "MapCrystal_TL", kit.GrCrystal2, new Vector2(-420f, 560f), new Vector2(100f, 140f));
            if (kit.GrFenceWide != null) AddSpriteIcon(lvlPanel.transform, "MapFence_BL", kit.GrFenceWide, new Vector2(-245f, -735f), new Vector2(260f, 150f));
            if (kit.GrFenceMed != null) AddSpriteIcon(lvlPanel.transform, "MapFence_BR", kit.GrFenceMed, new Vector2(360f, -645f), new Vector2(210f, 150f));
            if (kit.GrFenceWide != null) AddSpriteIcon(lvlPanel.transform, "MapFence_Top", kit.GrFenceWide, new Vector2(-335f, 470f), new Vector2(195f, 108f));
            if (kit.GrPuddle1 != null) AddSpriteIcon(lvlPanel.transform, "MapPuddle_B", kit.GrPuddle1, new Vector2(10f, -920f), new Vector2(280f, 140f));
            if (kit.GrPuddle2 != null) AddSpriteIcon(lvlPanel.transform, "MapPuddle_L", kit.GrPuddle2, new Vector2(-425f, -490f), new Vector2(240f, 120f));
            if (kit.GrPuddle3 != null) AddSpriteIcon(lvlPanel.transform, "MapPuddle_Mid", kit.GrPuddle3, new Vector2(-345f, 45f), new Vector2(210f, 115f));
            if (kit.GrFlowerBush1 != null) AddSpriteIcon(lvlPanel.transform, "MapFlowers_BR", kit.GrFlowerBush1, new Vector2(230f, -595f), new Vector2(150f, 110f));
            if (kit.GrSproutRun1 != null) AddSpriteIcon(lvlPanel.transform, "MapSprout_1", kit.GrSproutRun1, new Vector2(130f, -815f), new Vector2(145f, 160f)).gameObject.AddComponent<UIFloatPulse>();
            if (kit.GrSproutWave != null) AddSpriteIcon(lvlPanel.transform, "MapSprout_2", kit.GrSproutWave, new Vector2(-195f, -355f), new Vector2(135f, 150f)).gameObject.AddComponent<UIFloatPulse>();
            if (kit.GrSproutRun2 != null) AddSpriteIcon(lvlPanel.transform, "MapSprout_3", kit.GrSproutRun2, new Vector2(145f, -95f), new Vector2(130f, 145f)).gameObject.AddComponent<UIFloatPulse>();
            if (kit.GrGooIdle != null) AddSpriteIcon(lvlPanel.transform, "MapGoo_1", kit.GrGooIdle, new Vector2(310f, -795f), new Vector2(165f, 130f)).gameObject.AddComponent<UIFloatPulse>();
            if (kit.GrGooSlide != null) AddSpriteIcon(lvlPanel.transform, "MapGoo_2", kit.GrGooSlide, new Vector2(-180f, 155f), new Vector2(145f, 115f)).gameObject.AddComponent<UIFloatPulse>();

            var lvlBackBtn = CreateCircleSpriteButton("LevelSelectBackBtn", lvlPanel.transform, kit.MuBackOct ?? kit.CircleHome, AnchorPreset.TopLeft, new Vector2(26f, -26f), 112f, UISoundKind.Back);
            CreateCoinBadge(lvlPanel.transform, "LevelCurrencyPill", kit, AnchorPreset.TopRight, new Vector2(-24f, -26f), new Vector2(256f, 74f), out var lvlEnergyTxt, out var lvlEnergyCounter);
            CreateGemBadge(lvlPanel.transform, "LevelGemPill", kit, AnchorPreset.TopRight, new Vector2(-24f, -110f), new Vector2(256f, 74f), out var lvlGemsTxt);

            var starPill = CreateAnchoredRect("TotalStarsPill", lvlPanel.transform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -196f), new Vector2(196f, 54f), AnchorPreset.TopRight);
            var spImg = starPill.AddComponent<Image>();
            spImg.sprite = kit.MuPillTeal ?? kit.TealBtn;
            spImg.type = Image.Type.Sliced;
            AddSpriteIcon(starPill.transform, "StarIcon", kit.StarGold, new Vector2(-64f, 0f), new Vector2(34f, 34f));
            var lvlTotalStarsTxt = CreateTmp(starPill.transform, "TotalStarsText", "0 / 15", 22f, FontStyles.Bold, new Color(1f, 0.92f, 0.45f), kit.Font, new Vector2(18f, 0f), new Vector2(130f, 40f));

            var levelButtons = new Button[5];
            var levelLabels = new TMP_Text[5];
            var levelBadges = new TMP_Text[5];
            var levelSubs = new TMP_Text[5];
            var levelBests = new TMP_Text[5];
            var levelStars = new Image[15];
            var levelLocks = new GameObject[5];
            var levelPlays = new GameObject[5];
            var levelCardTransforms = new Transform[5];

            Vector2[] roadOffsets =
            {
                new Vector2(0f, -610f),
                new Vector2(175f, -365f),
                new Vector2(-175f, -115f),
                new Vector2(175f, 130f),
                new Vector2(-55f, 345f)
            };

            for (int i = 0; i < 5; i++)
            {
                var cardGo = CreateAnchoredRect($"StageCard_{i + 1}", lvlPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), roadOffsets[i], new Vector2(490f, 198f));
                levelCardTransforms[i] = cardGo.transform;
                var cardImg = cardGo.AddComponent<Image>();
                cardImg.sprite = kit.MuTealGold ?? kit.TealBtn ?? kit.DefaultUiSprite;
                cardImg.type = Image.Type.Sliced;
                var lvlBtn = cardGo.AddComponent<Button>();
                var cb = lvlBtn.colors;
                cb.disabledColor = new Color(0.84f, 0.88f, 0.88f, 1f);
                lvlBtn.colors = cb;
                levelButtons[i] = lvlBtn;
                cardGo.AddComponent<UIButtonJuice>().ConfigureSound(UISoundKind.LevelSelect);

                var titleTxt = CreateTmp(cardGo.transform, "Title", $"Lv {i + 1}\nStage", 27f, FontStyles.Bold, Color.white, kit.Font, new Vector2(0f, 26f), new Vector2(410f, 82f));
                levelLabels[i] = titleTxt;
                levelBadges[i] = null;
                levelSubs[i] = null;
                levelBests[i] = null;

                for (int s = 0; s < 3; s++)
                {
                    float sx = (s - 1) * 52f - 18f;
                    levelStars[i * 3 + s] = AddSpriteIcon(cardGo.transform, $"Star_{s + 1}", kit.StarGold, new Vector2(sx, -46f), new Vector2(44f, 44f));
                }

                var lockOverlay = CreateAnchoredRect("LockOverlay", cardGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(150f, -44f), new Vector2(54f, 54f));
                var lockImg = lockOverlay.AddComponent<Image>();
                lockImg.sprite = kit.MuLockIcon ?? kit.IconShieldDark;
                lockImg.preserveAspect = true;
                lockOverlay.SetActive(false);
                levelLocks[i] = lockOverlay;

                var playTag = CreateAnchoredRect("PlayTag", cardGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(150f, -44f), new Vector2(52f, 52f));
                var ptImg = playTag.AddComponent<Image>();
                ptImg.sprite = kit.MuCheckGreen ?? kit.IconPlayTriangle;
                ptImg.preserveAspect = true;
                levelPlays[i] = playTag;
            }
            lvlTrans.SetStaggerItems(levelCardTransforms);

            // 4. SHOP & UPGRADES PANEL (Matches Assets/Menu Uis/Menu UIs (1).jpeg Coral-Rivet Teal Frame + Bottom 4-Tab Nav!)
            var shopPanel = CreateStretchObj("ShopPanel", safeRoot.transform);
            shopPanel.AddComponent<CanvasGroup>();
            var shopTrans = shopPanel.AddComponent<UIPanelTransition>();

            var shopCoinGo = CreateCoinBadge(shopPanel.transform, "ShopCurrency", kit, AnchorPreset.TopLeft, new Vector2(24f, -24f), new Vector2(256f, 74f), out var shopEnergyTxt, out var shopEnergyCounter);
            CreateGemBadge(shopPanel.transform, "ShopGemPill", kit, AnchorPreset.TopLeft, new Vector2(296f, -24f), new Vector2(218f, 74f), out var shopGemsTxt);
            var shopBackBtn = CreateCircleSpriteButton("ShopBackBtn", shopPanel.transform, kit.MuBackOct ?? kit.CircleHome, AnchorPreset.TopRight, new Vector2(-24f, -20f), 104f, UISoundKind.Back);

            var shopCrest = CreateGooRunnersLogo(shopPanel.transform, "ShopLogoCrest", kit, new Vector2(0f, -86f), new Vector2(440f, 255f), AnchorPreset.TopCenter);

            var shopFrame = CreateAnchoredRect("ShopMainFrame", shopPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -45f), new Vector2(960f, 1220f));
            var sfImg = shopFrame.AddComponent<Image>();
            sfImg.sprite = kit.MuPanelShop ?? kit.DarkBevelPanel;
            sfImg.type = Image.Type.Sliced;

            var shopHeaderBar = CreateAnchoredRect("ArmoryHeaderBanner", shopFrame.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, 4f), new Vector2(540f, 114f));
            var ahImg = shopHeaderBar.AddComponent<Image>();
            ahImg.sprite = kit.MuRivetsBar ?? kit.TealBtn;
            ahImg.type = Image.Type.Sliced;
            var shopBannerHeaderTxt = CreateTmp(shopHeaderBar.transform, "ArmoryHeader", "SHOP", 38f, FontStyles.Bold, Color.white, kit.Font, Vector2.zero, new Vector2(440f, 64f));
            if (kit.GrCrystal1 != null) AddSpriteIcon(shopFrame.transform, "ShopCrystalL", kit.GrCrystal1, new Vector2(-395f, 595f), new Vector2(95f, 110f));
            if (kit.GrSproutWave != null) AddSpriteIcon(shopFrame.transform, "ShopSproutR", kit.GrSproutWave, new Vector2(390f, 602f), new Vector2(105f, 115f));

            // 4A. PACKS GRID
            var shopPacksGrid = CreateStretchObj("ShopPacksGrid", shopFrame.transform);
            string[] packTitles = { "COIN PACKS", "GEM BUNDLES", "STARTER CRATE", "GOO SHIELD" };
            Sprite[] packArt = { kit.MuIllusCoins, kit.MuIllusGems, kit.MuIllusChestGems, kit.MuIllusShield };
            var packButtons = new Button[4];
            var packLabels = new TMP_Text[4];
            for (int i = 0; i < 4; i++)
            {
                int col = i % 2;
                int row = i / 2;
                float px = col == 0 ? -206f : 206f;
                float py = row == 0 ? 225f : -270f;
                var slotGo = CreateAnchoredRect($"PackCard_{i + 1}", shopPacksGrid.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(px, py), new Vector2(396f, 466f));
                var sImg = slotGo.AddComponent<Image>();
                sImg.sprite = kit.MuCardShopSlot ?? kit.CardBevel;
                sImg.type = Image.Type.Sliced;
                packButtons[i] = slotGo.AddComponent<Button>();
                slotGo.AddComponent<UIButtonJuice>().ConfigureSound(UISoundKind.NavTab);

                AddSpriteIcon(slotGo.transform, "PackArt", packArt[i] ?? kit.IconCoin, new Vector2(0f, 42f), new Vector2(305f, 295f));
                packLabels[i] = CreateTmp(slotGo.transform, "PackLabel", packTitles[i], 23f, FontStyles.Bold, Color.white, kit.Font, new Vector2(0f, -168f), new Vector2(290f, 52f));
            }

            // 4B. FUNCTIONAL UPGRADES GRID
            var shopUpgradesGrid = CreateStretchObj("ShopUpgradesGrid", shopFrame.transform);
            var shopTierPill = CreateAnchoredRect("ShopTierPill", shopUpgradesGrid.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -104f), new Vector2(780f, 58f));
            var stpImg = shopTierPill.AddComponent<Image>();
            stpImg.sprite = kit.MuPillTeal ?? kit.TealBtn;
            stpImg.type = Image.Type.Sliced;
            var shopEvoTxt = CreateTmp(shopTierPill.transform, "ShopEvoText", "Tier 1: Sprout Launcher  -  Total Lv 0", 23f, FontStyles.Bold, new Color(0.88f, 0.98f, 0.72f), kit.Font, Vector2.zero, new Vector2(720f, 44f));

            var upgTitle = new TMP_Text[4];
            var upgDetail = new TMP_Text[4];
            var upgSliders = new Slider[4];
            var upgCost = new TMP_Text[4];
            var upgBtns = new Button[4];
            Sprite[] upgIcons =
            {
                kit.CuteRateIcon ?? kit.UpgIconRate,
                kit.CutePowerIcon ?? kit.UpgIconStrength,
                kit.CuteRestoreIcon ?? kit.UpgIconRestore,
                kit.CuteDefenseIcon ?? kit.UpgIconDefense
            };
            Color[] barAccents =
            {
                new Color(0.26f, 0.78f, 1.00f),
                new Color(1.00f, 0.56f, 0.24f),
                new Color(0.28f, 0.88f, 0.46f),
                new Color(0.68f, 0.52f, 1.00f)
            };

            for (int i = 0; i < 4; i++)
            {
                int col = i % 2;
                int row = i / 2;
                float cx = col == 0 ? -206f : 206f;
                float cy = row == 0 ? 190f : -280f;

                var cardGo = CreateAnchoredRect($"UpgradeCard_{i + 1}", shopUpgradesGrid.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(cx, cy), new Vector2(396f, 446f));
                var cImg = cardGo.AddComponent<Image>();
                cImg.sprite = kit.MuCardShopSlot ?? kit.CardBevel;
                cImg.type = Image.Type.Sliced;

                upgTitle[i] = CreateTmp(cardGo.transform, "Title", $"UPGRADE {i + 1}", 22f, FontStyles.Bold, new Color(0.98f, 0.92f, 0.58f), kit.Font, new Vector2(0f, 168f), new Vector2(330f, 48f));
                AddSpriteIcon(cardGo.transform, "UpgIcon", upgIcons[i] ?? kit.IconCoin, new Vector2(0f, 76f), new Vector2(106f, 106f));
                upgDetail[i] = CreateTmp(cardGo.transform, "Detail", "Effect", 19f, FontStyles.Bold, Color.white, kit.Font, new Vector2(0f, -24f), new Vector2(328f, 92f));

                var progGo = CreateAnchoredRect("LevelProgress", cardGo.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -86f), new Vector2(310f, 20f));
                upgSliders[i] = SetupFillBar(progGo.transform, kit.BarTrack, kit.BarFill, new Color(0.05f, 0.14f, 0.16f), barAccents[i]);
                upgSliders[i].maxValue = 5f;

                var buyBtn = CreateSpriteButton("BuyBtn", cardGo.transform, kit.GreenBtn, "50", 26f, new Vector2(0f, 52f), new Vector2(280f, 70f), kit.Font, AnchorPreset.BottomCenter, UISoundKind.None);
                buyBtn.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.01f);
                AddSpriteIcon(buyBtn.transform, "CostCoin", kit.MuCoinIcon ?? kit.IconCoin, new Vector2(-88f, 0f), new Vector2(36f, 36f));
                upgBtns[i] = buyBtn;
                upgCost[i] = buyBtn.GetComponentInChildren<TMP_Text>();
            }
            shopUpgradesGrid.SetActive(false);
            shopTrans.SetStaggerItems(new[] { shopFrame.transform });

            var shopBurstGo = CreateStretchObj("ShopCoinBurst", shopPanel.transform);
            var shopBurst = shopBurstGo.AddComponent<UICoinBurstEffect>();
            shopBurst.ConfigureSprites(kit.MuCoinIcon ?? kit.IconCoin, kit.MuStarGold ?? kit.StarGold);

            Button CreateBottomNavTab(string name, string label, Sprite icon, float xPos, bool active)
            {
                var tabGo = CreateAnchoredRect(name, shopPanel.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(xPos, 0f), new Vector2(268f, 174f), AnchorPreset.BottomCenter);
                var tImg = tabGo.AddComponent<Image>();
                tImg.sprite = active ? (kit.MuTabActive ?? kit.TealBtn) : (kit.MuTabInactive ?? kit.TealBtn);
                tImg.type = Image.Type.Sliced;
                var btn = tabGo.AddComponent<Button>();
                tabGo.AddComponent<UIButtonJuice>().ConfigureSound(UISoundKind.NavTab);
                AddSpriteIcon(tabGo.transform, "TabIcon", icon, new Vector2(0f, 18f), new Vector2(72f, 72f));
                CreateTmp(tabGo.transform, "TabLabel", label, 22f, FontStyles.Bold, active ? Color.white : new Color(0.72f, 0.85f, 0.86f), kit.Font, new Vector2(0f, -52f), new Vector2(240f, 40f));
                return btn;
            }
            var navShopBtn = CreateBottomNavTab("NavTab_Shop", "SHOP", kit.MuCartIcon ?? kit.IconCartWhite, -404f, true);
            var navLevelsBtn = CreateBottomNavTab("NavTab_Levels", "LEVELS", kit.MuCastleIcon ?? kit.IconMapFlag, -135f, false);
            var navRewardsBtn = CreateBottomNavTab("NavTab_Rewards", "REWARDS", kit.MuRewardsTabIcon ?? kit.CuteGiftBox, 135f, false);
            var navUpgradesBtn = CreateBottomNavTab("NavTab_Upgrades", "UPGRADES", kit.MuUpgradesTabIcon ?? kit.CutePowerIcon, 404f, false);

            // 5. SETTINGS PANEL
            var settingsPanel = BuildSettingsOverlay(safeRoot.transform, kit, includeResetButton: true,
                out var masterSlider, out var musicSlider, out var sfxSlider,
                out var musicToggle, out var sfxToggle, out var vibToggle,
                out var resetBtn, out var settingsBackBtn);

            // 6. DAILY REWARDS PANEL (Matches Assets/Menu Uis/Menu UIs (5).jpeg — Chest + 7-Day Grid + CLAIM!)
            var surprisePanel = CreateOverlayPanel("SurpriseRewardPanel", safeRoot.transform, new Color(0.06f, 0.14f, 0.15f, 0.56f), addTransition: false);
            var surpriseBgCg = surprisePanel.AddComponent<CanvasGroup>();
            var dailyBackBtn = CreateCircleSpriteButton("SurpriseBackBtn", surprisePanel.transform, kit.MuBackOct ?? kit.CircleHome, AnchorPreset.TopLeft, new Vector2(26f, -26f), 110f, UISoundKind.Back);

            CreateGooRunnersLogo(surprisePanel.transform, "DailyCrest", kit, new Vector2(0f, -42f), new Vector2(490f, 285f), AnchorPreset.TopCenter);

            var scBanner = CreateAnchoredRect("SurpriseBanner", surprisePanel.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -342f), new Vector2(560f, 108f), AnchorPreset.TopCenter);
            var scBanImg = scBanner.AddComponent<Image>();
            scBanImg.sprite = kit.MuRivetsBar ?? kit.AmberBtn;
            scBanImg.type = Image.Type.Sliced;
            var surpriseHeadingTxt = CreateTmp(scBanner.transform, "SurpriseHeading", "DAILY REWARDS", 34f, FontStyles.Bold, Color.white, kit.Font, Vector2.zero, new Vector2(480f, 62f));

            var surpriseGlowImg = AddSpriteIcon(surprisePanel.transform, "SurpriseRadialGlow", kit.RadialGlow, new Vector2(0f, 285f), new Vector2(460f, 460f));
            surpriseGlowImg.color = new Color(0.55f, 0.98f, 0.64f, 0.55f);
            surpriseGlowImg.gameObject.AddComponent<UIFloatPulse>();
            if (kit.GrSproutWave != null) AddSpriteIcon(surprisePanel.transform, "DailySprout", kit.GrSproutWave, new Vector2(-285f, 240f), new Vector2(150f, 165f)).gameObject.AddComponent<UIFloatPulse>();
            if (kit.GrGooWave != null) AddSpriteIcon(surprisePanel.transform, "DailyGoo", kit.GrGooWave, new Vector2(285f, 235f), new Vector2(165f, 150f)).gameObject.AddComponent<UIFloatPulse>();

            var surpriseGiftIcon = AddSpriteIcon(surprisePanel.transform, "SurpriseGiftIcon", kit.MuIllusLockedChest ?? kit.CuteGiftBox, new Vector2(0f, 295f), new Vector2(360f, 360f));
            surpriseGiftIcon.gameObject.AddComponent<UIFloatPulse>();

            var surpriseCard = CreateAnchoredRect("DailyGridCard", surprisePanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -210f), new Vector2(972f, 680f));
            var scCardImg = surpriseCard.AddComponent<Image>();
            scCardImg.sprite = kit.MuPanelDaily ?? kit.DarkBevelPanel;
            scCardImg.type = Image.Type.Sliced;
            surpriseCard.AddComponent<CanvasGroup>();
            var scTrans = surpriseCard.AddComponent<UIPanelTransition>();
            scTrans.SetBackdrop(surpriseBgCg);
            scTrans.SetPlayAudio(true);

            var dayImages = new Image[7];
            var dayChecks = new GameObject[7];
            string[] dayTitles = { "DAY 1", "DAY 2", "DAY 3", "DAY 4", "DAY 5", "DAY 6", "DAY 7" };
            string[] dayRewards = { "+200", "+10", "+1 LEAF", "+1 ROCK", "+1 WATER", "+1 VINE", "+500\n+25" };
            Sprite[] daySprites =
            {
                kit.MuIllusCoins ?? kit.IconCoin,
                kit.MuIllusGems ?? kit.MuGemIcon,
                kit.GrSproutRun1 ?? kit.IconLeaf,
                kit.CutePowerIcon ?? kit.UpgIconStrength,
                kit.CuteRateIcon ?? kit.UpgIconRate,
                kit.CuteRestoreIcon ?? kit.UpgIconRestore,
                kit.MuIllusDay7Chest ?? kit.CuteGiftBox
            };

            for (int d = 0; d < 7; d++)
            {
                bool row1 = d < 4;
                float dx = row1 ? (-339f + d * 226f) : (d == 6 ? 255f : -260f + (d - 4) * 234f);
                float dy = row1 ? 148f : -162f;
                Vector2 sz = d == 6 ? new Vector2(262f, 290f) : new Vector2(210f, 282f);

                var dGo = CreateAnchoredRect($"DayCard_{d + 1}", surpriseCard.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(dx, dy), sz);
                dayImages[d] = dGo.AddComponent<Image>();
                dayImages[d].sprite = d == 6 ? (kit.MuCardDay7 ?? kit.CuteGoldBanner) : (kit.MuCardDayCream ?? kit.CuteWhiteCard);
                dayImages[d].type = Image.Type.Sliced;

                CreateTmp(dGo.transform, "DayNum", dayTitles[d], 21f, FontStyles.Bold, Color.white, kit.Font, new Vector2(0f, sz.y * 0.405f), new Vector2(sz.x * 0.72f, 36f));
                AddSpriteIcon(dGo.transform, "Art", daySprites[d], new Vector2(0f, 18f), d == 6 ? new Vector2(128f, 114f) : new Vector2(96f, 96f));
                var amtTxt = CreateTmp(dGo.transform, "Amt", dayRewards[d], (d >= 2 && d <= 5) ? 21f : (d == 6 ? 23f : 27f), FontStyles.Bold, d == 6 ? new Color(1f, 0.94f, 0.58f) : new Color(0.14f, 0.22f, 0.26f), kit.Font, new Vector2(0f, -86f), new Vector2(sz.x - 20f, 64f));
                if (d < 6) amtTxt.outlineWidth = 0f;

                var chk = AddSpriteIcon(dGo.transform, "ClaimedCheck", kit.MuCheckGreen ?? kit.IconPlayTriangle, new Vector2(sz.x * 0.32f, -sz.y * 0.34f), new Vector2(46f, 46f));
                chk.gameObject.SetActive(false);
                dayChecks[d] = chk.gameObject;
            }

            var dailyClaimBtn = CreateSpriteButton("SurpriseOpenBtn", surprisePanel.transform, kit.MuPlayGreen ?? kit.GreenBtn, "CLAIM", 38f, new Vector2(0f, 96f), new Vector2(460f, 136f), kit.Font, AnchorPreset.BottomCenter, UISoundKind.RewardConfirm);
            var dailyClaimTxt = dailyClaimBtn.GetComponentInChildren<TMP_Text>();
            scTrans.SetStaggerItems(new[] { surpriseGiftIcon.transform, surpriseCard.transform, dailyClaimBtn.transform });

            var menuBurstGo = CreateStretchObj("MenuCoinBurst", safeRoot.transform);
            var menuBurst = menuBurstGo.AddComponent<UICoinBurstEffect>();
            menuBurst.ConfigureSprites(kit.MuCoinIcon ?? kit.IconCoin, kit.MuStarGold ?? kit.StarGold);

            // Wire MenuManager fields
            var so = new SerializedObject(mm);
            so.FindProperty("splashPanel").objectReferenceValue = splash;
            so.FindProperty("mainMenuPanel").objectReferenceValue = hub;
            so.FindProperty("levelSelectPanel").objectReferenceValue = lvlPanel;
            so.FindProperty("shopPanel").objectReferenceValue = shopPanel;
            so.FindProperty("settingsPanel").objectReferenceValue = settingsPanel;
            so.FindProperty("surprisePanel").objectReferenceValue = surprisePanel;

            so.FindProperty("splashContinueButton").objectReferenceValue = splashBtn;
            so.FindProperty("splashProgressSlider").objectReferenceValue = splashProgSlider;
            so.FindProperty("menuEnergyText").objectReferenceValue = menuEnergyTxt;
            so.FindProperty("menuEnergyCounter").objectReferenceValue = menuEnergyCounter;
            so.FindProperty("menuGemsText").objectReferenceValue = menuGemsTxt;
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
            so.FindProperty("levelSelectGemsText").objectReferenceValue = lvlGemsTxt;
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
            so.FindProperty("shopGemsText").objectReferenceValue = shopGemsTxt;
            so.FindProperty("shopEvolutionText").objectReferenceValue = shopEvoTxt;
            so.FindProperty("shopPacksGrid").objectReferenceValue = shopPacksGrid;
            so.FindProperty("shopUpgradesGrid").objectReferenceValue = shopUpgradesGrid;
            so.FindProperty("shopBannerHeaderText").objectReferenceValue = shopBannerHeaderTxt;
            AssignArray(so.FindProperty("shopPackButtons"), packButtons);
            AssignArray(so.FindProperty("shopPackLabels"), packLabels);
            so.FindProperty("navShopTabButton").objectReferenceValue = navShopBtn;
            so.FindProperty("navLevelsTabButton").objectReferenceValue = navLevelsBtn;
            so.FindProperty("navRewardsTabButton").objectReferenceValue = navRewardsBtn;
            so.FindProperty("navUpgradesTabButton").objectReferenceValue = navUpgradesBtn;
            so.FindProperty("navShopTabImg").objectReferenceValue = navShopBtn.GetComponent<Image>();
            so.FindProperty("navUpgradesTabImg").objectReferenceValue = navUpgradesBtn.GetComponent<Image>();
            so.FindProperty("navTabActiveSprite").objectReferenceValue = kit.MuTabActive ?? kit.TealBtn;
            so.FindProperty("navTabInactiveSprite").objectReferenceValue = kit.MuTabInactive ?? kit.TealBtn;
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

            so.FindProperty("surpriseOpenButton").objectReferenceValue = null;
            so.FindProperty("surpriseCollectButton").objectReferenceValue = null;
            so.FindProperty("surpriseBackButton").objectReferenceValue = dailyBackBtn;
            so.FindProperty("surpriseHeadingText").objectReferenceValue = surpriseHeadingTxt;
            so.FindProperty("surpriseRewardText").objectReferenceValue = null;
            so.FindProperty("surpriseSubText").objectReferenceValue = null;
            so.FindProperty("surpriseGiftIcon").objectReferenceValue = surpriseGiftIcon;
            so.FindProperty("surpriseRadialGlow").objectReferenceValue = surpriseGlowImg;
            AssignArray(so.FindProperty("dailyDayCardImages"), dayImages);
            AssignArray(so.FindProperty("dailyDayChecks"), dayChecks);
            so.FindProperty("dailyClaimButton").objectReferenceValue = dailyClaimBtn;
            so.FindProperty("dailyClaimButtonText").objectReferenceValue = dailyClaimTxt;
            so.ApplyModifiedPropertiesWithoutUndo();

            EnsureCuteMainMenuDiorama();
            EnsureMainMenuAmbientParticles(kit);
            WireOrCreateUIAudioManager();

            splash.SetActive(false);
            hub.SetActive(true);
            lvlPanel.SetActive(false);
            shopPanel.SetActive(false);
            settingsPanel.SetActive(false);
            surprisePanel.SetActive(false);
            var previewStage = GameObject.Find("PreviewCannonStage");
            if (previewStage != null)
            {
                previewStage.transform.position = new Vector3(0f, 1.85f, 0f);
                previewStage.SetActive(false);
            }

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
            var hudCanvas = canvasObj.GetComponent<Canvas>();
            if (hudCanvas != null) hudCanvas.sortingOrder = 10;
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
            cpImg.sprite = kit.CuteCyanPill ?? kit.TealBtn;
            cpImg.type = Image.Type.Sliced;
            var crowdIconImg = AddSpriteIcon(crowdPill.transform, "LeafIcon", kit.IconLeaf, new Vector2(-80f, 0f), new Vector2(42f, 42f));
            var crowdTxt = CreateTmp(crowdPill.transform, "CrowdText", "0 / 120", 28f, FontStyles.Bold, Color.white, kit.Font, new Vector2(22f, 0f), new Vector2(158f, 50f));

            var patchPill = CreateAnchoredRect("RestoredPill", safeRoot.transform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -156f), new Vector2(246f, 52f), AnchorPreset.TopLeft);
            var rpImg = patchPill.AddComponent<Image>();
            rpImg.sprite = kit.CardBevel != null ? kit.CardBevel : kit.DefaultUiSprite;
            rpImg.type = Image.Type.Sliced;
            rpImg.color = new Color(0.20f, 0.80f, 0.44f, 0.96f);
            var rpOut = patchPill.AddComponent<Outline>();
            rpOut.effectColor = new Color(1f, 1f, 1f, 0.88f);
            rpOut.effectDistance = new Vector2(2f, -2f);
            AddSpriteDot(patchPill.transform, "PatchDot", new Color(0.95f, 0.98f, 0.45f), new Vector2(-90f, 0f), 20f);
            var restoredTxt = CreateTmp(patchPill.transform, "RestoredText", "PATCH 0", 22f, FontStyles.Bold, Color.white, kit.Font, new Vector2(16f, 0f), new Vector2(166f, 42f));

            // Center Level Card (Menu Uis dark-teal & gold theme + high-contrast white/mint text)
            var centerCard = CreateAnchoredRect("TopBattleCard", safeRoot.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(62f, -16f), new Vector2(540f, 174f), AnchorPreset.TopCenter);
            var ccImg = centerCard.AddComponent<Image>();
            ccImg.sprite = kit.MuPanelDaily ?? kit.CuteCreamPanel ?? kit.DarkBevelPanel ?? kit.DefaultUiSprite;
            ccImg.type = Image.Type.Sliced;
            ccImg.color = Color.white;

            var lvlTitleTxt = CreateTmp(centerCard.transform, "LevelTitleText", "Lv 1: Green Meadow", 23f, FontStyles.Bold, new Color(0.56f, 0.98f, 0.68f), kit.Font, new Vector2(-62f, 60f), new Vector2(310f, 34f));
            lvlTitleTxt.alignment = TextAlignmentOptions.Left;
            var timerTxt = CreateTmp(centerCard.transform, "TimerText", "00:00", 23f, FontStyles.Bold, new Color(1f, 0.88f, 0.44f), kit.Font, new Vector2(162f, 60f), new Vector2(105f, 34f));
            timerTxt.alignment = TextAlignmentOptions.Right;

            // Level completion progress bar
            var progObj = CreateAnchoredRect("LevelProgressBar", centerCard.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(425f, 15f));
            var lvlProgSlider = SetupFillBar(progObj.transform, kit.BarTrack, kit.BarFill, new Color(0.06f, 0.14f, 0.16f, 0.95f), new Color(0.28f, 0.92f, 0.50f));
            lvlProgSlider.maxValue = 1f;
            lvlProgSlider.value = 0f;

            // Polluter Base HP bar with Skull icon
            var enemyBarObj = CreateAnchoredRect("EnemyHpBar", centerCard.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(14f, -4f), new Vector2(396f, 32f));
            var enemyHpSlider = SetupFillBar(enemyBarObj.transform, kit.BarTrack, kit.BarFill, new Color(0.18f, 0.08f, 0.10f, 0.95f), new Color(0.96f, 0.30f, 0.40f));
            AddSpriteIcon(centerCard.transform, "SkullIcon", kit.IconSkull, new Vector2(-196f, -4f), new Vector2(42f, 42f));
            var enemyHpTxt = CreateTmp(enemyBarObj.transform, "EnemyHpText", "Base: 35/35", 20f, FontStyles.Bold, Color.white, kit.Font, Vector2.zero, new Vector2(360f, 28f));

            // Defense Line HP bar with Blue Shield icon
            var playerBarObj = CreateAnchoredRect("PlayerHpBar", centerCard.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(14f, -48f), new Vector2(396f, 32f));
            var playerHpSlider = SetupFillBar(playerBarObj.transform, kit.BarTrack, kit.BarFill, new Color(0.08f, 0.14f, 0.20f, 0.95f), new Color(0.20f, 0.72f, 0.98f));
            AddSpriteIcon(centerCard.transform, "ShieldIcon", kit.IconShieldBlue, new Vector2(-196f, -48f), new Vector2(42f, 42f));
            var playerHpTxt = CreateTmp(playerBarObj.transform, "PlayerHpText", "DEF 5/5", 20f, FontStyles.Bold, Color.white, kit.Font, Vector2.zero, new Vector2(360f, 28f));

            // Top-Right Pause Circle Button
            var pauseBtn = CreateCircleSpriteButton("PauseButton", safeRoot.transform, kit.CirclePause, AnchorPreset.TopRight, new Vector2(-24f, -20f), 94f, UISoundKind.None);

            // Boss Shield / Victory Surge Banner
            var bannerGo = CreateAnchoredRect("BossShieldBanner", safeRoot.transform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -205f), new Vector2(680f, 58f));
            var banImg = bannerGo.AddComponent<Image>();
            banImg.sprite = kit.MuRivetsBar ?? kit.CuteCoralBanner ?? kit.DefaultUiSprite;
            banImg.type = Image.Type.Sliced;
            banImg.color = Color.white;
            CreateTmp(bannerGo.transform, "BannerText", "SMOG SHIELD ACTIVE! HIT RESTORE GATES!", 23f, FontStyles.Bold, Color.white, kit.Font, Vector2.zero, new Vector2(650f, 48f));
            bannerGo.SetActive(false);

            // --- 2. BOTTOM ACTION BAR ---
            var hintGo = CreateAnchoredRect("ControlsHint", safeRoot.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 134f), new Vector2(900f, 56f));
            var hImg = hintGo.AddComponent<Image>();
            hImg.sprite = kit.MuPillTeal ?? kit.CuteWhiteCard ?? kit.DefaultUiSprite;
            hImg.type = Image.Type.Sliced;
            var hintTxt = CreateTmp(hintGo.transform, "HintText", "DRAG BOTTOM TO AIM & FIRE  |  HIT x2 & RESTORE GATES!", 20f, FontStyles.Bold, Color.white, kit.Font, Vector2.zero, new Vector2(860f, 44f));

            // Formation Toggle Button (Bottom-Left)
            var formBtn = CreateSpriteButton("FormationButton", safeRoot.transform, kit.MuTealGold ?? kit.TealBtn, "COMPACT", 26f, new Vector2(28f, 22f), new Vector2(290f, 98f), kit.Font, AnchorPreset.BottomLeft, UISoundKind.NavTab);
            var formTxt = formBtn.GetComponentInChildren<TMP_Text>();

            // Titan Supercharge Gauge (Bottom-Right)
            var champGo = CreateAnchoredRect("ChampionButton", safeRoot.transform, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-28f, 22f), new Vector2(560f, 98f), AnchorPreset.BottomRight);
            var cgImg = champGo.AddComponent<Image>();
            cgImg.sprite = kit.MuPillTeal ?? kit.GoldBar;
            cgImg.type = Image.Type.Sliced;
            var champBtn = champGo.AddComponent<Button>();
            champGo.AddComponent<UIButtonJuice>().ConfigureSound(UISoundKind.UpgradeSuccess);
            var champSliderObj = CreateStretchObj("ChampionChargeSlider", champGo.transform, 14f, 14f);
            var champSlider = SetupFillBar(champSliderObj.transform, kit.BarTrack, kit.BarFill, new Color(0.06f, 0.14f, 0.16f, 0.80f), new Color(1f, 0.82f, 0.24f));
            AddSpriteIcon(champGo.transform, "TitanStar", kit.MuStarGold ?? kit.StarGold, new Vector2(-228f, 2f), new Vector2(54f, 54f));
            var champTxt = CreateTmp(champGo.transform, "ChampionText", "TITAN 0%", 28f, FontStyles.Bold, Color.white, kit.Font, new Vector2(18f, 0f), new Vector2(450f, 64f));

            // --- 3. PAUSE PANEL ---
            var pausePanel = CreateOverlayPanel("PausePanel", safeRoot.transform, new Color(0.06f, 0.14f, 0.16f, 0.78f), addTransition: false);
            var pauseBgCg = pausePanel.AddComponent<CanvasGroup>();
            var pauseCard = CreateAnchoredRect("PauseCard", pausePanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 860f));
            var pcImg = pauseCard.AddComponent<Image>();
            pcImg.sprite = kit.MuPanelShop ?? kit.DarkBevelPanel ?? kit.DefaultUiSprite;
            pcImg.type = Image.Type.Sliced;
            pcImg.color = Color.white;
            pauseCard.AddComponent<CanvasGroup>();
            var pauseTrans = pauseCard.AddComponent<UIPanelTransition>();
            pauseTrans.SetBackdrop(pauseBgCg);
            pauseTrans.SetPlayAudio(false);

            var pauseTitleBanner = CreateAnchoredRect("PauseBanner", pauseCard.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 345f), new Vector2(560f, 118f));
            var ptbImg = pauseTitleBanner.AddComponent<Image>();
            ptbImg.sprite = kit.MuRivetsBar ?? kit.WoodFrame ?? kit.DarkBevelPanel;
            ptbImg.type = Image.Type.Sliced;
            CreateTmp(pauseTitleBanner.transform, "PauseTitle", "GAME PAUSED", 34f, FontStyles.Bold, Color.white, kit.Font, Vector2.zero, new Vector2(460f, 70f));

            var resumeBtn = CreateSpriteButton("ResumeButton", pauseCard.transform, kit.MuPlayGreen ?? kit.GreenBtn, "RESUME", 36f, new Vector2(0f, 155f), new Vector2(510f, 130f), kit.Font, AnchorPreset.Center, UISoundKind.None);
            var pauseRestartBtn = CreateSpriteButton("PauseRestartButton", pauseCard.transform, kit.MuTealGold ?? kit.TealBtn, "RESTART", 34f, new Vector2(0f, 10f), new Vector2(510f, 120f), kit.Font);
            var pauseSettingsBtn = CreateSpriteButton("PauseSettingsButton", pauseCard.transform, kit.MuTealGold ?? kit.AmberBtn, "   SETTINGS", 30f, new Vector2(0f, -135f), new Vector2(510f, 120f), kit.Font, AnchorPreset.Center, UISoundKind.NavTab);
            AddSpriteIcon(pauseSettingsBtn.transform, "GearIcon", kit.CircleSettings, new Vector2(-175f, 0f), new Vector2(62f, 62f));
            var pauseMenuBtn = CreateSpriteButton("PauseMenuButton", pauseCard.transform, kit.MuTealGold ?? kit.TealBtn, "   MAIN MENU", 30f, new Vector2(0f, -280f), new Vector2(510f, 120f), kit.Font, AnchorPreset.Center, UISoundKind.Back);
            AddSpriteIcon(pauseMenuBtn.transform, "HomeIcon", kit.CircleHome, new Vector2(-175f, 0f), new Vector2(62f, 62f));
            pauseTrans.SetStaggerItems(new[] { resumeBtn.transform, pauseRestartBtn.transform, pauseSettingsBtn.transform, pauseMenuBtn.transform });

            // --- 4. INLINE SETTINGS PANEL ---
            var settingsPanel = BuildSettingsOverlay(safeRoot.transform, kit, includeResetButton: false,
                out var masterSlider, out var musicSlider, out var sfxSlider,
                out var musicToggle, out var sfxToggle, out var vibToggle,
                out _, out var settingsBackBtn);

            // --- 5. VICTORY & DEFEAT RESULT PANEL ---
            var resultPanel = CreateOverlayPanel("ResultPanel", safeRoot.transform, new Color(0.06f, 0.14f, 0.16f, 0.78f), addTransition: false);
            var resultBgCg = resultPanel.AddComponent<CanvasGroup>();

            // 5A. VICTORY CARD (Matching Menu Uis dark-teal coral-rivet style!)
            var victoryCard = CreateAnchoredRect("VictoryCard", resultPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 1080f));
            if (kit.RadialGlow != null)
            {
                var glowImg = AddSpriteIcon(victoryCard.transform, "VictoryRadialGlow", kit.RadialGlow, new Vector2(0f, 275f), new Vector2(560f, 560f));
                glowImg.color = new Color(1f, 0.90f, 0.36f, 0.78f);
                glowImg.gameObject.AddComponent<UIFloatPulse>();
            }
            var vcImg = victoryCard.AddComponent<Image>();
            vcImg.sprite = kit.MuPanelShop ?? kit.VictoryFrame;
            vcImg.type = Image.Type.Sliced;
            vcImg.color = Color.white;
            victoryCard.AddComponent<CanvasGroup>();
            var vcTrans = victoryCard.AddComponent<UIPanelTransition>();
            vcTrans.SetBackdrop(resultBgCg);
            vcTrans.SetPlayAudio(false);

            var vicBanner = CreateAnchoredRect("VictoryBanner", victoryCard.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 455f), new Vector2(620f, 128f));
            var vbImg = vicBanner.AddComponent<Image>();
            vbImg.sprite = kit.MuRivetsBar ?? kit.AmberBtn;
            vbImg.type = Image.Type.Sliced;
            CreateTmp(vicBanner.transform, "VictoryBannerLabel", "VICTORY!", 44f, FontStyles.Bold, new Color(1f, 0.92f, 0.44f), kit.Font, Vector2.zero, new Vector2(500f, 76f));
            AddSpriteIcon(vicBanner.transform, "VictoryCrown", kit.CuteCrown ?? kit.StarGold, new Vector2(0f, 84f), new Vector2(126f, 106f)).gameObject.AddComponent<UIFloatPulse>();
            if (kit.GrSproutJump != null) AddSpriteIcon(victoryCard.transform, "VicSprout", kit.GrSproutJump, new Vector2(-310f, 210f), new Vector2(130f, 145f)).gameObject.AddComponent<UIFloatPulse>();
            if (kit.GrCrystal1 != null) AddSpriteIcon(victoryCard.transform, "VicCrystal", kit.GrCrystal1, new Vector2(315f, 200f), new Vector2(115f, 130f));

            var victoryStars = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                float sx = (i - 1) * 168f;
                float sy = i == 1 ? 305f : 275f;
                float size = i == 1 ? 156f : 132f;
                victoryStars[i] = AddSpriteIcon(victoryCard.transform, $"Star_{i + 1}", kit.MuStarGold ?? kit.StarGold, new Vector2(sx, sy), new Vector2(size, size));
            }
            var resTitleTxt = CreateTmp(victoryCard.transform, "VictoryHeading", "ZONE RESTORED!", 34f, FontStyles.Bold, new Color(0.42f, 0.96f, 0.58f), kit.Font, new Vector2(0f, 155f), new Vector2(700f, 56f));

            var vicRewBox = CreateAnchoredRect("VictoryRewardBox", victoryCard.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 14f), new Vector2(720f, 206f));
            var vrbImg = vicRewBox.AddComponent<Image>();
            vrbImg.sprite = kit.CuteWhiteCard ?? kit.CardBevel ?? kit.DefaultUiSprite;
            vrbImg.type = Image.Type.Sliced;

            var rewardCoinIcon = AddSpriteIcon(vicRewBox.transform, "RewardCoin", kit.MuCoinIcon ?? kit.IconCoin, new Vector2(-175f, 44f), new Vector2(76f, 76f));
            AddSpriteIcon(vicRewBox.transform, "RewardLeaf", kit.MuGemIcon ?? kit.IconLeaf, new Vector2(185f, 44f), new Vector2(68f, 68f));
            var rewTxt = CreateTmp(vicRewBox.transform, "RewardCounterText", "+0 COINS", 36f, FontStyles.Bold, new Color(0.76f, 0.36f, 0.02f), kit.Font, new Vector2(8f, 44f), new Vector2(360f, 68f));
            rewTxt.outlineWidth = 0f;
            var victoryRewardCounter = rewTxt.gameObject.AddComponent<UIAnimatedCounter>();
            victoryRewardCounter.SetIconToPunch(rewardCoinIcon.rectTransform);

            var resStarsTxt = CreateTmp(vicRewBox.transform, "ResultStarsText", "EARNED: 3 / 3 STARS", 22f, FontStyles.Bold, new Color(0.10f, 0.24f, 0.34f), kit.Font, new Vector2(0f, -14f), new Vector2(660f, 38f));
            resStarsTxt.outlineWidth = 0f;
            var resStatsTxt = CreateTmp(vicRewBox.transform, "ResultStatsText", "Run Energy: +0", 21f, FontStyles.Bold, new Color(0.22f, 0.34f, 0.40f), kit.Font, new Vector2(0f, -58f), new Vector2(660f, 68f));
            resStatsTxt.outlineWidth = 0f;

            var watchAdBtn = CreateSpriteButton("WatchAdBtn", victoryCard.transform, kit.MuTealGold ?? kit.AmberBtn, "WATCH AD FOR 2x COINS (3s)", 24f, new Vector2(0f, -162f), new Vector2(580f, 88f), kit.Font, AnchorPreset.Center, UISoundKind.NavTab);
            var nextLvlBtn = CreateSpriteButton("NextLevelBtn", victoryCard.transform, kit.MuPlayGreen ?? kit.GreenBtn, "CONTINUE", 34f, new Vector2(158f, -278f), new Vector2(320f, 118f), kit.Font, AnchorPreset.Center, UISoundKind.LevelSelect);
            var replayBtn = CreateSpriteButton("ReplayBtn", victoryCard.transform, kit.MuTealGold ?? kit.TealBtn, "REPLAY", 30f, new Vector2(-158f, -278f), new Vector2(285f, 112f), kit.Font, AnchorPreset.Center, UISoundKind.ButtonClick);
            var vicShopBtn = CreateCircleSpriteButton("VictoryShopBtn", victoryCard.transform, kit.CircleShop, AnchorPreset.Center, new Vector2(-84f, -405f), 88f, UISoundKind.NavTab);
            var vicMenuBtn = CreateCircleSpriteButton("VictoryMenuBtn", victoryCard.transform, kit.CircleHome, AnchorPreset.Center, new Vector2(84f, -405f), 88f, UISoundKind.Back);
            vcTrans.SetStaggerItems(new[] { resTitleTxt.transform, rewTxt.transform, watchAdBtn.transform, replayBtn.transform, nextLvlBtn.transform });

            var victoryBurstOverlay = CreateStretchObj("VictoryCoinBurstOverlay", safeRoot.transform);
            var victoryBurst = victoryBurstOverlay.AddComponent<UICoinBurstEffect>();
            victoryBurst.ConfigureSprites(kit.MuCoinIcon ?? kit.IconCoin, kit.MuStarGold ?? kit.StarGold);

            // 5B. DEFEAT CARD
            var defeatCard = CreateAnchoredRect("DefeatCard", resultPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820f, 840f));
            var dcImg = defeatCard.AddComponent<Image>();
            dcImg.sprite = kit.MuPanelDaily ?? kit.DefeatFrame;
            dcImg.type = Image.Type.Sliced;
            dcImg.color = Color.white;
            defeatCard.AddComponent<CanvasGroup>();
            var dcTrans = defeatCard.AddComponent<UIPanelTransition>();
            dcTrans.SetBackdrop(resultBgCg);
            dcTrans.SetPlayAudio(false);

            var defBanner = CreateAnchoredRect("DefeatBanner", defeatCard.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 342f), new Vector2(580f, 122f));
            var dbImg = defBanner.AddComponent<Image>();
            dbImg.sprite = kit.MuRivetsBar ?? kit.AmberBtn;
            dbImg.type = Image.Type.Sliced;
            CreateTmp(defBanner.transform, "DefeatHeading", "TRY AGAIN!", 40f, FontStyles.Bold, new Color(1f, 0.62f, 0.58f), kit.Font, Vector2.zero, new Vector2(480f, 70f));

            AddSpriteIcon(defeatCard.transform, "BrokenCrown", kit.CuteBandageCrown ?? kit.CrownBroken, new Vector2(-75f, 165f), new Vector2(205f, 172f)).gameObject.AddComponent<UIFloatPulse>();
            if (kit.GrGooSquish != null) AddSpriteIcon(defeatCard.transform, "DefGooSquish", kit.GrGooSquish, new Vector2(135f, 152f), new Vector2(170f, 132f)).gameObject.AddComponent<UIFloatPulse>();
            var defTipBox = CreateAnchoredRect("DefeatTipBox", defeatCard.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -10f), new Vector2(680f, 132f));
            var dtbImg = defTipBox.AddComponent<Image>();
            dtbImg.sprite = kit.CuteWhiteCard ?? kit.CardBevel ?? kit.DefaultUiSprite;
            dtbImg.type = Image.Type.Sliced;
            var defeatStatsTxt = CreateTmp(defTipBox.transform, "DefeatStatsText", "Almost had 'em! Upgrade Cannon or aim for x2 gates!", 23f, FontStyles.Bold, new Color(0.14f, 0.24f, 0.30f), kit.Font, Vector2.zero, new Vector2(620f, 108f));
            defeatStatsTxt.outlineWidth = 0f;

            var defReviveBtn = CreateSpriteButton("DefeatReviveBtn", defeatCard.transform, kit.MuPlayGreen ?? kit.GreenBtn, "REVIVE", 34f, new Vector2(0f, -142f), new Vector2(420f, 108f), kit.Font, AnchorPreset.Center, UISoundKind.LevelSelect);
            var defRetryBtn = CreateSpriteButton("DefeatRetryBtn", defeatCard.transform, kit.MuTealGold ?? kit.AmberBtn, "RESTART", 30f, new Vector2(-158f, -268f), new Vector2(300f, 108f), kit.Font, AnchorPreset.Center, UISoundKind.ButtonClick);
            var defMenuBtn = CreateSpriteButton("DefeatMenuBtn", defeatCard.transform, kit.MuTealGold ?? kit.TealBtn, "MAIN MENU", 28f, new Vector2(158f, -268f), new Vector2(300f, 108f), kit.Font, AnchorPreset.Center, UISoundKind.Back);
            dcTrans.SetStaggerItems(new[] { defReviveBtn.transform, defRetryBtn.transform, defMenuBtn.transform });

            // 6. MOCK 3s AD OVERLAY
            var mockAdPanel = CreateOverlayPanel("MockAdPanel", safeRoot.transform, new Color(0.06f, 0.14f, 0.16f, 0.84f), addTransition: true);
            var adCard = CreateAnchoredRect("AdCard", mockAdPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(780f, 440f));
            var acImg = adCard.AddComponent<Image>();
            acImg.sprite = kit.MuPanelDaily ?? kit.DarkBevelPanel ?? kit.DefaultUiSprite;
            acImg.type = Image.Type.Sliced;
            acImg.color = Color.white;
            var adTxt = CreateTmp(adCard.transform, "MockAdTimerText", "ECO PARTNER MESSAGE\n2x Energy Reward in 3s...", 30f, FontStyles.Bold, new Color(1f, 0.90f, 0.42f), kit.Font, new Vector2(0f, 55f), new Vector2(700f, 160f));
            var adCloseBtn = CreateSpriteButton("MockAdCloseBtn", adCard.transform, kit.MuTealGold ?? kit.TealBtn, "CANCEL", 28f, new Vector2(0f, -125f), new Vector2(320f, 94f), kit.Font, AnchorPreset.Center, UISoundKind.Back);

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
            so.FindProperty("defeatReviveButton").objectReferenceValue = defReviveBtn;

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
            var panel = CreateOverlayPanel("SettingsPanel", parent, new Color(0.06f, 0.14f, 0.16f, 0.78f), addTransition: false);
            var bgCg = panel.AddComponent<CanvasGroup>();
            var card = CreateAnchoredRect("SettingsCard", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(860f, 1080f));
            var cImg = card.AddComponent<Image>();
            cImg.sprite = kit.MuPanelDaily ?? kit.CuteCreamPanel ?? kit.DarkBevelPanel;
            cImg.type = Image.Type.Sliced;
            cImg.color = Color.white;
            card.AddComponent<CanvasGroup>();
            var cardTrans = card.AddComponent<UIPanelTransition>();
            cardTrans.SetBackdrop(bgCg);
            cardTrans.SetPlayAudio(true);

            var titleBanner = CreateAnchoredRect("TitleBanner", card.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 452f), new Vector2(580f, 118f));
            var tbImg = titleBanner.AddComponent<Image>();
            tbImg.sprite = kit.MuRivetsBar ?? kit.WoodFrame ?? kit.DarkBevelPanel;
            tbImg.type = Image.Type.Sliced;
            CreateTmp(titleBanner.transform, "Title", "SETTINGS", 38f, FontStyles.Bold, Color.white, kit.Font, Vector2.zero, new Vector2(440f, 70f));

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
                backBtn = CreateSpriteButton("SettingsBackBtn", card.transform, kit.MuTealGold ?? kit.TealBtn, "BACK", 32f, new Vector2(175f, -425f), new Vector2(320f, 108f), kit.Font, AnchorPreset.Center, UISoundKind.Back);
            }
            else
            {
                backBtn = CreateSpriteButton("SettingsBackBtn", card.transform, kit.MuTealGold ?? kit.TealBtn, "BACK", 34f, new Vector2(0f, -425f), new Vector2(400f, 108f), kit.Font, AnchorPreset.Center, UISoundKind.Back);
            }

            return panel;
        }

        private static Slider CreateLabeledSlider(Transform parent, string name, string label, Vector2 pos, SpriteKit kit)
        {
            var row = CreateAnchoredRect(name + "_Row", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(740f, 96f));
            var txt = CreateTmp(row.transform, "Label", label, 26f, FontStyles.Bold, new Color(0.86f, 0.96f, 0.88f), kit.Font, new Vector2(0f, 26f), new Vector2(720f, 36f));
            txt.alignment = TextAlignmentOptions.Left;

            var sObj = CreateAnchoredRect(name, row.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(720f, 34f));
            var slider = SetupFillBar(sObj.transform, kit.BarTrack, kit.BarFill, new Color(0.06f, 0.14f, 0.16f), new Color(0.28f, 0.88f, 0.46f));
            slider.minValue = 0.001f;
            slider.maxValue = 1f;
            slider.interactable = true;

            var handleArea = CreateStretchObj("Handle Slide Area", sObj.transform, 10f, 0f);
            var handleObj = CreateAnchoredRect("Handle", handleArea.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(44f, 44f));
            var hImg = handleObj.AddComponent<Image>();
            hImg.sprite = kit.MuCoinIcon ?? kit.IconCoin ?? kit.DefaultUiSprite;
            hImg.preserveAspect = true;
            hImg.color = Color.white;
            slider.handleRect = handleObj.GetComponent<RectTransform>();
            return slider;
        }

        private static Toggle CreateLabeledToggle(Transform parent, string name, string label, Sprite iconSprite, Vector2 pos, SpriteKit kit)
        {
            var row = CreateAnchoredRect(name + "_Row", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, new Vector2(740f, 84f));
            var bg = row.AddComponent<Image>();
            bg.sprite = kit.MuPillTeal ?? kit.CardBevel ?? kit.DefaultUiSprite;
            bg.type = Image.Type.Sliced;
            bg.color = Color.white;

            AddSpriteIcon(row.transform, "Icon", iconSprite, new Vector2(-315f, 0f), new Vector2(56f, 56f));
            var txt = CreateTmp(row.transform, "Label", label, 26f, FontStyles.Bold, Color.white, kit.Font, new Vector2(-45f, 0f), new Vector2(430f, 60f));
            txt.alignment = TextAlignmentOptions.Left;

            var togObj = CreateAnchoredRect(name, row.transform, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-95f, 0f), new Vector2(140f, 56f));
            var toggle = togObj.AddComponent<Toggle>();
            var tBg = togObj.AddComponent<Image>();
            tBg.sprite = kit.BarTrack != null ? kit.BarTrack : kit.DefaultUiSprite;
            tBg.type = Image.Type.Sliced;
            tBg.color = new Color(0.24f, 0.30f, 0.34f);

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
            img.sprite = kit.MuPillTeal ?? kit.CuteGoldPill ?? kit.AmberBtn;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            var coinImg = AddSpriteIcon(go.transform, "CoinIcon", kit.MuCoinIcon ?? kit.IconCoin, new Vector2(-size.x * 0.33f, 0f), new Vector2(size.y * 0.78f, size.y * 0.78f));
            countText = CreateTmp(go.transform, "AmountText", "0", 30f, FontStyles.Bold, Color.white, kit.Font, new Vector2(22f, 0f), new Vector2(size.x * 0.62f, size.y * 0.82f));
            counter = countText.gameObject.AddComponent<UIAnimatedCounter>();
            counter.SetIconToPunch(coinImg.rectTransform);
            return go;
        }

        private static GameObject CreateGemBadge(Transform parent, string name, SpriteKit kit, AnchorPreset anchor, Vector2 pos, Vector2 size, out TMP_Text countText)
        {
            var go = CreateAnchoredRect(name, parent, GetMinMax(anchor).min, GetMinMax(anchor).max, pos, size);
            var rt = go.GetComponent<RectTransform>();
            rt.pivot = GetPivot(anchor);
            var img = go.AddComponent<Image>();
            img.sprite = kit.MuPillTeal ?? kit.CuteCyanPill ?? kit.TealBtn;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
            AddSpriteIcon(go.transform, "GemIcon", kit.MuGemIcon ?? kit.CuteGem, new Vector2(-size.x * 0.32f, 0f), new Vector2(size.y * 0.72f, size.y * 0.72f));
            countText = CreateTmp(go.transform, "GemText", "0", 30f, FontStyles.Bold, Color.white, kit.Font, new Vector2(20f, 0f), new Vector2(size.x * 0.58f, size.y * 0.82f));
            return go;
        }

        private static GameObject CreateGooRunnersLogo(Transform parent, string name, SpriteKit kit, Vector2 pos, Vector2 size, AnchorPreset anchor = AnchorPreset.Center)
        {
            var (min, max) = GetMinMax(anchor);
            var go = CreateAnchoredRect(name, parent, min, max, pos, size, anchor);
            if (kit.GrLogo != null)
            {
                var img = go.AddComponent<Image>();
                img.sprite = kit.GrLogo;
                img.preserveAspect = true;
                img.raycastTarget = false;
            }
            else
            {
                CreateSwarmKingdomLogoText(go.transform, kit.Font, size.y * 0.14f, Vector2.zero);
            }
            return go;
        }

        private static void CreateSwarmKingdomLogoText(Transform parent, TMP_FontAsset font, float size, Vector2 pos)
        {
            var topWord = CreateTmp(parent, "LogoLine1", "GOO", size, FontStyles.Bold, new Color(0.32f, 0.94f, 0.62f), font, pos + new Vector2(0f, size * 0.44f), new Vector2(560f, size * 1.25f));
            topWord.outlineWidth = 0.28f;
            topWord.outlineColor = new Color32(18, 52, 34, 255);

            var botWord = CreateTmp(parent, "LogoLine2", "RUNNERS", size * 0.92f, FontStyles.Bold, new Color(0.76f, 0.52f, 1.00f), font, pos - new Vector2(0f, size * 0.44f), new Vector2(600f, size * 1.25f));
            botWord.outlineWidth = 0.28f;
            botWord.outlineColor = new Color32(42, 16, 68, 255);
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

        private static void EnsureCuteMainMenuDiorama()
        {
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.49f, 0.80f, 0.98f, 1f);
            }
            var sun = Object.FindFirstObjectByType<Light>();
            if (sun != null)
            {
                sun.color = new Color(1f, 0.97f, 0.90f);
                sun.intensity = 1.28f;
            }
            RenderSettings.ambientLight = new Color(0.78f, 0.88f, 0.98f);

            var old = GameObject.Find("CuteMenuDiorama");
            if (old != null) Object.DestroyImmediate(old);

            var root = new GameObject("CuteMenuDiorama");
            Material grassMat = LowPolyEnvFactory.EnsureLitMaterial("Assets/Materials/MainMenu/MenuGrass.mat", new Color(0.42f, 0.80f, 0.34f), 0.15f);
            Material mintTreeMat = LowPolyEnvFactory.EnsureLitMaterial("Assets/Materials/MainMenu/MenuTreeMint.mat", new Color(0.28f, 0.76f, 0.42f), 0.15f);
            Material trunkMat = LowPolyEnvFactory.EnsureLitMaterial("Assets/Materials/MainMenu/MenuTrunk.mat", new Color(0.60f, 0.40f, 0.24f), 0.1f);
            Material stoneMat = LowPolyEnvFactory.EnsureLitMaterial("Assets/Materials/MainMenu/MenuTowerStone.mat", new Color(0.95f, 0.90f, 0.80f), 0.15f);
            Material roofMat = LowPolyEnvFactory.EnsureLitMaterial("Assets/Materials/MainMenu/MenuTowerRoof.mat", new Color(0.94f, 0.46f, 0.32f), 0.2f);
            Material hillMat = LowPolyEnvFactory.EnsureLitMaterial("Assets/Materials/MainMenu/MenuHill.mat", new Color(0.46f, 0.78f, 0.46f), 0.1f);
            Material cloudMat = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Standard"));
            cloudMat.color = new Color(0.99f, 0.99f, 1f, 1f);
            if (cloudMat.HasProperty("_BaseColor")) cloudMat.SetColor("_BaseColor", new Color(0.99f, 0.99f, 1f, 1f));
            AssetDatabase.DeleteAsset("Assets/Materials/MainMenu/MenuCloud.mat");
            AssetDatabase.CreateAsset(cloudMat, "Assets/Materials/MainMenu/MenuCloud.mat");
            Material pathMat = LowPolyEnvFactory.EnsureLitMaterial("Assets/Materials/MainMenu/MenuPath.mat", new Color(0.86f, 0.76f, 0.56f), 0.1f);
            Material wallTrimMat = LowPolyEnvFactory.EnsureLitMaterial("Assets/Materials/MainMenu/MenuWallTrim.mat", new Color(0.64f, 0.42f, 0.24f), 0.1f);
            Material factoryMat = LowPolyEnvFactory.EnsureLitMaterial("Assets/Materials/MainMenu/MenuFactory.mat", new Color(0.24f, 0.26f, 0.32f), 0.2f);
            Material goldMat = LowPolyEnvFactory.EnsureLitMaterial("Assets/Materials/MainMenu/MenuGoldTrim.mat", new Color(0.96f, 0.80f, 0.24f), 0.3f);

            Mesh crownMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Environments/Meshes/GreenValley/LP_Crown.asset");
            Mesh coneMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Environments/Meshes/GreenValley/LP_Cone7.asset");
            Mesh hillMesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Environments/Meshes/GreenValley/LP_Mountain.asset");

            // Lush meadow base below cannon preview
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ground.name = "MeadowBase";
            ground.transform.SetParent(root.transform, false);
            ground.transform.position = new Vector3(0f, -0.35f, 5.5f);
            ground.transform.localScale = new Vector3(28f, 0.5f, 24f);
            ground.GetComponent<Renderer>().sharedMaterial = grassMat;

            var road = GameObject.CreatePrimitive(PrimitiveType.Cube);
            road.name = "CobblePath";
            road.transform.SetParent(root.transform, false);
            road.transform.position = new Vector3(0f, 0.16f, 4.5f);
            road.transform.localScale = new Vector3(3.4f, 0.06f, 15f);
            road.GetComponent<Renderer>().sharedMaterial = pathMat;

            // Road stone/wood fences framing the lane (matches Menu UIs village road)
            for (int side = -1; side <= 1; side += 2)
            {
                var curb = GameObject.CreatePrimitive(PrimitiveType.Cube);
                curb.name = side < 0 ? "RoadCurbL" : "RoadCurbR";
                curb.transform.SetParent(root.transform, false);
                curb.transform.position = new Vector3(side * 1.85f, 0.26f, 4.8f);
                curb.transform.localScale = new Vector3(0.24f, 0.24f, 14.5f);
                curb.GetComponent<Renderer>().sharedMaterial = wallTrimMat;
            }

            // Cute Portal Gate at far road horizon instead of factory chimneys
            var fac = new GameObject("DistantPortalGate");
            fac.transform.SetParent(root.transform, false);
            fac.transform.position = new Vector3(0f, 0.18f, 12.2f);
            for (int side = -1; side <= 1; side += 2)
            {
                var p = GameObject.CreatePrimitive(PrimitiveType.Cube);
                p.transform.SetParent(fac.transform, false);
                p.transform.localPosition = new Vector3(side * 0.95f, 0.95f, 0f);
                p.transform.localScale = new Vector3(0.45f, 1.9f, 0.45f);
                p.GetComponent<Renderer>().sharedMaterial = wallTrimMat;
            }
            var lintel = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lintel.transform.SetParent(fac.transform, false);
            lintel.transform.localPosition = new Vector3(0f, 1.95f, 0f);
            lintel.transform.localScale = new Vector3(2.4f, 0.45f, 0.50f);
            lintel.GetComponent<Renderer>().sharedMaterial = goldMat;

            // Cute flanking cottages along both sides of the road
            float[] towerXs = { -3.8f, 3.8f, -4.6f, 4.6f };
            float[] towerZs = { 4.8f, 4.8f, 8.6f, 8.6f };
            for (int i = 0; i < towerXs.Length; i++)
            {
                var tRoot = new GameObject($"CuteCottage_{i + 1}");
                tRoot.transform.SetParent(root.transform, false);
                tRoot.transform.position = new Vector3(towerXs[i], 0.15f, towerZs[i]);

                var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                body.transform.SetParent(tRoot.transform, false);
                body.transform.localPosition = new Vector3(0f, 0.95f, 0f);
                body.transform.localScale = new Vector3(1.85f, 1.9f, 1.85f);
                body.GetComponent<Renderer>().sharedMaterial = stoneMat;

                var roof = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                roof.transform.SetParent(tRoot.transform, false);
                if (coneMesh != null) roof.GetComponent<MeshFilter>().sharedMesh = coneMesh;
                roof.transform.localPosition = new Vector3(0f, 2.35f, 0f);
                roof.transform.localScale = new Vector3(2.45f, 1.55f, 2.45f);
                roof.GetComponent<Renderer>().sharedMaterial = roofMat;
            }

            // Puffy trees framing sides
            Vector3[] treePos =
            {
                new Vector3(-3.1f, 0.15f, 3.8f), new Vector3(3.1f, 0.15f, 4.1f),
                new Vector3(-5.6f, 0.15f, 5.4f), new Vector3(5.6f, 0.15f, 5.5f),
                new Vector3(-2.6f, 0.15f, 8.8f), new Vector3(2.6f, 0.15f, 9.0f)
            };
            for (int i = 0; i < treePos.Length; i++)
            {
                var tree = new GameObject($"CuteTree_{i + 1}");
                tree.transform.SetParent(root.transform, false);
                tree.transform.position = treePos[i];

                var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                trunk.transform.SetParent(tree.transform, false);
                trunk.transform.localPosition = new Vector3(0f, 0.65f, 0f);
                trunk.transform.localScale = new Vector3(0.32f, 0.65f, 0.32f);
                trunk.GetComponent<Renderer>().sharedMaterial = trunkMat;

                var foliage = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                foliage.transform.SetParent(tree.transform, false);
                if (crownMesh != null) foliage.GetComponent<MeshFilter>().sharedMesh = crownMesh;
                foliage.transform.localPosition = new Vector3(0f, 1.65f, 0f);
                foliage.transform.localScale = new Vector3(1.55f, 1.45f, 1.55f);
                foliage.GetComponent<Renderer>().sharedMaterial = mintTreeMat;
            }

            // Soft rolling pastel hills & low-poly sky clouds
            Vector3[] hillPos = { new Vector3(-7.5f, 0.1f, 13.5f), new Vector3(0f, 0.1f, 15.2f), new Vector3(7.5f, 0.1f, 13.5f) };
            for (int i = 0; i < hillPos.Length; i++)
            {
                var hill = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                hill.name = $"SoftHill_{i + 1}";
                hill.transform.SetParent(root.transform, false);
                if (hillMesh != null) hill.GetComponent<MeshFilter>().sharedMesh = hillMesh;
                hill.transform.position = hillPos[i];
                hill.transform.localScale = new Vector3(6.5f, 3.8f, 4.5f);
                hill.GetComponent<Renderer>().sharedMaterial = hillMat;
            }

            Vector3[] cloudPos = { new Vector3(-4.5f, 6.2f, 13.5f), new Vector3(4.3f, 6.6f, 14.5f), new Vector3(0.1f, 7.2f, 16.5f) };
            for (int i = 0; i < cloudPos.Length; i++)
            {
                var cloud = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                cloud.name = $"SkyCloud_{i + 1}";
                cloud.transform.SetParent(root.transform, false);
                if (crownMesh != null) cloud.GetComponent<MeshFilter>().sharedMesh = crownMesh;
                cloud.transform.position = cloudPos[i];
                cloud.transform.localScale = new Vector3(2.8f, 1.15f, 1.4f);
                cloud.GetComponent<Renderer>().sharedMaterial = cloudMat;
            }

            // Subtle road-edge crystals keeping 3D background bright & clean (characters/arches render cleanly on MainMenuPanel!)
            Material crystalMat = LowPolyEnvFactory.EnsureLitMaterial("Assets/Materials/MainMenu/MenuCrystalEmerald.mat", new Color(0.24f, 0.92f, 0.68f), 0.65f);
            Vector3[] crystalPos = { new Vector3(-2.5f, 0.16f, 5.2f), new Vector3(2.5f, 0.16f, 5.0f), new Vector3(-2.6f, 0.16f, 7.6f), new Vector3(2.6f, 0.16f, 7.5f) };
            for (int i = 0; i < crystalPos.Length; i++)
            {
                var shard = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                shard.name = $"MenuCrystal_{i + 1}";
                shard.transform.SetParent(root.transform, false);
                if (coneMesh != null) shard.GetComponent<MeshFilter>().sharedMesh = coneMesh;
                shard.transform.position = crystalPos[i] + new Vector3(0f, 0.42f, 0f);
                shard.transform.localScale = new Vector3(0.45f, 0.95f, 0.45f);
                shard.GetComponent<Renderer>().sharedMaterial = crystalMat;
            }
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

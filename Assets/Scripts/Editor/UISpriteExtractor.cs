using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace EcoSwarm.EditorTools
{
    /// <summary>
    /// Non-destructively extracts clean, transparent PNG UI sprites from Assets/UI/UI elements.jpeg
    /// and Assets/UI/UI elements 2.jpeg into Assets/UI/Sprites/ without modifying the original JPEG assets,
    /// and configures Sprite 9-slice borders.
    /// </summary>
    public static class UISpriteExtractor
    {
        private const string Sheet1Path = "Assets/UI/UI elements.jpeg";
        private const string Sheet2Path = "Assets/UI/UI elements 2.jpeg";
        private const string SpriteOutDir = "Assets/UI/Sprites";

        [MenuItem("EcoSwarm/UI/Extract Sprites From UI Sheet")]
        public static string ExtractAllSprites()
        {
            if (!File.Exists(Sheet2Path)) return "Missing Assets/UI/UI elements 2.jpeg";
            LowPolyEnvFactory.EnsureFolder(SpriteOutDir);

            byte[] rawBytes = File.ReadAllBytes(Sheet2Path);
            var srcTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!ImageConversion.LoadImage(srcTex, rawBytes))
            {
                Object.DestroyImmediate(srcTex);
                return "Failed to decode UI elements 2.jpeg";
            }

            int sh = srcTex.height; // 2688
            Color32[] srcPixels = srcTex.GetPixels32();
            int sw = srcTex.width;  // 1512

            // Helper converting top-down coordinates (from image viewer) to Unity bottom-up RectInt
            void Extract(string fileName, int topX, int topY, int w, int h, int pad = 3, int tol = 54, Vector4? border = null)
            {
                int x0 = Mathf.Max(0, topX - pad);
                int yTop0 = Mathf.Max(0, topY - pad);
                int cw = Mathf.Min(sw - x0, w + pad * 2);
                int ch = Mathf.Min(sh - yTop0, h + pad * 2);
                int unityY0 = sh - (yTop0 + ch);

                Color32[] pixels = CopyRegion(srcPixels, sw, x0, unityY0, cw, ch);
                FloodRemoveBackground(pixels, cw, ch, tol);
                SaveSpritePng($"{SpriteOutDir}/{fileName}", pixels, cw, ch, border);
            }

            // 1. Game Title Logo
            Extract("UI_Logo_SludgeBreaker.png", 224, 128, 1068, 474, 4, 52);

            // 2. Circle Action & Settings Buttons (Pause, Settings, SFX, Music, Shop, Home)
            Extract("UI_Circle_Pause.png", 580, 1608, 118, 118, 4, 54);
            Extract("UI_Circle_Settings.png", 764, 1608, 118, 118, 4, 54);
            Extract("UI_Circle_Sfx.png", 898, 1608, 118, 118, 4, 54);
            Extract("UI_Circle_Music.png", 1032, 1608, 118, 118, 4, 54);
            Extract("UI_Circle_Shop.png", 1168, 1608, 118, 118, 4, 54);
            Extract("UI_Circle_Home.png", 1300, 1608, 118, 118, 4, 54);

            // 3. Icons, Stars & Crown
            Extract("UI_Icon_Skull.png", 96, 1142, 118, 106, 4, 52);
            Extract("UI_Icon_ShieldBlue.png", 1240, 2400, 78, 86, 2, 48);
            Extract("UI_Icon_ShieldDark.png", 1320, 2400, 78, 86, 2, 48);
            Extract("UI_Icon_Coin.png", 805, 2482, 96, 102, 4, 48);
            Extract("UI_Icon_Leaf.png", 898, 2482, 86, 102, 4, 48);
            Extract("UI_Star_Gold.png", 342, 1964, 142, 150, 4, 40);
            ExtractDesaturatedStar(srcPixels, sw, sh, "UI_Star_Empty.png", 342, 1964, 142, 150, 4, 40);
            Extract("UI_Crown_Broken.png", 1002, 1978, 214, 176, 4, 48);
            ExtractPlayTriangle(srcPixels, sw, sh, "UI_Icon_PlayTriangle.png", 856, 722, 76, 84);

            // 4. Seamless Blank 9-Sliceable Beveled Pill Buttons (interpolated cleanly across center)
            ExtractBlankPill(srcPixels, sw, sh, "UI_Btn_GreenPill_Blank.png", 460, 672, 594, 202, 88, 502, 54, new Vector4(56, 40, 56, 40));
            ExtractBlankPill(srcPixels, sw, sh, "UI_Btn_TealPill_Blank.png", 98, 910, 510, 174, 58, 448, 54, new Vector4(42, 34, 42, 34));
            ExtractAmberButtonFromTeal(srcPixels, sw, sh, "UI_Btn_AmberPill_Blank.png", 98, 910, 510, 174, 58, 448, 54, new Vector4(42, 34, 42, 34));
            ExtractBlankPill(srcPixels, sw, sh, "UI_Bar_GoldPill_Blank.png", 652, 910, 760, 174, 52, 704, 54, new Vector4(42, 34, 42, 34));

            // 5. Clean Victory Vine-Wooden Frame & Defeat Cracked-Stone Frame
            ExtractVictoryFrame(srcPixels, sw, sh, "UI_Frame_Victory.png");
            ExtractDefeatFrame(srcPixels, sw, sh, "UI_Frame_Defeat.png");

            Object.DestroyImmediate(srcTex);

            // 6. Additional Main Menu wood banner frame & crisp white icons from UI elements.jpeg
            if (File.Exists(Sheet1Path))
            {
                byte[] s1Bytes = File.ReadAllBytes(Sheet1Path);
                var s1Tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (ImageConversion.LoadImage(s1Tex, s1Bytes))
                {
                    Color32[] s1Px = s1Tex.GetPixels32();
                    int s1w = s1Tex.width;
                    int s1h = s1Tex.height;

                    ExtractBlankPill(s1Px, s1w, s1h, "UI_Panel_WoodFrame.png", 282, 2218, 950, 246, 114, 836, 48, new Vector4(114, 50, 114, 50));
                    ExtractLightIconOnWood(s1Px, s1w, s1h, "UI_Icon_MapFlag.png", 342, 1874, 110, 98);
                    ExtractLightIconOnWood(s1Px, s1w, s1h, "UI_Icon_CartWhite.png", 848, 1876, 108, 96);

                    // Top bar assets from UI elements.jpeg: Gear, Emerald, Brown & Grey capsule pills
                    ExtractCleanCircleIcon(s1Px, s1w, s1h, "UI_Circle_GearRef.png", 1298, 41, 174, 174, 86f);
                    ExtractCleanEmerald(s1Px, s1w, s1h, "UI_Icon_Emerald.png", 458, 52, 92, 128);
                    ExtractCleanCircleIcon(s1Px, s1w, s1h, "UI_Icon_TopCoin.png", 41, 51, 124, 128, 61.5f);
                    ExtractStonePillsFromGrey(s1Px, s1w, s1h, 672, 68, 70, 98, 240, 290, 56, new Vector4(36, 26, 36, 26));
                }
                Object.DestroyImmediate(s1Tex);
            }

            // 6B. Extract 4 Upgrade Icons from UI element3.png
            const string Sheet3Path = "Assets/UI/UI element3.png";
            if (File.Exists(Sheet3Path))
            {
                byte[] s3Bytes = File.ReadAllBytes(Sheet3Path);
                var s3Tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (ImageConversion.LoadImage(s3Tex, s3Bytes))
                {
                    Color32[] s3Px = s3Tex.GetPixels32();
                    int s3w = s3Tex.width;
                    int s3h = s3Tex.height;

                    ExtractFromSheet(s3Px, s3w, s3h, "UI_Icon_UpgStrength.png", 204, 1324, 166, 136, 0, 42);
                    ExtractFromSheet(s3Px, s3w, s3h, "UI_Icon_UpgRate.png", 504, 1324, 166, 136, 0, 42);
                    ExtractFromSheet(s3Px, s3w, s3h, "UI_Icon_UpgRestore.png", 822, 1324, 166, 136, 0, 42);
                    ExtractFromSheet(s3Px, s3w, s3h, "UI_Icon_UpgDefense.png", 1126, 1324, 166, 136, 0, 42);
                }
                Object.DestroyImmediate(s3Tex);
            }

            EnsureDirectRootUiSprites();

            // 7. Cohesive Rounded Beveled Panels, Sub-Cards, Glossy Bars & Victory Radial Glow
            GenerateBeveledRoundedPanel("UI_Panel_DarkBevel.png", 160, 160, 28f, 4f,
                new Color(0.11f, 0.21f, 0.28f, 0.96f),
                new Color(0.06f, 0.12f, 0.17f, 0.98f),
                new Color(0.28f, 0.78f, 0.72f, 0.90f),
                new Vector4(36, 36, 36, 36));
            GenerateBeveledRoundedPanel("UI_Card_ItemBevel.png", 128, 128, 22f, 3f,
                new Color(0.95f, 0.98f, 1.00f, 1.00f),
                new Color(0.76f, 0.84f, 0.90f, 1.00f),
                new Color(1.00f, 1.00f, 1.00f, 0.55f),
                new Vector4(28, 28, 28, 28));
            GenerateBeveledRoundedPanel("UI_Bar_TrackBevel.png", 128, 48, 20f, 2f,
                new Color(0.07f, 0.11f, 0.15f, 0.96f),
                new Color(0.10f, 0.15f, 0.20f, 0.98f),
                new Color(0.04f, 0.06f, 0.08f, 0.95f),
                new Vector4(22, 16, 22, 16));
            GenerateBeveledRoundedPanel("UI_Bar_FillBevel.png", 128, 44, 18f, 0f,
                new Color(1.00f, 1.00f, 1.00f, 1.00f),
                new Color(0.78f, 0.82f, 0.86f, 1.00f),
                new Color(1.00f, 1.00f, 1.00f, 0.00f),
                new Vector4(20, 14, 20, 14));
            GenerateRadialGlow("UI_Glow_Radial.png", 256);

            // 8. Cute Pastel-Arcade Kit matching the cute 3D game levels
            GenerateCuteArcadeKit();

            // 9. High-res beveled & illustrated assets extracted from Assets/Menu Uis/
            ExtractMenuUisAssets();

            // 10. Goo Runners Logo, Cute Mascots, Portals, Crystals & Level Map Road from Assets/Menu Uis/Desihn ele*
            string grLog = ExtractGooRunnersAssets();

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            return "OK: Extracted all polished UI sprites, Menu Uis & Goo Runners assets into Assets/UI/Sprites/ | " + grLog;
        }

        private static void GenerateCuteArcadeKit()
        {
            // Chunky warm-cream card with glossy sky-blue outline (matches cute game style)
            GenerateBeveledRoundedPanel("UI_Panel_CuteCream.png", 160, 160, 32f, 6f,
                new Color(1.00f, 0.99f, 0.95f, 1.00f),
                new Color(0.95f, 0.91f, 0.82f, 1.00f),
                new Color(0.22f, 0.64f, 1.00f, 1.00f),
                new Vector4(40, 40, 40, 40));

            // Light soft-white item card with pastel blue trim
            GenerateBeveledRoundedPanel("UI_Card_CuteWhite.png", 128, 128, 24f, 4f,
                new Color(1.00f, 1.00f, 1.00f, 1.00f),
                new Color(0.91f, 0.96f, 1.00f, 1.00f),
                new Color(0.55f, 0.80f, 1.00f, 1.00f),
                new Vector4(30, 30, 30, 30));

            // Glossy colorful ribbon banners
            GenerateBeveledRoundedPanel("UI_Banner_CuteBlue.png", 160, 72, 24f, 4f,
                new Color(0.28f, 0.72f, 1.00f, 1.00f),
                new Color(0.10f, 0.48f, 0.92f, 1.00f),
                new Color(0.08f, 0.24f, 0.48f, 1.00f),
                new Vector4(30, 26, 30, 26));
            GenerateBeveledRoundedPanel("UI_Banner_CuteGold.png", 160, 72, 24f, 4f,
                new Color(1.00f, 0.84f, 0.24f, 1.00f),
                new Color(0.96f, 0.58f, 0.08f, 1.00f),
                new Color(0.45f, 0.22f, 0.04f, 1.00f),
                new Vector4(30, 26, 30, 26));
            GenerateBeveledRoundedPanel("UI_Banner_CuteCoral.png", 160, 72, 24f, 4f,
                new Color(1.00f, 0.48f, 0.54f, 1.00f),
                new Color(0.88f, 0.24f, 0.34f, 1.00f),
                new Color(0.42f, 0.08f, 0.16f, 1.00f),
                new Vector4(30, 26, 30, 26));
            GenerateBeveledRoundedPanel("UI_Banner_CuteGreen.png", 160, 72, 24f, 4f,
                new Color(0.36f, 0.88f, 0.42f, 1.00f),
                new Color(0.16f, 0.68f, 0.24f, 1.00f),
                new Color(0.08f, 0.34f, 0.12f, 1.00f),
                new Vector4(30, 26, 30, 26));

            // Glossy HUD gold & cyan pills matching game reference HUD
            GenerateBeveledRoundedPanel("UI_Pill_CuteGold.png", 160, 64, 28f, 4f,
                new Color(1.00f, 0.86f, 0.20f, 1.00f),
                new Color(0.96f, 0.66f, 0.06f, 1.00f),
                new Color(0.14f, 0.18f, 0.28f, 1.00f),
                new Vector4(32, 20, 32, 20));
            GenerateBeveledRoundedPanel("UI_Pill_CuteCyan.png", 160, 64, 28f, 4f,
                new Color(0.28f, 0.84f, 1.00f, 1.00f),
                new Color(0.08f, 0.58f, 0.94f, 1.00f),
                new Color(0.14f, 0.18f, 0.28f, 1.00f),
                new Vector4(32, 20, 32, 20));

            // Cute illustrated arcade icons
            GenerateCuteGemIcon("UI_Icon_CuteGem.png", 128);
            GenerateCuteGiftBoxIcon("UI_Icon_GiftBox.png", 160);
            GenerateCuteCrownIcon("UI_Icon_CuteCrown.png", 160, withBandage: false);
            GenerateCuteCrownIcon("UI_Icon_CuteBandageCrown.png", 160, withBandage: true);
            GenerateCuteUpgradeBadge("UI_Icon_CuteRate.png", 128, new Color(0.24f, 0.72f, 1.00f), 0);
            GenerateCuteUpgradeBadge("UI_Icon_CutePower.png", 128, new Color(1.00f, 0.48f, 0.24f), 1);
            GenerateCuteUpgradeBadge("UI_Icon_CuteRestore.png", 128, new Color(0.28f, 0.84f, 0.44f), 2);
            GenerateCuteUpgradeBadge("UI_Icon_CuteDefense.png", 128, new Color(0.62f, 0.46f, 0.98f), 3);
        }

        private static void PaintSdf(Color32[] px, int w, int h, System.Func<int, int, Color> shader)
        {
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color c = shader(x, y);
                    if (c.a > 0.002f)
                    {
                        Color dst = px[y * w + x];
                        float outA = c.a + dst.a * (1f - c.a);
                        if (outA > 0.001f)
                        {
                            Color blended = (c * c.a + dst * dst.a * (1f - c.a)) / outA;
                            blended.a = outA;
                            px[y * w + x] = blended;
                        }
                    }
                }
            }
        }

        private static float SdfBox(Vector2 p, Vector2 b, float r)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x), Mathf.Abs(p.y)) - b + new Vector2(r, r);
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - r;
        }

        private static float SdfSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 pa = p - a, ba = b - a;
            float h = Mathf.Clamp01(Vector2.Dot(pa, ba) / Mathf.Max(0.0001f, Vector2.Dot(ba, ba)));
            return (pa - ba * h).magnitude;
        }

        private static void GenerateCuteGemIcon(string fileName, int s)
        {
            var px = new Color32[s * s];
            float half = s * 0.5f;
            PaintSdf(px, s, s, (x, y) =>
            {
                Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half) / (s * 0.38f);
                // Rounded hexagonal/diamond gem silhouette
                float d = Mathf.Max(Mathf.Abs(p.x) * 0.92f + Mathf.Abs(p.y) * 0.36f - 1.0f, Mathf.Abs(p.y) - 0.96f);
                d = Mathf.Max(d, SdfBox(p, new Vector2(0.95f, 0.92f), 0.28f));
                float pixelD = d * (s * 0.38f);
                if (pixelD > 1.5f) return Color.clear;
                Color outline = new Color(0.08f, 0.22f, 0.44f, 1f);
                Color body = p.y > 0.15f
                    ? new Color(0.55f, 0.94f, 1.00f, 1f)
                    : (p.x < 0f ? new Color(0.18f, 0.72f, 0.98f, 1f) : new Color(0.10f, 0.52f, 0.88f, 1f));
                // Inner bevel highlight facet
                if (Mathf.Abs(p.x) < 0.45f && Mathf.Abs(p.y) < 0.50f)
                    body = Color.Lerp(body, Color.white, p.y > 0f ? 0.38f : 0.12f);
                Color col = pixelD > -4.5f ? outline : body;
                col.a *= Mathf.Clamp01(1.2f - pixelD);
                return col;
            });
            SaveSpritePng($"{SpriteOutDir}/{fileName}", px, s, s, null);
        }

        private static void GenerateCuteGiftBoxIcon(string fileName, int s)
        {
            var px = new Color32[s * s];
            float half = s * 0.5f;
            PaintSdf(px, s, s, (x, y) =>
            {
                Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                // Gift base box (lower), lid (upper), ribbon bow (top)
                float dBox = SdfBox(p - new Vector2(0f, -14f), new Vector2(46f, 36f), 10f);
                float dLid = SdfBox(p - new Vector2(0f, 22f), new Vector2(52f, 14f), 8f);
                float dBowL = (new Vector2((p.x + 16f) * 0.85f, (p.y - 44f) * 1.2f)).magnitude - 15f;
                float dBowR = (new Vector2((p.x - 16f) * 0.85f, (p.y - 44f) * 1.2f)).magnitude - 15f;
                float dKnot = p.y > 26f ? (p - new Vector2(0f, 39f)).magnitude - 10f : 99f;
                float dAll = Mathf.Min(Mathf.Min(dBox, dLid), Mathf.Min(Mathf.Min(dBowL, dBowR), dKnot));
                if (dAll > 1.5f) return Color.clear;

                Color outline = new Color(0.24f, 0.10f, 0.22f, 1f);
                bool inBow = Mathf.Min(Mathf.Min(dBowL, dBowR), dKnot) < 0f;
                bool inRibbon = Mathf.Abs(p.x) < 10f && p.y < 36f && p.y > -50f;
                Color coral = new Color(1.00f, 0.36f, 0.48f);
                Color coralShade = new Color(0.86f, 0.20f, 0.36f);
                Color gold = new Color(1.00f, 0.84f, 0.20f);
                Color goldShade = new Color(0.95f, 0.62f, 0.08f);

                Color body = (inBow || inRibbon)
                    ? (p.y > 20f ? gold : goldShade)
                    : (dLid < 0f ? Color.Lerp(coral, Color.white, 0.14f) : (p.y < -28f ? coralShade : coral));
                if (dLid < 0f && p.y > 27f && !inRibbon) body = Color.Lerp(body, Color.white, 0.28f);
                if (dLid >= 0f && dBox < 0f && p.y > 2f && p.y < 9f) body = Color.Lerp(body, Color.black, 0.22f);

                Color col = dAll > -4.2f ? outline : body;
                col.a *= Mathf.Clamp01(1.2f - dAll);
                return col;
            });
            SaveSpritePng($"{SpriteOutDir}/{fileName}", px, s, s, null);
        }

        private static void GenerateCuteCrownIcon(string fileName, int s, bool withBandage)
        {
            var px = new Color32[s * s];
            float half = s * 0.5f;
            PaintSdf(px, s, s, (x, y) =>
            {
                Vector2 raw = new Vector2(x + 0.5f - half, y + 0.5f - half);
                float ang = withBandage ? 0.18f : 0f;
                float cs = Mathf.Cos(ang), sn = Mathf.Sin(ang);
                Vector2 p = new Vector2(raw.x * cs - raw.y * sn, raw.x * sn + raw.y * cs);

                float dBand = SdfBox(p - new Vector2(0f, -24f), new Vector2(46f, 15f), 8f);
                // 3 Rounded crown peaks
                float dMid = SdfSegment(p, new Vector2(0f, -14f), new Vector2(0f, 34f)) - 13f;
                float dL = SdfSegment(p, new Vector2(-28f, -14f), new Vector2(-42f, 24f)) - 11f;
                float dR = SdfSegment(p, new Vector2(28f, -14f), new Vector2(42f, 24f)) - 11f;
                float dFill = SdfBox(p - new Vector2(0f, -2f), new Vector2(34f, 16f), 6f);
                float dBalls = Mathf.Min((p - new Vector2(0f, 38f)).magnitude - 8f,
                    Mathf.Min((p - new Vector2(-44f, 28f)).magnitude - 7f, (p - new Vector2(44f, 28f)).magnitude - 7f));
                float dCrown = Mathf.Min(Mathf.Min(dBand, dFill), Mathf.Min(dBalls, Mathf.Min(dMid, Mathf.Min(dL, dR))));
                if (dCrown > 1.5f) return Color.clear;

                Color outline = new Color(0.32f, 0.16f, 0.04f);
                Color goldTop = new Color(1.00f, 0.88f, 0.24f);
                Color goldBot = new Color(0.95f, 0.62f, 0.08f);
                Color body = p.y > -8f ? goldTop : goldBot;

                // Center gem
                if ((p - new Vector2(0f, -22f)).magnitude < 9f)
                    body = withBandage ? new Color(0.55f, 0.72f, 0.96f) : new Color(0.98f, 0.24f, 0.42f);

                if (withBandage)
                {
                    float dPatch = SdfBox(p - new Vector2(18f, 6f), new Vector2(22f, 9f), 4f);
                    if (dPatch < 0f)
                        body = dPatch > -2.2f ? new Color(0.55f, 0.34f, 0.36f) : new Color(1.00f, 0.86f, 0.86f);
                }

                Color col = dCrown > -4.0f ? outline : body;
                col.a *= Mathf.Clamp01(1.2f - dCrown);
                return col;
            });
            SaveSpritePng($"{SpriteOutDir}/{fileName}", px, s, s, null);
        }

        private static void GenerateCuteUpgradeBadge(string fileName, int s, Color accent, int kind)
        {
            var px = new Color32[s * s];
            float half = s * 0.5f;
            PaintSdf(px, s, s, (x, y) =>
            {
                Vector2 p = new Vector2(x + 0.5f - half, y + 0.5f - half);
                float dCirc = p.magnitude - (s * 0.43f);
                if (dCirc > 1.5f) return Color.clear;

                Color outline = new Color(0.14f, 0.20f, 0.34f);
                Color bg = p.y > 0f ? Color.Lerp(accent, Color.white, 0.22f) : accent;

                float dSym = 99f;
                if (kind == 0) // Fire Rate: Lightning Bolt / Double Chevrons
                {
                    dSym = Mathf.Min(
                        SdfSegment(p, new Vector2(10f, 24f), new Vector2(-10f, 2f)) - 6f,
                        Mathf.Min(
                            SdfSegment(p, new Vector2(-10f, 2f), new Vector2(10f, 2f)) - 5f,
                            SdfSegment(p, new Vector2(10f, 2f), new Vector2(-10f, -24f)) - 6f));
                }
                else if (kind == 1) // Power: Bold Star/Burst
                {
                    float r = p.magnitude;
                    float a = Mathf.Atan2(p.y, p.x);
                    dSym = r - (18f + 9f * Mathf.Cos(a * 5f - Mathf.PI * 0.5f));
                }
                else if (kind == 2) // Restore: Cute Leaf Sprout
                {
                    float dLeafL = (new Vector2((p.x + 12f) * 0.85f - p.y * 0.35f, (p.y - 4f) * 1.15f)).magnitude - 13f;
                    float dLeafR = (new Vector2((p.x - 12f) * 0.85f + p.y * 0.35f, (p.y - 4f) * 1.15f)).magnitude - 13f;
                    float dStem = SdfSegment(p, new Vector2(0f, -24f), new Vector2(0f, 8f)) - 4f;
                    dSym = Mathf.Min(dStem, Mathf.Min(dLeafL, dLeafR));
                }
                else // Defense: Cute Shield
                {
                    dSym = Mathf.Max(SdfBox(p, new Vector2(20f, 24f), 8f), (p.y < -4f ? Mathf.Abs(p.x) * 1.2f - (p.y + 30f) : -10f));
                }

                Color col = dCirc > -4.0f ? outline : (dSym < 0f ? Color.white : (dSym < 3.0f ? Color.Lerp(bg, outline, 0.55f) : bg));
                col.a *= Mathf.Clamp01(1.2f - dCirc);
                return col;
            });
            SaveSpritePng($"{SpriteOutDir}/{fileName}", px, s, s, null);
        }

        private static void GenerateBeveledRoundedPanel(
            string fileName, int w, int h, float radius, float borderPx,
            Color topColor, Color bottomColor, Color rimColor, Vector4 sliceBorder)
        {
            Color32[] px = new Color32[w * h];
            float halfW = w * 0.5f;
            float halfH = h * 0.5f;
            float innerHalfW = halfW - radius - 1f;
            float innerHalfH = halfH - radius - 1f;

            for (int y = 0; y < h; y++)
            {
                float gradT = 1f - (float)y / Mathf.Max(1, h - 1); // 0 top -> 1 bottom
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x + 0.5f - halfW) - innerHalfW);
                    float dy = Mathf.Max(0f, Mathf.Abs(y + 0.5f - halfH) - innerHalfH);
                    float sdf = Mathf.Sqrt(dx * dx + dy * dy) - radius;

                    if (sdf > 1f)
                    {
                        px[y * w + x] = new Color32(0, 0, 0, 0);
                        continue;
                    }

                    Color body = Color.Lerp(topColor, bottomColor, gradT);
                    // Crisp glossy upper bevel highlight
                    if (gradT < 0.24f && sdf < -borderPx)
                    {
                        body = Color.Lerp(body, Color.white, 0.16f * (1f - gradT / 0.24f));
                    }
                    else if (gradT > 0.84f && sdf < -borderPx)
                    {
                        body = Color.Lerp(body, Color.black, 0.18f * ((gradT - 0.84f) / 0.16f));
                    }

                    if (borderPx > 0.1f && sdf > -borderPx)
                    {
                        body = Color.Lerp(body, rimColor, rimColor.a);
                    }

                    float aa = Mathf.Clamp01(1f - sdf);
                    body.a *= aa;
                    px[y * w + x] = body;
                }
            }

            SaveSpritePng($"{SpriteOutDir}/{fileName}", px, w, h, sliceBorder);
        }

        private static void GenerateRadialGlow(string fileName, int size)
        {
            Color32[] px = new Color32[size * size];
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float angle = Mathf.Atan2(dy, dx);
                    float rays = 0.78f + 0.22f * Mathf.Sin(angle * 12f);
                    float falloff = Mathf.Pow(Mathf.Clamp01(1f - r), 1.9f) * rays;
                    px[y * size + x] = new Color(1f, 0.94f, 0.58f, falloff * 0.82f);
                }
            }
            SaveSpritePng($"{SpriteOutDir}/{fileName}", px, size, size, null);
        }

        private static void ExtractPlayTriangle(Color32[] srcPixels, int sw, int sh, string fileName, int topX, int topY, int w, int h)
        {
            int unityY0 = sh - (topY + h);
            Color32[] px = CopyRegion(srcPixels, sw, topX, unityY0, w, h);
            Color32[] outPx = new Color32[w * h];
            for (int i = 0; i < px.Length; i++)
            {
                Color32 c = px[i];
                int minC = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                int maxC = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                bool isWhite = minC >= 195 && (maxC - minC) <= 45;
                bool isDarkBorder = c.r < 95 && c.g < 145 && c.b < 80 && c.g > c.r + 12;
                if (isWhite)
                {
                    outPx[i] = new Color32(255, 255, 255, 255);
                }
                else if (isDarkBorder)
                {
                    outPx[i] = c;
                }
            }
            SaveSpritePng($"{SpriteOutDir}/{fileName}", outPx, w, h, null);
        }

        private static void ExtractDesaturatedStar(
            Color32[] srcPixels, int sw, int sh,
            string fileName, int topX, int topY, int w, int h, int pad, int tol)
        {
            int x0 = Mathf.Max(0, topX - pad);
            int yTop0 = Mathf.Max(0, topY - pad);
            int cw = Mathf.Min(sw - x0, w + pad * 2);
            int ch = Mathf.Min(sh - yTop0, h + pad * 2);
            int unityY0 = sh - (yTop0 + ch);

            Color32[] pixels = CopyRegion(srcPixels, sw, x0, unityY0, cw, ch);
            FloodRemoveBackground(pixels, cw, ch, tol);

            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 c = pixels[i];
                if (c.a == 0) continue;
                int luma = Mathf.RoundToInt(c.r * 0.299f + c.g * 0.587f + c.b * 0.114f);
                byte grey = (byte)Mathf.Clamp(Mathf.RoundToInt(luma * 0.55f + 42f), 45, 165);
                pixels[i] = new Color32(grey, (byte)(grey - 4), (byte)(grey - 8), (byte)Mathf.RoundToInt(c.a * 0.88f));
            }
            SaveSpritePng($"{SpriteOutDir}/{fileName}", pixels, cw, ch, null);
        }

        private static void ExtractLightIconOnWood(Color32[] srcPixels, int sw, int sh, string fileName, int topX, int topY, int w, int h)
        {
            int unityY0 = sh - (topY + h);
            Color32[] px = CopyRegion(srcPixels, sw, topX, unityY0, w, h);

            // Isolate bright cream/white icon core and immediate dark drop-shadow rim; discard wood grain background
            bool[] core = new bool[w * h];
            for (int i = 0; i < px.Length; i++)
            {
                Color32 c = px[i];
                int minC = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                int maxC = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                bool isCreamWhite = minC >= 165 && (maxC - minC) <= 58;
                core[i] = isCreamWhite;
            }

            Color32[] outPx = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    int idx = y * w + x;
                    if (core[idx])
                    {
                        outPx[idx] = new Color32(255, 255, 255, 255);
                        continue;
                    }

                    bool nearCore = false;
                    for (int dy = -2; dy <= 2 && !nearCore; dy++)
                    {
                        for (int dx = -2; dx <= 2; dx++)
                        {
                            int nx = x + dx;
                            int ny = y + dy;
                            if (nx >= 0 && nx < w && ny >= 0 && ny < h && core[ny * w + nx])
                            {
                                nearCore = true;
                                break;
                            }
                        }
                    }

                    if (nearCore)
                    {
                        Color32 c = px[idx];
                        int luma = (c.r + c.g + c.b) / 3;
                        outPx[idx] = luma > 135
                            ? new Color32(248, 246, 240, 210)
                            : new Color32(62, 42, 26, 175);
                    }
                }
            }
            SaveSpritePng($"{SpriteOutDir}/{fileName}", outPx, w, h, null);
        }

        private static void ExtractFromSheet(
            Color32[] srcPixels, int sw, int sh,
            string fileName, int topX, int topY, int w, int h, int pad, int tol)
        {
            int x0 = Mathf.Max(0, topX - pad);
            int yTop0 = Mathf.Max(0, topY - pad);
            int cw = Mathf.Min(sw - x0, w + pad * 2);
            int ch = Mathf.Min(sh - yTop0, h + pad * 2);
            int unityY0 = sh - (yTop0 + ch);

            Color32[] pixels = CopyRegion(srcPixels, sw, x0, unityY0, cw, ch);
            FloodRemoveBackground(pixels, cw, ch, tol);
            SaveSpritePng($"{SpriteOutDir}/{fileName}", pixels, cw, ch, null);
        }

        private static void EnsureDirectRootUiSprites()
        {
            string[] rootSprites =
            {
                "Assets/UI/ui ele4 (1).png",
                "Assets/UI/ui ele4 (2).png",
                "Assets/UI/ui ele4 (3).png",
                "Assets/UI/ui ele4 (4).png",
                "Assets/UI/ui ele4 (5).png",
                "Assets/UI/ui ele4 (6).png",
                "Assets/UI/ui background.jpeg"
            };
            foreach (string path in rootSprites)
            {
                if (!File.Exists(path)) continue;
                if (AssetImporter.GetAtPath(path) is TextureImporter ti &&
                    (ti.textureType != TextureImporterType.Sprite || ti.spriteImportMode != SpriteImportMode.Single))
                {
                    ti.textureType = TextureImporterType.Sprite;
                    ti.spriteImportMode = SpriteImportMode.Single;
                    ti.alphaIsTransparency = path.EndsWith(".png");
                    ti.mipmapEnabled = false;
                    ti.maxTextureSize = 2048;
                    ti.SaveAndReimport();
                }
            }
        }

        private static void ExtractCleanCircleIcon(
            Color32[] srcPixels, int sw, int sh,
            string fileName, int topX, int topY, int w, int h, float radiusPx)
        {
            int unityY0 = sh - (topY + h);
            Color32[] px = CopyRegion(srcPixels, sw, topX, unityY0, w, h);
            float cx = (w - 1) * 0.5f;
            float cy = (h - 1) * 0.5f;
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float d = Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
                    float aa = Mathf.Clamp01(radiusPx + 1.0f - d);
                    int idx = y * w + x;
                    Color32 c = px[idx];
                    c.a = (byte)Mathf.RoundToInt(c.a * aa);
                    px[idx] = c;
                }
            }
            SaveSpritePng($"{SpriteOutDir}/{fileName}", px, w, h, null);
        }

        private static void ExtractCleanEmerald(
            Color32[] srcPixels, int sw, int sh,
            string fileName, int topX, int topY, int w, int h)
        {
            int unityY0 = sh - (topY + h);
            Color32[] px = CopyRegion(srcPixels, sw, topX, unityY0, w, h);
            bool[] visited = new bool[w * h];
            var q = new Queue<int>();

            bool IsExteriorPixel(Color32 c)
            {
                // Emerald body + dark-green outline always has green clearly strongest.
                bool hasGreenDominance = c.g >= c.r + 14 && c.g >= c.b + 10;
                return !hasGreenDominance;
            }

            void TrySeed(int idx)
            {
                if (!visited[idx] && IsExteriorPixel(px[idx]))
                {
                    visited[idx] = true;
                    q.Enqueue(idx);
                }
            }

            for (int x = 0; x < w; x++) { TrySeed(x); TrySeed((h - 1) * w + x); }
            for (int y = 0; y < h; y++) { TrySeed(y * w); TrySeed(y * w + w - 1); }

            while (q.Count > 0)
            {
                int idx = q.Dequeue();
                px[idx] = new Color32(0, 0, 0, 0);
                int cx = idx % w;
                int cy = idx / w;
                if (cx > 0) TrySeed(idx - 1);
                if (cx + 1 < w) TrySeed(idx + 1);
                if (cy > 0) TrySeed(idx - w);
                if (cy + 1 < h) TrySeed(idx + w);
            }
            SaveSpritePng($"{SpriteOutDir}/{fileName}", px, w, h, null);
        }

        private static void ExtractStonePillsFromGrey(
            Color32[] srcPixels, int sw, int sh,
            int capStartX, int topY, int capWidth, int h, int greyWidth, int brownWidth, int tol, Vector4 border)
        {
            Color32[] BuildCapsule(int outW)
            {
                int unityY0 = sh - (topY + h);
                Color32[] pixels = new Color32[outW * h];
                for (int y = 0; y < h; y++)
                {
                    int sy = unityY0 + y;
                    Color32 flatMid = srcPixels[sy * sw + capStartX];
                    for (int x = 0; x < outW; x++)
                    {
                        if (x < capWidth)
                        {
                            int sampleX = capStartX + (capWidth - 1 - x);
                            pixels[y * outW + x] = srcPixels[sy * sw + sampleX];
                        }
                        else if (x >= outW - capWidth)
                        {
                            int sampleX = capStartX + (x - (outW - capWidth));
                            pixels[y * outW + x] = srcPixels[sy * sw + sampleX];
                        }
                        else
                        {
                            pixels[y * outW + x] = flatMid;
                        }
                    }
                }
                FloodRemoveBackground(pixels, outW, h, tol);
                // Strip any remaining lower sky gradient outside the rounded stone capsule
                Color32 botBg = srcPixels[unityY0 * sw + capStartX + capWidth - 1];
                for (int y = 0; y < h / 2; y++)
                {
                    for (int x = 0; x < capWidth; x++)
                    {
                        int lIdx = y * outW + x;
                        Color32 cl = pixels[lIdx];
                        if (cl.a > 0 && cl.b > cl.r + 22 && Mathf.Abs(cl.r - botBg.r) + Mathf.Abs(cl.g - botBg.g) + Mathf.Abs(cl.b - botBg.b) < tol + 35)
                            pixels[lIdx] = new Color32(0, 0, 0, 0);
                        int rIdx = y * outW + (outW - 1 - x);
                        Color32 cr = pixels[rIdx];
                        if (cr.a > 0 && cr.b > cr.r + 22 && Mathf.Abs(cr.r - botBg.r) + Mathf.Abs(cr.g - botBg.g) + Mathf.Abs(cr.b - botBg.b) < tol + 35)
                            pixels[rIdx] = new Color32(0, 0, 0, 0);
                    }
                }
                return pixels;
            }

            Color32[] greyPx = BuildCapsule(greyWidth);
            SaveSpritePng($"{SpriteOutDir}/UI_Pill_GreyStone.png", greyPx, greyWidth, h, border);

            // Derive warm wood-brown pill from identical stone frame by shifting blue-slate interior to rich warm brown
            Color32[] brownPx = BuildCapsule(brownWidth);
            for (int i = 0; i < brownPx.Length; i++)
            {
                Color32 c = brownPx[i];
                if (c.a == 0) continue;
                bool isBlueSlate = c.b > c.r + 8 && c.b >= c.g;
                if (isBlueSlate)
                {
                    float lum = (c.r * 0.299f + c.g * 0.587f + c.b * 0.114f) / 255f;
                    byte nr = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(78f, 152f, lum * 2.2f)), 48, 170);
                    byte ng = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(50f, 104f, lum * 2.2f)), 32, 120);
                    byte nb = (byte)Mathf.Clamp(Mathf.RoundToInt(Mathf.Lerp(32f, 68f, lum * 2.2f)), 18, 82);
                    brownPx[i] = new Color32(nr, ng, nb, c.a);
                }
            }
            SaveSpritePng($"{SpriteOutDir}/UI_Pill_BrownStone.png", brownPx, brownWidth, h, border);
        }

        private static void ExtractBlankPill(
            Color32[] srcPixels, int sw, int sh,
            string fileName, int topX, int topY, int w, int h,
            int cleanLeft, int cleanRight, int tol, Vector4 border)
        {
            int unityY0 = sh - (topY + h);
            Color32[] pixels = new Color32[w * h];
            float span = Mathf.Max(1, cleanRight - cleanLeft);
            for (int y = 0; y < h; y++)
            {
                int sy = unityY0 + y;
                Color32 leftEdge = srcPixels[sy * sw + topX + cleanLeft];
                Color32 rightEdge = srcPixels[sy * sw + topX + cleanRight];
                for (int x = 0; x < w; x++)
                {
                    if (x <= cleanLeft || x >= cleanRight)
                    {
                        pixels[y * w + x] = srcPixels[sy * sw + topX + x];
                    }
                    else
                    {
                        float t = (x - cleanLeft) / span;
                        pixels[y * w + x] = Color32.Lerp(leftEdge, rightEdge, t);
                    }
                }
            }
            FloodRemoveBackground(pixels, w, h, tol);
            SaveSpritePng($"{SpriteOutDir}/{fileName}", pixels, w, h, border);
        }

        private static void ExtractAmberButtonFromTeal(
            Color32[] srcPixels, int sw, int sh,
            string fileName, int topX, int topY, int w, int h,
            int cleanLeft, int cleanRight, int tol, Vector4 border)
        {
            int unityY0 = sh - (topY + h);
            Color32[] pixels = new Color32[w * h];
            float span = Mathf.Max(1, cleanRight - cleanLeft);
            for (int y = 0; y < h; y++)
            {
                int sy = unityY0 + y;
                Color32 leftEdge = srcPixels[sy * sw + topX + cleanLeft];
                Color32 rightEdge = srcPixels[sy * sw + topX + cleanRight];
                for (int x = 0; x < w; x++)
                {
                    if (x <= cleanLeft || x >= cleanRight)
                    {
                        pixels[y * w + x] = srcPixels[sy * sw + topX + x];
                    }
                    else
                    {
                        float t = (x - cleanLeft) / span;
                        pixels[y * w + x] = Color32.Lerp(leftEdge, rightEdge, t);
                    }
                }
            }
            FloodRemoveBackground(pixels, w, h, tol);

            // Shift teal hue cleanly into rich warm amber/gold while preserving highlights & bevel shadows
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 c = pixels[i];
                if (c.a == 0) continue;
                if (c.g > c.r + 16 && c.b > c.r + 12)
                {
                    byte warmR = (byte)Mathf.Min(255, Mathf.RoundToInt(c.b * 1.24f + 30f));
                    byte warmG = (byte)Mathf.Min(255, Mathf.RoundToInt(c.g * 0.94f + 8f));
                    byte warmB = (byte)Mathf.Max(14, Mathf.RoundToInt(c.r * 0.65f));
                    pixels[i] = new Color32(warmR, warmG, warmB, c.a);
                }
            }
            SaveSpritePng($"{SpriteOutDir}/{fileName}", pixels, w, h, border);
        }

        private static void ExtractVictoryFrame(Color32[] srcPixels, int sw, int sh, string fileName)
        {
            int topX = 74, topY = 1794, w = 682, h = 790;
            int unityY0 = sh - (topY + h);
            Color32[] pixels = CopyRegion(srcPixels, sw, topX, unityY0, w, h);
            FloodRemoveBackground(pixels, w, h, 56);

            // Sample solid bright cream parchment and clear interior content (top-down y=136..692, x=82..598)
            Color32 parch = srcPixels[(sh - (topY + 148)) * sw + (topX + 125)];
            for (int topYy = 136; topYy <= 692; topYy++)
            {
                int uy = h - 1 - topYy;
                for (int x = 82; x <= 598; x++)
                {
                    pixels[uy * w + x] = parch;
                }
            }
            SaveSpritePng($"{SpriteOutDir}/{fileName}", pixels, w, h, new Vector4(90, 98, 90, 140));
        }

        private static void ExtractDefeatFrame(Color32[] srcPixels, int sw, int sh, string fileName)
        {
            int topX = 794, topY = 1822, w = 628, h = 486;
            int unityY0 = sh - (topY + h);
            Color32[] pixels = CopyRegion(srcPixels, sw, topX, unityY0, w, h);

            // Smoothly bridge bottom center rim with clean solid horizontal stone trim & dark outline
            Color32 stoneTrim = new Color32(118, 102, 114, 255);
            Color32 stoneShade = new Color32(92, 78, 90, 255);
            Color32 darkOutline = new Color32(58, 44, 54, 255);
            for (int topYy = 434; topYy < h; topYy++)
            {
                int uy = h - 1 - topYy;
                Color32 c = topYy <= 439 ? darkOutline
                    : (topYy <= 464 ? stoneTrim : (topYy <= 476 ? stoneShade : (topYy <= 482 ? darkOutline : new Color32(0, 0, 0, 0))));
                for (int x = 152; x <= 476; x++)
                {
                    pixels[uy * w + x] = c;
                }
            }
            FloodRemoveBackground(pixels, w, h, 54);

            // Clear center stone interior cleanly so live BrokenCrown, summary text & interactive Retry/Menu sit inside
            Color32 stoneCol = srcPixels[(sh - (topY + 240)) * sw + (topX + 115)];
            for (int topYy = 148; topYy <= 434; topYy++)
            {
                int uy = h - 1 - topYy;
                for (int x = 78; x <= 550; x++)
                {
                    pixels[uy * w + x] = stoneCol;
                }
            }
            SaveSpritePng($"{SpriteOutDir}/{fileName}", pixels, w, h, new Vector4(78, 62, 78, 136));
        }

        private static Color32[] CopyRegion(Color32[] src, int sw, int x0, int y0, int cw, int ch)
        {
            Color32[] dst = new Color32[cw * ch];
            for (int y = 0; y < ch; y++)
            {
                System.Array.Copy(src, (y0 + y) * sw + x0, dst, y * cw, cw);
            }
            return dst;
        }

        private static void FloodRemoveBackground(Color32[] pixels, int w, int h, int tol)
        {
            Color32 bg = pixels[0];
            byte[] state = new byte[w * h];
            for (int i = 0; i < state.Length; i++)
            {
                Color32 c = pixels[i];
                int d = Mathf.Abs(c.r - bg.r) + Mathf.Abs(c.g - bg.g) + Mathf.Abs(c.b - bg.b);
                if (d <= tol) state[i] = 1;
            }

            var q = new Queue<int>();
            void TrySeed(int idx) { if (state[idx] == 1) { state[idx] = 2; q.Enqueue(idx); } }
            for (int x = 0; x < w; x++) { TrySeed(x); TrySeed((h - 1) * w + x); }
            for (int y = 0; y < h; y++) { TrySeed(y * w); TrySeed(y * w + w - 1); }

            while (q.Count > 0)
            {
                int idx = q.Dequeue();
                pixels[idx] = new Color32(0, 0, 0, 0);
                int cx = idx % w;
                int cy = idx / w;
                if (cx > 0) TrySeed(idx - 1);
                if (cx + 1 < w) TrySeed(idx + 1);
                if (cy > 0) TrySeed(idx - w);
                if (cy + 1 < h) TrySeed(idx + w);
            }

            // Smooth 1px outer border pixels against transparent background
            for (int y = 1; y < h - 1; y++)
            {
                for (int x = 1; x < w - 1; x++)
                {
                    int idx = y * w + x;
                    if (state[idx] == 2) continue;
                    bool adjBg = state[idx - 1] == 2 || state[idx + 1] == 2 || state[idx - w] == 2 || state[idx + w] == 2;
                    if (!adjBg) continue;
                    Color32 c = pixels[idx];
                    int d = Mathf.Abs(c.r - bg.r) + Mathf.Abs(c.g - bg.g) + Mathf.Abs(c.b - bg.b);
                    if (d < tol + 42)
                    {
                        byte a = (byte)Mathf.Clamp((d - tol + 16) * 5, 40, 255);
                        pixels[idx] = new Color32(c.r, c.g, c.b, a);
                    }
                }
            }
        }

        private static void SaveSpritePng(string path, Color32[] pixels, int w, int h, Vector4? border)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(path, ImageConversion.EncodeToPNG(tex));
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(path) is TextureImporter ti)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.maxTextureSize = 1024;
                if (border.HasValue) ti.spriteBorder = border.Value;
                ti.SaveAndReimport();
            }
        }

        private static void ExtractMenuUisAssets()
        {
            const string dir = "Assets/Menu Uis";
            string p1 = $"{dir}/Menu UIs (1).jpeg";
            string p2 = $"{dir}/Menu UIs (2).jpeg";
            string p4 = $"{dir}/Menu UIs (4).jpeg";
            string p5 = $"{dir}/Menu UIs (5).jpeg";

            Texture2D LoadSheet(string path)
            {
                if (!File.Exists(path)) return null;
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (!ImageConversion.LoadImage(tex, File.ReadAllBytes(path)))
                {
                    Object.DestroyImmediate(tex);
                    return null;
                }
                return tex;
            }

            void SaveChamferedBlank(
                Texture2D tex, string outName, int topX, int topY, int w, int h, int chamferPx,
                int? blankX0, int? blankX1, int? blankY0, int? blankY1, bool sampleRowMode, int samplePos, Vector4 border)
            {
                if (tex == null) return;
                int sw = tex.width, sh = tex.height;
                Color32[] src = tex.GetPixels32();
                int cw = Mathf.Min(sw - topX, w);
                int ch = Mathf.Min(sh - topY, h);
                int unityY0 = sh - (topY + ch);
                Color32[] px = CopyRegion(src, sw, topX, unityY0, cw, ch);

                for (int y = 0; y < ch; y++)
                {
                    for (int x = 0; x < cw; x++)
                    {
                        int dxEdge = Mathf.Min(x, cw - 1 - x);
                        int dyEdge = Mathf.Min(y, ch - 1 - y);
                        if (dxEdge + dyEdge < chamferPx)
                        {
                            px[y * cw + x] = new Color32(0, 0, 0, 0);
                        }
                    }
                }

                int scanDepth = Mathf.Max(6, chamferPx / 2);
                for (int y = 0; y < ch; y++)
                {
                    for (int x = 0; x < cw; x++)
                    {
                        Color32 c = px[y * cw + x];
                        if (c.a == 0) continue;
                        if (c.r + c.g + c.b < 245) break;
                        if (x < scanDepth) px[y * cw + x] = new Color32(0, 0, 0, 0);
                        else break;
                    }
                    for (int x = cw - 1; x >= 0; x--)
                    {
                        Color32 c = px[y * cw + x];
                        if (c.a == 0) continue;
                        if (c.r + c.g + c.b < 245) break;
                        if (cw - 1 - x < scanDepth) px[y * cw + x] = new Color32(0, 0, 0, 0);
                        else break;
                    }
                }

                if (blankX0.HasValue && blankX1.HasValue && blankY0.HasValue && blankY1.HasValue)
                {
                    int bx0 = Mathf.Clamp(blankX0.Value, 0, cw - 1);
                    int bx1 = Mathf.Clamp(blankX1.Value, bx0, cw - 1);
                    int by0 = Mathf.Clamp(blankY0.Value, 0, ch - 1);
                    int by1 = Mathf.Clamp(blankY1.Value, by0, ch - 1);
                    int sp = Mathf.Clamp(samplePos, 0, sampleRowMode ? ch - 1 : cw - 1);

                    for (int y = by0; y <= by1; y++)
                    {
                        for (int x = bx0; x <= bx1; x++)
                        {
                            px[y * cw + x] = sampleRowMode ? px[sp * cw + x] : px[y * cw + sp];
                        }
                    }
                }

                SaveSpritePng($"{SpriteOutDir}/{outName}", px, cw, ch, border);
            }

            void ExtractCleanIcon(Texture2D tex, string outName, int topX, int topY, int w, int h, int tol = 46, bool ellipseTrim = false)
            {
                if (tex == null) return;
                int sw = tex.width, sh = tex.height;
                int cw = Mathf.Min(sw - topX, w);
                int ch = Mathf.Min(sh - topY, h);
                int unityY0 = sh - (topY + ch);
                Color32[] px = CopyRegion(tex.GetPixels32(), sw, topX, unityY0, cw, ch);
                FloodRemoveBackground(px, cw, ch, tol);
                if (ellipseTrim)
                {
                    float rx = cw * 0.49f, ry = ch * 0.49f;
                    for (int y = 0; y < ch; y++)
                    {
                        for (int x = 0; x < cw; x++)
                        {
                            float nx = (x - cw * 0.5f) / rx;
                            float ny = (y - ch * 0.5f) / ry;
                            if (nx * nx + ny * ny > 1.0f) px[y * cw + x] = new Color32(0, 0, 0, 0);
                        }
                    }
                }
                SaveSpritePng($"{SpriteOutDir}/{outName}", px, cw, ch, null);
            }

            void ExtractShopIllustration(Texture2D tex, string outName, int topX, int topY, int w, int h, float alphaFadeRadius = 0.80f)
            {
                if (tex == null) return;
                int sw = tex.width, sh = tex.height;
                int cw = Mathf.Min(sw - topX, w);
                int ch = Mathf.Min(sh - topY, h);
                int unityY0 = sh - (topY + ch);
                Color32[] px = CopyRegion(tex.GetPixels32(), sw, topX, unityY0, cw, ch);
                FloodRemoveBackground(px, cw, ch, 66);

                // Smoothly fade outer dark-teal vignette pixels cleanly into transparency
                float rx = cw * 0.5f, ry = ch * 0.5f;
                for (int y = 0; y < ch; y++)
                {
                    for (int x = 0; x < cw; x++)
                    {
                        int idx = y * cw + x;
                        Color32 c = px[idx];
                        if (c.a == 0) continue;

                        float nx = (x - rx) / rx;
                        float ny = (y - ry) / ry;
                        float rNorm = Mathf.Sqrt(nx * nx + ny * ny);
                        bool isTealGlow = c.g > c.r + 8 && c.b > c.r + 4 && c.r < 72 && c.g < 120;
                        if (isTealGlow)
                        {
                            float radialFade = 1f - Mathf.SmoothStep(alphaFadeRadius * 0.72f, alphaFadeRadius, rNorm);
                            px[idx] = new Color32(c.r, c.g, c.b, (byte)(c.a * radialFade));
                        }
                    }
                }
                SaveSpritePng($"{SpriteOutDir}/{outName}", px, cw, ch, null);
            }

            void ExtractWarmBackdropIllus(Texture2D tex, string outName, int topX, int topY, int w, int h, int tol = 32)
            {
                if (tex == null) return;
                int sw = tex.width, sh = tex.height;
                int cw = Mathf.Min(sw - topX, w);
                int ch = Mathf.Min(sh - topY, h);
                int unityY0 = sh - (topY + ch);
                Color32[] px = CopyRegion(tex.GetPixels32(), sw, topX, unityY0, cw, ch);
                FloodRemoveBackground(px, cw, ch, tol);

                // Smooth wide feather so chest sits softly without any harsh edge seam
                float rx = cw * 0.5f, ry = ch * 0.5f;
                for (int y = 0; y < ch; y++)
                {
                    for (int x = 0; x < cw; x++)
                    {
                        int idx = y * cw + x;
                        Color32 c = px[idx];
                        if (c.a == 0) continue;
                        float nx = (x - rx) / rx;
                        float ny = (y - ry) / ry;
                        float rNorm = Mathf.Sqrt(nx * nx + ny * ny);
                        if (rNorm > 0.56f)
                        {
                            float fade = 1f - Mathf.SmoothStep(0.56f, 0.86f, rNorm);
                            px[idx] = new Color32(c.r, c.g, c.b, (byte)(c.a * fade));
                        }
                    }
                }
                SaveSpritePng($"{SpriteOutDir}/{outName}", px, cw, ch, null);
            }

            // --- Sheet 4: Main Menu Elements ---
            var t4 = LoadSheet(p4);
            if (t4 != null)
            {
                SaveChamferedBlank(t4, "MU_Btn_PlayGreen.png", 408, 1425, 696, 256, 36,
                    92, 604, 44, 212, false, 70, new Vector4(104, 56, 104, 56));
                SaveChamferedBlank(t4, "MU_Btn_TealGold.png", 222, 1812, 490, 180, 32,
                    36, 448, 34, 146, false, 452, new Vector4(72, 44, 72, 44));
                // Extract coral-rivet bar cleanly with zero outer red sliver lines
                SaveChamferedBlank(t4, "MU_Bar_TealGoldRivets.png", 386, 2362, 740, 174, 34,
                    132, 608, 34, 140, false, 120, new Vector4(136, 44, 136, 44));
                SaveChamferedBlank(t4, "MU_Pill_TealGold.png", 494, 60, 370, 116, 26,
                    36, 334, 22, 94, false, 315, new Vector4(48, 30, 48, 30));
                SaveChamferedBlank(t4, "MU_Btn_SettingsOct.png", 1326, 50, 134, 138, 34,
                    null, null, null, null, false, 0, Vector4.zero);
                ExtractCleanIcon(t4, "MU_Icon_Coin.png", 56, 62, 98, 98, tol: 44, ellipseTrim: true);
                ExtractCleanIcon(t4, "MU_Icon_Gem.png", 500, 62, 96, 98, tol: 42);
                ExtractCleanIcon(t4, "MU_Icon_Castle.png", 268, 1844, 108, 104, tol: 62);
                ExtractCleanIcon(t4, "MU_Icon_Cart.png", 848, 1844, 114, 104, tol: 62);
                Object.DestroyImmediate(t4);
            }

            // --- Sheet 2: Levels Map Elements ---
            var t2 = LoadSheet(p2);
            if (t2 != null)
            {
                SaveChamferedBlank(t2, "MU_Btn_BackOct.png", 62, 64, 158, 156, 34,
                    null, null, null, null, false, 0, Vector4.zero);
                ExtractCleanIcon(t2, "MU_Icon_CheckGreen.png", 904, 2472, 68, 66, tol: 112);
                ExtractCleanIcon(t2, "MU_Icon_Lock.png", 772, 896, 52, 64, tol: 112);
                Object.DestroyImmediate(t2);
            }

            // --- Sheet 1: Shop Frame, Mint Cards, Bottom Nav & 4 Illustrations ---
            var t1 = LoadSheet(p1);
            if (t1 != null)
            {
                // Clean Shop Frame starting below top trees/tab keeping all 4 coral corners
                int fw = 1300, fh = 1558;
                Color32[] fPx = CopyRegion(t1.GetPixels32(), t1.width, 106, t1.height - (760 + fh), fw, fh);
                for (int y = 0; y < fh; y++)
                    for (int x = 0; x < fw; x++)
                        if (Mathf.Min(x, fw - 1 - x) + Mathf.Min(y, fh - 1 - y) < 20)
                            fPx[y * fw + x] = new Color32(0, 0, 0, 0);
                for (int y = fh - 48; y < fh; y++)
                    for (int x = 220; x < fw - 220; x++)
                        fPx[y * fw + x] = fPx[y * fw + 160];
                Color32 solidTeal = new Color32(22, 66, 69, 255);
                for (int y = 86; y < fh - 86; y++)
                    for (int x = 88; x < fw - 88; x++)
                        fPx[y * fw + x] = solidTeal;
                SaveSpritePng($"{SpriteOutDir}/MU_Panel_ShopTealFrame.png", fPx, fw, fh, new Vector4(130, 130, 130, 130));

                int cardW = 546, cardH = 628;
                Color32[] cPx = CopyRegion(t1.GetPixels32(), t1.width, 180, t1.height - (858 + cardH), cardW, cardH);
                for (int y = 0; y < cardH; y++)
                {
                    for (int x = 0; x < cardW; x++)
                    {
                        if (Mathf.Min(x, cardW - 1 - x) + Mathf.Min(y, cardH - 1 - y) < 16)
                            cPx[y * cardW + x] = new Color32(0, 0, 0, 0);
                    }
                }
                for (int y = 145; y < 575; y++)
                    for (int x = 44; x < cardW - 44; x++)
                        cPx[y * cardW + x] = cPx[y * cardW + 50];
                for (int y = 32; y < 106; y++)
                    for (int x = 94; x < cardW - 94; x++)
                        cPx[y * cardW + x] = cPx[y * cardW + 86];
                SaveSpritePng($"{SpriteOutDir}/MU_Card_ShopMintSlot.png", cPx, cardW, cardH, new Vector4(104, 126, 104, 72));

                SaveChamferedBlank(t1, "MU_Tab_ActiveTeal.png", 2, 2432, 374, 254, 12,
                    28, 346, 18, 224, false, 20, new Vector4(44, 44, 44, 44));
                SaveChamferedBlank(t1, "MU_Tab_InactiveTeal.png", 378, 2432, 374, 254, 12,
                    28, 346, 18, 224, false, 20, new Vector4(44, 44, 44, 44));

                ExtractShopIllustration(t1, "MU_Illus_CoinsTray.png", 232, 910, 440, 384, 0.88f);
                ExtractShopIllustration(t1, "MU_Illus_GemCluster.png", 838, 910, 440, 384, 0.88f);
                ExtractShopIllustration(t1, "MU_Illus_ChestGems.png", 232, 1592, 440, 380, 0.88f);
                ExtractShopIllustration(t1, "MU_Illus_SludgeShield.png", 838, 1592, 440, 380, 0.88f);
                ExtractCleanIcon(t1, "MU_Icon_TabRewards.png", 876, 2470, 120, 106, tol: 42);
                ExtractCleanIcon(t1, "MU_Icon_TabUpgrades.png", 1254, 2470, 120, 106, tol: 42);
                Object.DestroyImmediate(t1);
            }

            // --- Sheet 5: Daily Rewards Container, Day Cards & Treasure Chests ---
            var t5 = LoadSheet(p5);
            if (t5 != null)
            {
                int gw = 1358, gh = 898;
                Color32[] gPx = CopyRegion(t5.GetPixels32(), t5.width, 60, t5.height - (1436 + gh), gw, gh);
                for (int y = 0; y < gh; y++)
                    for (int x = 0; x < gw; x++)
                        if (Mathf.Min(x, gw - 1 - x) + Mathf.Min(y, gh - 1 - y) < 28)
                            gPx[y * gw + x] = new Color32(0, 0, 0, 0);
                // Solid teal interior clearing every DAY tab header completely out of 9-slice border zone!
                Color32 gridTeal = new Color32(22, 66, 69, 255);
                for (int y = 58; y < gh - 58; y++)
                    for (int x = 58; x < gw - 58; x++)
                        gPx[y * gw + x] = gridTeal;
                SaveSpritePng($"{SpriteOutDir}/MU_Panel_DailyGoldFrame.png", gPx, gw, gh, new Vector4(74, 74, 74, 74));

                // Day 1 Cream Card starting right at top dark-teal banner border
                int dw = 290, dh = 376;
                Color32[] dPx = CopyRegion(t5.GetPixels32(), t5.width, 129, t5.height - (1492 + dh), dw, dh);
                for (int y = 0; y < dh; y++)
                    for (int x = 0; x < dw; x++)
                        if (Mathf.Min(x, dw - 1 - x) + Mathf.Min(y, dh - 1 - y) < 14)
                            dPx[y * dw + x] = new Color32(0, 0, 0, 0);
                for (int y = 316; y < 358; y++)
                    for (int x = 70; x < dw - 70; x++)
                        dPx[y * dw + x] = dPx[y * dw + 64];
                Color32 dayCream = new Color32(239, 224, 198, 255);
                for (int y = 26; y < 306; y++)
                    for (int x = 32; x < dw - 32; x++)
                        dPx[y * dw + x] = dayCream;
                SaveSpritePng($"{SpriteOutDir}/MU_Card_DayCream.png", dPx, dw, dh, new Vector4(44, 48, 44, 88));

                int d7w = 324, d7h = 414;
                Color32[] d7Px = CopyRegion(t5.GetPixels32(), t5.width, 934, t5.height - (1896 + d7h), d7w, d7h);
                for (int y = 0; y < d7h; y++)
                    for (int x = 0; x < d7w; x++)
                        if (Mathf.Min(x, d7w - 1 - x) + Mathf.Min(y, d7h - 1 - y) < 16)
                            d7Px[y * d7w + x] = new Color32(0, 0, 0, 0);
                for (int y = 340; y < 386; y++)
                    for (int x = 78; x < d7w - 78; x++)
                        d7Px[y * d7w + x] = d7Px[y * d7w + 68];
                Color32 coralFill = d7Px[120 * d7w + 56];
                for (int y = 34; y < 326; y++)
                    for (int x = 42; x < d7w - 42; x++)
                        d7Px[y * d7w + x] = coralFill;
                SaveSpritePng($"{SpriteOutDir}/MU_Card_Day7Coral.png", d7Px, d7w, d7h, new Vector4(50, 50, 50, 94));

                ExtractWarmBackdropIllus(t5, "MU_Illus_LockedChest.png", 536, 886, 450, 448, tol: 24);
                ExtractCleanIcon(t5, "MU_Illus_Day7Chest.png", 988, 1972, 214, 188, tol: 58);
                Object.DestroyImmediate(t5);
            }

            GenerateWoodenShieldCrest("MU_Crest_WoodenShield.png", 640, 540);
        }

        private static string ExtractGooRunnersAssets()
        {
            const string dir = "Assets/Menu Uis";
            string logoPath = $"{dir}/Desihn ele (2).png";
            string sheetPath = $"{dir}/Desihn ele (1).png";
            var log = new System.Text.StringBuilder();

            // 1. GOO RUNNERS Logo (from Desihn ele (2).png)
            if (File.Exists(logoPath))
            {
                var logoTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (ImageConversion.LoadImage(logoTex, File.ReadAllBytes(logoPath)))
                {
                    int sw = logoTex.width, sh = logoTex.height;
                    Color32[] px = logoTex.GetPixels32();
                    FloodRemoveBackground(px, sw, sh, tol: 56);
                    DeFringeStickerEdges(px, sw, sh);

                    int minX = sw, maxX = 0, minY = sh, maxY = 0;
                    for (int y = 0; y < sh; y++)
                    {
                        for (int x = 0; x < sw; x++)
                        {
                            if (px[y * sw + x].a > 12)
                            {
                                if (x < minX) minX = x;
                                if (x > maxX) maxX = x;
                                if (y < minY) minY = y;
                                if (y > maxY) maxY = y;
                            }
                        }
                    }

                    if (maxX > minX && maxY > minY)
                    {
                        minX = Mathf.Max(0, minX - 10);
                        maxX = Mathf.Min(sw - 1, maxX + 10);
                        minY = Mathf.Max(0, minY - 10);
                        maxY = Mathf.Min(sh - 1, maxY + 10);
                        int cw = maxX - minX + 1;
                        int ch = maxY - minY + 1;
                        Color32[] crop = CopyRegion(px, sw, minX, minY, cw, ch);
                        SaveSpritePngWithSize($"{SpriteOutDir}/GR_Logo_GooRunners.png", crop, cw, ch, null, 2048);
                        log.Append($"Logo={cw}x{ch}; ");
                    }
                    Object.DestroyImmediate(logoTex);
                }
            }

            // 2. Cute Mascots, Arches, Crystals, Fences, Flowers & Goo Puddles (from Desihn ele (1).png)
            if (File.Exists(sheetPath))
            {
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (ImageConversion.LoadImage(tex, File.ReadAllBytes(sheetPath)))
                {
                    int sw = tex.width, sh = tex.height;
                    Color32[] px = tex.GetPixels32();
                    Color32 bg = px[0];

                    bool IsInk(int x, int y)
                    {
                        Color32 c = px[y * sw + x];
                        if (c.a < 24) return false;
                        int d = Mathf.Abs(c.r - bg.r) + Mathf.Abs(c.g - bg.g) + Mathf.Abs(c.b - bg.b);
                        return d > 42;
                    }

                    // Find row bands from top to bottom (y from sh-1 down to 0)
                    var rowHas = new bool[sh];
                    for (int y = 0; y < sh; y++)
                    {
                        for (int x = 0; x < sw; x++)
                        {
                            if (IsInk(x, y)) { rowHas[y] = true; break; }
                        }
                    }

                    var rowBands = new List<(int yTop, int yBot)>();
                    int rStart = -1, gap = 0;
                    for (int yTop = 0; yTop < sh; yTop++)
                    {
                        int y = sh - 1 - yTop;
                        if (rowHas[y])
                        {
                            if (rStart < 0) rStart = yTop;
                            gap = 0;
                        }
                        else if (rStart >= 0)
                        {
                            gap++;
                            if (gap > 20)
                            {
                                rowBands.Add((rStart, yTop - gap));
                                rStart = -1;
                                gap = 0;
                            }
                        }
                    }
                    if (rStart >= 0) rowBands.Add((rStart, sh - 1 - gap));

                    string[][] namesByRow =
                    {
                        new[] { "GR_Sprout_Run1", "GR_Sprout_Run2", "GR_Sprout_Jump", "GR_Sprout_Wave", "GR_Sprout_Run3" },
                        new[] { "GR_Goo_Idle", "GR_Goo_Slide", "GR_Goo_Jump", "GR_Goo_Squish", "GR_Goo_Wave" },
                        new[] { "GR_Arch_Portal", "GR_Arch_Stone", "GR_Arch_Wood", "GR_Arch_Ruined" },
                        new[] { "GR_Crystal_1", "GR_Crystal_2", "GR_Crystal_3", "GR_Crystal_4", "GR_Fence_Wide", "GR_Fence_Med", "GR_Fence_Post" },
                        new[] { "GR_Rock_1", "GR_Rock_2", "GR_Rock_3", "GR_Rock_4", "GR_FlowerBush_1", "GR_FlowerBush_2", "GR_FlowerBush_3", "GR_FlowerBush_4" },
                        new[] { "GR_Puddle_1", "GR_Puddle_2", "GR_Puddle_3", "GR_Puddle_4" }
                    };

                    for (int r = 0; r < rowBands.Count && r < namesByRow.Length; r++)
                    {
                        var (yt0, yt1) = rowBands[r];
                        var colHas = new bool[sw];
                        for (int x = 0; x < sw; x++)
                        {
                            for (int yt = yt0; yt <= yt1; yt++)
                            {
                                if (IsInk(x, sh - 1 - yt)) { colHas[x] = true; break; }
                            }
                        }

                        var cols = new List<(int x0, int x1)>();
                        int cStart = -1, cGap = 0;
                        int maxMergeGap = (r == 3 || r == 4) ? 24 : 34;
                        for (int x = 0; x < sw; x++)
                        {
                            if (colHas[x])
                            {
                                if (cStart < 0) cStart = x;
                                cGap = 0;
                            }
                            else if (cStart >= 0)
                            {
                                cGap++;
                                if (cGap > maxMergeGap)
                                {
                                    cols.Add((cStart, x - cGap));
                                    cStart = -1;
                                    cGap = 0;
                                }
                            }
                        }
                        if (cStart >= 0) cols.Add((cStart, sw - 1 - cGap));
                        if (r == 2 && cols.Count == 5)
                        {
                            cols[3] = (cols[3].x0, cols[4].x1);
                            cols.RemoveAt(4);
                        }
                        log.Append($"R{r}:{cols.Count} ");

                        for (int c = 0; c < cols.Count && c < namesByRow[r].Length; c++)
                        {
                            int x0 = Mathf.Max(0, cols[c].x0 - 8);
                            int x1 = Mathf.Min(sw - 1, cols[c].x1 + 8);

                            // Tighten vertical bounds strictly around this single cell
                            int cellYt0 = yt1, cellYt1 = yt0;
                            for (int yt = yt0; yt <= yt1; yt++)
                            {
                                for (int x = x0; x <= x1; x++)
                                {
                                    if (IsInk(x, sh - 1 - yt))
                                    {
                                        if (yt < cellYt0) cellYt0 = yt;
                                        if (yt > cellYt1) cellYt1 = yt;
                                        break;
                                    }
                                }
                            }
                            cellYt0 = Mathf.Max(0, cellYt0 - 8);
                            cellYt1 = Mathf.Min(sh - 1, cellYt1 + 8);

                            int cw = x1 - x0 + 1;
                            int ch = cellYt1 - cellYt0 + 1;
                            int unityY0 = sh - 1 - cellYt1;
                            Color32[] sub = CopyRegion(px, sw, x0, unityY0, cw, ch);
                            FloodRemoveBackground(sub, cw, ch, tol: 58);
                            ClearLargeWhitePockets(sub, cw, ch, minPocketPixels: 240);
                            DeFringeStickerEdges(sub, cw, ch);
                            SaveSpritePngWithSize($"{SpriteOutDir}/{namesByRow[r][c]}.png", sub, cw, ch, null, 1024);
                        }
                    }
                    Object.DestroyImmediate(tex);
                }
            }

            // 3. Clean Winding Dirt Road Level Map Backdrop matching Desihn ele (1).jpeg (zero baked level plates)
            GenerateGooRunnersLevelMapBackdrop($"{SpriteOutDir}/GR_Bg_LevelMapRoad.png", 540, 960);
            return log.ToString();
        }

        private static void ClearLargeWhitePockets(Color32[] px, int w, int h, int minPocketPixels)
        {
            var visited = new bool[w * h];
            var q = new Queue<int>();
            var comp = new List<int>();

            bool IsPureWhite(Color32 c) => c.a > 20 && c.r > 238 && c.g > 238 && c.b > 238 && Mathf.Abs(c.r - c.b) < 12;

            for (int start = 0; start < w * h; start++)
            {
                if (visited[start] || !IsPureWhite(px[start])) continue;
                comp.Clear();
                visited[start] = true;
                q.Enqueue(start);
                while (q.Count > 0)
                {
                    int idx = q.Dequeue();
                    comp.Add(idx);
                    int x = idx % w, y = idx / w;
                    if (x > 0 && !visited[idx - 1] && IsPureWhite(px[idx - 1])) { visited[idx - 1] = true; q.Enqueue(idx - 1); }
                    if (x + 1 < w && !visited[idx + 1] && IsPureWhite(px[idx + 1])) { visited[idx + 1] = true; q.Enqueue(idx + 1); }
                    if (y > 0 && !visited[idx - w] && IsPureWhite(px[idx - w])) { visited[idx - w] = true; q.Enqueue(idx - w); }
                    if (y + 1 < h && !visited[idx + w] && IsPureWhite(px[idx + w])) { visited[idx + w] = true; q.Enqueue(idx + w); }
                }
                if (comp.Count >= minPocketPixels)
                {
                    for (int i = 0; i < comp.Count; i++) px[comp[i]] = new Color32(0, 0, 0, 0);
                }
            }
        }

        private static void DeFringeStickerEdges(Color32[] px, int w, int h)
        {
            var clearList = new List<int>();
            for (int pass = 0; pass < 2; pass++)
            {
                clearList.Clear();
                for (int y = 1; y < h - 1; y++)
                {
                    for (int x = 1; x < w - 1; x++)
                    {
                        int idx = y * w + x;
                        Color32 c = px[idx];
                        if (c.a == 0) continue;
                        bool touchesTransparent = px[idx - 1].a == 0 || px[idx + 1].a == 0 || px[idx - w].a == 0 || px[idx + w].a == 0;
                        if (!touchesTransparent) continue;

                        int minC = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
                        int maxC = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                        int chroma = maxC - minC;
                        // Clear neutral bright-white/grey sticker fringe left from JPEG/PNG anti-aliasing
                        if (minC > 195 && chroma < 28)
                        {
                            clearList.Add(idx);
                        }
                        else if (minC > 165 && chroma < 24)
                        {
                            px[idx] = new Color32(c.r, c.g, c.b, (byte)(c.a * 0.45f));
                        }
                    }
                }
                for (int i = 0; i < clearList.Count; i++) px[clearList[i]] = new Color32(0, 0, 0, 0);
            }
        }

        private static void SaveSpritePngWithSize(string path, Color32[] pixels, int w, int h, Vector4? border, int maxSize)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.Apply();
            File.WriteAllBytes(path, ImageConversion.EncodeToPNG(tex));
            Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(path) is TextureImporter ti)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = false;
                ti.maxTextureSize = maxSize;
                if (border.HasValue) ti.spriteBorder = border.Value;
                ti.SaveAndReimport();
            }
        }

        private static void GenerateGooRunnersLevelMapBackdrop(string path, int w, int h)
        {
            var px = new Color32[w * h];
            Color skyTop = new Color(0.52f, 0.84f, 0.96f);
            Color skyBot = new Color(0.84f, 0.95f, 0.97f);
            Color hillFar = new Color(0.50f, 0.79f, 0.46f);
            Color hillNear = new Color(0.39f, 0.69f, 0.35f);
            Color grassBright = new Color(0.51f, 0.76f, 0.36f);
            Color grassEdge = new Color(0.41f, 0.64f, 0.28f);
            Color treeLight = new Color(0.34f, 0.67f, 0.31f);
            Color treeDark = new Color(0.24f, 0.54f, 0.23f);
            Color roadMain = new Color(0.85f, 0.77f, 0.61f);
            Color roadCenter = new Color(0.90f, 0.83f, 0.68f);
            Color curbBrick = new Color(0.76f, 0.42f, 0.28f);
            Color curbDark = new Color(0.54f, 0.28f, 0.18f);

            bool InCloud(float nx, float ny, float cx, float cy, float s)
            {
                if (ny < cy - 0.015f * s) return false;
                float d1 = Vector2.Distance(new Vector2(nx, ny * 1.6f), new Vector2(cx, cy * 1.6f));
                float d2 = Vector2.Distance(new Vector2(nx, ny * 1.6f), new Vector2(cx - 0.08f * s, (cy - 0.005f) * 1.6f));
                float d3 = Vector2.Distance(new Vector2(nx, ny * 1.6f), new Vector2(cx + 0.08f * s, (cy - 0.005f) * 1.6f));
                return d1 < 0.095f * s || d2 < 0.068f * s || d3 < 0.072f * s;
            }

            for (int y = 0; y < h; y++)
            {
                float ny = (float)y / h;
                for (int x = 0; x < w; x++)
                {
                    float nx = (float)x / w;
                    Color c;

                    float peakFar = 0.76f + 0.09f * Mathf.Sin(nx * 5.0f - 0.4f) + 0.03f * Mathf.Cos(nx * 10.5f);
                    float peakNear = 0.69f + 0.055f * Mathf.Sin(nx * 4.2f + 1.2f) + 0.02f * Mathf.Sin(nx * 9.0f);

                    if (ny > peakFar)
                    {
                        float skyT = Mathf.Clamp01((ny - 0.70f) / 0.30f);
                        c = Color.Lerp(skyBot, skyTop, skyT);
                        if (InCloud(nx, ny, 0.16f, 0.89f, 1.0f) || InCloud(nx, ny, 0.84f, 0.87f, 0.92f))
                        {
                            c = Color.Lerp(c, new Color(0.96f, 0.99f, 1f), 0.90f);
                        }
                    }
                    else if (ny > peakNear)
                    {
                        c = Color.Lerp(hillFar, new Color(0.56f, 0.84f, 0.50f), Mathf.Clamp01((ny - peakNear) * 5f));
                    }
                    else
                    {
                        float grassPatch = 0.5f + 0.5f * Mathf.Sin(nx * 13f + ny * 8f);
                        c = Color.Lerp(grassEdge, grassBright, grassPatch * 0.55f + (1f - ny) * 0.35f);

                        // Soft distant hill band
                        if (ny > 0.63f) c = Color.Lerp(hillNear, c, 0.45f);

                        // Winding S-curve dirt path from bottom center up to portal plateau
                        float pathT = Mathf.Clamp01(ny / 0.79f);
                        float pathCenter = 0.50f + 0.13f * Mathf.Sin(pathT * Mathf.PI * 2.1f) - pathT * 0.24f;
                        float halfRoad = Mathf.Lerp(0.23f, 0.105f, pathT);
                        float curbW = Mathf.Lerp(0.032f, 0.015f, pathT);
                        float dx = Mathf.Abs(nx - pathCenter);

                        if (ny < 0.79f && dx < halfRoad + curbW)
                        {
                            if (dx < halfRoad)
                            {
                                float centerBlend = 1f - Mathf.SmoothStep(0f, halfRoad, dx);
                                float grain = 0.5f + 0.5f * Mathf.Sin(nx * 41f + Mathf.Cos(ny * 53f) * 3f);
                                c = Color.Lerp(roadMain, roadCenter, centerBlend * 0.55f + grain * 0.12f);
                            }
                            else
                            {
                                float brickSeg = Mathf.FloorToInt(ny * 44f) % 2 == 0 ? 1f : 0.88f;
                                c = Color.Lerp(curbDark, curbBrick, 0.75f) * brickSeg;
                                c.a = 1f;
                            }
                        }

                        // Lush faceted emerald tree canopies framing outer left & right margins
                        float leftCrown = Mathf.Sin(ny * 22f) * 0.045f + 0.085f;
                        float rightCrown = Mathf.Cos(ny * 19f + 1.0f) * 0.055f + 0.115f;
                        if (ny < 0.76f && (nx < leftCrown || nx > 1f - rightCrown))
                        {
                            float shade = Mathf.Clamp01(Mathf.Abs(Mathf.Sin((nx + ny) * 28f)));
                            c = Color.Lerp(treeDark, treeLight, shade);
                        }
                    }

                    px[y * w + x] = c;
                }
            }

            SaveSpritePngWithSize(path, px, w, h, null, 1024);
        }

        private static void GenerateWoodenShieldCrest(string fileName, int w, int h)
        {
            var px = new Color32[w * h];
            float cx = w * 0.5f;
            float cy = h * 0.56f;

            for (int y = 36; y < h - 10; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float nx = Mathf.Abs(x - cx) / (w * 0.44f);
                    float nyTop = (y - cy) / (h * 0.34f);
                    float nyBot = (cy - y) / (h * 0.48f);

                    float halfWidthAllowed;
                    if (y >= cy)
                    {
                        float t = Mathf.Clamp01(nyTop);
                        halfWidthAllowed = 1.0f - t * 0.42f;
                        if (t > 1.0f) continue;
                    }
                    else
                    {
                        float t = Mathf.Clamp01(nyBot);
                        if (t >= 0.99f) continue;
                        halfWidthAllowed = Mathf.Pow(Mathf.Max(0f, 1f - t * 0.98f), 0.72f);
                    }

                    float edgeDist = halfWidthAllowed - nx;
                    if (y > cy + h * 0.34f * (1f - nx * 0.52f)) continue;
                    float topRimDist = (cy + h * 0.34f * (1f - nx * 0.52f)) - y;
                    float minPx = Mathf.Min(edgeDist * (w * 0.44f), topRimDist);
                    if (minPx < 0f) continue;

                    Color c;
                    if (minPx < 5f)
                    {
                        c = new Color(0.24f, 0.14f, 0.05f, Mathf.Clamp01(minPx * 0.45f));
                    }
                    else if (minPx < 30f)
                    {
                        float gShade = 0.75f + 0.25f * (float)y / h;
                        float innerBevel = (minPx - 5f) / 25f;
                        Color gLight = new Color(0.98f, 0.84f, 0.42f);
                        Color gDark = new Color(0.72f, 0.48f, 0.14f);
                        c = Color.Lerp(gLight, gDark, Mathf.Abs(innerBevel - 0.35f)) * gShade;
                        c.a = 1f;
                    }
                    else if (minPx < 35f)
                    {
                        c = new Color(0.28f, 0.16f, 0.06f, 1f);
                    }
                    else
                    {
                        int plankIdx = Mathf.FloorToInt((x - cx) / 58f);
                        float seamDist = Mathf.Abs(((x - cx) % 58f + 58f) % 58f - 29f);
                        float plankTone = ((plankIdx & 1) == 0 ? 1.04f : 0.94f);
                        float seam = seamDist > 26.5f ? 0.62f : 1f;
                        float shade = (0.76f + 0.24f * (float)y / h) * plankTone * seam;
                        c = new Color(0.56f * shade, 0.37f * shade, 0.20f * shade, 1f);
                    }
                    px[y * w + x] = c;
                }
            }

            SaveSpritePng($"{SpriteOutDir}/{fileName}", px, w, h, null);
        }
    }
}

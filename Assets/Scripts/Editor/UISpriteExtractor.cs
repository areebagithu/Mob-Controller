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

            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            return "OK: Extracted all polished UI sprites and beveled panel kits into Assets/UI/Sprites/";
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
    }
}

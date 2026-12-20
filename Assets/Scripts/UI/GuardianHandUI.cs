using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSwarm
{
    /// <summary>
    /// Builds the guardian picker at runtime (no scene wiring needed): four round buttons on the right edge
    /// for Leaf / Rock / Water / Vine. Rock, Water and Vine recharge over time; tapping a full one makes the
    /// next few shots that type. Keys 1-4 do the same on PC / WebGL.
    /// </summary>
    public class GuardianHandUI : MonoBehaviour
    {
        private class Slot
        {
            public UnitAgent.GuardianType type;
            public RectTransform root;
            public Image face;
            public Image fill;
            public Image ring;
            public TMP_Text title;
            public TMP_Text counter;
            public Color color;
            public float punch;
            public bool wasReady;
        }

        private CannonController _cannon;
        private GameManager _gameManager;
        private Slot[] _slots;
        private Canvas _canvas;
        private static Sprite _circleSprite;

        public void Bind(CannonController cannon, GameManager gameManager)
        {
            _cannon = cannon;
            _gameManager = gameManager;
            Build();
            if (_cannon != null) _cannon.OnGuardianSelectionChanged += HandleSelectionChanged;
        }

        private void OnDestroy()
        {
            if (_cannon != null) _cannon.OnGuardianSelectionChanged -= HandleSelectionChanged;
            if (_canvas != null) Destroy(_canvas.gameObject);
        }

        private void HandleSelectionChanged()
        {
            if (_slots == null || _cannon == null) return;
            for (int i = 0; i < _slots.Length; i++)
            {
                if (_slots[i].type == _cannon.ActiveGuardianType) _slots[i].punch = 1f;
            }
        }

        private static Sprite CircleSprite()
        {
            if (_circleSprite != null) return _circleSprite;
            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            var px = new Color32[size * size];
            float r = size * 0.5f - 1f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - size * 0.5f + 0.5f;
                    float dy = y - size * 0.5f + 0.5f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    byte a = (byte)(Mathf.Clamp01(r - d) * 255f);
                    px[y * size + x] = new Color32(255, 255, 255, a);
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            _circleSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _circleSprite;
        }

        private void Build()
        {
            var canvasGo = new GameObject("GuardianHandCanvas");
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 15;
            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            var column = new GameObject("GuardianColumn", typeof(RectTransform)).GetComponent<RectTransform>();
            column.SetParent(canvasGo.transform, false);
            column.anchorMin = column.anchorMax = new Vector2(1f, 0.5f);
            column.pivot = new Vector2(1f, 0.5f);
            column.anchoredPosition = new Vector2(-24f, 40f);
            column.sizeDelta = new Vector2(170f, 720f);

            UnitAgent.GuardianType[] types =
            {
                UnitAgent.GuardianType.Leaf, UnitAgent.GuardianType.Rock,
                UnitAgent.GuardianType.Water, UnitAgent.GuardianType.Vine
            };
            Color[] colors =
            {
                new Color(0.36f, 0.82f, 0.36f), new Color(0.62f, 0.55f, 0.48f),
                new Color(0.25f, 0.70f, 1f), new Color(0.15f, 0.62f, 0.32f)
            };
            string[] names = { "LEAF", "ROCK", "WATER", "VINE" };

            _slots = new Slot[types.Length];
            for (int i = 0; i < types.Length; i++)
            {
                _slots[i] = BuildSlot(column, types[i], colors[i], names[i], i);
            }
        }

        private Slot BuildSlot(RectTransform parent, UnitAgent.GuardianType type, Color color, string label, int index)
        {
            Sprite circle = CircleSprite();
            var slot = new Slot { type = type, color = color };

            var root = new GameObject($"Btn_{label}", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 1f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = new Vector2(0f, -90f - index * 178f);
            root.sizeDelta = new Vector2(150f, 150f);
            slot.root = root;

            // Selection ring (shows when this type is active)
            var ringImg = MakeImage("Ring", root, circle, new Color(1f, 0.92f, 0.35f, 0f), new Vector2(172f, 172f));
            slot.ring = ringImg;

            var bg = MakeImage("Back", root, circle, new Color(0.08f, 0.1f, 0.12f, 0.85f), new Vector2(150f, 150f));

            var fill = MakeImage("Charge", root, circle, color, new Vector2(150f, 150f));
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Radial360;
            fill.fillOrigin = (int)Image.Origin360.Top;
            fill.fillClockwise = true;
            slot.fill = fill;

            var face = MakeImage("Face", root, circle, Color.Lerp(color, Color.white, 0.15f), new Vector2(118f, 118f));
            slot.face = face;

            var btn = root.gameObject.AddComponent<Button>();
            btn.targetGraphic = face;
            btn.transition = Selectable.Transition.None;
            UnitAgent.GuardianType captured = type;
            btn.onClick.AddListener(() =>
            {
                if (_cannon != null && _cannon.TrySelectGuardianType(captured)) slot.punch = 1f;
                else slot.punch = 0.35f;
            });

            slot.title = MakeText("Title", root, label, 30f, Color.white, new Vector2(0f, 6f));
            MakeText("Key", root, (index + 1).ToString(), 22f, new Color(1f, 1f, 1f, 0.7f), new Vector2(0f, -38f));
            slot.counter = MakeText("Counter", root, string.Empty, 30f, new Color(1f, 0.92f, 0.35f), new Vector2(-62f, 58f));
            return slot;
        }

        private static Image MakeImage(string name, RectTransform parent, Sprite sprite, Color color, Vector2 size)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            return img;
        }

        private static TMP_Text MakeText(string name, RectTransform parent, string text, float size, Color color, Vector2 pos)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(150f, 50f);
            var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.raycastTarget = false;
            tmp.outlineWidth = 0.2f;
            tmp.outlineColor = new Color32(0, 0, 0, 200);
            return tmp;
        }

        private void Update()
        {
            if (_slots == null || _cannon == null) return;

            bool visible = _gameManager == null || _gameManager.IsPlaying || _gameManager.CurrentState == GameManager.GameState.Paused;
            if (_canvas != null && _canvas.enabled != visible) _canvas.enabled = visible;
            if (!visible) return;

            for (int i = 0; i < _slots.Length; i++)
            {
                Slot s = _slots[i];
                float charge = _cannon.GetSpecialCharge01(s.type);
                bool active = _cannon.ActiveGuardianType == s.type;
                bool ready = charge >= 0.999f;

                s.fill.fillAmount = active && s.type != UnitAgent.GuardianType.Leaf ? 1f : charge;
                s.face.color = ready || active
                    ? Color.Lerp(s.color, Color.white, 0.15f)
                    : new Color(s.color.r * 0.45f, s.color.g * 0.45f, s.color.b * 0.45f, 1f);

                float ringPulse = active ? 0.75f + Mathf.Sin(Time.unscaledTime * 8f) * 0.25f : 0f;
                s.ring.color = new Color(1f, 0.92f, 0.35f, ringPulse);
                s.counter.text = active && s.type != UnitAgent.GuardianType.Leaf ? $"x{_cannon.ActiveSpecialShotsLeft}" : string.Empty;

                // A gentle bounce the moment a button becomes ready, so the player notices
                if (ready && !s.wasReady && s.type != UnitAgent.GuardianType.Leaf) s.punch = 0.8f;
                s.wasReady = ready;

                s.punch = Mathf.MoveTowards(s.punch, 0f, Time.unscaledDeltaTime * 4f);
                float scale = 1f + Mathf.Sin(s.punch * Mathf.PI) * 0.18f + (ready && !active && s.type != UnitAgent.GuardianType.Leaf ? Mathf.Sin(Time.unscaledTime * 5f + i) * 0.03f : 0f);
                s.root.localScale = Vector3.one * scale;
            }
        }
    }
}

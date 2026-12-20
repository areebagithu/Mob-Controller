using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Root Pipe: friendly guardians that run into the mouth disappear inside a hollow root tunnel,
    /// travel along it (a visible bulge moves through the pipe), and pop out of the far end multiplied (x2 by default).
    /// Built at runtime by LevelManager from LevelData.PipeSpec.
    /// </summary>
    public class MobPipe : MonoBehaviour
    {
        private struct Traveller
        {
            public ObjectPool pool;
            public int hp;
            public int damage;
            public bool champion;
            public float y;
            public float startTime;
            public int gateStart;
            public int gateCount;
        }

        private const int SegmentCount = 9;

        private int _multiplier = 2;
        private float _travelTime = 0.9f;
        private Vector3 _entry;
        private Vector3 _exit;
        private float _archHeight = 2.4f;

        private EcoSwarmConfig _config;
        private GameManager _gameManager;
        private FeedbackManager _feedbackManager;
        private CrowdFormationManager _crowdManager;
        private ObjectPool _fallbackPool;

        private readonly List<Traveller> _travellers = new List<Traveller>(64);
        private readonly List<int> _gateIdStore = new List<int>(256);
        private Transform[] _segments;
        private Vector3[] _segmentBaseScale;
        private Transform _entryMouth;
        private Transform _exitMouth;
        private Vector3 _entryMouthScale;
        private Vector3 _exitMouthScale;
        private float _entryPulse;
        private float _exitPulse;
        private TMP_Text _label;
        private Vector3 _labelBaseScale;
        private int _pipeId;
        private float _introTimer = 1.4f;

        public void Configure(
            Vector3 entry,
            Vector3 exit,
            int multiplier,
            float travelTime,
            EcoSwarmConfig config,
            GameManager gameManager,
            FeedbackManager feedbackManager,
            CrowdFormationManager crowdManager,
            ObjectPool fallbackPool,
            Material bodyMat,
            Material bandMat,
            TMP_FontAsset font)
        {
            _entry = new Vector3(entry.x, 0f, entry.z);
            _exit = new Vector3(exit.x, 0f, exit.z);
            _multiplier = Mathf.Max(2, multiplier);
            _travelTime = Mathf.Clamp(travelTime, 0.3f, 3f);
            _config = config;
            _gameManager = gameManager;
            _feedbackManager = feedbackManager;
            _crowdManager = crowdManager;
            _fallbackPool = fallbackPool;
            _pipeId = GetInstanceID();
            _archHeight = Mathf.Clamp(Vector3.Distance(_entry, _exit) * 0.28f, 1.8f, 3.2f);

            transform.position = _entry;
            BuildEntryTrigger();
            BuildVisuals(bodyMat, bandMat, font);
        }

        private void BuildEntryTrigger()
        {
            var col = gameObject.AddComponent<BoxCollider>();
            col.isTrigger = true;
            col.center = new Vector3(0f, 0.7f, 0f);
            col.size = new Vector3(2.35f, 1.5f, 1.05f);

            var rb = gameObject.AddComponent<Rigidbody>();
            rb.useGravity = false;
            rb.isKinematic = true;

            int layer = LayerMask.NameToLayer("GateTrigger");
            if (layer >= 0) gameObject.layer = layer;
        }

        private Vector3 PointOnPipe(float t)
        {
            // Quadratic arc: rises from the mouth, peaks in the middle, drops into the exit mouth
            Vector3 flat = Vector3.Lerp(_entry, _exit, t);
            float y = 0.95f + Mathf.Sin(t * Mathf.PI) * _archHeight;
            return new Vector3(flat.x, y, flat.z);
        }

        private void BuildVisuals(Material bodyMat, Material bandMat, TMP_FontAsset font)
        {
            var visualRoot = new GameObject("PipeVisuals").transform;
            visualRoot.SetParent(transform, false);
            visualRoot.position = Vector3.zero;

            // Arched tube segments
            _segments = new Transform[SegmentCount];
            _segmentBaseScale = new Vector3[SegmentCount];
            for (int i = 0; i < SegmentCount; i++)
            {
                float t0 = (i + 0.15f) / (SegmentCount + 0.3f);
                float t1 = (i + 1.15f) / (SegmentCount + 0.3f);
                Vector3 a = PointOnPipe(t0);
                Vector3 b = PointOnPipe(t1);
                Vector3 mid = (a + b) * 0.5f;
                Vector3 dir = b - a;
                float len = dir.magnitude;

                var seg = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                seg.name = $"PipeSegment_{i}";
                Destroy(seg.GetComponent<Collider>());
                seg.transform.SetParent(visualRoot, true);
                seg.transform.position = mid;
                seg.transform.rotation = Quaternion.FromToRotation(Vector3.up, dir.normalized);
                // Sleek translucent glowing conduit segments so track visibility stays crisp
                Vector3 scale = new Vector3(0.46f, len * 0.5f + 0.04f, 0.46f);
                seg.transform.localScale = scale;
                Material beamMat = RuntimeMaterials.Get(new Color(0.28f, 0.88f, 1.00f), bodyMat, 0.65f);
                if (beamMat != null) seg.GetComponent<Renderer>().sharedMaterial = beamMat;
                _segments[i] = seg.transform;
                _segmentBaseScale[i] = scale;

                // Decorative bands every other segment
                if (i % 2 == 1 && bandMat != null)
                {
                    var band = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                    band.name = $"PipeBand_{i}";
                    Destroy(band.GetComponent<Collider>());
                    band.transform.SetParent(seg.transform, false);
                    band.transform.localScale = new Vector3(1.32f, 0.14f, 1.32f);
                    band.GetComponent<Renderer>().sharedMaterial = bandMat;
                }
            }

            _entryMouth = BuildMouth("EntryMouth", visualRoot, _entry, bodyMat, bandMat, true);
            _exitMouth = BuildMouth("ExitMouth", visualRoot, _exit, bodyMat, bandMat, false);
            _entryMouthScale = _entryMouth.localScale;
            _exitMouthScale = _exitMouth.localScale;

            // Big multiplier label above the entry portal
            var labelObj = new GameObject("PipeLabel");
            labelObj.transform.SetParent(transform, false);
            labelObj.transform.localPosition = new Vector3(0f, 1.65f, -0.25f);
            labelObj.transform.localRotation = Quaternion.Euler(32f, 0f, 0f);
            var tmp = labelObj.AddComponent<TextMeshPro>();
            if (font != null) tmp.font = font;
            tmp.text = $"x{_multiplier}";
            tmp.fontSize = 8.0f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.94f, 0.35f);
            tmp.outlineWidth = 0.22f;
            tmp.outlineColor = new Color32(28, 16, 8, 245);
            tmp.GetComponent<RectTransform>().sizeDelta = new Vector2(4f, 2f);
            _label = tmp;
            _labelBaseScale = labelObj.transform.localScale;

            // Exit portal sign
            var exitSign = new GameObject("PipeExitSign");
            exitSign.transform.SetParent(visualRoot, false);
            exitSign.transform.position = _exit + new Vector3(0f, 1.55f, 0f);
            exitSign.transform.rotation = Quaternion.Euler(32f, 0f, 0f);
            var exitTmp = exitSign.AddComponent<TextMeshPro>();
            if (font != null) exitTmp.font = font;
            exitTmp.text = "OUT";
            exitTmp.fontSize = 4.5f;
            exitTmp.fontStyle = FontStyles.Bold;
            exitTmp.alignment = TextAlignmentOptions.Center;
            exitTmp.color = new Color(0.45f, 0.98f, 1.0f);
            exitTmp.outlineWidth = 0.20f;
            exitTmp.outlineColor = new Color32(10, 24, 38, 240);
            exitTmp.GetComponent<RectTransform>().sizeDelta = new Vector2(3f, 1.2f);
        }

        private Transform BuildMouth(string name, Transform parent, Vector3 pos, Material bodyMat, Material bandMat, bool isEntry)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = new Vector3(pos.x, 0.04f, pos.z);

            // Stylized ground warp portal: dark core + vibrant orange (IN) or cyan (OUT) glowing ring
            Material ringCol = isEntry
                ? RuntimeMaterials.Get(new Color(1.00f, 0.62f, 0.12f), bandMat, 0.9f)
                : RuntimeMaterials.Get(new Color(0.18f, 0.85f, 1.00f), bodyMat, 0.9f);
            Material dark = RuntimeMaterials.Get(new Color(0.06f, 0.05f, 0.09f), bodyMat);
            RuntimeMaterials.Prim(PrimitiveType.Cylinder, "PortalRim", root, Vector3.zero, Vector3.zero, new Vector3(2.20f, 0.08f, 2.20f), ringCol);
            RuntimeMaterials.Prim(PrimitiveType.Cylinder, "PortalHole", root, new Vector3(0f, 0.05f, 0f), Vector3.zero, new Vector3(1.55f, 0.07f, 1.55f), dark);
            return root;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_gameManager == null || !_gameManager.IsPlaying) return;
            if (!other.TryGetComponent<UnitAgent>(out var unit)) return;
            if (unit.UnitTeam != UnitAgent.Team.Friendly || unit.IsConsumed || unit.IsDying) return;
            if (unit.HasTriggeredGate(_pipeId)) return;

            if (_gateIdStore.Count > 4096) CompactGateStore();
            int gateStart = _gateIdStore.Count;
            unit.CopyTriggeredGatesTo(_gateIdStore);

            _travellers.Add(new Traveller
            {
                pool = unit.OwnerPool != null ? unit.OwnerPool : _fallbackPool,
                hp = unit.SpawnBaseHP,
                damage = unit.SpawnBaseDamage,
                champion = unit.IsChampion,
                y = unit.transform.position.y,
                startTime = Time.time,
                gateStart = gateStart,
                gateCount = _gateIdStore.Count - gateStart
            });

            unit.Consume();
            _entryPulse = 1f;
            _feedbackManager?.OnPipeEntered(_entry);
        }

        private void CompactGateStore()
        {
            if (_travellers.Count == 0) _gateIdStore.Clear();
        }

        private void Update()
        {
            float now = Time.time;
            bool playing = _gameManager != null && (_gameManager.IsPlaying || _gameManager.IsVictorySurge);

            for (int i = _travellers.Count - 1; i >= 0; i--)
            {
                if (!playing)
                {
                    _travellers.RemoveAt(i);
                    continue;
                }
                if (now - _travellers[i].startTime >= _travelTime)
                {
                    Traveller tr = _travellers[i];
                    _travellers.RemoveAt(i);
                    Release(tr);
                }
            }
            if (_travellers.Count == 0) _gateIdStore.Clear();

            AnimatePipe(now);

            if (_introTimer > 0f && _gameManager != null && _gameManager.IsPlaying)
            {
                _introTimer -= Time.deltaTime;
                if (_introTimer <= 0f)
                {
                    _feedbackManager?.ShowWorldPopup(_entry + Vector3.up * 3.4f, $"PIPE x{_multiplier}! AIM HERE", new Color(1f, 0.95f, 0.45f));
                }
            }
        }

        private void Release(Traveller tr)
        {
            if (tr.pool == null) return;

            int count = _crowdManager != null ? _crowdManager.ReserveAvailableSlots(_multiplier) : _multiplier;
            if (count <= 0) count = 1; // the guardian that went in always comes back out

            for (int i = 0; i < count; i++)
            {
                float side = count == 1 ? 0f : Mathf.Lerp(-0.75f, 0.75f, (float)i / (count - 1));
                Vector3 pos = new Vector3(_exit.x + side + Random.Range(-0.12f, 0.12f), tr.y, _exit.z + 0.75f + Random.Range(0f, 0.25f));
                GameObject obj = tr.pool.Get(pos, Quaternion.identity);
                if (obj == null || !obj.TryGetComponent<UnitAgent>(out var clone)) continue;

                // Keep 1st unit as Champion if a Champion entered; extra clones exit as standard boosted guardians
                bool spawnAsChampion = tr.champion && i == 0;
                clone.Initialize(UnitAgent.Team.Friendly, tr.pool, _config, _gameManager, _feedbackManager, tr.hp, tr.damage, spawnAsChampion);
                clone.MarkGatesTriggered(_gateIdStore, tr.gateStart, tr.gateCount);
                clone.MarkGateTriggered(_pipeId);
                clone.TriggerVaultJump();
                clone.ApplyExternalPush(new Vector3(side * 2.2f, 0f, 3.6f), 0.24f);
                if (i > 0) _gameManager?.RegisterGuardianSpawned();
            }

            _exitPulse = 1f;
            _feedbackManager?.OnPipeExited(_exit, count);
        }

        private void AnimatePipe(float now)
        {
            // Bulges travelling through the tube, one per guardian inside
            if (_segments != null)
            {
                for (int s = 0; s < _segments.Length; s++)
                {
                    if (_segments[s] == null) continue;
                    float segT = (s + 0.65f) / (_segments.Length + 0.3f);
                    float bulge = 0f;
                    for (int i = 0; i < _travellers.Count; i++)
                    {
                        float p = Mathf.Clamp01((now - _travellers[i].startTime) / _travelTime);
                        float d = Mathf.Abs(p - segT);
                        if (d < 0.14f) bulge = Mathf.Max(bulge, 1f - d / 0.14f);
                    }
                    Vector3 b = _segmentBaseScale[s];
                    float swell = 1f + bulge * 0.28f;
                    _segments[s].localScale = new Vector3(b.x * swell, b.y, b.z * swell);
                }
            }

            _entryPulse = Mathf.MoveTowards(_entryPulse, 0f, Time.deltaTime * 6f);
            _exitPulse = Mathf.MoveTowards(_exitPulse, 0f, Time.deltaTime * 5f);
            if (_entryMouth != null) _entryMouth.localScale = _entryMouthScale * (1f + Mathf.Sin(_entryPulse * Mathf.PI) * 0.12f);
            if (_exitMouth != null) _exitMouth.localScale = _exitMouthScale * (1f + Mathf.Sin(_exitPulse * Mathf.PI) * 0.18f);
            if (_label != null)
            {
                float bob = Mathf.Sin(now * 3.2f + _pipeId * 0.01f) * 0.08f;
                _label.transform.localPosition = new Vector3(0f, 1.65f + bob, -0.25f);
                _label.transform.localScale = _labelBaseScale * (1f + Mathf.Sin(_entryPulse * Mathf.PI) * 0.22f);
            }
        }
    }
}

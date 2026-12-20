using TMPro;
using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Flanking enemy sub-base for multi-base levels (Levels 4-5).
    /// Displays bold 3D HP typography, spawns flank defenders, and awards bonus Energy when destroyed.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    [RequireComponent(typeof(Rigidbody))]
    public class EnemyOutpost : MonoBehaviour, IDamageable
    {
        private int _currentHP = 18;
        private int _maxHP = 18;
        private float _spawnInterval = 4.6f;
        private int _waveSize = 1;
        private float _spawnTimer = 1.8f;
        private float _hitFlashTimer;
        private bool _isDestroyed;

        private EcoSwarmConfig _config;
        private ObjectPool _enemyPool;
        private GameManager _gameManager;
        private FeedbackManager _feedbackManager;
        private EnemyBase _mainBase;
        private TMP_Text _hpLabel;
        private Renderer _bodyRenderer;
        private BoxCollider _collider;
        private GameObject _intactVisual;
        private GameObject _ruinVisual;
        private Color _baseColor = Color.white;
        private Vector3 _baseScale = Vector3.one;

        public bool IsDestroyed => _isDestroyed;
        public int CurrentHP => _currentHP;

        public void Configure(
            int maxHp,
            float spawnInterval,
            int waveSize,
            EcoSwarmConfig cfg,
            ObjectPool enemyPool,
            GameManager gm,
            FeedbackManager fb,
            EnemyBase mainBase,
            Material bodyMat,
            Material roofMat,
            Material accentMat,
            TMP_FontAsset font)
        {
            _maxHP = Mathf.Max(4, maxHp);
            _currentHP = _maxHP;
            _spawnInterval = Mathf.Max(2.2f, spawnInterval);
            _waveSize = Mathf.Clamp(waveSize, 1, 3);
            _spawnTimer = 1.4f;
            _isDestroyed = false;

            _config = cfg;
            _enemyPool = enemyPool;
            _gameManager = gm;
            _feedbackManager = fb;
            _mainBase = mainBase;

            _collider = GetComponent<BoxCollider>();
            _collider.isTrigger = true;
            _collider.size = new Vector3(1.8f, 2.0f, 1.6f);
            _collider.center = new Vector3(0f, 0.9f, 0f);

            var rb = GetComponent<Rigidbody>();
            rb.useGravity = false;
            rb.isKinematic = true;

            _baseScale = transform.localScale;
            BuildVisuals(bodyMat, roofMat, accentMat, font);
            RefreshHpLabel();
        }

        private void BuildVisuals(Material bodyMat, Material roofMat, Material accentMat, TMP_FontAsset font)
        {
            _intactVisual = new GameObject("IntactOutpost");
            _intactVisual.transform.SetParent(transform, false);

            var body = CreatePrim(PrimitiveType.Cube, "Body", _intactVisual.transform,
                new Vector3(0f, 0.85f, 0f), new Vector3(1.65f, 1.70f, 1.45f), bodyMat);
            _bodyRenderer = body.GetComponent<Renderer>();
            if (_bodyRenderer != null) _baseColor = MaterialTintUtility.GetSharedColor(_bodyRenderer, Color.white);

            CreatePrim(PrimitiveType.Cube, "Roof", _intactVisual.transform,
                new Vector3(0f, 1.80f, 0f), new Vector3(1.85f, 0.24f, 1.62f), roofMat != null ? roofMat : bodyMat);
            CreatePrim(PrimitiveType.Cylinder, "Stack", _intactVisual.transform,
                new Vector3(0f, 2.18f, 0.15f), new Vector3(0.42f, 0.36f, 0.42f), roofMat != null ? roofMat : bodyMat);
            CreatePrim(PrimitiveType.Cube, "Trim", _intactVisual.transform,
                new Vector3(0f, 0.18f, -0.74f), new Vector3(1.70f, 0.24f, 0.08f), accentMat != null ? accentMat : bodyMat);

            var lblObj = new GameObject("OutpostHpText");
            lblObj.transform.SetParent(_intactVisual.transform, false);
            lblObj.transform.localPosition = new Vector3(0f, 1.10f, -0.82f);
            lblObj.transform.localRotation = Quaternion.Euler(26f, 0f, 0f);
            var tmp = lblObj.AddComponent<TextMeshPro>();
            if (font != null) tmp.font = font;
            tmp.fontSize = 6.2f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = Color.white;
            tmp.outlineWidth = 0.22f;
            tmp.outlineColor = new Color32(18, 12, 18, 245);
            tmp.GetComponent<RectTransform>().sizeDelta = new Vector2(2.6f, 1.5f);
            _hpLabel = tmp;

            _ruinVisual = new GameObject("RuinPad");
            _ruinVisual.transform.SetParent(transform, false);
            CreatePrim(PrimitiveType.Cube, "ScorchPad", _ruinVisual.transform,
                new Vector3(0f, 0.05f, 0f), new Vector3(1.80f, 0.10f, 1.60f), roofMat != null ? roofMat : bodyMat);
            _ruinVisual.SetActive(false);
        }

        private static GameObject CreatePrim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            Collider c = go.GetComponent<Collider>();
            if (c != null) Destroy(c);
            Renderer r = go.GetComponent<Renderer>();
            if (r != null && mat != null) r.sharedMaterial = mat;
            return go;
        }

        private void Update()
        {
            if (_hitFlashTimer > 0f)
            {
                _hitFlashTimer = Mathf.Max(0f, _hitFlashTimer - Time.deltaTime);
                float t = _hitFlashTimer / 0.10f;
                transform.localScale = Vector3.Lerp(_baseScale, _baseScale * 0.92f, Mathf.Sin(t * Mathf.PI));
                if (_bodyRenderer != null)
                {
                    MaterialTintUtility.SetColor(_bodyRenderer, Color.Lerp(_baseColor, Color.white, t * 0.7f));
                }
            }
            else if (transform.localScale != _baseScale)
            {
                transform.localScale = _baseScale;
                if (_bodyRenderer != null) MaterialTintUtility.SetColor(_bodyRenderer, _baseColor);
            }

            if (_isDestroyed || _gameManager == null || !_gameManager.IsPlaying || _enemyPool == null || _config == null)
            {
                return;
            }

            _spawnTimer += Time.deltaTime;
            if (_spawnTimer >= _spawnInterval)
            {
                _spawnTimer = 0f;
                SpawnFlankDefenders();
            }
        }

        private void SpawnFlankDefenders()
        {
            Vector3 origin = transform.position + new Vector3(0f, 0.5f, -1.25f);
            for (int i = 0; i < _waveSize; i++)
            {
                float xJitter = (_waveSize > 1 ? (i - (_waveSize - 1) * 0.5f) * 0.65f : 0f) + Random.Range(-0.18f, 0.18f);
                Vector3 pos = new Vector3(Mathf.Clamp(origin.x + xJitter, -4.9f, 4.9f), origin.y, origin.z);
                GameObject enemyObj = _enemyPool.Get(pos, Quaternion.Euler(0f, 180f, 0f));
                if (enemyObj.TryGetComponent<UnitAgent>(out var unit))
                {
                    unit.Initialize(UnitAgent.Team.Enemy, _enemyPool, _config, _gameManager, _feedbackManager, 2, 1);
                }
            }
        }

        public bool ApplyDamage(int amount, Vector3 hitPoint, GameObject source)
        {
            if (_isDestroyed || _gameManager == null || !_gameManager.IsPlaying) return _isDestroyed;
            TakeOutpostDamage(Mathf.Max(1, amount), hitPoint);
            return _isDestroyed;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_isDestroyed || _gameManager == null || !_gameManager.IsPlaying) return;
            if (!other.TryGetComponent<UnitAgent>(out var unit)) return;
            if (unit.UnitTeam != UnitAgent.Team.Friendly || unit.IsConsumed || unit.IsDying) return;

            int dmg = Mathf.Max(1, unit.BaseDamage);
            Vector3 hitPos = unit.transform.position;
            unit.Consume();
            TakeOutpostDamage(dmg, hitPos);
        }

        private void TakeOutpostDamage(int dmg, Vector3 hitPos)
        {
            _currentHP = Mathf.Max(0, _currentHP - dmg);
            _hitFlashTimer = 0.10f;
            RefreshHpLabel();
            _feedbackManager?.OnEnemyBaseHit(hitPos + Vector3.up * 0.9f, dmg, false);

            if (_currentHP <= 0)
            {
                DestroyOutpost();
            }
        }

        public void DestroyForVictorySurge()
        {
            if (_isDestroyed) return;
            DestroyOutpost(awardBonus: false);
        }

        private void DestroyOutpost(bool awardBonus = true)
        {
            _isDestroyed = true;
            if (_collider != null) _collider.enabled = false;
            if (_intactVisual != null) _intactVisual.SetActive(false);
            if (_ruinVisual != null) _ruinVisual.SetActive(true);

            _feedbackManager?.OnOutpostDestroyed(transform.position, awardBonus ? 25 : 0);
            if (awardBonus)
            {
                _gameManager?.AddRunBonusEnergy(25);
                if (_mainBase != null && _mainBase.IsShieldActive)
                {
                    _mainBase.WeakenBossShield();
                }
            }
        }

        private void RefreshHpLabel()
        {
            if (_hpLabel != null)
            {
                _hpLabel.text = _currentHP.ToString();
            }
        }
    }
}

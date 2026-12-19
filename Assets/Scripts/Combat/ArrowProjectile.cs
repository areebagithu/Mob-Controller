using UnityEngine;

namespace EcoSwarm
{
    /// <summary>
    /// Pooled arrow/bolt projectile used by ranged Archer units (Friendly Archer & Enemy Archer).
    /// Respects FactionSide identification via UnitIdentity and IDamageable targets.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ArrowProjectile : MonoBehaviour, IPoolable
    {
        [SerializeField] private float speed = 16f;
        [SerializeField] private float maxLifetime = 1.6f;

        private ObjectPool _ownerPool;
        private FactionSide _sourceFaction;
        private int _damage = 1;
        private Vector3 _direction = Vector3.forward;
        private float _elapsed;
        private bool _consumed;

        public void Launch(FactionSide faction, int damage, Vector3 dir, ObjectPool pool)
        {
            _sourceFaction = faction;
            _damage = Mathf.Max(1, damage);
            _direction = dir.sqrMagnitude > 0.001f ? dir.normalized : Vector3.forward;
            _ownerPool = pool;
            _elapsed = 0f;
            _consumed = false;
            transform.rotation = Quaternion.LookRotation(_direction);
        }

        public void OnSpawnedFromPool()
        {
            _elapsed = 0f;
            _consumed = false;
        }

        public void OnReturnedToPool()
        {
            _consumed = true;
        }

        private void Update()
        {
            if (_consumed) return;
            _elapsed += Time.deltaTime;
            transform.position += _direction * (speed * Time.deltaTime);

            if (_elapsed >= maxLifetime)
            {
                Despawn();
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_consumed) return;

            if (other.TryGetComponent<UnitAgent>(out var unit))
            {
                bool hitHostile = (_sourceFaction == FactionSide.Friendly && unit.UnitTeam == UnitAgent.Team.Enemy)
                               || (_sourceFaction == FactionSide.Enemy && unit.UnitTeam == UnitAgent.Team.Friendly);
                if (!hitHostile || unit.IsConsumed) return;

                unit.ApplyDamage(_damage, transform.position, gameObject);
                Despawn();
                return;
            }

            if (_sourceFaction == FactionSide.Friendly && other.TryGetComponent<EnemyBase>(out var enemyBase))
            {
                enemyBase.ApplyDamage(_damage, transform.position, gameObject);
                Despawn();
            }
        }

        private void Despawn()
        {
            if (_consumed) return;
            _consumed = true;
            if (_ownerPool != null) _ownerPool.Return(gameObject);
            else gameObject.SetActive(false);
        }
    }
}

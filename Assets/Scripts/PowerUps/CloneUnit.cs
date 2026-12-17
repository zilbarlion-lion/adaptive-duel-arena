using AdaptiveDuelArena.Arena;
using AdaptiveDuelArena.Combat;
using UnityEngine;

namespace AdaptiveDuelArena.PowerUps
{
    /// <summary>
    /// Temporary allied clone spawned by the Clone power-up. Moves around the arena,
    /// avoids cover, and fires supportive bolts at the opponent to deal damage and distract.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(CircleCollider2D))]
    [RequireComponent(typeof(Health))]
    public class CloneUnit : MonoBehaviour
    {
        private Rigidbody2D _rb;
        private Health _health;
        private SpriteRenderer _spriteRenderer;

        private Transform _ownerTransform;
        private Transform _targetTransform;
        private int _teamId;
        private float _lifetime;
        private float _remaining;

        private float _moveSpeed;
        private float _fireCooldown;
        private float _fireTimer;
        private float _damage;
        private float _strafeSign = 1f;
        private float _strafeTimer;
        private Color _coreColor;
        private Color _glowColor;

        private readonly RaycastHit2D[] _hits = new RaycastHit2D[4];
        private ContactFilter2D _obstacleFilter;

        public void Initialize(
            Transform owner,
            Transform target,
            int teamId,
            float duration,
            Color primaryColor,
            Color accentColor,
            bool isBossClone)
        {
            _ownerTransform = owner;
            _targetTransform = target;
            _teamId = teamId;
            _lifetime = Mathf.Max(2f, duration);
            _remaining = _lifetime;

            _moveSpeed = isBossClone ? 7.2f : 8.5f;
            _fireCooldown = 0.62f;
            _fireTimer = 0.35f;
            _damage = isBossClone ? 6.5f : 7.5f;
            _strafeSign = Random.value < 0.5f ? -1f : 1f;
            _strafeTimer = Random.Range(1.2f, 2.2f);
            _coreColor = Color.Lerp(accentColor, Color.white, 0.65f);
            _glowColor = accentColor;

            _rb = GetComponent<Rigidbody2D>();
            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            CircleCollider2D col = GetComponent<CircleCollider2D>();
            col.radius = isBossClone ? 0.50f : 0.44f;

            CombatTeam team = GetComponent<CombatTeam>();
            if (team == null) team = gameObject.AddComponent<CombatTeam>();
            team.TeamId = teamId;

            _spriteRenderer = GetComponent<SpriteRenderer>();
            if (_spriteRenderer == null) _spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            _spriteRenderer.sprite = ProceduralSpriteFactory.CreateDuelistSprite(primaryColor, accentColor, isBossClone);
            _spriteRenderer.color = new Color(0.85f, 0.96f, 1f, 0.72f);
            _spriteRenderer.sortingOrder = 4;

            transform.localScale = Vector3.one * (isBossClone ? 0.95f : 0.85f);

            _health = GetComponent<Health>();
            _health.ResetHealth(35f);
            _health.OnDied += HandleCloneDied;

            HitFlash flash = GetComponent<HitFlash>();
            if (flash == null) flash = gameObject.AddComponent<HitFlash>();
            flash.SetBaseColor(_spriteRenderer.color);

            _obstacleFilter = new ContactFilter2D { useTriggers = false };
            SimpleVfxBurst.Spawn(transform.position, accentColor, maxScale: 1.8f, duration: 0.30f, sparkCount: 6);
        }

        private void OnDestroy()
        {
            if (_health != null) _health.OnDied -= HandleCloneDied;
        }

        private void HandleCloneDied()
        {
            SimpleVfxBurst.Spawn(transform.position, _glowColor, maxScale: 1.6f, duration: 0.26f, sparkCount: 5);
            Destroy(gameObject);
        }

        private void Update()
        {
            _remaining -= Time.deltaTime;
            if (_remaining <= 0f)
            {
                SimpleVfxBurst.Spawn(transform.position, _glowColor, maxScale: 1.5f, duration: 0.25f, sparkCount: 5);
                Destroy(gameObject);
                return;
            }

            // Subtle flicker in the final 1.5s to signal clone expiration.
            if (_remaining < 1.5f && _spriteRenderer != null)
            {
                float alpha = Mathf.Lerp(0.25f, 0.72f, Mathf.PingPong(Time.time * 8f, 1f));
                Color c = _spriteRenderer.color;
                c.a = alpha;
                _spriteRenderer.color = c;
            }

            _strafeTimer -= Time.deltaTime;
            if (_strafeTimer <= 0f)
            {
                _strafeTimer = Random.Range(1.2f, 2.3f);
                _strafeSign = -_strafeSign;
            }

            if (_targetTransform == null) return;

            Vector2 toTarget = (Vector2)_targetTransform.position - (Vector2)transform.position;
            if (toTarget.sqrMagnitude > 0.05f)
            {
                Vector2 aimDir = toTarget.normalized;
                float angle = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, angle);

                _fireTimer -= Time.deltaTime;
                if (_fireTimer <= 0f)
                {
                    FireBolt(aimDir);
                }
            }
        }

        private void FixedUpdate()
        {
            if (_targetTransform == null)
            {
                SetBodyVelocity(Vector2.zero);
                return;
            }

            Vector2 toTarget = (Vector2)_targetTransform.position - (Vector2)transform.position;
            float dist = toTarget.magnitude;
            Vector2 forward = dist > 0.05f ? toTarget / dist : Vector2.right;
            Vector2 lateral = new Vector2(-forward.y, forward.x) * _strafeSign;

            Vector2 moveDir;
            if (dist > 10.5f) moveDir = (forward * 0.85f + lateral * 0.45f).normalized;
            else if (dist < 5.5f) moveDir = (-forward * 0.6f + lateral * 0.8f).normalized;
            else moveDir = lateral;

            if (HasObstacleAhead(moveDir))
            {
                Vector2 turn = new Vector2(-moveDir.y, moveDir.x) * _strafeSign;
                moveDir = (moveDir * 0.2f + turn).normalized;
            }

            SetBodyVelocity(moveDir * _moveSpeed);
        }

        private bool HasObstacleAhead(Vector2 dir)
        {
            int count = Physics2D.CircleCast(transform.position, 0.45f, dir, _obstacleFilter, _hits, 1.8f);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _hits[i].collider;
                if (col == null || col.isTrigger) continue;
                if (col.gameObject == gameObject || col.transform == _ownerTransform || col.transform == _targetTransform) continue;
                return true;
            }
            return false;
        }

        private void FireBolt(Vector2 dir)
        {
            _fireTimer = _fireCooldown;
            GameObject bolt = new GameObject("CloneProjectile");
            bolt.transform.position = transform.position + (Vector3)(dir * 0.65f);

            Projectile proj = bolt.AddComponent<Projectile>();
            proj.Initialize(dir, 19f, _damage, 2.0f, gameObject, _coreColor, _glowColor, _teamId);
        }

        private void SetBodyVelocity(Vector2 velocity)
        {
#if UNITY_6000_0_OR_NEWER
            _rb.linearVelocity = velocity;
#else
            _rb.velocity = velocity;
#endif
        }
    }
}

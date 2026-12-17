using AdaptiveDuelArena.Arena;
using UnityEngine;

namespace AdaptiveDuelArena.Combat
{
    /// <summary>
    /// Lightweight 2D energy projectile that travels in a straight line,
    /// damages combatants other than its owner, and stops on cover or walls.
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D))]
    [RequireComponent(typeof(Rigidbody2D))]
    public class Projectile : MonoBehaviour
    {
        private Vector2 _direction;
        private float _speed;
        private float _damage;
        private float _lifetime;
        private GameObject _owner;
        private float _elapsed;

        public void Initialize(Vector2 direction, float speed, float damage, float lifetime, GameObject owner, Color coreColor, Color glowColor)
        {
            _direction = direction.normalized;
            _speed = speed;
            _damage = damage;
            _lifetime = lifetime;
            _owner = owner;
            _elapsed = 0f;

            float angle = Mathf.Atan2(_direction.y, _direction.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, angle);

            Rigidbody2D rb = GetComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.gravityScale = 0f;

            CircleCollider2D col = GetComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.22f;

            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSpriteFactory.CreateProjectileSprite(coreColor, glowColor);
            sr.sortingOrder = 6;
            transform.localScale = Vector3.one * 0.6f;
        }

        private void Update()
        {
            transform.position += (Vector3)(_direction * (_speed * Time.deltaTime));
            _elapsed += Time.deltaTime;
            if (_elapsed >= _lifetime)
            {
                Destroy(gameObject);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other == null || other.gameObject == _owner) return;

            // Ignore collisions between two projectiles.
            if (other.GetComponent<Projectile>() != null) return;

            Health targetHealth = other.GetComponent<Health>();
            if (targetHealth != null)
            {
                targetHealth.TakeDamage(_damage);
                Destroy(gameObject);
                return;
            }

            // Destroy on solid arena walls or cover pillars.
            if (!other.isTrigger)
            {
                Destroy(gameObject);
            }
        }
    }
}

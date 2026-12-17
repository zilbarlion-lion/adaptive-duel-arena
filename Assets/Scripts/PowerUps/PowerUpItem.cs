using System;
using AdaptiveDuelArena.Arena;
using AdaptiveDuelArena.Combat;
using UnityEngine;

namespace AdaptiveDuelArena.PowerUps
{
    /// <summary>
    /// Collectible arena pickup (positive power-up or negative trap) with spawn pop,
    /// shrinking lifetime ring, and trigger collection by either Player or Adaptive AI.
    /// </summary>
    [RequireComponent(typeof(CircleCollider2D))]
    public class PowerUpItem : MonoBehaviour
    {
        private PowerUpDescriptor _descriptor;
        private float _lifetime;
        private float _elapsed;
        private bool _consumed;

        private Transform _timerRingTransform;
        private SpriteRenderer _timerRingRenderer;
        private Vector3 _basePosition;
        private Action<PowerUpItem> _onFinished;

        public PowerUpType Type => _descriptor.Type;
        public bool IsPositive => _descriptor.IsPositive;
        public string DisplayName => _descriptor.DisplayName;

        public void Initialize(PowerUpType type, float lifetimeSeconds, Action<PowerUpItem> onFinished)
        {
            _descriptor = PowerUpCatalog.Get(type);
            _lifetime = Mathf.Max(3f, lifetimeSeconds);
            _elapsed = 0f;
            _consumed = false;
            _onFinished = onFinished;
            _basePosition = transform.position;

            CircleCollider2D col = GetComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.78f;

            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSpriteFactory.CreatePowerUpBadgeSprite(
                _descriptor.PrimaryColor,
                _descriptor.RimColor,
                !_descriptor.IsPositive,
                _descriptor.IconKind
            );
            sr.sortingOrder = 4;

            // Shrinking outer countdown ring showing remaining time on the arena floor.
            GameObject ringObj = new GameObject("LifetimeRing");
            ringObj.transform.SetParent(transform, false);
            _timerRingTransform = ringObj.transform;
            _timerRingRenderer = ringObj.AddComponent<SpriteRenderer>();
            _timerRingRenderer.sprite = ProceduralSpriteFactory.CreateRingSprite(Color.white);
            _timerRingRenderer.color = new Color(_descriptor.RimColor.r, _descriptor.RimColor.g, _descriptor.RimColor.b, 0.75f);
            _timerRingRenderer.sortingOrder = 3;
            _timerRingTransform.localScale = Vector3.one * 0.22f;

            transform.localScale = Vector3.one * 0.05f;
            SimpleVfxBurst.Spawn(transform.position, _descriptor.RimColor, maxScale: 2.1f, duration: 0.35f, sparkCount: 6);
        }

        private void Update()
        {
            if (_consumed) return;

            _elapsed += Time.deltaTime;
            float remainingRatio = 1f - Mathf.Clamp01(_elapsed / _lifetime);

            // Pop-in scale during first 0.22s, then gentle breathing pulse.
            float pop = Mathf.Clamp01(_elapsed / 0.22f);
            float pulse = 1f + Mathf.Sin(_elapsed * 4.5f) * 0.06f;
            float scale = Mathf.Lerp(0.1f, 1.0f, 1f - (1f - pop) * (1f - pop)) * pulse;
            transform.localScale = Vector3.one * scale;

            // Gentle hover bob + subtle warning wobble for traps.
            float bobY = Mathf.Sin(_elapsed * 3.2f) * 0.12f;
            transform.position = _basePosition + new Vector3(0f, bobY, 0f);
            if (!_descriptor.IsPositive)
            {
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(_elapsed * 5f) * 8f);
            }

            // Shrink timer ring smoothly toward zero as expiration approaches.
            if (_timerRingTransform != null)
            {
                _timerRingTransform.localScale = Vector3.one * Mathf.Lerp(0.08f, 0.22f, remainingRatio);
                if (remainingRatio < 0.25f && _timerRingRenderer != null)
                {
                    float blink = Mathf.PingPong(_elapsed * 10f, 1f);
                    Color c = _descriptor.RimColor;
                    _timerRingRenderer.color = new Color(c.r, c.g, c.b, Mathf.Lerp(0.2f, 0.9f, blink));
                }
            }

            if (_elapsed >= _lifetime)
            {
                Expire();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_consumed || other == null) return;

            CombatStatusEffects effects = other.GetComponent<CombatStatusEffects>();
            if (effects == null) return;

            _consumed = true;
            effects.ApplyPowerUp(_descriptor.Type);
            SimpleVfxBurst.Spawn(transform.position, _descriptor.RimColor, maxScale: 2.5f, duration: 0.36f, sparkCount: 8);

            _onFinished?.Invoke(this);
            Destroy(gameObject);
        }

        private void Expire()
        {
            if (_consumed) return;
            _consumed = true;
            SimpleVfxBurst.Spawn(transform.position, _descriptor.PrimaryColor, maxScale: 1.4f, duration: 0.24f, sparkCount: 4);
            _onFinished?.Invoke(this);
            Destroy(gameObject);
        }
    }
}

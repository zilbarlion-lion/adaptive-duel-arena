using AdaptiveDuelArena.Arena;
using UnityEngine;

namespace AdaptiveDuelArena.Combat
{
    /// <summary>
    /// Simple faction marker (0 = Player team, 1 = AI team) so combatants and their Clones
    /// do not damage each other with friendly projectiles.
    /// </summary>
    public class CombatTeam : MonoBehaviour
    {
        [SerializeField] private int teamId;

        public int TeamId
        {
            get => teamId;
            set => teamId = value;
        }
    }

    /// <summary>
    /// Flashes a combatant's SpriteRenderer briefly on damage or heal for crisp impact feedback.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class HitFlash : MonoBehaviour
    {
        [SerializeField] private float flashDuration = 0.12f;
        [SerializeField] private Color damageFlashColor = new Color(1f, 0.45f, 0.45f, 1f);
        [SerializeField] private Color healFlashColor = new Color(0.35f, 1f, 0.65f, 1f);

        private Health _health;
        private SpriteRenderer _spriteRenderer;
        private Color _baseColor = Color.white;
        private Color _activeFlashColor;
        private float _flashTimer;
        private bool _hasCapturedBaseColor;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _spriteRenderer = GetComponent<SpriteRenderer>();
            CaptureBaseColor();
        }

        private void OnEnable()
        {
            if (_health != null)
            {
                _health.OnDamaged += HandleDamaged;
                _health.OnHealed += HandleHealed;
            }
        }

        private void OnDisable()
        {
            if (_health != null)
            {
                _health.OnDamaged -= HandleDamaged;
                _health.OnHealed -= HandleHealed;
            }
        }

        public void SetBaseColor(Color color)
        {
            _baseColor = color;
            _hasCapturedBaseColor = true;
            if (_flashTimer <= 0f && _spriteRenderer != null)
            {
                _spriteRenderer.color = _baseColor;
            }
        }

        public bool IsFlashing => _flashTimer > 0f;

        private void CaptureBaseColor()
        {
            if (_spriteRenderer != null && !_hasCapturedBaseColor)
            {
                _baseColor = _spriteRenderer.color;
                _hasCapturedBaseColor = true;
            }
        }

        private void HandleDamaged(float _)
        {
            TriggerFlash(damageFlashColor);
        }

        private void HandleHealed(float _)
        {
            TriggerFlash(healFlashColor);
        }

        private void TriggerFlash(Color color)
        {
            CaptureBaseColor();
            _activeFlashColor = color;
            _flashTimer = flashDuration;
            if (_spriteRenderer != null)
            {
                _spriteRenderer.color = _activeFlashColor;
            }
        }

        private void LateUpdate()
        {
            if (_flashTimer <= 0f || _spriteRenderer == null) return;

            _flashTimer -= Time.deltaTime;
            if (_flashTimer <= 0f)
            {
                _spriteRenderer.color = _baseColor;
            }
            else
            {
                float t = _flashTimer / Mathf.Max(0.01f, flashDuration);
                _spriteRenderer.color = Color.Lerp(_baseColor, _activeFlashColor, t);
            }
        }
    }

    /// <summary>
    /// Lightweight procedural burst effect (expanding ring + radial sparks) used for
    /// power-up spawns, pickups, and combat impacts without external particle prefabs.
    /// </summary>
    public class SimpleVfxBurst : MonoBehaviour
    {
        private SpriteRenderer _ringRenderer;
        private Transform[] _sparks;
        private SpriteRenderer[] _sparkRenderers;
        private Vector2[] _sparkDirs;

        private Color _baseColor;
        private float _duration;
        private float _maxScale;
        private float _elapsed;

        public static void Spawn(Vector3 position, Color color, float maxScale = 2.4f, float duration = 0.34f, int sparkCount = 6)
        {
            GameObject root = new GameObject("VfxBurst");
            root.transform.position = position;
            SimpleVfxBurst burst = root.AddComponent<SimpleVfxBurst>();
            burst.Initialize(color, maxScale, duration, sparkCount);
        }

        private void Initialize(Color color, float maxScale, float duration, int sparkCount)
        {
            _baseColor = color;
            _maxScale = maxScale;
            _duration = Mathf.Max(0.1f, duration);
            _elapsed = 0f;

            _ringRenderer = gameObject.AddComponent<SpriteRenderer>();
            _ringRenderer.sprite = ProceduralSpriteFactory.CreateRingSprite(color);
            _ringRenderer.sortingOrder = 12;
            transform.localScale = Vector3.one * 0.15f;

            Sprite dotSprite = ProceduralSpriteFactory.CreateProjectileSprite(Color.white, color);
            _sparks = new Transform[sparkCount];
            _sparkRenderers = new SpriteRenderer[sparkCount];
            _sparkDirs = new Vector2[sparkCount];

            float step = 360f / Mathf.Max(1, sparkCount);
            float angleOffset = Random.Range(0f, step);
            for (int i = 0; i < sparkCount; i++)
            {
                float rad = (angleOffset + step * i) * Mathf.Deg2Rad;
                _sparkDirs[i] = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));

                GameObject spark = new GameObject("Spark");
                spark.transform.SetParent(transform, false);
                spark.transform.localScale = Vector3.one * 0.32f;

                SpriteRenderer sr = spark.AddComponent<SpriteRenderer>();
                sr.sprite = dotSprite;
                sr.sortingOrder = 13;

                _sparks[i] = spark.transform;
                _sparkRenderers[i] = sr;
            }
        }

        private void Update()
        {
            _elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(_elapsed / _duration);
            float easeOut = 1f - (1f - t) * (1f - t);

            // Expand and fade ring.
            float ringScale = Mathf.Lerp(0.12f, _maxScale * 0.28f, easeOut);
            transform.localScale = Vector3.one * ringScale;
            if (_ringRenderer != null)
            {
                _ringRenderer.color = new Color(_baseColor.r, _baseColor.g, _baseColor.b, (1f - t) * 0.9f);
            }

            // Push radial sparks outward.
            float invScale = ringScale > 0.001f ? 1f / ringScale : 1f;
            float sparkDist = Mathf.Lerp(0.1f, _maxScale * 0.9f, easeOut) * invScale;
            for (int i = 0; i < _sparks.Length; i++)
            {
                if (_sparks[i] == null) continue;
                _sparks[i].localPosition = _sparkDirs[i] * sparkDist;
                _sparks[i].localScale = Vector3.one * (0.35f * (1f - t * 0.7f) * invScale);
                _sparkRenderers[i].color = new Color(1f, 1f, 1f, 1f - t);
            }

            if (t >= 1f)
            {
                Destroy(gameObject);
            }
        }
    }
}

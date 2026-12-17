using AdaptiveDuelArena.AI;
using AdaptiveDuelArena.Audio;
using AdaptiveDuelArena.Combat;
using AdaptiveDuelArena.Core;
using AdaptiveDuelArena.PowerUps;
using UnityEngine;

namespace AdaptiveDuelArena.Player
{
    /// <summary>
    /// Handles 8-directional top-down movement, mouse aim rotation, rapid ranged fire,
    /// and a directional dash with cooldown while reporting combat habits to the AI tracker.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(CircleCollider2D))]
    [RequireComponent(typeof(Health))]
    public class PlayerController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float moveSpeed = 9.5f;
        [SerializeField] private float acceleration = 60f;

        [Header("Ranged Attack")]
        [SerializeField] private float fireCooldown = 0.22f;
        [SerializeField] private float projectileSpeed = 22f;
        [SerializeField] private float projectileDamage = 12f;
        [SerializeField] private float muzzleOffset = 0.78f;

        [Header("Dash / Dodge")]
        [SerializeField] private float dashSpeed = 24f;
        [SerializeField] private float dashDuration = 0.16f;
        [SerializeField] private float dashCooldown = 1.05f;

        private Rigidbody2D _rb;
        private Health _health;
        private SpriteRenderer _spriteRenderer;
        private HitFlash _hitFlash;
        private CombatStatusEffects _statusEffects;
        private SoundManager _soundManager;
        private Camera _mainCamera;
        private PlayerPatternTracker _patternTracker;

        private Vector2 _moveInput;
        private Vector2 _aimDirection = Vector2.right;
        private Vector2 _dashDirection;
        private Vector2 _smoothedVelocity;

        private float _fireTimer;
        private float _dashTimer;
        private float _dashCooldownTimer;
        private bool _inputEnabled = true;
        private Color _baseTint = Color.white;

        public Vector2 CurrentVelocity => _smoothedVelocity;
        public float DashCooldownProgress => dashCooldown <= 0f ? 1f : 1f - Mathf.Clamp01(_dashCooldownTimer / dashCooldown);
        public bool IsDashing => _dashTimer > 0f;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _health = GetComponent<Health>();
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _hitFlash = GetComponent<HitFlash>();
            _statusEffects = GetComponent<CombatStatusEffects>();

            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        public void Initialize(Camera mainCam, PlayerPatternTracker tracker, SoundManager soundManager = null)
        {
            _mainCamera = mainCam;
            _patternTracker = tracker;
            _soundManager = soundManager;
            if (_hitFlash == null) _hitFlash = GetComponent<HitFlash>();
            if (_statusEffects == null) _statusEffects = GetComponent<CombatStatusEffects>();
            if (_spriteRenderer != null) _baseTint = _spriteRenderer.color;
        }

        public void SetInputEnabled(bool enabled)
        {
            _inputEnabled = enabled;
            if (!enabled)
            {
                _moveInput = Vector2.zero;
                _dashTimer = 0f;
                SetBodyVelocity(Vector2.zero);
                if (_health != null) _health.IsInvulnerable = false;
            }
        }

        private void Update()
        {
            if (!_inputEnabled || (_health != null && _health.IsDead)) return;

            _fireTimer = Mathf.Max(0f, _fireTimer - Time.deltaTime);
            _dashCooldownTimer = Mathf.Max(0f, _dashCooldownTimer - Time.deltaTime);

            ReadMovementInput();
            UpdateAimTowardMouse();
            HandleCombatInputs();
            UpdateDashVisuals();
        }

        private void FixedUpdate()
        {
            if (!_inputEnabled || (_health != null && _health.IsDead))
            {
                SetBodyVelocity(Vector2.zero);
                return;
            }

            if (_dashTimer > 0f)
            {
                _dashTimer -= Time.fixedDeltaTime;
                _smoothedVelocity = _dashDirection * dashSpeed;
                SetBodyVelocity(_smoothedVelocity);

                if (_dashTimer <= 0f && _health != null)
                {
                    _health.IsInvulnerable = false;
                }
                return;
            }

            float speedMult = _statusEffects != null ? _statusEffects.SpeedMultiplier : 1f;
            Vector2 targetVel = _moveInput * (moveSpeed * speedMult);
            _smoothedVelocity = Vector2.MoveTowards(_smoothedVelocity, targetVel, acceleration * Time.fixedDeltaTime);
            SetBodyVelocity(_smoothedVelocity);
        }

        private void ReadMovementInput()
        {
            _moveInput = InputBridge.GetMoveVector();
            if (_statusEffects != null && _statusEffects.ControlsReversed)
            {
                _moveInput = -_moveInput;
            }
        }

        private void UpdateAimTowardMouse()
        {
            if (_mainCamera == null) _mainCamera = Camera.main;
            if (_mainCamera == null) return;

            Vector2 mouseScreen = InputBridge.GetMouseScreenPosition();
            Vector3 mouseWorld = _mainCamera.ScreenToWorldPoint(new Vector3(mouseScreen.x, mouseScreen.y, Mathf.Abs(_mainCamera.transform.position.z)));
            Vector2 dir = (Vector2)mouseWorld - (Vector2)transform.position;
            if (dir.sqrMagnitude > 0.001f)
            {
                _aimDirection = dir.normalized;
                float angle = Mathf.Atan2(_aimDirection.y, _aimDirection.x) * Mathf.Rad2Deg;
                transform.rotation = Quaternion.Euler(0f, 0f, angle);
            }
        }

        private void HandleCombatInputs()
        {
            // Rapid ranged fire on Left Mouse Button.
            if (InputBridge.IsFireHeld() && _fireTimer <= 0f && !IsDashing)
            {
                FireProjectile();
            }

            // Quick directional dash on Spacebar.
            if (InputBridge.WasDashPressedThisFrame() && _dashCooldownTimer <= 0f && !IsDashing)
            {
                TriggerDash();
            }
        }

        private void FireProjectile()
        {
            _fireTimer = fireCooldown;

            float damageMult = _statusEffects != null ? _statusEffects.DamageMultiplier : 1f;
            bool isBoosted = damageMult > 1.01f;

            Vector3 spawnPos = transform.position + (Vector3)(_aimDirection * muzzleOffset);
            GameObject bolt = new GameObject("PlayerProjectile");
            bolt.transform.position = spawnPos;

            Projectile proj = bolt.AddComponent<Projectile>();
            proj.Initialize(
                _aimDirection,
                projectileSpeed,
                projectileDamage * damageMult,
                2.2f,
                gameObject,
                isBoosted ? new Color(1f, 0.98f, 0.78f, 1f) : new Color(0.85f, 0.98f, 1f, 1f),
                isBoosted ? new Color(1f, 0.76f, 0.14f, 1f) : new Color(0.16f, 0.86f, 1f, 1f),
                teamId: 0
            );

            // Feed attack range data into the live pattern tracker.
            _patternTracker?.RecordPlayerAttack(transform.position);
            _soundManager?.PlayPlayerShoot(isBoosted);
        }

        private void TriggerDash()
        {
            _dashDirection = _moveInput.sqrMagnitude > 0.05f ? _moveInput.normalized : _aimDirection;
            _dashTimer = dashDuration;
            _dashCooldownTimer = dashCooldown;

            if (_health != null)
            {
                _health.IsInvulnerable = true;
            }

            // Record dodge side (Left / Right relative to the AI) for adaptive learning.
            _patternTracker?.RecordPlayerDash(transform.position, _dashDirection);
            _soundManager?.PlayDash();
        }

        private void UpdateDashVisuals()
        {
            if (_spriteRenderer == null) return;
            if (_hitFlash != null && _hitFlash.IsFlashing) return;
            _spriteRenderer.color = IsDashing ? new Color(0.55f, 0.95f, 1f, 0.85f) : _baseTint;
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

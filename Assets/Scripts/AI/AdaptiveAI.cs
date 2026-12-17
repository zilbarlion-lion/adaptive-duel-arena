using AdaptiveDuelArena.Audio;
using AdaptiveDuelArena.Combat;
using AdaptiveDuelArena.Player;
using AdaptiveDuelArena.PowerUps;
using UnityEngine;

namespace AdaptiveDuelArena.AI
{
    /// <summary>
    /// Adaptive arena boss whose movement, spacing, and aiming evolve each level
    /// based on the PlayerPatternSnapshot learned from previous stages.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(CircleCollider2D))]
    [RequireComponent(typeof(Health))]
    public class AdaptiveAI : MonoBehaviour
    {
        [Header("Base Combat Stats")]
        [SerializeField] private float baseMoveSpeed = 6.2f;
        [SerializeField] private float baseFireCooldown = 0.85f;
        [SerializeField] private float projectileSpeed = 16.5f;
        [SerializeField] private float projectileDamage = 11f;
        [SerializeField] private float muzzleOffset = 0.92f;

        [Header("Obstacle Avoidance")]
        [SerializeField] private float obstacleLookAhead = 2.4f;
        [SerializeField] private float avoidanceRadius = 0.65f;

        [Header("Power-Up Awareness")]
        [SerializeField] private float positiveSeekRange = 20f;
        [SerializeField] private float trapAvoidRadius = 5.2f;

        [Header("Fairness & Difficulty Caps")]
        [SerializeField] private float maxMoveSpeed = 10.2f;
        [SerializeField] private float minFireCooldown = 0.42f;
        [SerializeField] private float maxPredictionWeight = 0.85f;
        [SerializeField] private float maxDodgeBiasLead = 3.2f;

        private Rigidbody2D _rb;
        private Health _health;
        private CombatStatusEffects _statusEffects;
        private CombatStatusEffects _playerStatusEffects;
        private PowerUpSpawner _powerUpSpawner;
        private SoundManager _soundManager;
        private Transform _playerTransform;
        private PlayerController _playerController;

        private int _currentLevel = 1;
        private PlayerPatternSnapshot _memory;
        private bool _combatActive;

        private float _fireTimer;
        private float _strafeSwitchTimer;
        private float _strafeSign = 1f;
        private float _lungeTimer;
        private float _lungeCooldownTimer;
        private readonly RaycastHit2D[] _avoidanceHits = new RaycastHit2D[6];
        private ContactFilter2D _obstacleFilter;

        // Derived level parameters.
        private float _effectiveSpeed;
        private float _effectiveFireCooldown;
        private float _preferredDistance;
        private float _predictionWeight;
        private float _dodgeBiasLeadDistance;
        private bool _useRushMode;
        private bool _useKiteMode;

        public string ActiveStrategyLabel { get; private set; } = "Level 1: Baseline Scan";

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _health = GetComponent<Health>();
            _statusEffects = GetComponent<CombatStatusEffects>();

            _rb.gravityScale = 0f;
            _rb.freezeRotation = true;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            _obstacleFilter = new ContactFilter2D { useTriggers = false };
        }

        // Configures AI behavior for the target level using accumulated player memory.
        public void ConfigureForLevel(
            int level,
            PlayerPatternSnapshot previousMemory,
            PlayerController player,
            PowerUpSpawner powerUpSpawner = null,
            SoundManager soundManager = null)
        {
            _currentLevel = Mathf.Max(1, level);
            _memory = previousMemory;
            _playerController = player;
            _playerTransform = player != null ? player.transform : null;
            _playerStatusEffects = player != null ? player.GetComponent<CombatStatusEffects>() : null;
            _powerUpSpawner = powerUpSpawner;
            _soundManager = soundManager;
            if (_statusEffects == null) _statusEffects = GetComponent<CombatStatusEffects>();

            _fireTimer = 0.9f;
            _strafeSwitchTimer = 1.8f;
            _lungeTimer = 0f;
            _lungeCooldownTimer = 3.2f;

            ApplyAdaptiveProfile();
        }

        public void SetCombatActive(bool active)
        {
            _combatActive = active;
            if (!active)
            {
                SetBodyVelocity(Vector2.zero);
            }
        }

        // Translates level number + learned player habits into concrete combat parameters.
        private void ApplyAdaptiveProfile()
        {
            _useRushMode = false;
            _useKiteMode = false;

            if (_currentLevel == 1 || !_memory.hasData)
            {
                // Level 1: Direct fire and neutral spacing while collecting player habits.
                _effectiveSpeed = baseMoveSpeed;
                _effectiveFireCooldown = baseFireCooldown;
                _preferredDistance = 10.5f;
                _predictionWeight = 0f;
                _dodgeBiasLeadDistance = 0f;
                ActiveStrategyLabel = "Baseline (Direct Fire)";
                return;
            }

            // Fair progressive scaling across Levels 2-5 and infinite Levels 6+ with strict Difficulty Caps.
            float earlySteps = Mathf.Min(_currentLevel - 1, 4);
            float loopSteps = Mathf.Max(0, _currentLevel - 5);
            _effectiveSpeed = Mathf.Min(maxMoveSpeed, baseMoveSpeed + 0.55f * earlySteps + 0.18f * loopSteps);
            _effectiveFireCooldown = Mathf.Max(minFireCooldown, baseFireCooldown - 0.09f * earlySteps - 0.02f * loopSteps);

            // Enable velocity prediction + directional dodge trap from Level 2 onward (capped so player skill always wins).
            _predictionWeight = Mathf.Clamp(0.50f + 0.08f * earlySteps + 0.02f * loopSteps, 0.50f, maxPredictionWeight);
            float biasStrength = Mathf.Abs(_memory.dodgeLeftPercent - 50f) / 50f;
            _dodgeBiasLeadDistance = _memory.DominantDodgeSign != 0
                ? Mathf.Min(maxDodgeBiasLead, (1.4f + 0.38f * earlySteps + 0.12f * loopSteps) * Mathf.Clamp01(biasStrength * 1.8f))
                : 0f;

            // Counter the player's range habit while respecting the speed cap.
            string rangeTactic;
            if (_memory.PrefersFarRange)
            {
                _useRushMode = true;
                _preferredDistance = 5.5f;
                _effectiveSpeed = Mathf.Min(maxMoveSpeed, _effectiveSpeed + 0.75f);
                rangeTactic = "Gap-Close Rush";
            }
            else if (_memory.PrefersCloseRange)
            {
                _useKiteMode = true;
                _preferredDistance = 13.5f;
                rangeTactic = "Kite Spacing";
            }
            else
            {
                _preferredDistance = 9.5f;
                rangeTactic = "Adaptive Duel";
            }

            string aimTactic = _memory.DominantDodgeSign < 0
                ? "Left-Dodge Predict"
                : _memory.DominantDodgeSign > 0
                    ? "Right-Dodge Predict"
                    : "Velocity Lead";

            ActiveStrategyLabel = $"{rangeTactic} + {aimTactic}";
        }

        private void Update()
        {
            if (!_combatActive || _playerTransform == null || (_health != null && _health.IsDead)) return;

            _fireTimer -= Time.deltaTime;
            _strafeSwitchTimer -= Time.deltaTime;
            _lungeCooldownTimer = Mathf.Max(0f, _lungeCooldownTimer - Time.deltaTime);

            if (_strafeSwitchTimer <= 0f)
            {
                _strafeSwitchTimer = Random.Range(1.4f, 2.8f);
                // On Level 2+, prefer strafing toward the player's favored dodge lane to cut them off.
                if (_currentLevel >= 2 && _memory.DominantDodgeSign != 0 && Random.value < 0.65f)
                {
                    _strafeSign = _memory.DominantDodgeSign;
                }
                else
                {
                    _strafeSign = -_strafeSign;
                }
            }

            // Rush mode periodically triggers a short gap-closing burst against ranged players.
            if (_useRushMode && _lungeCooldownTimer <= 0f && _lungeTimer <= 0f)
            {
                float dist = Vector2.Distance(transform.position, _playerTransform.position);
                if (dist > 8.5f)
                {
                    _lungeTimer = 0.45f;
                    _lungeCooldownTimer = 3.4f;
                }
            }

            Vector2 aimDir = ComputeAimDirection();
            float aimAngle = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
            transform.rotation = Quaternion.Euler(0f, 0f, aimAngle);

            if (_fireTimer <= 0f)
            {
                FireAttack(aimDir);
            }
        }

        private void FixedUpdate()
        {
            if (!_combatActive || _playerTransform == null || (_health != null && _health.IsDead))
            {
                SetBodyVelocity(Vector2.zero);
                return;
            }

            Vector2 desiredVelocity = ComputeMovementVelocity();
            SetBodyVelocity(desiredVelocity);
        }

        private Vector2 ComputeMovementVelocity()
        {
            Vector2 toPlayer = (Vector2)_playerTransform.position - (Vector2)transform.position;
            float dist = toPlayer.magnitude;
            if (dist < 0.05f) return Vector2.zero;

            Vector2 forward = toPlayer / dist;
            Vector2 lateral = new Vector2(-forward.y, forward.x) * _strafeSign;

            Vector2 moveDir;
            float speedMult = _statusEffects != null ? _statusEffects.SpeedMultiplier : 1f;
            float speed = _effectiveSpeed * speedMult;

            // Check active power-up on the arena floor: seek positive buffs, actively avoid negative traps.
            PowerUpItem activeItem = _powerUpSpawner != null ? _powerUpSpawner.ActivePowerUp : null;
            bool seekingPowerUp = false;
            Vector2 powerUpGoalDir = Vector2.zero;

            if (activeItem != null && activeItem.IsPositive)
            {
                Vector2 toItem = (Vector2)activeItem.transform.position - (Vector2)transform.position;
                float itemDist = toItem.magnitude;
                bool lowHpHeal = activeItem.Type == PowerUpType.ExtraHealth
                    && _health != null
                    && _health.CurrentHealth < _health.MaxHealth * 0.72f;

                float effectiveSeekRange = positiveSeekRange + (_currentLevel - 1) * 2.2f;
                if (itemDist > 0.35f && (lowHpHeal || itemDist <= effectiveSeekRange))
                {
                    seekingPowerUp = true;
                    powerUpGoalDir = toItem / itemDist;
                }
            }

            if (seekingPowerUp)
            {
                moveDir = (powerUpGoalDir * 0.92f + lateral * 0.22f).normalized;
                speed *= 1.12f;
            }
            else if (_lungeTimer > 0f)
            {
                _lungeTimer -= Time.fixedDeltaTime;
                moveDir = (forward * 0.9f + lateral * 0.35f).normalized;
                speed *= 1.65f;
            }
            else if (dist > _preferredDistance + 1.5f)
            {
                moveDir = (forward * 0.8f + lateral * 0.5f).normalized;
            }
            else if (dist < _preferredDistance - 1.5f)
            {
                // Backpedal faster in Kite mode, gently otherwise.
                float retreatWeight = _useKiteMode ? 0.9f : 0.55f;
                moveDir = (-forward * retreatWeight + lateral * 0.75f).normalized;
            }
            else
            {
                moveDir = lateral;
            }

            // Repel strongly away from any active negative trap so the AI dodges hazards.
            if (activeItem != null && !activeItem.IsPositive)
            {
                Vector2 awayFromTrap = (Vector2)transform.position - (Vector2)activeItem.transform.position;
                float trapDist = awayFromTrap.magnitude;
                if (trapDist < trapAvoidRadius && trapDist > 0.01f)
                {
                    float repelWeight = Mathf.Lerp(2.4f, 0.6f, trapDist / trapAvoidRadius);
                    moveDir = (moveDir + (awayFromTrap / trapDist) * repelWeight).normalized;
                }
            }

            moveDir = ApplyObstacleAvoidance(moveDir);
            return moveDir * speed;
        }

        // Steers around arena cover pillars using a forward CircleCast that ignores self and player.
        private Vector2 ApplyObstacleAvoidance(Vector2 desiredDir)
        {
            if (!HasBlockingObstacle(desiredDir)) return desiredDir;

            Vector2 leftTurn = new Vector2(-desiredDir.y, desiredDir.x);
            Vector2 rightTurn = new Vector2(desiredDir.y, -desiredDir.x);

            bool leftClear = !HasBlockingObstacle(leftTurn);
            bool rightClear = !HasBlockingObstacle(rightTurn);

            if (leftClear && !rightClear) return (desiredDir * 0.3f + leftTurn).normalized;
            if (rightClear && !leftClear) return (desiredDir * 0.3f + rightTurn).normalized;
            return (desiredDir * 0.25f + (leftTurn * _strafeSign)).normalized;
        }

        private bool HasBlockingObstacle(Vector2 direction)
        {
            int count = Physics2D.CircleCast(transform.position, avoidanceRadius, direction, _obstacleFilter, _avoidanceHits, obstacleLookAhead);
            for (int i = 0; i < count; i++)
            {
                Collider2D col = _avoidanceHits[i].collider;
                if (col == null || col.isTrigger) continue;
                if (col.gameObject == gameObject || col.transform == _playerTransform) continue;
                return true;
            }
            return false;
        }

        // Level 1 fires straight at player; Level 2+ predicts velocity + favored dodge direction.
        // If the player's Clone decoy is closer, the AI may shift focus to shoot it down.
        private Vector2 ComputeAimDirection()
        {
            Vector2 aiPos = transform.position;
            CloneUnit playerClone = _playerStatusEffects != null ? _playerStatusEffects.ActiveClone : null;
            if (playerClone != null)
            {
                float distToPlayer = Vector2.Distance(aiPos, _playerTransform.position);
                float distToClone = Vector2.Distance(aiPos, playerClone.transform.position);
                if (distToClone < distToPlayer * 0.92f)
                {
                    return ((Vector2)playerClone.transform.position - aiPos).normalized;
                }
            }

            Vector2 playerPos = _playerTransform.position;

            if (_currentLevel == 1 || _predictionWeight <= 0f)
            {
                return (playerPos - aiPos).normalized;
            }

            float dist = Vector2.Distance(aiPos, playerPos);
            float timeToHit = Mathf.Clamp(dist / projectileSpeed, 0.08f, 0.75f);

            Vector2 predictedPos = playerPos;
            if (_playerController != null)
            {
                predictedPos += _playerController.CurrentVelocity * (timeToHit * _predictionWeight);
            }

            // Offset aim toward the player's learned dodge side (Left or Right relative to facing the AI).
            if (_memory.DominantDodgeSign != 0 && _dodgeBiasLeadDistance > 0.01f)
            {
                Vector2 playerToAI = (aiPos - playerPos).normalized;
                Vector2 playerRight = new Vector2(playerToAI.y, -playerToAI.x);
                predictedPos += playerRight * (_memory.DominantDodgeSign * _dodgeBiasLeadDistance);
            }

            return (predictedPos - aiPos).normalized;
        }

        private void FireAttack(Vector2 aimDir)
        {
            _fireTimer = _effectiveFireCooldown;
            _soundManager?.PlayAIShoot();

            // Level 1-2: Single focused shot; Level 3+: Adds a flanking trap shot toward dodge bias.
            SpawnBossProjectile(aimDir, projectileSpeed);

            if (_currentLevel >= 3)
            {
                float flankAngle = _memory.DominantDodgeSign != 0 ? -_memory.DominantDodgeSign * 13f : 12f;
                SpawnBossProjectile(RotateVector(aimDir, flankAngle), projectileSpeed * 0.95f);

                if (_currentLevel >= 4)
                {
                    SpawnBossProjectile(RotateVector(aimDir, -flankAngle), projectileSpeed * 0.95f);
                }
            }
        }

        private void SpawnBossProjectile(Vector2 dir, float speed)
        {
            float damageMult = _statusEffects != null ? _statusEffects.DamageMultiplier : 1f;
            bool isBoosted = damageMult > 1.01f;

            Vector3 spawnPos = transform.position + (Vector3)(dir * muzzleOffset);
            GameObject bolt = new GameObject("AIProjectile");
            bolt.transform.position = spawnPos;

            Projectile proj = bolt.AddComponent<Projectile>();
            proj.Initialize(
                dir,
                speed,
                projectileDamage * damageMult,
                2.8f,
                gameObject,
                isBoosted ? new Color(1f, 0.98f, 0.76f, 1f) : new Color(1f, 0.9f, 0.78f, 1f),
                isBoosted ? new Color(1f, 0.76f, 0.14f, 1f) : new Color(1f, 0.28f, 0.42f, 1f),
                teamId: 1
            );
        }

        private static Vector2 RotateVector(Vector2 v, float degrees)
        {
            float rad = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);
            return new Vector2(v.x * cos - v.y * sin, v.x * sin + v.y * cos).normalized;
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

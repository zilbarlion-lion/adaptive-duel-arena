using System;
using AdaptiveDuelArena.Arena;
using AdaptiveDuelArena.Combat;
using UnityEngine;

namespace AdaptiveDuelArena.PowerUps
{
    /// <summary>
    /// Tracks active timed buffs and debuffs for a combatant (Player or Adaptive AI),
    /// renders a crisp status aura ring, and exposes live timer state for the HUD.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public class CombatStatusEffects : MonoBehaviour
    {
        private Health _health;
        private Transform _opponentTransform;
        private int _teamId;
        private bool _isBoss;

        private bool _hasActiveEffect;
        private PowerUpType _activeType;
        private string _activeName = string.Empty;
        private bool _isPositiveActive;
        private Color _activeColor = Color.white;
        private float _remainingTime;
        private float _totalDuration;

        // Brief toast fallback for instant effects (Heal / Self-Damage) so HUD shows them cleanly.
        private float _instantBannerTimer;
        private float _instantBannerDuration;

        private SpriteRenderer _auraRenderer;
        private CloneUnit _activeClone;

        public event Action<PowerUpType, bool> OnPowerUpApplied;

        public bool HasHudEffect => _hasActiveEffect || _instantBannerTimer > 0f;
        public string ActiveEffectName => _activeName;
        public bool IsPositiveActive => _isPositiveActive;
        public Color ActiveEffectColor => _activeColor;
        public float RemainingSeconds => _hasActiveEffect ? _remainingTime : _instantBannerTimer;
        public float NormalizedRemaining
        {
            get
            {
                if (_hasActiveEffect) return _totalDuration > 0.01f ? Mathf.Clamp01(_remainingTime / _totalDuration) : 0f;
                if (_instantBannerTimer > 0f) return _instantBannerDuration > 0.01f ? Mathf.Clamp01(_instantBannerTimer / _instantBannerDuration) : 0f;
                return 0f;
            }
        }

        public float DamageMultiplier => _hasActiveEffect && _activeType == PowerUpType.DoubleDamage ? 2.0f : 1.0f;
        public float SpeedMultiplier
        {
            get
            {
                if (!_hasActiveEffect) return 1.0f;
                if (_activeType == PowerUpType.SpeedBoost) return 1.38f;
                if (_activeType == PowerUpType.SlowTrap) return 0.52f;
                if (_activeType == PowerUpType.ReverseControls && _isBoss) return 0.68f;
                return 1.0f;
            }
        }
        public bool ControlsReversed => _hasActiveEffect && _activeType == PowerUpType.ReverseControls;
        public CloneUnit ActiveClone => _activeClone;

        private void Awake()
        {
            _health = GetComponent<Health>();
        }

        public void Configure(Transform opponent, int teamId, bool isBoss)
        {
            _opponentTransform = opponent;
            _teamId = teamId;
            _isBoss = isBoss;

            CombatTeam team = GetComponent<CombatTeam>();
            if (team == null) team = gameObject.AddComponent<CombatTeam>();
            team.TeamId = teamId;
        }

        public void ClearAllEffects()
        {
            _hasActiveEffect = false;
            _instantBannerTimer = 0f;
            _remainingTime = 0f;
            _totalDuration = 0f;
            _activeName = string.Empty;

            if (_health != null)
            {
                _health.DamageTakenMultiplier = 1f;
            }

            if (_auraRenderer != null)
            {
                _auraRenderer.enabled = false;
            }

            if (_activeClone != null)
            {
                Destroy(_activeClone.gameObject);
                _activeClone = null;
            }
        }

        // Applies any positive power-up or negative trap to this combatant.
        public void ApplyPowerUp(PowerUpType type)
        {
            PowerUpDescriptor info = PowerUpCatalog.Get(type);
            OnPowerUpApplied?.Invoke(type, info.IsPositive);

            switch (type)
            {
                case PowerUpType.ExtraHealth:
                    if (_health != null) _health.Heal(30f);
                    TriggerInstantBanner(info);
                    return;

                case PowerUpType.SelfDamage:
                    if (_health != null) _health.TakeDamage(22f, ignoreShield: true);
                    TriggerInstantBanner(info);
                    return;

                case PowerUpType.Clone:
                    SpawnClone(info);
                    ActivateTimedEffect(info);
                    return;

                default:
                    ActivateTimedEffect(info);
                    return;
            }
        }

        private void TriggerInstantBanner(PowerUpDescriptor info)
        {
            if (_hasActiveEffect) return;
            _activeName = info.DisplayName;
            _isPositiveActive = info.IsPositive;
            _activeColor = info.RimColor;
            _instantBannerDuration = 1.8f;
            _instantBannerTimer = _instantBannerDuration;
        }

        private void ActivateTimedEffect(PowerUpDescriptor info)
        {
            _hasActiveEffect = true;
            _instantBannerTimer = 0f;
            _activeType = info.Type;
            _activeName = info.DisplayName;
            _isPositiveActive = info.IsPositive;
            _activeColor = info.RimColor;
            _totalDuration = Mathf.Max(0.5f, info.Duration);
            _remainingTime = _totalDuration;

            if (_health != null)
            {
                _health.DamageTakenMultiplier = info.Type == PowerUpType.Shield ? 0.35f : 1f;
            }

            EnsureAuraVisual();
            if (_auraRenderer != null)
            {
                _auraRenderer.enabled = true;
                _auraRenderer.color = new Color(info.RimColor.r, info.RimColor.g, info.RimColor.b, 0.85f);
            }
        }

        private void SpawnClone(PowerUpDescriptor info)
        {
            if (_activeClone != null)
            {
                Destroy(_activeClone.gameObject);
            }

            Vector2 offset = UnityEngine.Random.insideUnitCircle.normalized * 1.8f;
            if (offset.sqrMagnitude < 0.2f) offset = Vector2.up * 1.8f;

            GameObject cloneObj = new GameObject(_isBoss ? "AI_Clone" : "Player_Clone");
            cloneObj.transform.position = (Vector2)transform.position + offset;

            _activeClone = cloneObj.AddComponent<CloneUnit>();
            Color primary = _isBoss ? new Color(0.55f, 0.16f, 0.32f, 1f) : new Color(0.12f, 0.48f, 0.68f, 1f);
            Color accent = _isBoss ? new Color(1f, 0.45f, 0.56f, 1f) : new Color(0.35f, 0.96f, 1f, 1f);
            _activeClone.Initialize(transform, _opponentTransform, _teamId, info.Duration, primary, accent, _isBoss);
        }

        private void EnsureAuraVisual()
        {
            if (_auraRenderer != null) return;

            GameObject aura = new GameObject("StatusAuraRing");
            aura.transform.SetParent(transform, false);
            aura.transform.localScale = Vector3.one * 0.16f;

            _auraRenderer = aura.AddComponent<SpriteRenderer>();
            _auraRenderer.sprite = ProceduralSpriteFactory.CreateRingSprite(Color.white);
            _auraRenderer.sortingOrder = 4;
            _auraRenderer.enabled = false;
        }

        private void Update()
        {
            if (_instantBannerTimer > 0f)
            {
                _instantBannerTimer = Mathf.Max(0f, _instantBannerTimer - Time.deltaTime);
            }

            if (!_hasActiveEffect) return;

            _remainingTime -= Time.deltaTime;
            if (_auraRenderer != null && _auraRenderer.enabled)
            {
                float pulse = 0.145f + Mathf.Sin(Time.time * 7f) * 0.015f;
                _auraRenderer.transform.localScale = Vector3.one * pulse;
            }

            // If a Clone was destroyed early by enemy fire, end the Clone HUD timer cleanly.
            if (_activeType == PowerUpType.Clone && _activeClone == null)
            {
                _remainingTime = 0f;
            }

            if (_remainingTime <= 0f)
            {
                _hasActiveEffect = false;
                _remainingTime = 0f;
                if (_health != null) _health.DamageTakenMultiplier = 1f;
                if (_auraRenderer != null) _auraRenderer.enabled = false;
            }
        }
    }
}

using System;
using UnityEngine;

namespace AdaptiveDuelArena.AI
{
    /// <summary>
    /// Immutable summary of observed player habits passed from PatternTracker to AdaptiveAI and HUD.
    /// </summary>
    [Serializable]
    public struct PlayerPatternSnapshot
    {
        public float dodgeLeftPercent;
        public float dodgeRightPercent;
        public float farRangePercent;
        public int recordedDodges;
        public int recordedAttacks;
        public bool hasData;

        // -1 = Left bias, +1 = Right bias, 0 = Balanced
        public int DominantDodgeSign
        {
            get
            {
                if (!hasData) return 0;
                if (dodgeLeftPercent >= 56f) return -1;
                if (dodgeRightPercent >= 56f) return 1;
                return 0;
            }
        }

        public string DominantDodgeLabel
        {
            get
            {
                if (!hasData) return "Analyzing";
                if (dodgeLeftPercent >= 56f) return $"Left {Mathf.RoundToInt(dodgeLeftPercent)}%";
                if (dodgeRightPercent >= 56f) return $"Right {Mathf.RoundToInt(dodgeRightPercent)}%";
                return $"Balanced {Mathf.RoundToInt(Mathf.Max(dodgeLeftPercent, dodgeRightPercent))}%";
            }
        }

        public bool PrefersFarRange => hasData && farRangePercent >= 58f;
        public bool PrefersCloseRange => hasData && farRangePercent <= 42f;

        public string RangeLabel
        {
            get
            {
                if (!hasData) return "Scanning";
                if (PrefersFarRange) return $"Far ({Mathf.RoundToInt(farRangePercent)}%)";
                if (PrefersCloseRange) return $"Close ({Mathf.RoundToInt(100f - farRangePercent)}%)";
                return "Mid";
            }
        }

        public string FormatMemorySummary()
        {
            if (!hasData)
            {
                return "Observing player actions...";
            }
            return $"Dodge Bias: {DominantDodgeLabel} | Range: {RangeLabel}";
        }
    }

    /// <summary>
    /// Continuously observes the player during a level, measuring combat range preferences
    /// (Far vs Close) and directional dodge habits (Left vs Right relative to the AI).
    /// </summary>
    public class PlayerPatternTracker : MonoBehaviour
    {
        [Header("Tracking Thresholds")]
        [SerializeField] private float farRangeThreshold = 9.5f;
        [SerializeField] private float passiveSampleInterval = 0.30f;

        private Transform _player;
        private Transform _ai;
        private Vector2 _lastPlayerPos;
        private float _sampleTimer;

        // Weighted accumulators for the active level.
        private float _leftDodgeScore;
        private float _rightDodgeScore;
        private float _farRangeScore;
        private float _closeRangeScore;
        private int _dodgeCount;
        private int _attackCount;

        // Committed memory carried forward from completed levels.
        public PlayerPatternSnapshot CommittedMemory { get; private set; }

        public void BeginLevel(Transform playerTransform, Transform aiTransform, bool resetCommittedMemory = false)
        {
            _player = playerTransform;
            _ai = aiTransform;
            _lastPlayerPos = _player != null ? (Vector2)_player.position : Vector2.zero;
            _sampleTimer = 0f;

            _leftDodgeScore = 0f;
            _rightDodgeScore = 0f;
            _farRangeScore = 0f;
            _closeRangeScore = 0f;
            _dodgeCount = 0;
            _attackCount = 0;

            if (resetCommittedMemory)
            {
                CommittedMemory = default;
            }
        }

        private void Update()
        {
            if (_player == null || _ai == null) return;

            _sampleTimer += Time.deltaTime;
            if (_sampleTimer < passiveSampleInterval) return;

            float dt = _sampleTimer;
            _sampleTimer = 0f;

            Vector2 currentPos = _player.position;
            Vector2 displacement = currentPos - _lastPlayerPos;
            _lastPlayerPos = currentPos;

            // Lightly sample combat positioning between attacks.
            float dist = Vector2.Distance(currentPos, _ai.position);
            if (dist >= farRangeThreshold)
            {
                _farRangeScore += 0.45f;
            }
            else
            {
                _closeRangeScore += 0.45f;
            }

            // Lightly sample sustained lateral strafing so AI still learns even if player dashes rarely.
            if (displacement.magnitude / Mathf.Max(0.01f, dt) > 3.5f)
            {
                RecordLateralBias(currentPos, displacement.normalized, 0.22f);
            }
        }

        // Called by PlayerController whenever the player fires an attack.
        public void RecordPlayerAttack(Vector2 playerPos)
        {
            if (_ai == null) return;

            _attackCount++;
            float dist = Vector2.Distance(playerPos, _ai.position);
            if (dist >= farRangeThreshold)
            {
                _farRangeScore += 2.2f;
            }
            else
            {
                _closeRangeScore += 2.2f;
            }
        }

        // Called by PlayerController whenever the player executes a Spacebar dash.
        public void RecordPlayerDash(Vector2 playerPos, Vector2 dashDirection)
        {
            if (_ai == null || dashDirection.sqrMagnitude < 0.01f) return;

            _dodgeCount++;
            RecordLateralBias(playerPos, dashDirection.normalized, 3.0f);
        }

        // Determines whether a movement/dash vector leans Left or Right relative to facing the AI.
        private void RecordLateralBias(Vector2 playerPos, Vector2 moveDir, float weight)
        {
            Vector2 toAI = ((Vector2)_ai.position - playerPos);
            if (toAI.sqrMagnitude < 0.05f) return;

            toAI.Normalize();
            // Right-hand perpendicular vector when facing the AI in 2D top-down space.
            Vector2 rightOfAI = new Vector2(toAI.y, -toAI.x);
            float lateralDot = Vector2.Dot(moveDir, rightOfAI);

            // Ignore pure forward/backward movement with negligible lateral component.
            if (Mathf.Abs(lateralDot) < 0.22f) return;

            if (lateralDot > 0f)
            {
                _rightDodgeScore += weight * Mathf.Abs(lateralDot);
            }
            else
            {
                _leftDodgeScore += weight * Mathf.Abs(lateralDot);
            }
        }

        // Returns live pattern readings for the HUD during combat.
        public PlayerPatternSnapshot GetLiveSnapshot()
        {
            float totalDodge = _leftDodgeScore + _rightDodgeScore;
            float totalRange = _farRangeScore + _closeRangeScore;

            bool enoughCurrent = totalRange >= 1.5f || totalDodge >= 0.8f;
            if (!enoughCurrent)
            {
                return CommittedMemory.hasData ? CommittedMemory : default;
            }

            float leftPct = totalDodge > 0.01f ? (_leftDodgeScore / totalDodge) * 100f : 50f;
            float farPct = totalRange > 0.01f ? (_farRangeScore / totalRange) * 100f : 50f;

            // Blend gently with prior committed memory so HUD feels continuous across levels.
            if (CommittedMemory.hasData)
            {
                float currentWeight = Mathf.Clamp01((_dodgeCount + _attackCount * 0.35f) / 6f);
                leftPct = Mathf.Lerp(CommittedMemory.dodgeLeftPercent, leftPct, Mathf.Max(0.35f, currentWeight));
                farPct = Mathf.Lerp(CommittedMemory.farRangePercent, farPct, Mathf.Max(0.35f, currentWeight));
            }

            return new PlayerPatternSnapshot
            {
                dodgeLeftPercent = leftPct,
                dodgeRightPercent = 100f - leftPct,
                farRangePercent = farPct,
                recordedDodges = _dodgeCount,
                recordedAttacks = _attackCount,
                hasData = true
            };
        }

        // Locks in the current level's learned behavior for the AI to exploit in the next level.
        public PlayerPatternSnapshot CommitLevelMemory()
        {
            PlayerPatternSnapshot live = GetLiveSnapshot();
            if (live.hasData)
            {
                if (CommittedMemory.hasData)
                {
                    // Weight recent level habits higher (70%) while retaining long-term trend (30%).
                    CommittedMemory = new PlayerPatternSnapshot
                    {
                        dodgeLeftPercent = Mathf.Lerp(CommittedMemory.dodgeLeftPercent, live.dodgeLeftPercent, 0.70f),
                        dodgeRightPercent = Mathf.Lerp(CommittedMemory.dodgeRightPercent, live.dodgeRightPercent, 0.70f),
                        farRangePercent = Mathf.Lerp(CommittedMemory.farRangePercent, live.farRangePercent, 0.70f),
                        recordedDodges = CommittedMemory.recordedDodges + _dodgeCount,
                        recordedAttacks = CommittedMemory.recordedAttacks + _attackCount,
                        hasData = true
                    };
                }
                else
                {
                    CommittedMemory = live;
                }
            }

            return CommittedMemory;
        }
    }
}

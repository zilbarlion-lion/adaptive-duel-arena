using UnityEngine;

namespace AdaptiveDuelArena.PowerUps
{
    public enum PowerUpType
    {
        // Positive power-ups
        Clone,
        ExtraHealth,
        DoubleDamage,
        SpeedBoost,
        Shield,

        // Negative traps / hazards
        ReverseControls,
        SlowTrap,
        SelfDamage
    }

    /// <summary>
    /// Immutable visual and gameplay metadata for each power-up or trap type.
    /// </summary>
    public readonly struct PowerUpDescriptor
    {
        public readonly PowerUpType Type;
        public readonly string DisplayName;
        public readonly bool IsPositive;
        public readonly float Duration;
        public readonly Color PrimaryColor;
        public readonly Color RimColor;
        public readonly int IconKind;

        public PowerUpDescriptor(
            PowerUpType type,
            string displayName,
            bool isPositive,
            float duration,
            Color primaryColor,
            Color rimColor,
            int iconKind)
        {
            Type = type;
            DisplayName = displayName;
            IsPositive = isPositive;
            Duration = duration;
            PrimaryColor = primaryColor;
            RimColor = rimColor;
            IconKind = iconKind;
        }
    }

    public static class PowerUpCatalog
    {
        public static PowerUpDescriptor Get(PowerUpType type)
        {
            switch (type)
            {
                case PowerUpType.Clone:
                    return new PowerUpDescriptor(
                        type, "CLONE DECOY", true, 9.0f,
                        new Color(0.10f, 0.72f, 0.96f, 1f),
                        new Color(0.45f, 0.95f, 1f, 1f),
                        iconKind: 0
                    );

                case PowerUpType.ExtraHealth:
                    return new PowerUpDescriptor(
                        type, "EXTRA HEALTH +30", true, 0f,
                        new Color(0.14f, 0.78f, 0.45f, 1f),
                        new Color(0.42f, 1f, 0.68f, 1f),
                        iconKind: 1
                    );

                case PowerUpType.DoubleDamage:
                    return new PowerUpDescriptor(
                        type, "DOUBLE DAMAGE x2", true, 8.0f,
                        new Color(0.95f, 0.68f, 0.12f, 1f),
                        new Color(1f, 0.90f, 0.36f, 1f),
                        iconKind: 2
                    );

                case PowerUpType.SpeedBoost:
                    return new PowerUpDescriptor(
                        type, "SPEED BOOST", true, 7.0f,
                        new Color(0.20f, 0.85f, 0.78f, 1f),
                        new Color(0.55f, 1f, 0.94f, 1f),
                        iconKind: 3
                    );

                case PowerUpType.Shield:
                    return new PowerUpDescriptor(
                        type, "ENERGY SHIELD", true, 7.5f,
                        new Color(0.25f, 0.56f, 0.98f, 1f),
                        new Color(0.62f, 0.82f, 1f, 1f),
                        iconKind: 3
                    );

                // All negative traps share an unmistakable danger-RED color scheme for instant readability.
                case PowerUpType.ReverseControls:
                    return new PowerUpDescriptor(
                        type, "REVERSE TRAP (AVOID)", false, 5.0f,
                        new Color(0.78f, 0.08f, 0.12f, 1f),
                        new Color(1f, 0.22f, 0.22f, 1f),
                        iconKind: 4
                    );

                case PowerUpType.SlowTrap:
                    return new PowerUpDescriptor(
                        type, "SLOW TRAP (AVOID)", false, 5.5f,
                        new Color(0.72f, 0.06f, 0.10f, 1f),
                        new Color(1f, 0.26f, 0.20f, 1f),
                        iconKind: 4
                    );

                default: // SelfDamage
                    return new PowerUpDescriptor(
                        type, "DAMAGE TRAP -22", false, 0f,
                        new Color(0.84f, 0.07f, 0.10f, 1f),
                        new Color(1f, 0.20f, 0.18f, 1f),
                        iconKind: 5
                    );
            }
        }

        // Weighted random roll (~70% positive power-ups, ~30% negative traps).
        public static PowerUpType RollRandomType()
        {
            if (Random.value < 0.70f)
            {
                int roll = Random.Range(0, 5);
                switch (roll)
                {
                    case 0: return PowerUpType.Clone;
                    case 1: return PowerUpType.ExtraHealth;
                    case 2: return PowerUpType.DoubleDamage;
                    case 3: return PowerUpType.SpeedBoost;
                    default: return PowerUpType.Shield;
                }
            }

            int trapRoll = Random.Range(0, 3);
            switch (trapRoll)
            {
                case 0: return PowerUpType.ReverseControls;
                case 1: return PowerUpType.SlowTrap;
                default: return PowerUpType.SelfDamage;
            }
        }
    }
}

# Adaptive Duel Arena — Portfolio Case Study

## 1. Project Concept
**Adaptive Duel Arena** is a 2D Top-Down tactical arena dueler built in **Unity 6 (URP 2D, C#)**. Rather than relying on scripted boss phases, the opponent observes *how* the player fights during each stage—measuring directional dodge tendencies and preferred engagement range—and adapts its combat strategy across 5 handcrafted arenas that cycle infinitely with escalating AI intelligence and tactical power-up contests.

- **Genre:** 2D Top-Down Tactical Action / Boss Duel
- **Engine & Language:** Unity 6 (URP 2D, New Input System), C#
- **Visual Direction:** Clean Cyber/Sci-Fi Arenas with per-map color palettes, procedural sprite badges, hit-flash, screen shake, and burst VFX
- **Current Milestone:** Phase 4 — Procedural Cyber SFX, Pause Menu, Limited Power-Ups & Bright RED Hazard Traps

---

## 2. System Architecture
The codebase is split into modular namespaces under `Assets/Scripts/` with zero mutable static state (`UAL0010`/`UAL0013` clean):

| Module | Script(s) | Responsibility |
| :--- | :--- | :--- |
| **Arena** | `ArenaGenerator.cs`, `CameraFollow.cs`, `ProceduralSpriteFactory.cs` | 5 handcrafted arena layouts (*Cyber Nexus, Twin Corridors, Neon Citadel, Split Foundry, Sovereign Sanctum*) with unique palettes/lighting, infinite Level 6+ palette-shifted looping, clear-point spawn queries, and bounded `SmoothDamp` camera + screen shake. |
| **PowerUps** | `PowerUpType.cs`, `PowerUpItem.cs`, `PowerUpSpawner.cs`, `CombatStatusEffects.cs`, `CloneUnit.cs` | Single-slot randomized power-up spawner capped at **max 4 per level** (8–15s cooldown, 10s map lifetime): glowing positive orbs (**Clone Decoy**, **Extra Health**, **Double Damage x2**, **Speed Boost**, **Energy Shield**) vs. unmistakable **BRIGHT RED** warning diamond traps (**Reverse Controls**, **Slow Trap**, **Self-Damage**). |
| **Audio** | `SoundManager.cs` | Pure C# procedural Sci-Fi SFX synthesizer (player/AI shots, dash whoosh, hits, ascending buff chime, warning trap buzz, stage clear, game over, UI clicks) with persistent Mute toggle (`M` / HUD button). |
| **Combat** | `Health.cs`, `Projectile.cs`, `CombatEffects.cs` | Event-driven HP/Shield/Heal system, team-aware projectiles (zero friendly fire with Clones), `HitFlash` feedback, and lightweight procedural `SimpleVfxBurst` rings/sparks. |
| **Player** | `PlayerController.cs` | 8-directional movement via Unity 6 Input System (`InputBridge`), mouse aim, rapid fire (with 2× damage tint), Spacebar dash, and full status effect integration. |
| **AI** | `PlayerPatternTracker.cs`, `AdaptiveAI.cs` | Real-time behavioral profiling + multi-level adaptive boss that actively seeks positive power-ups, avoids negative traps, reacts to Player Clones, and scales infinitely past Level 6+. |
| **UI** | `DuelHUD.cs`, `DuelMenuOverlay.cs` | Top HUD (level/arena badge, HP bars, dash gauge, AI Memory, active Power-Up timers), bottom-left Live Score & Best Record pill, Start/Name modal, How to Play popup, and Game Over Top 5 leaderboard with Reset Scores. |
| **Core & Editor** | `DuelGameManager.cs`, `HighScoreManager.cs`, `InputBridge.cs`, `Assets/Editor/SceneSetup.cs` | Stateless Unity 6 Input bridge, JSON `PlayerPrefs` Top 5 & fair player style profile persistence, scoring loop, and one-click `Tools -> Build Adaptive Duel Arena` scene & `EventSystem` generator. |

---

## 3. Adaptive AI Learning & Power-Up Flow
```text
Player Actions (Shots, Spacing, Dashes, Power-Up Contests)
        │
        ▼
PlayerPatternTracker (Weighted Range % & Relative Left/Right Dodge Dot Product)
        │
        ▼
PlayerPatternSnapshot (Committed Level Memory — 70% Recent / 30% History)
        │
        ▼
AdaptiveAI Brain (Level 2+: Dodge-Lead Prediction + Rush/Kite + Power-Up Seek / Trap Avoid)
```

---

## 4. Technical Highlights & Challenges Solved
1. **Unity 6 Analyzer & Input System Cleanliness:**  
   Eliminated all mutable static fields (`UAL0010`/`UAL0013` compliant for fast Domain Reload) and wrapped input in a stateless `InputBridge` supporting Unity 6's `com.unity.inputsystem` alongside legacy fallback.
2. **Tactical AI Power-Up & Trap Awareness:**  
   `AdaptiveAI` evaluates the single active arena pickup—prioritizing heals at low HP, contesting positive buffs with obstacle-avoiding navigation, and applying a continuous repulsion vector to steer safely around negative traps.
3. **Zero-Friendly-Fire Clone Decoy System:**  
   `CloneUnit` shares a `CombatTeam` faction ID with its summoner (Player or AI), orbits and flanks the opponent autonomously, fires support bolts, and distracts enemy aim while cleanly expiring with visual flicker and burst VFX.
4. **5 Handcrafted Arenas + Infinite Palette-Shifted Cycling:**  
   Built distinct tactical geometry (split cross bunker, parallel corridors, octagonal obstacle ring, asymmetric L-fortresses, grand diamond sanctum) that loops seamlessly from Level 6 onward with HSV-shifted palettes and continuous AI difficulty scaling.
5. **Fair Adaptive Memory & Top 5 Playstyle Leaderboard:**  
   Every New Game strictly resets Level 1 AI difficulty to a fair baseline—even when returning under the same player name—while enforcing balanced Difficulty Caps (speed, fire rate, prediction, HP) at higher levels. PlayerPrefs JSON persistence tracks Top 5 scores alongside AI-detected playstyle titles (`Sniper`, `Aggressive`, `Dodger`, `Tactician`).

---

## 5. Recommended Media for Portfolio Showcase
- **Screenshot 1 (Map Variety Grid):** A 5-panel collage showcasing *Cyber Nexus*, *Twin Corridors*, *Neon Citadel*, *Split Foundry*, and *Sovereign Sanctum*.
- **GIF 1 (Clone & Power-Up Contest):** A 12-second clip showing a glowing Clone power-up spawning, the AI racing to contest it, the Player dashing in to grab it, and the translucent Clone flanking alongside the HUD timer bar.
- **GIF 2 (Adaptive AI Evolution):** Level 1 direct fire vs. Level 3+ predictive dodge-trapping and trap avoidance.

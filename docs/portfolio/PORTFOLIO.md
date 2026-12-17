# Adaptive Duel Arena — Portfolio Case Study

## 1. Project Concept
**Adaptive Duel Arena** is a 2D Top-Down tactical arena dueler built in **Unity (C#)**. Rather than relying on scripted boss phases, the opponent observes *how* the player fights during each stage—measuring directional dodge tendencies and preferred engagement range—and adapts its combat strategy in every subsequent, expanding arena.

- **Genre:** 2D Top-Down Tactical Action / Boss Duel
- **Engine & Language:** Unity 2D, C#
- **Visual Direction:** Clean Cyber/Sci-Fi Arena (procedural tiled slate grid, beveled cover blocks, cyan/crimson combat readability)
- **Current Milestone:** Phase 1 — Core Skeleton, Expanding Arena & Adaptive AI Loop

---

## 2. System Architecture
The codebase is split into modular namespaces under `Assets/Scripts/` with clear single responsibilities and event-driven communication:

| Module | Script(s) | Responsibility |
| :--- | :--- | :--- |
| **Arena** | `ArenaGenerator.cs`, `CameraFollow.cs`, `ProceduralSpriteFactory.cs` | Generates expanding textured arenas (`36×36` → `46×46` → `56×56+`), symmetric cover pillars, procedural 9-sliced sprites, and bounded `SmoothDamp` camera tracking. |
| **Combat** | `Health.cs`, `Projectile.cs` | Shared event-driven HP system (`OnHealthChanged`, `OnDied`) and owner-aware 2D energy projectiles. |
| **Player** | `PlayerController.cs` | Smooth 8-directional movement (`WASD`/Arrows), mouse-aim rotation, rapid ranged fire (`LMB`), and a cooldown-gated dash (`Space`) with brief i-frames. |
| **AI** | `PlayerPatternTracker.cs`, `AdaptiveAI.cs` | Real-time behavioral profiling (`PlayerPatternSnapshot`) and multi-level adaptive boss brain (direct fire in Level 1 → predictive lead, dodge trapping, and rush/kite counters in Level 2+). |
| **UI** | `DuelHUD.cs` | Minimal top HUD displaying current level, HP bars, dash readiness, and a live **AI Memory** box (`Dodge Bias: Left 68% \| Range: Far`). |
| **Core** | `DuelGameManager.cs` | Zero-setup scene bootstrapper and level progression loop that transfers learned AI memory across stages. |

---

## 3. Adaptive AI Learning Flow
```text
Player Actions (Shots, Spacing, Dashes)
        │
        ▼
PlayerPatternTracker (Weighted Range % & Relative Left/Right Dodge Dot Product)
        │
        ▼
PlayerPatternSnapshot (Committed Level Memory — 70% Recent / 30% History)
        │
        ▼
AdaptiveAI Brain (Level 2+: Velocity Lead + Dodge Trap Aim + Rush/Kite Spacing)
```

---

## 4. Technical Challenges Solved (Phase 1)
1. **Relative Left/Right Dodge Detection in 2D:**  
   Instead of tracking raw screen-left or screen-right movement (which breaks when player and boss swap positions), `PlayerPatternTracker` projects each dash vector onto the perpendicular right-hand axis of the Player→AI vector via `Vector2.Dot`. This gives frame-invariant Left/Right dodge percentages from any angle in the arena.
2. **Crisp Large-Scale Arena Texturing Without Heavy Assets:**  
   `ProceduralSpriteFactory` synthesizes a seamless 256×256 tileable cyber floor sprite (`SpriteDrawMode.Tiled`) and 9-sliced walls/cover blocks (`SpriteMeshType.FullRect` with borders), keeping large `56×56+` maps visually sharp with minimal memory footprint.
3. **Cover-Aware AI Navigation Without External Pathfinding:**  
   `AdaptiveAI` performs zero-allocation `Physics2D.CircleCast` probes using a `ContactFilter2D` to steer smoothly around cover pillars while maintaining its Rush or Kite engagement distance.
4. **Zero-Friction Unity Bootstrap & Cross-Version Safety:**  
   `DuelGameManager` can run immediately from an empty 2D scene without manual prefab wiring, while supporting both Unity 2022 LTS and Unity 6 APIs (`linearVelocity` / `velocity`, `LegacyRuntime.ttf` / `Arial.ttf`).

---

## 5. Recommended Media for Portfolio Showcase
Once running in Unity, capture the following visuals to feature in this case study:
- **Screenshot 1 (Wide Arena & HUD):** Level 1 duel showing the textured cyber floor, cover pillars, top HP bars, and the **AI Memory** box updating live.
- **GIF 1 (Adaptation in Action):** A 10-second clip comparing Level 1 (direct AI shots) vs. Level 2 (AI rushing a ranged player and leading shots into their favorite Left-dash lane).
- **Screenshot 2 (Arena Expansion):** Side-by-side comparison of Level 1 (`36×36`) and Level 3 (`56×56`) showing increased tactical space and cover density.

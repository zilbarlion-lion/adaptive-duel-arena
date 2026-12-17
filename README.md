# Adaptive Duel Arena

A 2D Top-Down tactical arena dueler built in **Unity (C#)** where you face an evolving AI boss across expanding cyber-themed arenas. Every level you play teaches the AI your habits—dodge direction bias and preferred combat range—and the boss adapts its aiming, spacing, and attack patterns in the next stage.

## Core Concept
- **Expanding Textured Arena:** A spacious top-down cyber arena with procedural tiled flooring, glowing boundaries, tactical cover pillars, and smooth bounded camera follow.
- **Responsive 8-Directional Combat:** `WASD` / Arrow movement, mouse-aim rotation, rapid ranged fire (`Left Click`), and a directional dash (`Space`) with cooldown.
- **Adaptive AI Loop:**
  `Player Actions → Pattern Tracker → AI Brain → Next Level Behavior`
  - **Level 1:** Baseline movement and direct shots while silently profiling your playstyle.
  - **Level 2+:** Predictive lead aiming toward your dominant dodge direction (`Left`/`Right`) and range-counter positioning (rushing ranged players or kiting aggressive close-range players).
- **Live AI Memory HUD:** Minimal top HUD displaying current level, Player/AI health bars, and a live **AI Memory** readout (e.g., `Dodge Bias: Left 68% | Range: Far`).

## Project Structure
```text
my-new-game/
├── Assets/
│   ├── Scenes/          # Unity scenes
│   ├── Prefabs/         # Optional custom prefabs (auto-bootstrapped if omitted)
│   ├── Sprites/         # Custom art overrides (procedural sprites built-in)
│   └── Scripts/
│       ├── Arena/       # ArenaGenerator, CameraFollow, ProceduralSpriteFactory
│       ├── Combat/      # Health, Projectile
│       ├── Player/      # PlayerController
│       ├── AI/          # PlayerPatternTracker, AdaptiveAI
│       ├── UI/          # DuelHUD
│       └── Core/        # DuelGameManager (scene bootstrap & level loop)
└── docs/
    ├── roadmap.html             # Visual phase roadmap & AI learning flow SVG
    └── portfolio/PORTFOLIO.md   # Portfolio breakdown & technical highlights
```

## Quick Start in Unity
1. Open or create a **Unity 2D** project pointing to this repository folder.
2. Open an empty 2D scene (`Assets/Scenes/MainArena.unity`).
3. Create an empty GameObject named `GameManager` and attach `DuelGameManager.cs`.
4. Press **Play** — the bootstrap automatically generates the textured arena, cover pillars, player, adaptive AI, camera follow, and top HUD.

## Controls
- **Move:** `W A S D` or Arrow Keys
- **Aim:** Mouse Cursor
- **Shoot:** Left Mouse Button
- **Dash / Dodge:** `Space`
- **Restart (on Defeat):** `R`

## Documentation
- [Portfolio Overview](docs/portfolio/PORTFOLIO.md)
- [Visual Roadmap & Architecture](docs/roadmap.html)

# Adaptive Duel Arena

A 2D Top-Down tactical arena dueler built in **Unity 6 (URP 2D, C#)** where you battle an evolving AI boss across **5 handcrafted arenas** that loop infinitely with escalating difficulty and randomized tactical power-ups. Every level teaches the AI your dodge and range habits—while both combatants race for positive buffs and steer around traps.

## Key Features
- **5 Handcrafted Arenas + Infinite Loop:** *Cyber Nexus*, *Twin Corridors*, *Neon Citadel*, *Split Foundry*, and *Sovereign Sanctum*—each with unique cover architecture (cross bunkers, corridors, octagonal rings, L-fortresses, diamond sanctum) and per-map color/lighting palettes. From Level 6 onward, maps cycle infinitely with fresh palette shifts and scaling AI intelligence.
- **Limited Randomized Power-Ups & Bright RED Traps:** Only **one** pickup spawns at a time (up to **4 per level**, every 8–15s, lasting 10s on the map):
  - **Positive Buffs (Glowing Green/Blue/Gold Orbs):** `Clone Decoy` (spawns an allied flanking clone for 9s), `Extra Health (+30 HP)`, `Double Damage (x2)`, `Speed Boost`, and `Energy Shield`.
  - **Negative Traps (BRIGHT RED Warning Diamonds — Avoid!):** `Reverse Controls`, `Slow Trap`, and `Self-Damage (-22 HP)`.
- **Procedural Cyber SFX & Pause Menu:** Built-in synthesized Sci-Fi audio (`SoundManager.cs`) for shots, dashes, hits, buffs, trap warnings, stage clears, and UI clicks — plus an **`Esc` Pause menu** and persistent **`M` / HUD Mute button**.
- **Adaptive & Power-Up Aware AI:** Tracks your range preference and relative Left/Right dodge bias, adapts aiming/spacing each level, actively seeks positive power-ups, avoids negative traps, and reacts to Player Clones.
- **Crisp Game Feel & Live HUD:** Hit-flash, camera screen shake, procedural VFX bursts on spawn/pickup/hit, live **AI Memory** readout, and draining **Active Power-Up** timer bars.
- **Player Name Prompt, How to Play & Top 5 Leaderboard:** Enter your name before each duel (auto-remembers last player), open the built-in **How to Play** guide popup anytime from Start or Game Over, track live score & corner `Best:` record, and compete for the local JSON **Top 5** with AI-assigned playstyle titles (`Sniper`, `Aggressive`, `Dodger`, `Tactician`) and one-click Reset Scores.
- **Fair Adaptive AI & Difficulty Caps:** Level 1 always resets AI speed and reaction to fair baseline difficulty on every New Game (even with the same player name), while high levels enforce balanced speed/fire-rate/prediction caps so skill always wins.
- **Unity 6 Ready:** Full New Input System support (`InputBridge` + `InputSystemUIInputModule`), zero `CS0618` / `UAL0010` / `UAL0013` warnings, and one-click `Tools -> Build Adaptive Duel Arena` Editor setup.

## Project Structure
```text
Adaptive Duel Arena/
├── Assets/
│   ├── Editor/          # SceneSetup.cs (Tools -> Build Adaptive Duel Arena)
│   ├── Scenes/          # Unity scenes
│   ├── Sprites/         # Generated persistent PNG sprites & custom art overrides
│   └── Scripts/
│       ├── Arena/       # ArenaGenerator (5 cycling maps), CameraFollow, ProceduralSpriteFactory
│       ├── PowerUps/    # PowerUpSpawner, PowerUpItem, PowerUpType, CombatStatusEffects, CloneUnit
│       ├── Audio/       # SoundManager (procedural Sci-Fi SFX + Mute persistence)
│       ├── Combat/      # Health, Projectile, CombatEffects (HitFlash, SimpleVfxBurst, CombatTeam)
│       ├── Player/      # PlayerController
│       ├── AI/          # PlayerPatternTracker, AdaptiveAI
│       ├── UI/          # DuelHUD, DuelMenuOverlay (Start/Name, How to Play, Top 5 Game Over)
│       └── Core/        # DuelGameManager, HighScoreManager, InputBridge
└── docs/
    ├── roadmap.html             # Visual phase roadmap & AI learning flow SVG
    └── portfolio/PORTFOLIO.md   # Portfolio breakdown & technical highlights
```

## Quick Start in Unity
1. Open `Adaptive Duel Arena` in **Unity 6 (2D URP)**.
2. Click **`Tools -> Build Adaptive Duel Arena`** from the top menu bar.
3. Press **`Ctrl+S`** to save the scene and click **Play**.

## Controls
- **Move:** `W A S D` or Arrow Keys
- **Aim:** Mouse Cursor
- **Shoot:** Left Mouse Button
- **Dash / Dodge:** `Space`
- **Pause Menu:** `Esc`
- **Mute / Unmute SFX:** `M` (or bottom-right HUD button)
- **Restart (on Defeat):** `R`

## Documentation
- [Portfolio Case Study](docs/portfolio/PORTFOLIO.md)
- [Visual Roadmap & SVG Architecture](docs/roadmap.html)

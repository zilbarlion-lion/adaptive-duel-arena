using System.Collections;
using AdaptiveDuelArena.AI;
using AdaptiveDuelArena.Arena;
using AdaptiveDuelArena.Audio;
using AdaptiveDuelArena.Combat;
using AdaptiveDuelArena.Player;
using AdaptiveDuelArena.PowerUps;
using AdaptiveDuelArena.UI;
using UnityEngine;

namespace AdaptiveDuelArena.Core
{
    /// <summary>
    /// Entry-point orchestrator for Adaptive Duel Arena.
    /// Bootstraps the arena, camera, player, adaptive boss, pattern tracker, and HUD
    /// so the game runs cleanly out-of-the-box from an empty 2D scene.
    /// </summary>
    public class DuelGameManager : MonoBehaviour
    {
        [Header("Progression & Fair Caps")]
        [SerializeField] private int startingLevel = 1;
        [SerializeField] private float playerBaseHealth = 100f;
        [SerializeField] private float aiBaseHealth = 100f;
        [SerializeField] private float aiHealthPerLevel = 25f;
        [SerializeField] private float maxAiHealth = 250f;
        [SerializeField] private float levelTransitionDelay = 2.2f;

        [Header("Scoring")]
        [SerializeField] private int pointsPerHit = 15;
        [SerializeField] private int pointsPerPositivePowerUp = 50;
        [SerializeField] private int levelClearBaseBonus = 200;
        [SerializeField] private float remainingHpBonusMultiplier = 2f;

        [Header("Camera")]
        [SerializeField] private float cameraOrthoSize = 11f;

        [Header("Scene References (Auto-Wired by SceneSetup)")]
        [SerializeField] private ArenaGenerator arenaGenerator;
        [SerializeField] private PlayerPatternTracker patternTracker;
        [SerializeField] private PowerUpSpawner powerUpSpawner;
        [SerializeField] private SoundManager soundManager;
        [SerializeField] private DuelHUD duelHud;
        [SerializeField] private DuelMenuOverlay menuOverlay;
        [SerializeField] private CameraFollow cameraFollow;
        [SerializeField] private PlayerController scenePlayer;
        [SerializeField] private AdaptiveAI sceneAI;

        [Header("Optional Prefab Overrides")]
        [SerializeField] private GameObject playerPrefab;
        [SerializeField] private GameObject aiPrefab;

        private ArenaGenerator _arenaGenerator;
        private PlayerPatternTracker _patternTracker;
        private PowerUpSpawner _powerUpSpawner;
        private SoundManager _soundManager;
        private DuelHUD _hud;
        private DuelMenuOverlay _menuOverlay;
        private Camera _mainCamera;
        private CameraFollow _cameraFollow;

        private PlayerController _player;
        private Health _playerHealth;
        private CombatStatusEffects _playerStatus;
        private AdaptiveAI _ai;
        private Health _aiHealth;
        private CombatStatusEffects _aiStatus;

        private int _currentLevel;
        private int _currentScore;
        private string _activePlayerName = "Player";
        private PlayerStyleProfile _loadedProfile;
        private bool _isAwaitingStart;
        private bool _isPaused;
        private bool _isTransitioning;
        private bool _isGameOver;

        private void Start()
        {
            Time.timeScale = 1f;
            BootstrapSystems();
            PrepareStartScreen();
        }

        private void Update()
        {
            // Mute toggle (M) works anytime outside the player name input modal.
            if (!_isAwaitingStart && InputBridge.WasMutePressedThisFrame())
            {
                HandleToggleMuteRequested();
            }

            // Pause toggle (Esc) during active combat.
            if (!_isAwaitingStart && !_isGameOver && !_isTransitioning && InputBridge.WasPausePressedThisFrame())
            {
                SetPaused(!_isPaused);
            }

            // Keep R shortcut active only when Game Over modal is not open.
            if (_isGameOver && (_menuOverlay == null || !_menuOverlay.IsModalOpen) && InputBridge.WasRestartPressedThisFrame())
            {
                PrepareStartScreen();
            }
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            if (_playerHealth != null)
            {
                _playerHealth.OnDied -= HandlePlayerDied;
                _playerHealth.OnDamaged -= HandlePlayerDamaged;
            }
            if (_aiHealth != null)
            {
                _aiHealth.OnDied -= HandleAIDied;
                _aiHealth.OnDamaged -= HandleAIDamaged;
            }
            if (_playerStatus != null)
            {
                _playerStatus.OnPowerUpApplied -= HandlePlayerPowerUpApplied;
            }
            if (_aiStatus != null)
            {
                _aiStatus.OnPowerUpApplied -= HandleAIPowerUpApplied;
            }
            if (_menuOverlay != null)
            {
                _menuOverlay.OnStartGameRequested -= HandleStartGameRequested;
                _menuOverlay.OnResumeRequested -= HandleResumeRequested;
                _menuOverlay.OnNewGameRequested -= HandleNewGameRequested;
                _menuOverlay.OnResetHighScoresRequested -= HandleResetHighScoresRequested;
                _menuOverlay.OnToggleMuteRequested -= HandleToggleMuteRequested;
            }
        }

        // Ensures all core systems exist, reusing pre-wired scene references when available.
        private void BootstrapSystems()
        {
            SetupCamera();

            _arenaGenerator = arenaGenerator != null ? arenaGenerator : GetComponent<ArenaGenerator>();
            if (_arenaGenerator == null) _arenaGenerator = gameObject.AddComponent<ArenaGenerator>();

            _patternTracker = patternTracker != null ? patternTracker : GetComponent<PlayerPatternTracker>();
            if (_patternTracker == null) _patternTracker = gameObject.AddComponent<PlayerPatternTracker>();

            _powerUpSpawner = powerUpSpawner != null ? powerUpSpawner : GetComponent<PowerUpSpawner>();
            if (_powerUpSpawner == null) _powerUpSpawner = gameObject.AddComponent<PowerUpSpawner>();

            _soundManager = soundManager != null ? soundManager : GetComponent<SoundManager>();
            if (_soundManager == null) _soundManager = gameObject.AddComponent<SoundManager>();
            _soundManager.InitializeIfNeeded();

            _hud = duelHud != null ? duelHud : GetComponent<DuelHUD>();
            if (_hud == null) _hud = gameObject.AddComponent<DuelHUD>();

            _menuOverlay = menuOverlay != null ? menuOverlay : GetComponent<DuelMenuOverlay>();
            if (_menuOverlay == null) _menuOverlay = gameObject.AddComponent<DuelMenuOverlay>();

            SpawnCombatants();
            _powerUpSpawner.Initialize(_arenaGenerator, _player.transform, _ai.transform);
            _hud.Initialize(_player, _playerHealth, _aiHealth, _patternTracker, _ai, _playerStatus, _aiStatus);

            _menuOverlay.Initialize(_soundManager);
            _menuOverlay.OnStartGameRequested += HandleStartGameRequested;
            _menuOverlay.OnResumeRequested += HandleResumeRequested;
            _menuOverlay.OnNewGameRequested += HandleNewGameRequested;
            _menuOverlay.OnResetHighScoresRequested += HandleResetHighScoresRequested;
            _menuOverlay.OnToggleMuteRequested += HandleToggleMuteRequested;
        }

        private void SetupCamera()
        {
            _cameraFollow = cameraFollow;
            _mainCamera = _cameraFollow != null ? _cameraFollow.GetComponent<Camera>() : Camera.main;
            if (_mainCamera == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                _mainCamera = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
            }

            _mainCamera.orthographic = true;
            _mainCamera.orthographicSize = cameraOrthoSize;
            _mainCamera.backgroundColor = new Color(0.03f, 0.05f, 0.09f, 1f);
            _mainCamera.transform.position = new Vector3(0f, 0f, -10f);

            if (_cameraFollow == null) _cameraFollow = _mainCamera.GetComponent<CameraFollow>();
            if (_cameraFollow == null) _cameraFollow = _mainCamera.gameObject.AddComponent<CameraFollow>();
        }

        private void SpawnCombatants()
        {
            // Reuse scene Player wired by SceneSetup, or instantiate/create procedurally.
            GameObject playerObj = scenePlayer != null
                ? scenePlayer.gameObject
                : (playerPrefab != null
                    ? Instantiate(playerPrefab)
                    : CreateProceduralDuelist(
                        "Player",
                        new Color(0.11f, 0.34f, 0.48f, 1f),
                        new Color(0.18f, 0.90f, 1f, 1f),
                        isBoss: false,
                        scale: 1.0f,
                        colliderRadius: 0.52f
                    ));

            _playerHealth = EnsureComponent<Health>(playerObj);
            EnsureComponent<HitFlash>(playerObj);
            _playerStatus = EnsureComponent<CombatStatusEffects>(playerObj);
            _player = EnsureComponent<PlayerController>(playerObj);
            _player.Initialize(_mainCamera, _patternTracker, _soundManager);
            _playerHealth.OnDied += HandlePlayerDied;
            _playerHealth.OnDamaged += HandlePlayerDamaged;

            // Reuse scene AI wired by SceneSetup, or instantiate/create procedurally.
            GameObject aiObj = sceneAI != null
                ? sceneAI.gameObject
                : (aiPrefab != null
                    ? Instantiate(aiPrefab)
                    : CreateProceduralDuelist(
                        "AdaptiveAI_Boss",
                        new Color(0.38f, 0.11f, 0.20f, 1f),
                        new Color(1f, 0.30f, 0.44f, 1f),
                        isBoss: true,
                        scale: 1.25f,
                        colliderRadius: 0.62f
                    ));

            _aiHealth = EnsureComponent<Health>(aiObj);
            EnsureComponent<HitFlash>(aiObj);
            _aiStatus = EnsureComponent<CombatStatusEffects>(aiObj);
            _ai = EnsureComponent<AdaptiveAI>(aiObj);
            _aiHealth.OnDied += HandleAIDied;
            _aiHealth.OnDamaged += HandleAIDamaged;

            _playerStatus.Configure(_ai.transform, teamId: 0, isBoss: false);
            _playerStatus.OnPowerUpApplied += HandlePlayerPowerUpApplied;
            _aiStatus.Configure(_player.transform, teamId: 1, isBoss: true);
            _aiStatus.OnPowerUpApplied += HandleAIPowerUpApplied;
        }

        private GameObject CreateProceduralDuelist(
            string objName,
            Color primary,
            Color accent,
            bool isBoss,
            float scale,
            float colliderRadius)
        {
            GameObject go = new GameObject(objName);
            go.transform.localScale = Vector3.one * scale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = ProceduralSpriteFactory.CreateDuelistSprite(primary, accent, isBoss);
            sr.sortingOrder = 5;

            Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;

            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.radius = colliderRadius;

            return go;
        }

        // Builds the Level 1 backdrop cleanly and opens the Player Name + How to Play start prompt.
        private void PrepareStartScreen()
        {
            StopAllCoroutines();
            Time.timeScale = 1f;
            _isPaused = false;
            _isAwaitingStart = true;
            _isTransitioning = false;
            _isGameOver = false;
            _currentScore = 0;

            ClearActiveProjectiles();
            _powerUpSpawner?.StopSpawning();
            _playerStatus?.ClearAllEffects();
            _aiStatus?.ClearAllEffects();

            int initialLevel = Mathf.Max(1, startingLevel);
            _arenaGenerator.BuildArena(initialLevel);
            _player.transform.position = _arenaGenerator.PlayerSpawnPoint;
            _ai.transform.position = _arenaGenerator.AISpawnPoint;
            _playerHealth.ResetHealth(playerBaseHealth);
            _aiHealth.ResetHealth(aiBaseHealth);

            _cameraFollow.SetArenaBounds(_arenaGenerator.ArenaBounds);
            _cameraFollow.SetTarget(_player.transform);

            _player.SetInputEnabled(false);
            _ai.SetCombatActive(false);

            _hud.HideBanner();
            _hud.SetLevelInfo(initialLevel, _arenaGenerator.ArenaSize, _arenaGenerator.CurrentArenaName);

            string lastName = HighScoreManager.GetLastPlayerName();
            _menuOverlay.UpdateLiveScore(lastName, 0);
            _menuOverlay.ShowStartScreen(lastName);
        }

        private void HandleStartGameRequested(string playerName)
        {
            _activePlayerName = HighScoreManager.SanitizePlayerName(playerName);
            HighScoreManager.SaveLastPlayerName(_activePlayerName);
            _loadedProfile = HighScoreManager.LoadPlayerStyleProfile(_activePlayerName);

            _currentScore = 0;
            _isAwaitingStart = false;
            _menuOverlay.HideAllModals();
            _menuOverlay.UpdateLiveScore(_activePlayerName, _currentScore);

            // Always reset combat memory on a New Game so Level 1 AI starts at fair baseline difficulty.
            StartLevel(Mathf.Max(1, startingLevel), resetMemory: true);
        }

        private void HandleNewGameRequested()
        {
            PrepareStartScreen();
        }

        private void HandleResumeRequested()
        {
            SetPaused(false);
        }

        private void HandleToggleMuteRequested()
        {
            if (_soundManager == null) return;
            bool muted = _soundManager.ToggleMute();
            _menuOverlay?.UpdateMuteDisplay(muted);
        }

        private void SetPaused(bool paused)
        {
            _isPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            _player?.SetInputEnabled(!paused);

            if (paused)
            {
                _menuOverlay?.ShowPauseMenu();
            }
            else
            {
                _menuOverlay?.HideAllModals();
            }
        }

        private void HandleResetHighScoresRequested()
        {
            HighScoreManager.ResetHighScores();
            _menuOverlay.RefreshLeaderboardAfterReset();
        }

        private void StartLevel(int level, bool resetMemory)
        {
            _currentLevel = level;
            _isTransitioning = false;
            _isGameOver = false;

            ClearActiveProjectiles();
            _playerStatus?.ClearAllEffects();
            _aiStatus?.ClearAllEffects();
            _arenaGenerator.BuildArena(_currentLevel);

            // Reset combatants to opposite sides of the expanded arena.
            _player.transform.position = _arenaGenerator.PlayerSpawnPoint;
            _ai.transform.position = _arenaGenerator.AISpawnPoint;

            _playerHealth.ResetHealth(playerBaseHealth);
            float scaledAiHp = Mathf.Min(maxAiHealth, aiBaseHealth + (_currentLevel - 1) * aiHealthPerLevel);
            _aiHealth.ResetHealth(scaledAiHp);

            // Bind camera bounds and follow target.
            _cameraFollow.SetArenaBounds(_arenaGenerator.ArenaBounds);
            _cameraFollow.SetTarget(_player.transform);

            // Start fresh observation for this level while handing prior committed memory to the AI.
            _patternTracker.BeginLevel(_player.transform, _ai.transform, resetCommittedMemory: resetMemory);
            _ai.ConfigureForLevel(_currentLevel, _patternTracker.CommittedMemory, _player, _powerUpSpawner, _soundManager);
            _powerUpSpawner.BeginLevel();

            _player.SetInputEnabled(true);
            _ai.SetCombatActive(true);

            _hud.HideBanner();
            _hud.SetLevelInfo(_currentLevel, _arenaGenerator.ArenaSize, _arenaGenerator.CurrentArenaName);
            _menuOverlay.UpdateLiveScore(_activePlayerName, _currentScore);
        }

        private void AddScore(int delta)
        {
            if (delta <= 0) return;
            _currentScore += delta;
            _menuOverlay?.UpdateLiveScore(_activePlayerName, _currentScore);
        }

        private void HandlePlayerDamaged(float _)
        {
            _cameraFollow?.TriggerShake(intensity: 0.24f, duration: 0.13f);
            _soundManager?.PlayHit(isPlayerHit: true);
        }

        private void HandleAIDamaged(float _)
        {
            _cameraFollow?.TriggerShake(intensity: 0.11f, duration: 0.08f);
            _soundManager?.PlayHit(isPlayerHit: false);
            if (!_isAwaitingStart && !_isTransitioning && !_isGameOver)
            {
                AddScore(pointsPerHit);
            }
        }

        private void HandlePlayerPowerUpApplied(PowerUpType _, bool isPositive)
        {
            _soundManager?.PlayPowerUp(isPositive);
            if (isPositive && !_isAwaitingStart && !_isTransitioning && !_isGameOver)
            {
                AddScore(pointsPerPositivePowerUp);
            }
        }

        private void HandleAIPowerUpApplied(PowerUpType _, bool isPositive)
        {
            _soundManager?.PlayPowerUp(isPositive);
        }

        private void HandleAIDied()
        {
            if (_isTransitioning || _isGameOver || _isAwaitingStart) return;
            _isTransitioning = true;
            _soundManager?.PlayLevelClear();

            _player.SetInputEnabled(false);
            _ai.SetCombatActive(false);
            _powerUpSpawner?.StopSpawning();
            _playerStatus?.ClearAllEffects();
            _aiStatus?.ClearAllEffects();

            int stageBonus = levelClearBaseBonus * _currentLevel;
            int hpBonus = Mathf.RoundToInt(_playerHealth.CurrentHealth * remainingHpBonusMultiplier);
            int totalBonus = stageBonus + hpBonus;
            AddScore(totalBonus);

            // Lock in what the AI learned during this stage before loading the next level.
            PlayerPatternSnapshot learned = _patternTracker.CommitLevelMemory();
            _hud.ShowBanner(
                $"LEVEL {_currentLevel} CLEARED!  (+{totalBonus:N0} PTS)\nAI ADAPTING: {learned.FormatMemorySummary()}"
            );

            StartCoroutine(AdvanceLevelAfterDelay());
        }

        private void HandlePlayerDied()
        {
            if (_isTransitioning || _isGameOver || _isAwaitingStart) return;
            _isGameOver = true;
            _soundManager?.PlayGameOver();

            _player.SetInputEnabled(false);
            _ai.SetCombatActive(false);
            _powerUpSpawner?.StopSpawning();
            _playerStatus?.ClearAllEffects();
            _aiStatus?.ClearAllEffects();

            PlayerPatternSnapshot finalSnapshot = _patternTracker.CommitLevelMemory();
            string styleTitle = HighScoreManager.ResolveStyleTitle(finalSnapshot, _loadedProfile);
            HighScoreManager.SavePlayerStyleProfile(_activePlayerName, finalSnapshot, styleTitle);
            ScoreSubmissionResult result = HighScoreManager.RecordRun(_activePlayerName, _currentLevel, _currentScore, styleTitle);

            _hud.HideBanner();
            _menuOverlay.ShowGameOver(_activePlayerName, _currentLevel, _currentScore, styleTitle, result);
        }

        private IEnumerator AdvanceLevelAfterDelay()
        {
            yield return new WaitForSeconds(levelTransitionDelay);
            StartLevel(_currentLevel + 1, resetMemory: false);
        }

        private static void ClearActiveProjectiles()
        {
#if UNITY_6000_3_OR_NEWER
            Projectile[] projectiles = Object.FindObjectsByType<Projectile>();
#elif UNITY_2022_2_OR_NEWER
            Projectile[] projectiles = Object.FindObjectsByType<Projectile>(FindObjectsSortMode.None);
#else
            Projectile[] projectiles = Object.FindObjectsOfType<Projectile>();
#endif
            for (int i = 0; i < projectiles.Length; i++)
            {
                Destroy(projectiles[i].gameObject);
            }
        }

        private static T EnsureComponent<T>(GameObject target) where T : Component
        {
            T comp = target.GetComponent<T>();
            return comp != null ? comp : target.AddComponent<T>();
        }
    }
}

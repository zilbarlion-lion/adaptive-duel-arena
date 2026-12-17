using AdaptiveDuelArena.Arena;
using UnityEngine;

namespace AdaptiveDuelArena.PowerUps
{
    /// <summary>
    /// Spawns strictly ONE randomized power-up or trap at a time in an open arena spot,
    /// waiting a random 8-15s cooldown after the previous item is collected or expires.
    /// </summary>
    public class PowerUpSpawner : MonoBehaviour
    {
        [Header("Spawn Timing & Limit")]
        [SerializeField] private int maxPowerUpsPerLevel = 4;
        [SerializeField] private float minSpawnDelay = 8f;
        [SerializeField] private float maxSpawnDelay = 15f;
        [SerializeField] private float initialLevelDelayMin = 5f;
        [SerializeField] private float initialLevelDelayMax = 8f;
        [SerializeField] private float itemMapLifetime = 10f;

        private ArenaGenerator _arenaGenerator;
        private Transform _playerTransform;
        private Transform _aiTransform;

        private PowerUpItem _activeItem;
        private float _spawnCountdown;
        private int _spawnedThisLevel;
        private bool _spawningEnabled;

        public PowerUpItem ActivePowerUp => _activeItem;
        public int RemainingSpawnsThisLevel => Mathf.Max(0, maxPowerUpsPerLevel - _spawnedThisLevel);

        public void Initialize(ArenaGenerator arenaGenerator, Transform playerTransform, Transform aiTransform)
        {
            _arenaGenerator = arenaGenerator;
            _playerTransform = playerTransform;
            _aiTransform = aiTransform;
        }

        public void BeginLevel()
        {
            ClearActiveItem();
            _spawnedThisLevel = 0;
            _spawningEnabled = maxPowerUpsPerLevel > 0;
            _spawnCountdown = Random.Range(initialLevelDelayMin, initialLevelDelayMax);
        }

        public void StopSpawning()
        {
            _spawningEnabled = false;
            ClearActiveItem();
        }

        public void ClearActiveItem()
        {
            if (_activeItem != null)
            {
                Destroy(_activeItem.gameObject);
                _activeItem = null;
            }
        }

        private void Update()
        {
            if (!_spawningEnabled || _activeItem != null) return;
            if (_spawnedThisLevel >= maxPowerUpsPerLevel) return;

            _spawnCountdown -= Time.deltaTime;
            if (_spawnCountdown <= 0f)
            {
                SpawnSinglePowerUp();
            }
        }

        private void SpawnSinglePowerUp()
        {
            if (_arenaGenerator == null || _spawnedThisLevel >= maxPowerUpsPerLevel) return;

            Vector2 avoidA = _playerTransform != null ? (Vector2)_playerTransform.position : Vector2.zero;
            Vector2 avoidB = _aiTransform != null ? (Vector2)_aiTransform.position : Vector2.zero;

            Vector2 spawnPos = _arenaGenerator.GetRandomClearPoint(clearanceRadius: 1.5f, avoidA, avoidB);
            PowerUpType rolledType = PowerUpCatalog.RollRandomType();

            _spawnedThisLevel++;
            GameObject go = new GameObject($"PowerUp_{rolledType}");
            go.transform.position = spawnPos;

            _activeItem = go.AddComponent<PowerUpItem>();
            _activeItem.Initialize(rolledType, itemMapLifetime, HandleItemFinished);
        }

        private void HandleItemFinished(PowerUpItem finishedItem)
        {
            if (_activeItem == finishedItem)
            {
                _activeItem = null;
            }

            if (_spawningEnabled && _spawnedThisLevel < maxPowerUpsPerLevel)
            {
                _spawnCountdown = Random.Range(minSpawnDelay, maxSpawnDelay);
            }
        }
    }
}

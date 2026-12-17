using System.Collections.Generic;
using UnityEngine;

namespace AdaptiveDuelArena.Arena
{
    /// <summary>
    /// Builds a spacious, textured top-down arena that expands and rearranges cover
    /// as the player progresses to higher levels.
    /// </summary>
    public class ArenaGenerator : MonoBehaviour
    {
        [Header("Arena Dimensions")]
        [SerializeField] private float baseWidth = 36f;
        [SerializeField] private float baseHeight = 36f;
        [SerializeField] private float sizeGrowthPerLevel = 10f;
        [SerializeField] private float wallThickness = 1.5f;

        [Header("Cover Layout")]
        [SerializeField] private int baseCoverPairs = 4;
        [SerializeField] private int extraCoverPairsPerLevel = 2;
        [SerializeField] private Vector2 coverSizeRange = new Vector2(2.4f, 4.2f);
        [SerializeField] private float spawnClearRadius = 6.5f;

        [Header("Optional Custom Sprites")]
        [SerializeField] private Sprite customFloorTile;
        [SerializeField] private Sprite customCoverSprite;
        [SerializeField] private Sprite customWallSprite;
        [SerializeField] private Sprite customRingSprite;

        [SerializeField, HideInInspector] private Transform _arenaRoot;
        private readonly List<Rect> _placedCovers = new List<Rect>();

        public Rect ArenaBounds { get; private set; }
        public Vector2 ArenaSize { get; private set; }
        public Vector2 PlayerSpawnPoint { get; private set; }
        public Vector2 AISpawnPoint { get; private set; }

        // Clears any previous level geometry and constructs a fresh arena for the target level.
        public void BuildArena(int level)
        {
            ClearArena();

            _arenaRoot = new GameObject($"Arena_Level_{level}").transform;
            _arenaRoot.SetParent(transform, false);

            float growth = Mathf.Max(0, level - 1) * sizeGrowthPerLevel;
            float width = baseWidth + growth;
            float height = baseHeight + growth;
            ArenaSize = new Vector2(width, height);
            ArenaBounds = new Rect(-width * 0.5f, -height * 0.5f, width, height);

            // Spawn positions on opposite sides with generous room to maneuver.
            PlayerSpawnPoint = new Vector2(-width * 0.32f, -height * 0.15f);
            AISpawnPoint = new Vector2(width * 0.32f, height * 0.15f);

            BuildTexturedFloor(width, height);
            BuildCenterDecals(width, height);
            BuildPerimeterWalls(width, height);
            BuildTacticalCover(level, width, height);
        }

        private void ClearArena()
        {
            _placedCovers.Clear();
            if (_arenaRoot != null)
            {
                DestroySafe(_arenaRoot.gameObject);
                _arenaRoot = null;
            }

            // Also remove any previously serialized Edit-Mode arena children.
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (child.name.StartsWith("Arena_Level_"))
                {
                    DestroySafe(child.gameObject);
                }
            }
        }

        private static void DestroySafe(GameObject obj)
        {
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

        // Uses tiled rendering on a crisp procedural cyber tile so large arenas stay sharp.
        private void BuildTexturedFloor(float width, float height)
        {
            GameObject floor = new GameObject("ArenaFloor");
            floor.transform.SetParent(_arenaRoot, false);

            SpriteRenderer sr = floor.AddComponent<SpriteRenderer>();
            sr.sprite = customFloorTile != null ? customFloorTile : ProceduralSpriteFactory.GetFloorTileSprite();
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(width, height);
            sr.sortingOrder = -20;
        }

        // Adds subtle cyber center rings to anchor spatial awareness in the large map.
        private void BuildCenterDecals(float width, float height)
        {
            float innerRadiusScale = Mathf.Min(width, height) * 0.032f;
            CreateRingDecal("CenterRing_Inner", innerRadiusScale, new Color(0.18f, 0.72f, 0.90f, 0.22f), -18);
            CreateRingDecal("CenterRing_Outer", innerRadiusScale * 2.1f, new Color(0.45f, 0.35f, 0.95f, 0.14f), -19);
        }

        private void CreateRingDecal(string objName, float scale, Color color, int sortingOrder)
        {
            GameObject ring = new GameObject(objName);
            ring.transform.SetParent(_arenaRoot, false);
            ring.transform.localScale = Vector3.one * scale;

            SpriteRenderer sr = ring.AddComponent<SpriteRenderer>();
            if (customRingSprite != null)
            {
                sr.sprite = customRingSprite;
                sr.color = color;
            }
            else
            {
                sr.sprite = ProceduralSpriteFactory.CreateRingSprite(color);
            }
            sr.sortingOrder = sortingOrder;
        }

        // Creates four physical boundary walls around the perimeter.
        private void BuildPerimeterWalls(float width, float height)
        {
            float halfW = width * 0.5f;
            float halfH = height * 0.5f;
            float t = wallThickness;

            CreateWall("Wall_Top", new Vector2(0f, halfH + t * 0.5f), new Vector2(width + t * 2f, t));
            CreateWall("Wall_Bottom", new Vector2(0f, -halfH - t * 0.5f), new Vector2(width + t * 2f, t));
            CreateWall("Wall_Left", new Vector2(-halfW - t * 0.5f, 0f), new Vector2(t, height));
            CreateWall("Wall_Right", new Vector2(halfW + t * 0.5f, 0f), new Vector2(t, height));
        }

        private void CreateWall(string wallName, Vector2 position, Vector2 size)
        {
            GameObject wall = new GameObject(wallName);
            wall.transform.SetParent(_arenaRoot, false);
            wall.transform.position = position;

            SpriteRenderer sr = wall.AddComponent<SpriteRenderer>();
            sr.sprite = customWallSprite != null ? customWallSprite : ProceduralSpriteFactory.GetWallSprite();
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = size;
            sr.sortingOrder = 2;

            BoxCollider2D col = wall.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        // Places symmetric cover pairs so both combatants have fair lanes and flanking paths.
        private void BuildTacticalCover(int level, float width, float height)
        {
            Random.State previousState = Random.state;
            Random.InitState(104729 + level * 7919);

            int targetPairs = baseCoverPairs + (level - 1) * extraCoverPairsPerLevel;
            float marginX = width * 0.5f - 4.5f;
            float marginY = height * 0.5f - 4.5f;

            // Always place two flanking center pillars to create a natural duel centerpiece.
            TryPlaceCoverPair(new Vector2(0f, height * 0.16f), new Vector2(3.6f, 2.2f));

            int attempts = 0;
            int placedPairs = 1;
            while (placedPairs < targetPairs && attempts < targetPairs * 14)
            {
                attempts++;
                float x = Random.Range(3.5f, marginX);
                float y = Random.Range(-marginY, marginY);
                float w = Random.Range(coverSizeRange.x, coverSizeRange.y);
                float h = Random.Range(coverSizeRange.x, coverSizeRange.y);

                if (TryPlaceCoverPair(new Vector2(x, y), new Vector2(w, h)))
                {
                    placedPairs++;
                }
            }

            Random.state = previousState;
        }

        private bool TryPlaceCoverPair(Vector2 posA, Vector2 size)
        {
            Vector2 posB = -posA;
            if (!IsValidCoverPosition(posA, size) || !IsValidCoverPosition(posB, size))
            {
                return false;
            }

            CreateCoverBlock($"Cover_{_placedCovers.Count}", posA, size);
            if (posA.sqrMagnitude > 0.1f)
            {
                CreateCoverBlock($"Cover_{_placedCovers.Count}", posB, size);
            }
            return true;
        }

        private bool IsValidCoverPosition(Vector2 pos, Vector2 size)
        {
            if (Vector2.Distance(pos, PlayerSpawnPoint) < spawnClearRadius) return false;
            if (Vector2.Distance(pos, AISpawnPoint) < spawnClearRadius) return false;

            // Keep comfortable spacing between obstacles so movement feels fluid.
            float padding = 2.8f;
            Rect candidate = new Rect(
                pos.x - size.x * 0.5f - padding,
                pos.y - size.y * 0.5f - padding,
                size.x + padding * 2f,
                size.y + padding * 2f
            );

            for (int i = 0; i < _placedCovers.Count; i++)
            {
                if (_placedCovers[i].Overlaps(candidate)) return false;
            }
            return true;
        }

        private void CreateCoverBlock(string blockName, Vector2 position, Vector2 size)
        {
            GameObject block = new GameObject(blockName);
            block.transform.SetParent(_arenaRoot, false);
            block.transform.position = position;

            SpriteRenderer sr = block.AddComponent<SpriteRenderer>();
            sr.sprite = customCoverSprite != null ? customCoverSprite : ProceduralSpriteFactory.GetCoverPillarSprite();
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = size;
            sr.sortingOrder = 1;

            BoxCollider2D col = block.AddComponent<BoxCollider2D>();
            col.size = size;

            _placedCovers.Add(new Rect(position - size * 0.5f, size));
        }
    }
}

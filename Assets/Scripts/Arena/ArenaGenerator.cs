using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace AdaptiveDuelArena.Arena
{
    /// <summary>
    /// Builds 5 distinct handcrafted arena layouts with unique color palettes and lighting,
    /// then loops infinitely from Level 6+ with shifted palettes and clear power-up spawn queries.
    /// </summary>
    public class ArenaGenerator : MonoBehaviour
    {
        private readonly struct ArenaTheme
        {
            public readonly string Name;
            public readonly Vector2 Size;
            public readonly Color FloorTint;
            public readonly Color CoverTint;
            public readonly Color WallTint;
            public readonly Color InnerRingColor;
            public readonly Color OuterRingColor;
            public readonly Color AmbientLightColor;
            public readonly Color CameraBgColor;

            public ArenaTheme(
                string name,
                Vector2 size,
                Color floorTint,
                Color coverTint,
                Color wallTint,
                Color innerRing,
                Color outerRing,
                Color ambientLight,
                Color cameraBg)
            {
                Name = name;
                Size = size;
                FloorTint = floorTint;
                CoverTint = coverTint;
                WallTint = wallTint;
                InnerRingColor = innerRing;
                OuterRingColor = outerRing;
                AmbientLightColor = ambientLight;
                CameraBgColor = cameraBg;
            }
        }

        [Header("Arena Settings")]
        [SerializeField] private float wallThickness = 1.6f;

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
        public string CurrentArenaName { get; private set; } = "CYBER NEXUS";
        public Color CurrentAccentColor { get; private set; } = new Color(0.18f, 0.85f, 0.98f, 1f);

        // Clears previous geometry and builds the map layout + palette for the requested level.
        public void BuildArena(int level)
        {
            ClearArena();

            int safeLevel = Mathf.Max(1, level);
            int layoutIndex = (safeLevel - 1) % 5;
            int cycle = (safeLevel - 1) / 5;

            ArenaTheme theme = GetThemeForLevel(layoutIndex, cycle);
            CurrentArenaName = cycle == 0 ? theme.Name : $"{theme.Name} {ToRoman(cycle + 1)}";
            CurrentAccentColor = theme.WallTint;

            _arenaRoot = new GameObject($"Arena_Level_{safeLevel}").transform;
            _arenaRoot.SetParent(transform, false);

            // Slight size expansion on higher loop cycles while keeping map proportions intact.
            float cycleBonus = Mathf.Min(cycle * 3f, 9f);
            float width = theme.Size.x + cycleBonus;
            float height = theme.Size.y + cycleBonus;
            ArenaSize = new Vector2(width, height);
            ArenaBounds = new Rect(-width * 0.5f, -height * 0.5f, width, height);

            PlayerSpawnPoint = new Vector2(-width * 0.36f, -height * 0.22f);
            AISpawnPoint = new Vector2(width * 0.36f, height * 0.22f);

            BuildTexturedFloor(width, height, theme.FloorTint);
            BuildCenterDecals(width, height, theme.InnerRingColor, theme.OuterRingColor);
            BuildPerimeterWalls(width, height, theme.WallTint);
            BuildHandcraftedLayout(layoutIndex, width, height, theme.CoverTint);
            ApplySceneLightingAndBackdrop(theme);
        }

        // Returns an accessible open position inside the arena away from walls, cover, and combatants.
        public Vector2 GetRandomClearPoint(float clearanceRadius, Vector2 avoidA, Vector2 avoidB)
        {
            float margin = clearanceRadius + 2.4f;
            float minX = ArenaBounds.xMin + margin;
            float maxX = ArenaBounds.xMax - margin;
            float minY = ArenaBounds.yMin + margin;
            float maxY = ArenaBounds.yMax - margin;

            for (int attempt = 0; attempt < 45; attempt++)
            {
                Vector2 candidate = new Vector2(Random.Range(minX, maxX), Random.Range(minY, maxY));

                if (Vector2.Distance(candidate, avoidA) < 4.5f) continue;
                if (Vector2.Distance(candidate, avoidB) < 4.5f) continue;
                if (OverlapsCover(candidate, clearanceRadius)) continue;
                if (Physics2D.OverlapCircle(candidate, clearanceRadius) != null) continue;

                return candidate;
            }

            // Fallback: pick whichever mid-quadrant spot is clearest.
            Vector2[] fallbacks =
            {
                new Vector2(0f, ArenaBounds.height * 0.28f),
                new Vector2(0f, -ArenaBounds.height * 0.28f),
                new Vector2(ArenaBounds.width * 0.22f, 0f),
                new Vector2(-ArenaBounds.width * 0.22f, 0f)
            };

            for (int i = 0; i < fallbacks.Length; i++)
            {
                if (!OverlapsCover(fallbacks[i], clearanceRadius)) return fallbacks[i];
            }

            return Vector2.zero;
        }

        private bool OverlapsCover(Vector2 point, float radius)
        {
            Rect probe = new Rect(point.x - radius, point.y - radius, radius * 2f, radius * 2f);
            for (int i = 0; i < _placedCovers.Count; i++)
            {
                if (_placedCovers[i].Overlaps(probe)) return true;
            }
            return false;
        }

        private ArenaTheme GetThemeForLevel(int layoutIndex, int cycle)
        {
            ArenaTheme baseTheme;
            switch (layoutIndex)
            {
                case 0: // Map 1: Cyber Nexus (Navy & Cyan)
                    baseTheme = new ArenaTheme(
                        "CYBER NEXUS",
                        new Vector2(38f, 38f),
                        floorTint: new Color(0.92f, 0.98f, 1.05f, 1f),
                        coverTint: new Color(0.86f, 0.96f, 1.05f, 1f),
                        wallTint: new Color(0.75f, 0.96f, 1.05f, 1f),
                        innerRing: new Color(0.18f, 0.80f, 0.98f, 0.25f),
                        outerRing: new Color(0.45f, 0.36f, 0.96f, 0.16f),
                        ambientLight: new Color(0.94f, 0.98f, 1.0f, 1f),
                        cameraBg: new Color(0.03f, 0.05f, 0.10f, 1f)
                    );
                    break;

                case 1: // Map 2: Twin Corridors (Emerald Matrix & Mint)
                    baseTheme = new ArenaTheme(
                        "TWIN CORRIDORS",
                        new Vector2(46f, 34f),
                        floorTint: new Color(0.76f, 1.02f, 0.86f, 1f),
                        coverTint: new Color(0.68f, 1.00f, 0.84f, 1f),
                        wallTint: new Color(0.45f, 1.00f, 0.78f, 1f),
                        innerRing: new Color(0.18f, 0.92f, 0.62f, 0.24f),
                        outerRing: new Color(0.16f, 0.68f, 0.72f, 0.16f),
                        ambientLight: new Color(0.90f, 1.00f, 0.94f, 1f),
                        cameraBg: new Color(0.02f, 0.08f, 0.07f, 1f)
                    );
                    break;

                case 2: // Map 3: Neon Citadel (Royal Violet & Magenta)
                    baseTheme = new ArenaTheme(
                        "NEON CITADEL",
                        new Vector2(44f, 44f),
                        floorTint: new Color(0.95f, 0.80f, 1.06f, 1f),
                        coverTint: new Color(0.98f, 0.76f, 1.08f, 1f),
                        wallTint: new Color(0.95f, 0.52f, 1.00f, 1f),
                        innerRing: new Color(0.86f, 0.35f, 0.98f, 0.25f),
                        outerRing: new Color(0.46f, 0.32f, 0.98f, 0.18f),
                        ambientLight: new Color(0.98f, 0.90f, 1.00f, 1f),
                        cameraBg: new Color(0.07f, 0.03f, 0.11f, 1f)
                    );
                    break;

                case 3: // Map 4: Split Foundry (Molten Amber & Obsidian)
                    baseTheme = new ArenaTheme(
                        "SPLIT FOUNDRY",
                        new Vector2(48f, 38f),
                        floorTint: new Color(1.06f, 0.86f, 0.70f, 1f),
                        coverTint: new Color(1.05f, 0.82f, 0.62f, 1f),
                        wallTint: new Color(1.00f, 0.68f, 0.32f, 1f),
                        innerRing: new Color(1.00f, 0.62f, 0.20f, 0.25f),
                        outerRing: new Color(0.94f, 0.32f, 0.22f, 0.17f),
                        ambientLight: new Color(1.00f, 0.93f, 0.86f, 1f),
                        cameraBg: new Color(0.09f, 0.05f, 0.03f, 1f)
                    );
                    break;

                default: // Map 5: Sovereign Sanctum (Crimson Steel & Gold)
                    baseTheme = new ArenaTheme(
                        "SOVEREIGN SANCTUM",
                        new Vector2(54f, 46f),
                        floorTint: new Color(1.04f, 0.76f, 0.82f, 1f),
                        coverTint: new Color(1.02f, 0.74f, 0.80f, 1f),
                        wallTint: new Color(1.00f, 0.42f, 0.52f, 1f),
                        innerRing: new Color(1.00f, 0.78f, 0.28f, 0.26f),
                        outerRing: new Color(0.98f, 0.28f, 0.42f, 0.18f),
                        ambientLight: new Color(1.00f, 0.92f, 0.93f, 1f),
                        cameraBg: new Color(0.09f, 0.03f, 0.05f, 1f)
                    );
                    break;
            }

            if (cycle == 0) return baseTheme;

            // Shift hue subtly on each loop cycle (Level 6+, 11+, ...) so revisited layouts feel fresh.
            float hueShift = (cycle * 0.17f) % 1f;
            return new ArenaTheme(
                baseTheme.Name,
                baseTheme.Size,
                ShiftHue(baseTheme.FloorTint, hueShift),
                ShiftHue(baseTheme.CoverTint, hueShift),
                ShiftHue(baseTheme.WallTint, hueShift),
                ShiftHue(baseTheme.InnerRingColor, hueShift),
                ShiftHue(baseTheme.OuterRingColor, hueShift),
                ShiftHue(baseTheme.AmbientLightColor, hueShift * 0.5f),
                ShiftHue(baseTheme.CameraBgColor, hueShift)
            );
        }

        // Constructs 5 visually and tactically distinct obstacle layouts.
        private void BuildHandcraftedLayout(int layoutIndex, float width, float height, Color coverTint)
        {
            switch (layoutIndex)
            {
                case 0:
                    BuildLayoutCyberNexus(width, height, coverTint);
                    break;
                case 1:
                    BuildLayoutTwinCorridors(width, height, coverTint);
                    break;
                case 2:
                    BuildLayoutNeonCitadel(width, height, coverTint);
                    break;
                case 3:
                    BuildLayoutSplitFoundry(width, height, coverTint);
                    break;
                default:
                    BuildLayoutSovereignSanctum(width, height, coverTint);
                    break;
            }
        }

        // Map 1: Split central cross bunker with 4 outer diagonal shield wings.
        private void BuildLayoutCyberNexus(float w, float h, Color tint)
        {
            // Split central cross (leaves center core open for high-risk power-up duels).
            CreateCoverBlock("Cross_N", new Vector2(0f, 5.2f), new Vector2(2.2f, 5.4f), tint);
            CreateCoverBlock("Cross_S", new Vector2(0f, -5.2f), new Vector2(2.2f, 5.4f), tint);
            CreateCoverBlock("Cross_E", new Vector2(5.2f, 0f), new Vector2(5.4f, 2.2f), tint);
            CreateCoverBlock("Cross_W", new Vector2(-5.2f, 0f), new Vector2(5.4f, 2.2f), tint);

            // Outer L-shaped corner shield wings.
            float ox = w * 0.28f;
            float oy = h * 0.28f;
            CreateLShapeCover("Wing_NE", new Vector2(ox, oy), armLength: 4.8f, thickness: 1.8f, flipX: -1f, flipY: -1f, tint);
            CreateLShapeCover("Wing_SW", new Vector2(-ox, -oy), armLength: 4.8f, thickness: 1.8f, flipX: 1f, flipY: 1f, tint);
            CreateCoverBlock("Pillar_NW", new Vector2(-ox, oy), new Vector2(3.0f, 3.0f), tint);
            CreateCoverBlock("Pillar_SE", new Vector2(ox, -oy), new Vector2(3.0f, 3.0f), tint);
        }

        // Map 2: Wide rectangular arena with parallel corridors and staggered mid-lane gates.
        private void BuildLayoutTwinCorridors(float w, float h, Color tint)
        {
            float laneY = h * 0.23f;

            // Upper & lower horizontal corridor walls with side bypass gaps.
            CreateCoverBlock("Corridor_NW", new Vector2(-w * 0.16f, laneY), new Vector2(8.5f, 2.0f), tint);
            CreateCoverBlock("Corridor_NE", new Vector2(w * 0.16f, laneY), new Vector2(8.5f, 2.0f), tint);
            CreateCoverBlock("Corridor_SW", new Vector2(-w * 0.16f, -laneY), new Vector2(8.5f, 2.0f), tint);
            CreateCoverBlock("Corridor_SE", new Vector2(w * 0.16f, -laneY), new Vector2(8.5f, 2.0f), tint);

            // Central twin chokepoint pillars + outer vertical flank shields.
            CreateCoverBlock("MidGate_L", new Vector2(-5.4f, 0f), new Vector2(2.2f, 5.0f), tint);
            CreateCoverBlock("MidGate_R", new Vector2(5.4f, 0f), new Vector2(2.2f, 5.0f), tint);
            CreateCoverBlock("FlankShield_W", new Vector2(-w * 0.36f, h * 0.16f), new Vector2(2.2f, 4.6f), tint);
            CreateCoverBlock("FlankShield_E", new Vector2(w * 0.36f, -h * 0.16f), new Vector2(2.2f, 4.6f), tint);
        }

        // Map 3: Segmented octagonal obstacle ring surrounding a tactical inner coliseum.
        private void BuildLayoutNeonCitadel(float w, float h, Color tint)
        {
            float ringRadius = Mathf.Min(w, h) * 0.24f;
            int segments = 8;

            for (int i = 0; i < segments; i++)
            {
                // Leave 4 cardinal breach openings wider by alternating pillar lengths.
                float angleDeg = i * (360f / segments) + 22.5f;
                float rad = angleDeg * Mathf.Deg2Rad;
                Vector2 pos = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * ringRadius;
                bool isMajor = i % 2 == 0;
                Vector2 size = isMajor ? new Vector2(4.4f, 2.0f) : new Vector2(2.8f, 2.0f);
                CreateCoverBlock($"RingSeg_{i}", pos, size, tint, angleDeg + 90f);
            }

            // Asymmetric outer monoliths for flanking cover.
            CreateCoverBlock("OuterMono_1", new Vector2(-w * 0.34f, h * 0.30f), new Vector2(4.2f, 2.4f), tint);
            CreateCoverBlock("OuterMono_2", new Vector2(w * 0.32f, -h * 0.32f), new Vector2(2.6f, 4.6f), tint);
            CreateCoverBlock("OuterMono_3", new Vector2(w * 0.10f, h * 0.37f), new Vector2(5.2f, 2.0f), tint);
            CreateCoverBlock("OuterMono_4", new Vector2(-w * 0.12f, -h * 0.37f), new Vector2(5.2f, 2.0f), tint);
        }

        // Map 4: Asymmetric L-shaped fortresses and staggered diagonal foundry ribs.
        private void BuildLayoutSplitFoundry(float w, float h, Color tint)
        {
            // Asymmetric L-fortresses in opposite quadrants.
            CreateLShapeCover("FoundryL_NW", new Vector2(-w * 0.18f, h * 0.18f), armLength: 6.2f, thickness: 2.0f, flipX: 1f, flipY: -1f, tint);
            CreateLShapeCover("FoundryL_SE", new Vector2(w * 0.18f, -h * 0.18f), armLength: 6.2f, thickness: 2.0f, flipX: -1f, flipY: 1f, tint);

            // Staggered diagonal cover ribs across center and outer lanes.
            CreateCoverBlock("Rib_Center", new Vector2(0f, 0f), new Vector2(6.4f, 2.1f), tint, 32f);
            CreateCoverBlock("Rib_NE", new Vector2(w * 0.24f, h * 0.24f), new Vector2(5.2f, 2.0f), tint, -28f);
            CreateCoverBlock("Rib_SW", new Vector2(-w * 0.26f, -h * 0.24f), new Vector2(5.2f, 2.0f), tint, -28f);

            // Asymmetric side bunkers.
            CreateCoverBlock("SideBunker_N", new Vector2(w * 0.04f, h * 0.34f), new Vector2(3.6f, 2.6f), tint);
            CreateCoverBlock("SideBunker_S", new Vector2(-w * 0.08f, -h * 0.33f), new Vector2(4.4f, 2.4f), tint);
            CreateCoverBlock("SidePillar_W", new Vector2(-w * 0.36f, h * 0.02f), new Vector2(2.6f, 4.2f), tint);
            CreateCoverBlock("SidePillar_E", new Vector2(w * 0.36f, -h * 0.04f), new Vector2(2.6f, 4.2f), tint);
        }

        // Map 5: Grand Sovereign Sanctum with diamond inner ring + 4 outer L-bastions.
        private void BuildLayoutSovereignSanctum(float w, float h, Color tint)
        {
            // Inner diamond pillars around the core duel zone.
            CreateCoverBlock("Diamond_N", new Vector2(0f, 7.2f), new Vector2(4.8f, 2.2f), tint);
            CreateCoverBlock("Diamond_S", new Vector2(0f, -7.2f), new Vector2(4.8f, 2.2f), tint);
            CreateCoverBlock("Diamond_W", new Vector2(-8.2f, 0f), new Vector2(2.2f, 5.4f), tint);
            CreateCoverBlock("Diamond_E", new Vector2(8.2f, 0f), new Vector2(2.2f, 5.4f), tint);

            // Four outer L-bastions forming grand arena flanks.
            float bx = w * 0.28f;
            float by = h * 0.27f;
            CreateLShapeCover("Bastion_NW", new Vector2(-bx, by), armLength: 5.8f, thickness: 2.0f, flipX: 1f, flipY: -1f, tint);
            CreateLShapeCover("Bastion_NE", new Vector2(bx, by), armLength: 5.8f, thickness: 2.0f, flipX: -1f, flipY: -1f, tint);
            CreateLShapeCover("Bastion_SW", new Vector2(-bx, -by), armLength: 5.8f, thickness: 2.0f, flipX: 1f, flipY: 1f, tint);
            CreateLShapeCover("Bastion_SE", new Vector2(bx, -by), armLength: 5.8f, thickness: 2.0f, flipX: -1f, flipY: 1f, tint);

            // Outer mid-wall cover monoliths.
            CreateCoverBlock("SanctumWall_N", new Vector2(0f, h * 0.38f), new Vector2(7.0f, 2.0f), tint);
            CreateCoverBlock("SanctumWall_S", new Vector2(0f, -h * 0.38f), new Vector2(7.0f, 2.0f), tint);
        }

        // Builds a crisp L-shaped bunker out of two joined rectangular cover blocks.
        private void CreateLShapeCover(
            string prefix,
            Vector2 cornerCenter,
            float armLength,
            float thickness,
            float flipX,
            float flipY,
            Color tint)
        {
            Vector2 hPos = cornerCenter + new Vector2(flipX * (armLength - thickness) * 0.5f, 0f);
            Vector2 vPos = cornerCenter + new Vector2(0f, flipY * (armLength - thickness) * 0.5f);

            CreateCoverBlock($"{prefix}_H", hPos, new Vector2(armLength, thickness), tint);
            CreateCoverBlock($"{prefix}_V", vPos, new Vector2(thickness, armLength), tint);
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

        private void BuildTexturedFloor(float width, float height, Color tint)
        {
            GameObject floor = new GameObject("ArenaFloor");
            floor.transform.SetParent(_arenaRoot, false);

            SpriteRenderer sr = floor.AddComponent<SpriteRenderer>();
            sr.sprite = customFloorTile != null ? customFloorTile : ProceduralSpriteFactory.GetFloorTileSprite();
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = new Vector2(width, height);
            sr.color = tint;
            sr.sortingOrder = -20;
        }

        private void BuildCenterDecals(float width, float height, Color innerColor, Color outerColor)
        {
            float innerRadiusScale = Mathf.Min(width, height) * 0.032f;
            CreateRingDecal("CenterRing_Inner", innerRadiusScale, innerColor, -18);
            CreateRingDecal("CenterRing_Outer", innerRadiusScale * 2.1f, outerColor, -19);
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

        private void BuildPerimeterWalls(float width, float height, Color wallTint)
        {
            float halfW = width * 0.5f;
            float halfH = height * 0.5f;
            float t = wallThickness;

            CreateWall("Wall_Top", new Vector2(0f, halfH + t * 0.5f), new Vector2(width + t * 2f, t), wallTint);
            CreateWall("Wall_Bottom", new Vector2(0f, -halfH - t * 0.5f), new Vector2(width + t * 2f, t), wallTint);
            CreateWall("Wall_Left", new Vector2(-halfW - t * 0.5f, 0f), new Vector2(t, height), wallTint);
            CreateWall("Wall_Right", new Vector2(halfW + t * 0.5f, 0f), new Vector2(t, height), wallTint);
        }

        private void CreateWall(string wallName, Vector2 position, Vector2 size, Color wallTint)
        {
            GameObject wall = new GameObject(wallName);
            wall.transform.SetParent(_arenaRoot, false);
            wall.transform.position = position;

            SpriteRenderer sr = wall.AddComponent<SpriteRenderer>();
            sr.sprite = customWallSprite != null ? customWallSprite : ProceduralSpriteFactory.GetWallSprite();
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = size;
            sr.color = wallTint;
            sr.sortingOrder = 2;

            BoxCollider2D col = wall.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        private void CreateCoverBlock(string blockName, Vector2 position, Vector2 size, Color tint, float rotationDeg = 0f)
        {
            GameObject block = new GameObject(blockName);
            block.transform.SetParent(_arenaRoot, false);
            block.transform.position = position;
            if (Mathf.Abs(rotationDeg) > 0.01f)
            {
                block.transform.rotation = Quaternion.Euler(0f, 0f, rotationDeg);
            }

            SpriteRenderer sr = block.AddComponent<SpriteRenderer>();
            sr.sprite = customCoverSprite != null ? customCoverSprite : ProceduralSpriteFactory.GetCoverPillarSprite();
            sr.drawMode = SpriteDrawMode.Sliced;
            sr.size = size;
            sr.color = tint;
            sr.sortingOrder = 1;

            BoxCollider2D col = block.AddComponent<BoxCollider2D>();
            col.size = size;

            // Record conservative AABB for fast clear-spawn queries.
            float boundW = Mathf.Abs(rotationDeg) > 0.01f ? Mathf.Max(size.x, size.y) : size.x;
            float boundH = Mathf.Abs(rotationDeg) > 0.01f ? Mathf.Max(size.x, size.y) : size.y;
            _placedCovers.Add(new Rect(position.x - boundW * 0.5f, position.y - boundH * 0.5f, boundW, boundH));
        }

        // Safely updates camera background and URP Global Light 2D tint per map theme.
        private static void ApplySceneLightingAndBackdrop(ArenaTheme theme)
        {
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.backgroundColor = theme.CameraBgColor;
            }

            GameObject lightObj = GameObject.Find("Global Light 2D");
            if (lightObj == null) return;

            Component[] components = lightObj.GetComponents<Component>();
            for (int i = 0; i < components.Length; i++)
            {
                if (components[i] == null || components[i].GetType().Name != "Light2D") continue;
                PropertyInfo colorProp = components[i].GetType().GetProperty("color");
                if (colorProp != null && colorProp.CanWrite)
                {
                    colorProp.SetValue(components[i], theme.AmbientLightColor);
                }
                break;
            }
        }

        private static Color ShiftHue(Color c, float shift)
        {
            Color.RGBToHSV(c, out float h, out float s, out float v);
            h = (h + shift) % 1f;
            Color shifted = Color.HSVToRGB(h, s, v);
            shifted.a = c.a;
            return shifted;
        }

        private static string ToRoman(int number)
        {
            switch (number)
            {
                case 2: return "II";
                case 3: return "III";
                case 4: return "IV";
                case 5: return "V";
                default: return $"#{number}";
            }
        }
    }
}

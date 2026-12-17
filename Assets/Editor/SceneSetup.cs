using System.IO;
using AdaptiveDuelArena.AI;
using AdaptiveDuelArena.Arena;
using AdaptiveDuelArena.Audio;
using AdaptiveDuelArena.Combat;
using AdaptiveDuelArena.Core;
using AdaptiveDuelArena.Player;
using AdaptiveDuelArena.PowerUps;
using AdaptiveDuelArena.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace AdaptiveDuelArena.EditorTools
{
    /// <summary>
    /// Editor utility that builds the entire Adaptive Duel Arena scene in one click
    /// (textured arena, cover, camera follow, player, adaptive AI, HUD, and wired references).
    /// </summary>
    public static class SceneSetup
    {
        private const string GeneratedSpritesDir = "Assets/Sprites/Generated";

        [MenuItem("Tools/Build Adaptive Duel Arena")]
        public static void BuildAdaptiveDuelArenaScene()
        {
            if (Application.isPlaying)
            {
                EditorUtility.DisplayDialog(
                    "Adaptive Duel Arena",
                    "Please exit Play Mode before running Tools -> Build Adaptive Duel Arena.",
                    "OK"
                );
                return;
            }

            // 1. Export persistent sprite assets so Edit Mode and Play Mode keep crisp textures.
            SpriteAssets sprites = EnsurePersistentSprites();

            // 2. Clean any previously auto-generated objects to make repeated runs idempotent.
            CleanupPreviousBuild();

            // 3. Configure Main Camera + CameraFollow and Unity 6 EventSystem.
            CameraFollow cameraFollow = SetupMainCamera();
            EnsureEventSystem();

            // 4. Create GameManager with ArenaGenerator, PlayerPatternTracker, PowerUpSpawner, SoundManager, DuelHUD, DuelMenuOverlay, and DuelGameManager.
            GameObject managerObj = new GameObject("GameManager");
            ArenaGenerator arenaGenerator = managerObj.AddComponent<ArenaGenerator>();
            PlayerPatternTracker patternTracker = managerObj.AddComponent<PlayerPatternTracker>();
            PowerUpSpawner powerUpSpawner = managerObj.AddComponent<PowerUpSpawner>();
            SoundManager soundManager = managerObj.AddComponent<SoundManager>();
            DuelHUD duelHud = managerObj.AddComponent<DuelHUD>();
            DuelMenuOverlay menuOverlay = managerObj.AddComponent<DuelMenuOverlay>();
            DuelGameManager gameManager = managerObj.AddComponent<DuelGameManager>();

            WireArenaSprites(arenaGenerator, sprites);
            arenaGenerator.BuildArena(1);

            // 5. Create Player and Adaptive AI Boss at Level 1 spawn positions.
            PlayerController player = CreatePlayer(arenaGenerator.PlayerSpawnPoint, sprites.player);
            AdaptiveAI aiBoss = CreateAdaptiveAI(arenaGenerator.AISpawnPoint, sprites.aiBoss);

            // 6. Wire CameraFollow target to the Player.
            WireCameraTarget(cameraFollow, player.transform);

            // 7. Build the top HUD Canvas and Menu Overlay Canvas (Start, Pause, How to Play, Top 5 Game Over, Mute SFX).
            BuildAndWireHUD(duelHud, sprites.whiteUi, arenaGenerator.CurrentArenaName);
            BuildAndWireMenuOverlay(menuOverlay, sprites.whiteUi);

            // 8. Wire all scene references onto DuelGameManager so Play Mode reuses them cleanly.
            WireGameManager(gameManager, arenaGenerator, patternTracker, powerUpSpawner, soundManager, duelHud, menuOverlay, cameraFollow, player, aiBoss);

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Selection.activeGameObject = managerObj;

            EditorUtility.DisplayDialog(
                "Adaptive Duel Arena",
                "Scene built and wired successfully!\n\n" +
                "• Procedural Cyber SFX (SoundManager) + Mute [M] + Pause [Esc]\n" +
                "• Limited Power-Ups (Max 4/Level) + Bright RED Hazard Traps\n" +
                "• Start / Name Screen, How to Play Popup & Top 5 Leaderboard\n" +
                "• 5 Cycling Handcrafted Arenas + Fair AI Difficulty Caps\n\n" +
                "Press Ctrl+S to save the scene, then press Play.",
                "OK"
            );
        }

        private struct SpriteAssets
        {
            public Sprite floorTile;
            public Sprite coverPillar;
            public Sprite wall;
            public Sprite ring;
            public Sprite player;
            public Sprite aiBoss;
            public Sprite whiteUi;
        }

        // Generates and imports persistent PNG sprites under Assets/Sprites/Generated.
        private static SpriteAssets EnsurePersistentSprites()
        {
            if (!Directory.Exists(GeneratedSpritesDir))
            {
                Directory.CreateDirectory(GeneratedSpritesDir);
            }

            SpriteAssets assets = new SpriteAssets
            {
                floorTile = SaveSpriteAsset(
                    ProceduralSpriteFactory.GetFloorTileSprite().texture,
                    $"{GeneratedSpritesDir}/ArenaFloorTile.png",
                    pixelsPerUnit: 64f,
                    wrapMode: TextureWrapMode.Repeat,
                    filterMode: FilterMode.Bilinear,
                    border: Vector4.zero
                ),
                coverPillar = SaveSpriteAsset(
                    ProceduralSpriteFactory.GetCoverPillarSprite().texture,
                    $"{GeneratedSpritesDir}/CoverPillar.png",
                    pixelsPerUnit: 128f,
                    wrapMode: TextureWrapMode.Clamp,
                    filterMode: FilterMode.Bilinear,
                    border: new Vector4(10f, 10f, 10f, 10f)
                ),
                wall = SaveSpriteAsset(
                    ProceduralSpriteFactory.GetWallSprite().texture,
                    $"{GeneratedSpritesDir}/ArenaWall.png",
                    pixelsPerUnit: 32f,
                    wrapMode: TextureWrapMode.Clamp,
                    filterMode: FilterMode.Point,
                    border: new Vector4(4f, 4f, 4f, 4f)
                ),
                ring = SaveSpriteAsset(
                    ProceduralSpriteFactory.CreateRingSprite(Color.white).texture,
                    $"{GeneratedSpritesDir}/ArenaRing.png",
                    pixelsPerUnit: 25.6f,
                    wrapMode: TextureWrapMode.Clamp,
                    filterMode: FilterMode.Bilinear,
                    border: Vector4.zero
                ),
                player = SaveSpriteAsset(
                    ProceduralSpriteFactory.CreateDuelistSprite(
                        new Color(0.11f, 0.34f, 0.48f, 1f),
                        new Color(0.18f, 0.90f, 1f, 1f),
                        isBoss: false
                    ).texture,
                    $"{GeneratedSpritesDir}/PlayerDuelist.png",
                    pixelsPerUnit: 102.4f,
                    wrapMode: TextureWrapMode.Clamp,
                    filterMode: FilterMode.Bilinear,
                    border: Vector4.zero
                ),
                aiBoss = SaveSpriteAsset(
                    ProceduralSpriteFactory.CreateDuelistSprite(
                        new Color(0.38f, 0.11f, 0.20f, 1f),
                        new Color(1f, 0.30f, 0.44f, 1f),
                        isBoss: true
                    ).texture,
                    $"{GeneratedSpritesDir}/AdaptiveAIBoss.png",
                    pixelsPerUnit: 102.4f,
                    wrapMode: TextureWrapMode.Clamp,
                    filterMode: FilterMode.Bilinear,
                    border: Vector4.zero
                ),
                whiteUi = SaveSpriteAsset(
                    ProceduralSpriteFactory.GetWhiteSprite().texture,
                    $"{GeneratedSpritesDir}/UIWhite.png",
                    pixelsPerUnit: 4f,
                    wrapMode: TextureWrapMode.Clamp,
                    filterMode: FilterMode.Point,
                    border: Vector4.zero
                )
            };

            return assets;
        }

        private static Sprite SaveSpriteAsset(
            Texture2D sourceTex,
            string assetPath,
            float pixelsPerUnit,
            TextureWrapMode wrapMode,
            FilterMode filterMode,
            Vector4 border)
        {
            if (!File.Exists(assetPath))
            {
                File.WriteAllBytes(assetPath, sourceTex.EncodeToPNG());
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            }

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = pixelsPerUnit;
                importer.wrapMode = wrapMode;
                importer.filterMode = filterMode;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;

                TextureImporterSettings settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteAlignment = (int)SpriteAlignment.Center;
                settings.spriteBorder = border;
                importer.SetTextureSettings(settings);

                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);
        }

        private static void CleanupPreviousBuild()
        {
            string[] managedRoots = { "GameManager", "Player", "AdaptiveAI_Boss", "DuelHUD_Canvas", "DuelMenuOverlay_Canvas" };
            Scene activeScene = SceneManager.GetActiveScene();
            GameObject[] roots = activeScene.GetRootGameObjects();

            for (int i = 0; i < roots.Length; i++)
            {
                for (int j = 0; j < managedRoots.Length; j++)
                {
                    if (roots[i].name == managedRoots[j])
                    {
                        Object.DestroyImmediate(roots[i]);
                        break;
                    }
                }
            }
        }

        private static CameraFollow SetupMainCamera()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                GameObject camObj = new GameObject("Main Camera");
                camObj.tag = "MainCamera";
                cam = camObj.AddComponent<Camera>();
                camObj.AddComponent<AudioListener>();
            }

            cam.orthographic = true;
            cam.orthographicSize = 11f;
            cam.backgroundColor = new Color(0.03f, 0.05f, 0.09f, 1f);
            cam.transform.position = new Vector3(0f, 0f, -10f);

            CameraFollow follow = cam.GetComponent<CameraFollow>();
            if (follow == null) follow = cam.gameObject.AddComponent<CameraFollow>();
            return follow;
        }

        // Ensures a Unity 6 Input System compatible EventSystem exists for all UI buttons and input fields.
        private static void EnsureEventSystem()
        {
            EventSystem existing = Object.FindAnyObjectByType<EventSystem>();
            GameObject esObj = existing != null ? existing.gameObject : new GameObject("EventSystem");
            if (existing == null) esObj.AddComponent<EventSystem>();

#if ENABLE_INPUT_SYSTEM
            StandaloneInputModule legacy = esObj.GetComponent<StandaloneInputModule>();
            if (legacy != null) Object.DestroyImmediate(legacy);
            if (esObj.GetComponent<InputSystemUIInputModule>() == null)
            {
                esObj.AddComponent<InputSystemUIInputModule>();
            }
#else
            if (esObj.GetComponent<StandaloneInputModule>() == null)
            {
                esObj.AddComponent<StandaloneInputModule>();
            }
#endif
        }

        private static void WireArenaSprites(ArenaGenerator generator, SpriteAssets sprites)
        {
            SerializedObject so = new SerializedObject(generator);
            so.FindProperty("customFloorTile").objectReferenceValue = sprites.floorTile;
            so.FindProperty("customCoverSprite").objectReferenceValue = sprites.coverPillar;
            so.FindProperty("customWallSprite").objectReferenceValue = sprites.wall;
            so.FindProperty("customRingSprite").objectReferenceValue = sprites.ring;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static PlayerController CreatePlayer(Vector2 spawnPos, Sprite sprite)
        {
            GameObject go = new GameObject("Player");
            go.transform.position = spawnPos;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 5;

            Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.52f;

            go.AddComponent<Health>();
            CombatTeam team = go.AddComponent<CombatTeam>();
            team.TeamId = 0;
            go.AddComponent<HitFlash>();
            go.AddComponent<CombatStatusEffects>();
            return go.AddComponent<PlayerController>();
        }

        private static AdaptiveAI CreateAdaptiveAI(Vector2 spawnPos, Sprite sprite)
        {
            GameObject go = new GameObject("AdaptiveAI_Boss");
            go.transform.position = spawnPos;
            go.transform.localScale = Vector3.one * 1.25f;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 5;

            Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.radius = 0.62f;

            go.AddComponent<Health>();
            CombatTeam team = go.AddComponent<CombatTeam>();
            team.TeamId = 1;
            go.AddComponent<HitFlash>();
            go.AddComponent<CombatStatusEffects>();
            return go.AddComponent<AdaptiveAI>();
        }

        private static void WireCameraTarget(CameraFollow cameraFollow, Transform playerTransform)
        {
            SerializedObject so = new SerializedObject(cameraFollow);
            so.FindProperty("target").objectReferenceValue = playerTransform;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // Creates the visible HUD hierarchy in Edit Mode and assigns every DuelHUD serialized reference.
        private static void BuildAndWireHUD(DuelHUD hud, Sprite whiteSprite, string arenaName)
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            GameObject canvasObj = new GameObject("DuelHUD_Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            // Top translucent HUD header bar.
            RectTransform topBar = CreatePanel(
                "TopBar",
                canvasObj.transform,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                Vector2.zero,
                new Vector2(0f, 86f),
                new Color(0.04f, 0.07f, 0.12f, 0.86f),
                whiteSprite
            );

            // Player HP + Dash bars (top-left).
            CreateHealthBarBlock(
                "PlayerBar",
                topBar,
                isLeftAligned: true,
                fillColor: new Color(0.14f, 0.84f, 0.94f, 1f),
                whiteSprite,
                font,
                out Image playerHpFill,
                out Text playerHpText,
                out Image dashReadyFill
            );

            // Level badge (top-center).
            Text levelText = CreateText(
                "LevelBadge",
                topBar,
                $"LEVEL 1   •   {arenaName}",
                24,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(0.92f, 0.96f, 1f, 1f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 4f),
                new Vector2(460f, 44f),
                font
            );

            // Adaptive AI HP bar (top-right).
            CreateHealthBarBlock(
                "AIBar",
                topBar,
                isLeftAligned: false,
                fillColor: new Color(0.96f, 0.28f, 0.40f, 1f),
                whiteSprite,
                font,
                out Image aiHpFill,
                out Text aiHpText,
                out _
            );

            // Live "AI Memory" readout box below the top bar.
            RectTransform memoryCard = CreatePanel(
                "AIMemoryBox",
                canvasObj.transform,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -96f),
                new Vector2(640f, 68f),
                new Color(0.05f, 0.09f, 0.16f, 0.88f),
                whiteSprite
            );

            CreatePanel(
                "MemoryAccentLine",
                memoryCard,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                Vector2.zero,
                new Vector2(0f, 3f),
                new Color(0.20f, 0.84f, 0.96f, 0.95f),
                whiteSprite
            );

            CreateText(
                "AIMemoryHeader",
                memoryCard,
                "AI MEMORY",
                13,
                FontStyle.Bold,
                TextAnchor.UpperCenter,
                new Color(0.35f, 0.88f, 0.98f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -15f),
                new Vector2(600f, 20f),
                font
            );

            Text aiMemoryText = CreateText(
                "AIMemoryReadout",
                memoryCard,
                "Observing player actions...",
                19,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(0.95f, 0.97f, 1f, 1f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -2f),
                new Vector2(610f, 26f),
                font
            );

            Text aiStrategyText = CreateText(
                "AIStrategyReadout",
                memoryCard,
                "AI Mode: Baseline (Direct Fire)",
                14,
                FontStyle.Normal,
                TextAnchor.LowerCenter,
                new Color(0.68f, 0.78f, 0.90f, 1f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 12f),
                new Vector2(610f, 20f),
                font
            );

            // Center transition / defeat banner (inactive during live play).
            RectTransform banner = CreatePanel(
                "StatusBanner",
                canvasObj.transform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 40f),
                new Vector2(780f, 110f),
                new Color(0.04f, 0.07f, 0.13f, 0.92f),
                whiteSprite
            );

            Text bannerText = CreateText(
                "BannerText",
                banner,
                "",
                28,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(0.96f, 0.98f, 1f, 1f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(740f, 90f),
                font
            );
            banner.gameObject.SetActive(false);

            // Active Power-Up / Trap duration boxes under Player (left) and AI (right).
            CreateBuffBox(
                "PlayerBuffBox",
                canvasObj.transform,
                isLeftAligned: true,
                whiteSprite,
                font,
                out GameObject playerBuffPanel,
                out Text playerBuffText,
                out Image playerBuffFill
            );

            CreateBuffBox(
                "AIBuffBox",
                canvasObj.transform,
                isLeftAligned: false,
                whiteSprite,
                font,
                out GameObject aiBuffPanel,
                out Text aiBuffText,
                out Image aiBuffFill
            );

            // Assign every HUD reference onto DuelHUD via SerializedObject.
            SerializedObject hudSo = new SerializedObject(hud);
            hudSo.FindProperty("levelText").objectReferenceValue = levelText;
            hudSo.FindProperty("playerHpFill").objectReferenceValue = playerHpFill;
            hudSo.FindProperty("playerHpText").objectReferenceValue = playerHpText;
            hudSo.FindProperty("dashReadyFill").objectReferenceValue = dashReadyFill;
            hudSo.FindProperty("aiHpFill").objectReferenceValue = aiHpFill;
            hudSo.FindProperty("aiHpText").objectReferenceValue = aiHpText;
            hudSo.FindProperty("aiMemoryText").objectReferenceValue = aiMemoryText;
            hudSo.FindProperty("aiStrategyText").objectReferenceValue = aiStrategyText;
            hudSo.FindProperty("bannerPanel").objectReferenceValue = banner.gameObject;
            hudSo.FindProperty("bannerText").objectReferenceValue = bannerText;
            hudSo.FindProperty("playerBuffPanel").objectReferenceValue = playerBuffPanel;
            hudSo.FindProperty("playerBuffText").objectReferenceValue = playerBuffText;
            hudSo.FindProperty("playerBuffFill").objectReferenceValue = playerBuffFill;
            hudSo.FindProperty("aiBuffPanel").objectReferenceValue = aiBuffPanel;
            hudSo.FindProperty("aiBuffText").objectReferenceValue = aiBuffText;
            hudSo.FindProperty("aiBuffFill").objectReferenceValue = aiBuffFill;
            hudSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateBuffBox(
            string boxName,
            Transform parent,
            bool isLeftAligned,
            Sprite whiteSprite,
            Font font,
            out GameObject panelObj,
            out Text label,
            out Image fill)
        {
            Vector2 anchor = isLeftAligned ? new Vector2(0f, 1f) : new Vector2(1f, 1f);
            float xOffset = isLeftAligned ? 195f : -195f;

            RectTransform box = CreatePanel(
                boxName,
                parent,
                anchor,
                anchor,
                new Vector2(0.5f, 1f),
                new Vector2(xOffset, -96f),
                new Vector2(330f, 46f),
                new Color(0.05f, 0.09f, 0.16f, 0.88f),
                whiteSprite
            );
            panelObj = box.gameObject;

            label = CreateText(
                boxName + "_Label",
                box,
                "",
                15,
                FontStyle.Bold,
                isLeftAligned ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight,
                Color.white,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -15f),
                new Vector2(304f, 22f),
                font
            );

            RectTransform barBg = CreatePanel(
                boxName + "_BarBg",
                box,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 8f),
                new Vector2(304f, 8f),
                new Color(0.11f, 0.16f, 0.24f, 1f),
                whiteSprite
            );

            GameObject fillObj = new GameObject(boxName + "_Fill");
            fillObj.transform.SetParent(barBg, false);
            RectTransform fillRt = fillObj.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = Vector2.zero;
            fillRt.offsetMax = Vector2.zero;

            fill = fillObj.AddComponent<Image>();
            fill.sprite = whiteSprite;
            fill.color = new Color(0.25f, 0.88f, 0.96f, 1f);
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = isLeftAligned ? (int)Image.OriginHorizontal.Left : (int)Image.OriginHorizontal.Right;
            fill.fillAmount = 1f;

            panelObj.SetActive(false);
        }

        private static void BuildAndWireMenuOverlay(DuelMenuOverlay overlay, Sprite whiteSprite)
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");

            GameObject canvasObj = new GameObject("DuelMenuOverlay_Canvas");
            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 120;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            DuelMenuOverlay.BuildOverlayHierarchy(
                canvasObj.transform,
                whiteSprite,
                font,
                out Text liveScoreText,
                out Text bestRecordHudText,
                out Button muteHudButton,
                out Text muteHudButtonText,
                out GameObject startPanel,
                out InputField playerNameInput,
                out Text startBestText,
                out Text startProfileHintText,
                out Button startButton,
                out Button startHowToPlayButton,
                out GameObject pausePanel,
                out Button resumeButton,
                out Button pauseHowToPlayButton,
                out Button pauseNewGameButton,
                out GameObject howToPlayPanel,
                out Button closeHowToPlayButton,
                out GameObject gameOverPanel,
                out GameObject newRecordBadge,
                out Text gameOverSummaryText,
                out Text leaderboardText,
                out Button newGameButton,
                out Button gameOverHowToPlayButton,
                out Button resetScoresButton
            );

            SerializedObject so = new SerializedObject(overlay);
            so.FindProperty("liveScoreText").objectReferenceValue = liveScoreText;
            so.FindProperty("bestRecordHudText").objectReferenceValue = bestRecordHudText;
            so.FindProperty("muteHudButton").objectReferenceValue = muteHudButton;
            so.FindProperty("muteHudButtonText").objectReferenceValue = muteHudButtonText;
            so.FindProperty("startPanel").objectReferenceValue = startPanel;
            so.FindProperty("playerNameInput").objectReferenceValue = playerNameInput;
            so.FindProperty("startBestText").objectReferenceValue = startBestText;
            so.FindProperty("startProfileHintText").objectReferenceValue = startProfileHintText;
            so.FindProperty("startButton").objectReferenceValue = startButton;
            so.FindProperty("startHowToPlayButton").objectReferenceValue = startHowToPlayButton;
            so.FindProperty("pausePanel").objectReferenceValue = pausePanel;
            so.FindProperty("resumeButton").objectReferenceValue = resumeButton;
            so.FindProperty("pauseHowToPlayButton").objectReferenceValue = pauseHowToPlayButton;
            so.FindProperty("pauseNewGameButton").objectReferenceValue = pauseNewGameButton;
            so.FindProperty("howToPlayPanel").objectReferenceValue = howToPlayPanel;
            so.FindProperty("closeHowToPlayButton").objectReferenceValue = closeHowToPlayButton;
            so.FindProperty("gameOverPanel").objectReferenceValue = gameOverPanel;
            so.FindProperty("newRecordBadge").objectReferenceValue = newRecordBadge;
            so.FindProperty("gameOverSummaryText").objectReferenceValue = gameOverSummaryText;
            so.FindProperty("leaderboardText").objectReferenceValue = leaderboardText;
            so.FindProperty("newGameButton").objectReferenceValue = newGameButton;
            so.FindProperty("gameOverHowToPlayButton").objectReferenceValue = gameOverHowToPlayButton;
            so.FindProperty("resetScoresButton").objectReferenceValue = resetScoresButton;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void WireGameManager(
            DuelGameManager gameManager,
            ArenaGenerator arenaGenerator,
            PlayerPatternTracker patternTracker,
            PowerUpSpawner powerUpSpawner,
            SoundManager soundManager,
            DuelHUD duelHud,
            DuelMenuOverlay menuOverlay,
            CameraFollow cameraFollow,
            PlayerController player,
            AdaptiveAI aiBoss)
        {
            SerializedObject so = new SerializedObject(gameManager);
            so.FindProperty("arenaGenerator").objectReferenceValue = arenaGenerator;
            so.FindProperty("patternTracker").objectReferenceValue = patternTracker;
            so.FindProperty("powerUpSpawner").objectReferenceValue = powerUpSpawner;
            so.FindProperty("soundManager").objectReferenceValue = soundManager;
            so.FindProperty("duelHud").objectReferenceValue = duelHud;
            so.FindProperty("menuOverlay").objectReferenceValue = menuOverlay;
            so.FindProperty("cameraFollow").objectReferenceValue = cameraFollow;
            so.FindProperty("scenePlayer").objectReferenceValue = player;
            so.FindProperty("sceneAI").objectReferenceValue = aiBoss;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateHealthBarBlock(
            string blockName,
            Transform parent,
            bool isLeftAligned,
            Color fillColor,
            Sprite whiteSprite,
            Font font,
            out Image hpFill,
            out Text hpLabel,
            out Image dashFill)
        {
            Vector2 anchor = isLeftAligned ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f);
            float xOffset = isLeftAligned ? 240f : -240f;

            RectTransform container = CreatePanel(
                blockName,
                parent,
                anchor,
                anchor,
                new Vector2(0.5f, 0.5f),
                new Vector2(xOffset, 0f),
                new Vector2(420f, 64f),
                Color.clear,
                whiteSprite
            );

            hpLabel = CreateText(
                blockName + "_Label",
                container,
                isLeftAligned ? "PLAYER   100 / 100" : "ADAPTIVE AI   100 / 100",
                17,
                FontStyle.Bold,
                isLeftAligned ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight,
                new Color(0.90f, 0.95f, 1f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -14f),
                new Vector2(420f, 24f),
                font
            );

            RectTransform barBg = CreatePanel(
                blockName + "_Bg",
                container,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -4f),
                new Vector2(420f, 22f),
                new Color(0.11f, 0.16f, 0.24f, 1f),
                whiteSprite
            );

            GameObject fillObj = new GameObject(blockName + "_Fill");
            fillObj.transform.SetParent(barBg, false);
            RectTransform fillRt = fillObj.AddComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(2f, 2f);
            fillRt.offsetMax = new Vector2(-2f, -2f);

            hpFill = fillObj.AddComponent<Image>();
            hpFill.sprite = whiteSprite;
            hpFill.color = fillColor;
            hpFill.type = Image.Type.Filled;
            hpFill.fillMethod = Image.FillMethod.Horizontal;
            hpFill.fillOrigin = isLeftAligned ? (int)Image.OriginHorizontal.Left : (int)Image.OriginHorizontal.Right;
            hpFill.fillAmount = 1f;

            dashFill = null;
            if (isLeftAligned)
            {
                RectTransform dashBg = CreatePanel(
                    "DashBar_Bg",
                    container,
                    new Vector2(0.5f, 0f),
                    new Vector2(0.5f, 0f),
                    new Vector2(0.5f, 0f),
                    new Vector2(0f, 4f),
                    new Vector2(420f, 6f),
                    new Color(0.08f, 0.12f, 0.19f, 1f),
                    whiteSprite
                );

                GameObject dashObj = new GameObject("DashBar_Fill");
                dashObj.transform.SetParent(dashBg, false);
                RectTransform dashRt = dashObj.AddComponent<RectTransform>();
                dashRt.anchorMin = Vector2.zero;
                dashRt.anchorMax = Vector2.one;
                dashRt.offsetMin = Vector2.zero;
                dashRt.offsetMax = Vector2.zero;

                dashFill = dashObj.AddComponent<Image>();
                dashFill.sprite = whiteSprite;
                dashFill.color = new Color(0.45f, 0.96f, 0.78f, 0.95f);
                dashFill.type = Image.Type.Filled;
                dashFill.fillMethod = Image.FillMethod.Horizontal;
                dashFill.fillAmount = 1f;
            }
        }

        private static RectTransform CreatePanel(
            string name,
            Transform parent,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 pivot,
            Vector2 anchoredPos,
            Vector2 sizeDelta,
            Color color,
            Sprite sprite)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            if (color.a > 0f)
            {
                Image img = go.AddComponent<Image>();
                img.sprite = sprite;
                img.color = color;
            }
            return rt;
        }

        private static Text CreateText(
            string name,
            Transform parent,
            string content,
            int fontSize,
            FontStyle style,
            TextAnchor alignment,
            Color color,
            Vector2 anchorMin,
            Vector2 anchorMax,
            Vector2 anchoredPos,
            Vector2 sizeDelta,
            Font font)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = sizeDelta;

            Text text = go.AddComponent<Text>();
            text.font = font;
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            return text;
        }
    }
}

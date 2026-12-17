using AdaptiveDuelArena.AI;
using AdaptiveDuelArena.Arena;
using AdaptiveDuelArena.Combat;
using AdaptiveDuelArena.Player;
using AdaptiveDuelArena.PowerUps;
using UnityEngine;
using UnityEngine.UI;

namespace AdaptiveDuelArena.UI
{
    /// <summary>
    /// Minimal top HUD displaying current level, Player and AI health bars,
    /// dash readiness, and a live "AI Memory" readout of learned player habits.
    /// Auto-constructs a clean Canvas layout if custom UI references are not assigned.
    /// </summary>
    public class DuelHUD : MonoBehaviour
    {
        [Header("Optional Custom UI References")]
        [SerializeField] private Text levelText;
        [SerializeField] private Image playerHpFill;
        [SerializeField] private Text playerHpText;
        [SerializeField] private Image dashReadyFill;
        [SerializeField] private Image aiHpFill;
        [SerializeField] private Text aiHpText;
        [SerializeField] private Text aiMemoryText;
        [SerializeField] private Text aiStrategyText;
        [SerializeField] private GameObject bannerPanel;
        [SerializeField] private Text bannerText;

        [Header("Active Power-Up Indicators")]
        [SerializeField] private GameObject playerBuffPanel;
        [SerializeField] private Text playerBuffText;
        [SerializeField] private Image playerBuffFill;
        [SerializeField] private GameObject aiBuffPanel;
        [SerializeField] private Text aiBuffText;
        [SerializeField] private Image aiBuffFill;

        private PlayerController _player;
        private Health _playerHealth;
        private Health _aiHealth;
        private CombatStatusEffects _playerStatus;
        private CombatStatusEffects _aiStatus;
        private PlayerPatternTracker _tracker;
        private AdaptiveAI _ai;

        private Font _uiFont;
        private float _memoryRefreshTimer;

        public void Initialize(
            PlayerController player,
            Health playerHealth,
            Health aiHealth,
            PlayerPatternTracker tracker,
            AdaptiveAI ai,
            CombatStatusEffects playerStatus = null,
            CombatStatusEffects aiStatus = null)
        {
            UnbindEvents();

            _player = player;
            _playerHealth = playerHealth;
            _aiHealth = aiHealth;
            _playerStatus = playerStatus != null ? playerStatus : (player != null ? player.GetComponent<CombatStatusEffects>() : null);
            _aiStatus = aiStatus != null ? aiStatus : (ai != null ? ai.GetComponent<CombatStatusEffects>() : null);
            _tracker = tracker;
            _ai = ai;

            EnsureUIExists();
            EnsureBuffWidgetsExist();

            if (_playerHealth != null)
            {
                _playerHealth.OnHealthChanged += HandlePlayerHealthChanged;
                HandlePlayerHealthChanged(_playerHealth.CurrentHealth, _playerHealth.MaxHealth);
            }

            if (_aiHealth != null)
            {
                _aiHealth.OnHealthChanged += HandleAIHealthChanged;
                HandleAIHealthChanged(_aiHealth.CurrentHealth, _aiHealth.MaxHealth);
            }

            RefreshAIMemoryDisplay();
        }

        private void OnDestroy()
        {
            UnbindEvents();
        }

        private void UnbindEvents()
        {
            if (_playerHealth != null) _playerHealth.OnHealthChanged -= HandlePlayerHealthChanged;
            if (_aiHealth != null) _aiHealth.OnHealthChanged -= HandleAIHealthChanged;
        }

        public void SetLevelInfo(int level, Vector2 arenaSize, string arenaName = "")
        {
            EnsureUIExists();
            if (levelText != null)
            {
                levelText.text = string.IsNullOrEmpty(arenaName)
                    ? $"LEVEL {level}   •   ARENA {Mathf.RoundToInt(arenaSize.x)}×{Mathf.RoundToInt(arenaSize.y)}"
                    : $"LEVEL {level}   •   {arenaName}";
            }
            RefreshAIMemoryDisplay();
        }

        public void ShowBanner(string message)
        {
            EnsureUIExists();
            if (bannerPanel != null) bannerPanel.SetActive(true);
            if (bannerText != null) bannerText.text = message;
        }

        public void HideBanner()
        {
            if (bannerPanel != null) bannerPanel.SetActive(false);
        }

        private void Update()
        {
            if (_player != null && dashReadyFill != null)
            {
                dashReadyFill.fillAmount = _player.DashCooldownProgress;
            }

            UpdateBuffIndicator(_playerStatus, playerBuffPanel, playerBuffText, playerBuffFill);
            UpdateBuffIndicator(_aiStatus, aiBuffPanel, aiBuffText, aiBuffFill);

            // Refresh AI Memory readout smoothly 4 times per second.
            _memoryRefreshTimer += Time.deltaTime;
            if (_memoryRefreshTimer >= 0.25f)
            {
                _memoryRefreshTimer = 0f;
                RefreshAIMemoryDisplay();
            }
        }

        private void HandlePlayerHealthChanged(float current, float max)
        {
            if (playerHpFill != null) playerHpFill.fillAmount = max > 0f ? current / max : 0f;
            if (playerHpText != null) playerHpText.text = $"PLAYER   {Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
        }

        private void HandleAIHealthChanged(float current, float max)
        {
            if (aiHpFill != null) aiHpFill.fillAmount = max > 0f ? current / max : 0f;
            if (aiHpText != null) aiHpText.text = $"ADAPTIVE AI   {Mathf.CeilToInt(current)} / {Mathf.CeilToInt(max)}";
        }

        private void RefreshAIMemoryDisplay()
        {
            if (aiMemoryText != null && _tracker != null)
            {
                PlayerPatternSnapshot snapshot = _tracker.GetLiveSnapshot();
                aiMemoryText.text = snapshot.FormatMemorySummary();
            }

            if (aiStrategyText != null && _ai != null)
            {
                aiStrategyText.text = $"AI Mode: {_ai.ActiveStrategyLabel}";
            }
        }

        private static void UpdateBuffIndicator(
            CombatStatusEffects status,
            GameObject panel,
            Text label,
            Image fill)
        {
            if (panel == null) return;

            if (status == null || !status.HasHudEffect)
            {
                if (panel.activeSelf) panel.SetActive(false);
                return;
            }

            if (!panel.activeSelf) panel.SetActive(true);

            if (label != null)
            {
                label.text = $"{status.ActiveEffectName}   {status.RemainingSeconds:0.0}s";
                label.color = status.IsPositiveActive
                    ? new Color(0.92f, 0.98f, 1f, 1f)
                    : new Color(1f, 0.72f, 0.80f, 1f);
            }

            if (fill != null)
            {
                fill.fillAmount = status.NormalizedRemaining;
                fill.color = status.ActiveEffectColor;
            }
        }

        // Creates compact active power-up timer widgets if the scene canvas predates Phase 2.
        private void EnsureBuffWidgetsExist()
        {
            if (playerBuffPanel != null && aiBuffPanel != null) return;

            Canvas canvas = GetComponentInChildren<Canvas>();
            if (canvas == null && levelText != null) canvas = levelText.GetComponentInParent<Canvas>();
            if (canvas == null) return;

            if (_uiFont == null) _uiFont = LoadBuiltinFont();
            Sprite whiteSprite = ProceduralSpriteFactory.GetWhiteSprite();

            if (playerBuffPanel == null)
            {
                CreateBuffWidget(
                    "PlayerBuffBox",
                    canvas.transform,
                    isLeftAligned: true,
                    whiteSprite,
                    out playerBuffPanel,
                    out playerBuffText,
                    out playerBuffFill
                );
            }

            if (aiBuffPanel == null)
            {
                CreateBuffWidget(
                    "AIBuffBox",
                    canvas.transform,
                    isLeftAligned: false,
                    whiteSprite,
                    out aiBuffPanel,
                    out aiBuffText,
                    out aiBuffFill
                );
            }
        }

        private void CreateBuffWidget(
            string widgetName,
            Transform parent,
            bool isLeftAligned,
            Sprite whiteSprite,
            out GameObject panelObj,
            out Text label,
            out Image fill)
        {
            Vector2 anchor = isLeftAligned ? new Vector2(0f, 1f) : new Vector2(1f, 1f);
            float xOffset = isLeftAligned ? 195f : -195f;

            RectTransform box = CreatePanel(
                widgetName,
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
                widgetName + "_Label",
                box,
                "",
                15,
                FontStyle.Bold,
                isLeftAligned ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight,
                Color.white,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -15f),
                new Vector2(304f, 22f)
            );

            RectTransform barBg = CreatePanel(
                widgetName + "_BarBg",
                box,
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0.5f, 0f),
                new Vector2(0f, 8f),
                new Vector2(304f, 8f),
                new Color(0.11f, 0.16f, 0.24f, 1f),
                whiteSprite
            );

            GameObject fillObj = new GameObject(widgetName + "_Fill");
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

        // Programmatically creates a clean top HUD when no manual Canvas is assigned.
        private void EnsureUIExists()
        {
            if (levelText != null && aiMemoryText != null) return;

            _uiFont = LoadBuiltinFont();
            Sprite whiteSprite = ProceduralSpriteFactory.GetWhiteSprite();

            GameObject canvasObj = new GameObject("DuelHUD_Canvas");
            canvasObj.transform.SetParent(transform, false);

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
                new Vector2(0f, 0f),
                new Vector2(0f, 86f),
                new Color(0.04f, 0.07f, 0.12f, 0.86f),
                whiteSprite
            );

            // Player HP bar (top-left).
            CreateHealthBarBlock(
                "PlayerBar",
                topBar,
                isLeftAligned: true,
                fillColor: new Color(0.14f, 0.84f, 0.94f, 1f),
                whiteSprite,
                out playerHpFill,
                out playerHpText,
                out dashReadyFill
            );

            // Level badge (top-center).
            levelText = CreateText(
                "LevelBadge",
                topBar,
                "LEVEL 1   •   ARENA 36×36",
                24,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(0.92f, 0.96f, 1f, 1f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 4f),
                new Vector2(460f, 44f)
            );

            // AI HP bar (top-right).
            CreateHealthBarBlock(
                "AIBar",
                topBar,
                isLeftAligned: false,
                fillColor: new Color(0.96f, 0.28f, 0.40f, 1f),
                whiteSprite,
                out aiHpFill,
                out aiHpText,
                out _
            );

            // Compact "AI Memory" live card centered just beneath the top bar.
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

            // Subtle cyan top accent stripe on the AI Memory card.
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
                new Vector2(600f, 20f)
            );

            aiMemoryText = CreateText(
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
                new Vector2(610f, 26f)
            );

            aiStrategyText = CreateText(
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
                new Vector2(610f, 20f)
            );

            // Center transition / defeat banner (hidden during active combat).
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
            bannerPanel = banner.gameObject;
            bannerText = CreateText(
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
                new Vector2(740f, 90f)
            );
            bannerPanel.SetActive(false);
        }

        private void CreateHealthBarBlock(
            string blockName,
            Transform parent,
            bool isLeftAligned,
            Color fillColor,
            Sprite whiteSprite,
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
                isLeftAligned ? "PLAYER" : "ADAPTIVE AI",
                17,
                FontStyle.Bold,
                isLeftAligned ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight,
                new Color(0.90f, 0.95f, 1f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -14f),
                new Vector2(420f, 24f)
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

        private RectTransform CreatePanel(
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

        private Text CreateText(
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
            Vector2 sizeDelta)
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
            text.font = _uiFont;
            text.text = content;
            text.fontSize = fontSize;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            return text;
        }

        // Supports both Unity 2022.2+/Unity 6 (LegacyRuntime.ttf) and older Unity versions (Arial.ttf).
        private static Font LoadBuiltinFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            }
            return font;
        }
    }
}

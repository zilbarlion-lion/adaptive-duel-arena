using System;
using System.Text;
using AdaptiveDuelArena.Arena;
using AdaptiveDuelArena.Audio;
using AdaptiveDuelArena.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace AdaptiveDuelArena.UI
{
    /// <summary>
    /// Manages the Start / Player Name modal, How to Play popup, Game Over Top 5 leaderboard,
    /// and the clean bottom-left Best Score & Live Score HUD corner widget.
    /// </summary>
    public class DuelMenuOverlay : MonoBehaviour
    {
        [Header("Corner Score, Best & Audio HUD")]
        [SerializeField] private Text liveScoreText;
        [SerializeField] private Text bestRecordHudText;
        [SerializeField] private Button muteHudButton;
        [SerializeField] private Text muteHudButtonText;

        [Header("Start / Player Name Modal")]
        [SerializeField] private GameObject startPanel;
        [SerializeField] private InputField playerNameInput;
        [SerializeField] private Text startBestText;
        [SerializeField] private Text startProfileHintText;
        [SerializeField] private Button startButton;
        [SerializeField] private Button startHowToPlayButton;

        [Header("Pause Modal")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseHowToPlayButton;
        [SerializeField] private Button pauseNewGameButton;

        [Header("How to Play Popup")]
        [SerializeField] private GameObject howToPlayPanel;
        [SerializeField] private Button closeHowToPlayButton;

        [Header("Game Over & Top 5 Modal")]
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private GameObject newRecordBadge;
        [SerializeField] private Text gameOverSummaryText;
        [SerializeField] private Text leaderboardText;
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button gameOverHowToPlayButton;
        [SerializeField] private Button resetScoresButton;

        public event Action<string> OnStartGameRequested;
        public event Action OnResumeRequested;
        public event Action OnNewGameRequested;
        public event Action OnResetHighScoresRequested;
        public event Action OnToggleMuteRequested;

        private enum HelpReturnTarget { Start, Pause, GameOver }

        private SoundManager _soundManager;
        private bool _listenersBound;
        private HelpReturnTarget _helpReturnTarget = HelpReturnTarget.Start;

        public bool IsModalOpen =>
            (startPanel != null && startPanel.activeSelf) ||
            (pausePanel != null && pausePanel.activeSelf) ||
            (howToPlayPanel != null && howToPlayPanel.activeSelf) ||
            (gameOverPanel != null && gameOverPanel.activeSelf);

        public void Initialize(SoundManager soundManager = null)
        {
            _soundManager = soundManager;
            EnsureEventSystemExists();
            EnsureOverlayUIExists();
            BindButtonListeners();
            RefreshBestHud();
            UpdateMuteDisplay(_soundManager != null && _soundManager.IsMuted);
        }

        public void UpdateMuteDisplay(bool isMuted)
        {
            if (muteHudButtonText != null)
            {
                muteHudButtonText.text = isMuted ? "SFX: MUTED  [M]" : "SFX: ON  [M]";
                muteHudButtonText.color = isMuted
                    ? new Color(1f, 0.56f, 0.62f, 1f)
                    : new Color(0.45f, 0.95f, 0.80f, 1f);
            }
        }

        public void UpdateLiveScore(string playerName, int score)
        {
            if (liveScoreText != null)
            {
                liveScoreText.text = $"{playerName}   •   SCORE: {score:N0}";
            }
        }

        public void RefreshBestHud()
        {
            string summary = HighScoreManager.FormatBestSummary();
            if (bestRecordHudText != null) bestRecordHudText.text = summary;
            if (startBestText != null) startBestText.text = summary;
        }

        public void ShowStartScreen(string defaultName)
        {
            EnsureOverlayUIExists();
            BindButtonListeners();

            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);
            if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
            if (startPanel != null) startPanel.SetActive(true);

            if (playerNameInput != null)
            {
                playerNameInput.text = defaultName;
            }

            UpdateStartProfileHint(defaultName);
            RefreshBestHud();
        }

        public void ShowPauseMenu()
        {
            EnsureOverlayUIExists();
            BindButtonListeners();

            if (startPanel != null) startPanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(true);
        }

        public void HideAllModals()
        {
            if (startPanel != null) startPanel.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);
            if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
        }

        public void ShowGameOver(
            string playerName,
            int level,
            int score,
            string styleTitle,
            ScoreSubmissionResult result)
        {
            EnsureOverlayUIExists();
            BindButtonListeners();

            if (startPanel != null) startPanel.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);
            if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(true);

            if (newRecordBadge != null)
            {
                newRecordBadge.SetActive(result.IsNewBest);
            }

            if (gameOverSummaryText != null)
            {
                gameOverSummaryText.text =
                    $"{playerName}   •   Reached Level {level}   •   Score: {score:N0}\n" +
                    $"AI Style Classification: {styleTitle}";
            }

            RenderLeaderboard(result.Table);
            RefreshBestHud();
        }

        public void RefreshLeaderboardAfterReset()
        {
            if (newRecordBadge != null) newRecordBadge.SetActive(false);
            RenderLeaderboard(HighScoreManager.LoadTopScores());
            RefreshBestHud();
        }

        private void RenderLeaderboard(HighScoreTable table)
        {
            if (leaderboardText == null) return;

            if (table == null || table.entries == null || table.entries.Count == 0)
            {
                leaderboardText.text = "No high scores recorded yet.\nPlay a duel to claim #1!";
                return;
            }

            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < table.entries.Count; i++)
            {
                HighScoreEntry e = table.entries[i];
                sb.Append($"#{i + 1}   {e.playerName,-14}   Lv.{e.level,-2}   {e.score,6:N0} pts   [{e.styleTitle}]");
                if (i < table.entries.Count - 1) sb.Append('\n');
            }
            leaderboardText.text = sb.ToString();
        }

        private void UpdateStartProfileHint(string rawName)
        {
            if (startProfileHintText == null) return;

            PlayerStyleProfile profile = HighScoreManager.LoadPlayerStyleProfile(rawName);
            if (profile != null && profile.runsCompleted > 0)
            {
                startProfileHintText.text =
                    $"Profile Recognized: {profile.styleTitle} ({profile.runsCompleted} runs) — Level 1 AI always resets to fair baseline";
            }
            else
            {
                startProfileHintText.text =
                    "New Challenger — Level 1 AI always starts fair and adapts as you climb";
            }
        }

        private void BindButtonListeners()
        {
            if (_listenersBound) return;
            _listenersBound = true;

            if (playerNameInput != null)
            {
                playerNameInput.onValueChanged.AddListener(UpdateStartProfileHint);
            }

            if (startButton != null)
            {
                startButton.onClick.AddListener(HandleStartClicked);
            }

            if (startHowToPlayButton != null)
            {
                startHowToPlayButton.onClick.AddListener(() => { _soundManager?.PlayUiClick(); OpenHowToPlay(HelpReturnTarget.Start); });
            }

            if (resumeButton != null)
            {
                resumeButton.onClick.AddListener(() => { _soundManager?.PlayUiClick(); OnResumeRequested?.Invoke(); });
            }

            if (pauseHowToPlayButton != null)
            {
                pauseHowToPlayButton.onClick.AddListener(() => { _soundManager?.PlayUiClick(); OpenHowToPlay(HelpReturnTarget.Pause); });
            }

            if (pauseNewGameButton != null)
            {
                pauseNewGameButton.onClick.AddListener(() => { _soundManager?.PlayUiClick(); OnNewGameRequested?.Invoke(); });
            }

            if (gameOverHowToPlayButton != null)
            {
                gameOverHowToPlayButton.onClick.AddListener(() => { _soundManager?.PlayUiClick(); OpenHowToPlay(HelpReturnTarget.GameOver); });
            }

            if (closeHowToPlayButton != null)
            {
                closeHowToPlayButton.onClick.AddListener(() => { _soundManager?.PlayUiClick(); CloseHowToPlay(); });
            }

            if (newGameButton != null)
            {
                newGameButton.onClick.AddListener(() => { _soundManager?.PlayUiClick(); OnNewGameRequested?.Invoke(); });
            }

            if (resetScoresButton != null)
            {
                resetScoresButton.onClick.AddListener(() => { _soundManager?.PlayUiClick(); OnResetHighScoresRequested?.Invoke(); });
            }

            if (muteHudButton != null)
            {
                muteHudButton.onClick.AddListener(() => OnToggleMuteRequested?.Invoke());
            }
        }

        private void HandleStartClicked()
        {
            _soundManager?.PlayUiClick();
            string entered = playerNameInput != null ? playerNameInput.text : "Player";
            OnStartGameRequested?.Invoke(HighScoreManager.SanitizePlayerName(entered));
        }

        private void OpenHowToPlay(HelpReturnTarget returnTarget)
        {
            _helpReturnTarget = returnTarget;
            if (startPanel != null) startPanel.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (howToPlayPanel != null) howToPlayPanel.SetActive(true);
        }

        private void CloseHowToPlay()
        {
            if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
            switch (_helpReturnTarget)
            {
                case HelpReturnTarget.Pause:
                    if (pausePanel != null) pausePanel.SetActive(true);
                    break;
                case HelpReturnTarget.GameOver:
                    if (gameOverPanel != null) gameOverPanel.SetActive(true);
                    break;
                default:
                    if (startPanel != null) startPanel.SetActive(true);
                    break;
            }
        }

        // Ensures a Unity 6 Input System compatible EventSystem exists so UI buttons and InputFields work immediately.
        private static void EnsureEventSystemExists()
        {
            if (EventSystem.current != null) return;

            EventSystem existing = FindAnyObjectByType<EventSystem>();
            if (existing != null)
            {
                EnsureCorrectInputModule(existing.gameObject);
                return;
            }

            GameObject esObj = new GameObject("EventSystem");
            esObj.AddComponent<EventSystem>();
            EnsureCorrectInputModule(esObj);
        }

        private static void EnsureCorrectInputModule(GameObject esObj)
        {
#if ENABLE_INPUT_SYSTEM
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

        // Builds all overlay UI elements cleanly at runtime if SceneSetup hasn't pre-wired them.
        private void EnsureOverlayUIExists()
        {
            if (startPanel != null && pausePanel != null && howToPlayPanel != null && gameOverPanel != null && muteHudButton != null)
            {
                return;
            }

            Font font = LoadBuiltinFont();
            Sprite whiteSprite = ProceduralSpriteFactory.GetWhiteSprite();

            GameObject canvasObj = new GameObject("DuelMenuOverlay_Canvas");
            canvasObj.transform.SetParent(transform, false);

            Canvas canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 120;

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasObj.AddComponent<GraphicRaycaster>();

            BuildOverlayHierarchy(
                canvasObj.transform,
                whiteSprite,
                font,
                out liveScoreText,
                out bestRecordHudText,
                out muteHudButton,
                out muteHudButtonText,
                out startPanel,
                out playerNameInput,
                out startBestText,
                out startProfileHintText,
                out startButton,
                out startHowToPlayButton,
                out pausePanel,
                out resumeButton,
                out pauseHowToPlayButton,
                out pauseNewGameButton,
                out howToPlayPanel,
                out closeHowToPlayButton,
                out gameOverPanel,
                out newRecordBadge,
                out gameOverSummaryText,
                out leaderboardText,
                out newGameButton,
                out gameOverHowToPlayButton,
                out resetScoresButton
            );
        }

        // Shared builder called both at runtime and from SceneSetup.cs so Edit Mode & Play Mode stay identical.
        public static void BuildOverlayHierarchy(
            Transform canvasParent,
            Sprite whiteSprite,
            Font font,
            out Text outLiveScoreText,
            out Text outBestHudText,
            out Button outMuteBtn,
            out Text outMuteBtnText,
            out GameObject outStartPanel,
            out InputField outNameInput,
            out Text outStartBestText,
            out Text outStartProfileHint,
            out Button outStartBtn,
            out Button outStartHelpBtn,
            out GameObject outPausePanel,
            out Button outResumeBtn,
            out Button outPauseHelpBtn,
            out Button outPauseNewGameBtn,
            out GameObject outHowToPlayPanel,
            out Button outCloseHelpBtn,
            out GameObject outGameOverPanel,
            out GameObject outNewRecordBadge,
            out Text outGameOverSummary,
            out Text outLeaderboardText,
            out Button outNewGameBtn,
            out Button outGameOverHelpBtn,
            out Button outResetScoresBtn)
        {
            // 1. Clean Bottom-Left Corner HUD Pill (Live Score + Best Record).
            RectTransform cornerPill = CreatePanel(
                "ScoreCornerHUD",
                canvasParent,
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(0f, 0f),
                new Vector2(24f, 20f),
                new Vector2(440f, 64f),
                new Color(0.04f, 0.07f, 0.13f, 0.86f),
                whiteSprite
            );

            CreatePanel(
                "ScoreCornerAccent",
                cornerPill,
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                new Vector2(0f, 0.5f),
                Vector2.zero,
                new Vector2(4f, 0f),
                new Color(0.18f, 0.86f, 0.98f, 0.95f),
                whiteSprite
            );

            outLiveScoreText = CreateText(
                "LiveScoreText",
                cornerPill,
                "Player   •   SCORE: 0",
                18,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                new Color(0.95f, 0.98f, 1f, 1f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(4f, -20f),
                new Vector2(-36f, 26f),
                font
            );

            outBestHudText = CreateText(
                "BestRecordText",
                cornerPill,
                "Best: No record yet",
                15,
                FontStyle.Normal,
                TextAnchor.MiddleLeft,
                new Color(1f, 0.84f, 0.36f, 1f),
                new Vector2(0f, 0f),
                new Vector2(1f, 0f),
                new Vector2(4f, 18f),
                new Vector2(-36f, 22f),
                font
            );

            // 1b. Compact Bottom-Right Audio Mute Toggle & Pause Hint.
            RectTransform muteRect = CreatePanel(
                "MuteHudButton",
                canvasParent,
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(1f, 0f),
                new Vector2(-24f, 20f),
                new Vector2(190f, 44f),
                new Color(0.05f, 0.09f, 0.16f, 0.86f),
                whiteSprite
            );
            outMuteBtn = muteRect.gameObject.AddComponent<Button>();
            outMuteBtn.targetGraphic = muteRect.GetComponent<Image>();
            outMuteBtnText = CreateText(
                "MuteHudLabel",
                muteRect,
                "SFX: ON  [M]",
                14,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(0.45f, 0.95f, 0.80f, 1f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                font
            );

            // 2. Start / Player Name Modal.
            RectTransform startBackdrop = CreatePanel(
                "StartModal",
                canvasParent,
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero,
                new Color(0.02f, 0.04f, 0.08f, 0.72f),
                whiteSprite
            );
            outStartPanel = startBackdrop.gameObject;

            RectTransform startCard = CreatePanel(
                "StartCard",
                startBackdrop,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(680f, 430f),
                new Color(0.05f, 0.09f, 0.16f, 0.97f),
                whiteSprite
            );

            CreatePanel(
                "StartAccent",
                startCard,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                Vector2.zero,
                new Vector2(0f, 4f),
                new Color(0.18f, 0.86f, 0.98f, 1f),
                whiteSprite
            );

            CreateText(
                "Title",
                startCard,
                "ADAPTIVE DUEL ARENA",
                34,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(0.95f, 0.98f, 1f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -52f),
                new Vector2(620f, 46f),
                font
            );

            CreateText(
                "Subtitle",
                startCard,
                "5 Cycling Arenas • Randomized Power-Ups & Traps • Fair Adaptive AI",
                16,
                FontStyle.Normal,
                TextAnchor.MiddleCenter,
                new Color(0.58f, 0.74f, 0.90f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -90f),
                new Vector2(620f, 26f),
                font
            );

            CreateText(
                "NameLabel",
                startCard,
                "PLAYER NAME",
                14,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                new Color(0.32f, 0.88f, 0.98f, 1f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 66f),
                new Vector2(460f, 22f),
                font
            );

            outNameInput = CreateInputField(
                "PlayerNameInput",
                startCard,
                new Vector2(0f, 24f),
                new Vector2(460f, 50f),
                whiteSprite,
                font
            );

            outStartProfileHint = CreateText(
                "ProfileHint",
                startCard,
                "Level 1 AI always resets to fair starting difficulty",
                14,
                FontStyle.Normal,
                TextAnchor.MiddleCenter,
                new Color(0.68f, 0.78f, 0.90f, 1f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -20f),
                new Vector2(610f, 24f),
                font
            );

            outStartBestText = CreateText(
                "StartBestText",
                startCard,
                "Best: No record yet",
                16,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(1f, 0.84f, 0.36f, 1f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -54f),
                new Vector2(560f, 26f),
                font
            );

            outStartBtn = CreateButton(
                "StartButton",
                startCard,
                "START DUEL",
                new Vector2(-115f, -138f),
                new Vector2(215f, 54f),
                new Color(0.12f, 0.76f, 0.92f, 1f),
                new Color(0.03f, 0.08f, 0.14f, 1f),
                whiteSprite,
                font
            );

            outStartHelpBtn = CreateButton(
                "StartHowToPlayButton",
                startCard,
                "HOW TO PLAY",
                new Vector2(115f, -138f),
                new Vector2(215f, 54f),
                new Color(0.14f, 0.21f, 0.34f, 1f),
                new Color(0.92f, 0.96f, 1f, 1f),
                whiteSprite,
                font
            );

            // 2b. Pause Modal (Esc during gameplay).
            RectTransform pauseBackdrop = CreatePanel(
                "PauseModal",
                canvasParent,
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero,
                new Color(0.02f, 0.04f, 0.08f, 0.74f),
                whiteSprite
            );
            outPausePanel = pauseBackdrop.gameObject;

            RectTransform pauseCard = CreatePanel(
                "PauseCard",
                pauseBackdrop,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(460f, 340f),
                new Color(0.05f, 0.09f, 0.16f, 0.98f),
                whiteSprite
            );

            CreatePanel(
                "PauseAccent",
                pauseCard,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                Vector2.zero,
                new Vector2(0f, 4f),
                new Color(0.18f, 0.86f, 0.98f, 1f),
                whiteSprite
            );

            CreateText(
                "PauseTitle",
                pauseCard,
                "PAUSED",
                32,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(0.95f, 0.98f, 1f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -52f),
                new Vector2(400f, 42f),
                font
            );

            outResumeBtn = CreateButton(
                "ResumeButton",
                pauseCard,
                "RESUME  [ESC]",
                new Vector2(0f, 32f),
                new Vector2(280f, 52f),
                new Color(0.12f, 0.76f, 0.92f, 1f),
                new Color(0.03f, 0.08f, 0.14f, 1f),
                whiteSprite,
                font
            );

            outPauseHelpBtn = CreateButton(
                "PauseHowToPlayButton",
                pauseCard,
                "HOW TO PLAY",
                new Vector2(0f, -36f),
                new Vector2(280f, 48f),
                new Color(0.14f, 0.21f, 0.34f, 1f),
                new Color(0.92f, 0.96f, 1f, 1f),
                whiteSprite,
                font
            );

            outPauseNewGameBtn = CreateButton(
                "PauseNewGameButton",
                pauseCard,
                "NEW GAME / MENU",
                new Vector2(0f, -104f),
                new Vector2(280f, 48f),
                new Color(0.32f, 0.14f, 0.20f, 1f),
                new Color(1f, 0.86f, 0.90f, 1f),
                whiteSprite,
                font
            );
            outPausePanel.SetActive(false);

            // 3. How to Play Popup.
            RectTransform helpBackdrop = CreatePanel(
                "HowToPlayModal",
                canvasParent,
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero,
                new Color(0.02f, 0.04f, 0.08f, 0.82f),
                whiteSprite
            );
            outHowToPlayPanel = helpBackdrop.gameObject;

            RectTransform helpCard = CreatePanel(
                "HowToPlayCard",
                helpBackdrop,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(920f, 680f),
                new Color(0.05f, 0.09f, 0.16f, 0.98f),
                whiteSprite
            );

            CreatePanel(
                "HelpAccent",
                helpCard,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                Vector2.zero,
                new Vector2(0f, 4f),
                new Color(0.32f, 0.90f, 0.68f, 1f),
                whiteSprite
            );

            CreateText(
                "HelpTitle",
                helpCard,
                "HOW TO PLAY — ADAPTIVE DUEL ARENA",
                28,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(0.95f, 0.98f, 1f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -44f),
                new Vector2(840f, 40f),
                font
            );

            const string guideBody =
                "OBJECTIVE & 5 CYCLING ARENAS\n" +
                "Defeat the Adaptive AI Boss to advance through 5 handcrafted arenas (Cyber Nexus, Twin Corridors, Neon Citadel, Split Foundry, Sovereign Sanctum). From Level 6+, maps loop infinitely with fresh color palettes and rising AI skill.\n\n" +
                "CONTROLS\n" +
                "• Move: W A S D / Arrows   • Aim: Mouse   • Shoot: Left Click   • Dash: Spacebar (brief invulnerability)   • Pause: Esc   • Mute SFX: M\n\n" +
                "LIMITED POWER-UPS & RED TRAPS (Max 4 per level • 1 active every 8–15s • 10s map timer)\n" +
                "• POSITIVE BUFFS (Glowing Green / Blue / Gold Orbs — GRAB THEM!): Clone Decoy (allied shooter for 9s), Extra Health (+30 HP), Double Damage (2x shots), Speed Boost, Energy Shield.\n" +
                "• NEGATIVE TRAPS (BRIGHT RED Warning Diamonds with ! or X — AVOID THEM!): Reverse Controls, Slow Trap, Self-Damage (-22 HP). Both you and the AI contest positive orbs and dodge RED traps!\n\n" +
                "SCORING, TOP 5 & FAIR ADAPTIVE AI\n" +
                "• Earn +15/hit, +50/positive power-up, +200 x Level on stage clear, and +2 x remaining HP. Top 5 runs save locally with your AI style title (Sniper, Aggressive, Dodger, Tactician).\n" +
                "• Fair Balance: Level 1 ALWAYS resets AI speed and reaction to baseline on every New Game (even with the same name), and high levels have a strict Difficulty Cap.";

            Text helpBody = CreateText(
                "HelpBodyText",
                helpCard,
                guideBody,
                16,
                FontStyle.Normal,
                TextAnchor.UpperLeft,
                new Color(0.84f, 0.90f, 0.97f, 1f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, 8f),
                new Vector2(836f, 490f),
                font
            );
            helpBody.horizontalOverflow = HorizontalWrapMode.Wrap;
            helpBody.verticalOverflow = VerticalWrapMode.Overflow;
            helpBody.lineSpacing = 1.18f;

            outCloseHelpBtn = CreateButton(
                "CloseHelpButton",
                helpCard,
                "GOT IT — CLOSE",
                new Vector2(0f, -290f),
                new Vector2(240f, 50f),
                new Color(0.18f, 0.80f, 0.62f, 1f),
                new Color(0.03f, 0.10f, 0.08f, 1f),
                whiteSprite,
                font
            );
            outHowToPlayPanel.SetActive(false);

            // 4. Game Over & Top 5 Leaderboard Modal.
            RectTransform goBackdrop = CreatePanel(
                "GameOverModal",
                canvasParent,
                Vector2.zero,
                Vector2.one,
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                Vector2.zero,
                new Color(0.02f, 0.04f, 0.08f, 0.80f),
                whiteSprite
            );
            outGameOverPanel = goBackdrop.gameObject;

            RectTransform goCard = CreatePanel(
                "GameOverCard",
                goBackdrop,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                Vector2.zero,
                new Vector2(760f, 560f),
                new Color(0.05f, 0.09f, 0.16f, 0.98f),
                whiteSprite
            );

            CreatePanel(
                "GameOverAccent",
                goCard,
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(0.5f, 1f),
                Vector2.zero,
                new Vector2(0f, 4f),
                new Color(0.96f, 0.30f, 0.44f, 1f),
                whiteSprite
            );

            CreateText(
                "GameOverTitle",
                goCard,
                "DUEL OVER",
                34,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(0.98f, 0.96f, 0.98f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -46f),
                new Vector2(680f, 44f),
                font
            );

            RectTransform badgeRect = CreatePanel(
                "NewRecordBadge",
                goCard,
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -86f),
                new Vector2(280f, 32f),
                new Color(0.96f, 0.72f, 0.12f, 0.24f),
                whiteSprite
            );
            outNewRecordBadge = badgeRect.gameObject;
            CreateText(
                "NewRecordText",
                badgeRect,
                "★  NEW HIGH SCORE!  ★",
                16,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(1f, 0.88f, 0.35f, 1f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                font
            );
            outNewRecordBadge.SetActive(false);

            outGameOverSummary = CreateText(
                "GameOverSummary",
                goCard,
                "Player • Reached Level 1 • Score: 0",
                18,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                new Color(0.84f, 0.92f, 1f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -152f),
                new Vector2(700f, 52f),
                font
            );

            RectTransform boardBox = CreatePanel(
                "LeaderboardBox",
                goCard,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -16f),
                new Vector2(680f, 224f),
                new Color(0.03f, 0.06f, 0.11f, 0.92f),
                whiteSprite
            );

            CreateText(
                "LeaderboardHeader",
                boardBox,
                "TOP 5 HIGH SCORES",
                15,
                FontStyle.Bold,
                TextAnchor.UpperCenter,
                new Color(0.32f, 0.88f, 0.98f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0.5f, 1f),
                new Vector2(0f, -16f),
                new Vector2(640f, 24f),
                font
            );

            outLeaderboardText = CreateText(
                "LeaderboardRows",
                boardBox,
                "No high scores recorded yet.",
                17,
                FontStyle.Normal,
                TextAnchor.UpperLeft,
                new Color(0.92f, 0.95f, 1f, 1f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -14f),
                new Vector2(630f, 168f),
                font
            );
            outLeaderboardText.lineSpacing = 1.25f;

            outNewGameBtn = CreateButton(
                "NewGameButton",
                goCard,
                "NEW GAME",
                new Vector2(-215f, -220f),
                new Vector2(200f, 52f),
                new Color(0.12f, 0.76f, 0.92f, 1f),
                new Color(0.03f, 0.08f, 0.14f, 1f),
                whiteSprite,
                font
            );

            outGameOverHelpBtn = CreateButton(
                "GameOverHelpButton",
                goCard,
                "HOW TO PLAY",
                new Vector2(0f, -220f),
                new Vector2(180f, 52f),
                new Color(0.14f, 0.21f, 0.34f, 1f),
                new Color(0.92f, 0.96f, 1f, 1f),
                whiteSprite,
                font
            );

            outResetScoresBtn = CreateButton(
                "ResetScoresButton",
                goCard,
                "RESET SCORES",
                new Vector2(215f, -220f),
                new Vector2(200f, 52f),
                new Color(0.38f, 0.13f, 0.20f, 1f),
                new Color(1f, 0.82f, 0.86f, 1f),
                whiteSprite,
                font
            );

            outGameOverPanel.SetActive(false);
        }

        private static InputField CreateInputField(
            string name,
            Transform parent,
            Vector2 anchoredPos,
            Vector2 size,
            Sprite whiteSprite,
            Font font)
        {
            RectTransform rt = CreatePanel(
                name,
                parent,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                anchoredPos,
                size,
                new Color(0.09f, 0.14f, 0.24f, 1f),
                whiteSprite
            );

            Text placeholder = CreateText(
                "Placeholder",
                rt,
                "Enter your name...",
                19,
                FontStyle.Italic,
                TextAnchor.MiddleLeft,
                new Color(0.45f, 0.56f, 0.70f, 1f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                new Vector2(-28f, 0f),
                font
            );

            Text textComp = CreateText(
                "Text",
                rt,
                "",
                20,
                FontStyle.Bold,
                TextAnchor.MiddleLeft,
                new Color(0.96f, 0.98f, 1f, 1f),
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                new Vector2(-28f, 0f),
                font
            );
            textComp.supportRichText = false;

            InputField input = rt.gameObject.AddComponent<InputField>();
            input.targetGraphic = rt.GetComponent<Image>();
            input.textComponent = textComp;
            input.placeholder = placeholder;
            input.characterLimit = 16;
            input.caretColor = new Color(0.22f, 0.88f, 1f, 1f);
            input.selectionColor = new Color(0.18f, 0.76f, 0.96f, 0.35f);
            return input;
        }

        private static Button CreateButton(
            string name,
            Transform parent,
            string label,
            Vector2 anchoredPos,
            Vector2 size,
            Color bgColor,
            Color textColor,
            Sprite whiteSprite,
            Font font)
        {
            RectTransform rt = CreatePanel(
                name,
                parent,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                anchoredPos,
                size,
                bgColor,
                whiteSprite
            );

            Button btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = rt.GetComponent<Image>();

            ColorBlock colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.84f, 0.84f, 0.84f, 1f);
            btn.colors = colors;

            CreateText(
                name + "_Label",
                rt,
                label,
                17,
                FontStyle.Bold,
                TextAnchor.MiddleCenter,
                textColor,
                Vector2.zero,
                Vector2.one,
                Vector2.zero,
                Vector2.zero,
                font
            );

            return btn;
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

        private static Font LoadBuiltinFont()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            return font;
        }
    }
}

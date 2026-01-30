using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using DG.Tweening;

public class GameSceneUI : MonoBehaviour
{
    [Header("Deal UI")]
    [SerializeField] private Button dealButton; // Reference to the button in the scene

    [Header("Game Over UI")]
    //[SerializeField] private Animator centerPanel;
    [SerializeField] private GamePanelGO centerPanelGO;
    [SerializeField] private GameObject losePanel;
    [SerializeField] private GameObject victoryPanel;

    [Header("Rematch UI")]
    public Image tickImage;
    public Image questionImage;
    public GameObject[] p1ReadyTicks;
    public GameObject[] p2ReadyTicks;
    public Button[] rematchButtons;

    // Cached reference so we don't do Find every frame
    private CardHandUI cardHandUI;

    private void Start()
    {
        // Cache CardHandUI once (it lives in the scene)
        cardHandUI = FindFirstObjectByType<CardHandUI>();

        // Register this bridge with the GameManager
        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetGameUIBridge(this);
            GameManager.Instance.SetGamePanelBridge(centerPanelGO);

            // Only show the deal button if we are the host/server
            if (dealButton != null){
                ShowHideButton(dealButton.GetComponent<CanvasGroup>(), GameManager.Instance.IsServer ? 1f : 0f, GameManager.Instance.IsServer);
                //dealButton.gameObject.SetActive(GameManager.Instance.IsServer);
            }
        }

        // Subscribe to turn/game state changes (no Update spam)
        if (GameManager.Instance != null)
        {
            GameManager.Instance.currentTurn.OnValueChanged += OnTurnChanged;
            GameManager.Instance.gameStarted.OnValueChanged += OnGameStartedChanged;

            // Rematch tick handlers
            GameManager.Instance.p1ReadyToRestart.OnValueChanged += (oldVal, newVal) =>
            {
                foreach (GameObject tick in p1ReadyTicks)
                    if (tick != null) tick.SetActive(newVal);

                CheckIfIMarkedReady();
            };

            GameManager.Instance.p2ReadyToRestart.OnValueChanged += (oldVal, newVal) =>
            {
                foreach (GameObject tick in p2ReadyTicks)
                    if (tick != null) tick.SetActive(newVal);

                CheckIfIMarkedReady();
            };
        }

        // Initialize glow state once
        RefreshTurnGlow();
    }

    private void OnDestroy()
    {
        // Unsubscribe safely
        if (GameManager.Instance != null)
        {
            GameManager.Instance.currentTurn.OnValueChanged -= OnTurnChanged;
            GameManager.Instance.gameStarted.OnValueChanged -= OnGameStartedChanged;
        }
    }

    private void OnGameStartedChanged(bool oldVal, bool newVal)
    {
        // When game starts/stops, refresh glow (or clear it)
        RefreshTurnGlow();
    }

    private void OnTurnChanged(int oldTurn, int newTurn)
    {
        RefreshTurnGlow();
    }

    /// <summary>
    /// Single source of truth for turn glow.
    /// We do NOT touch outline GameObjects directly anymore, because those can be destroyed/re-instantiated.
    /// CardHandUI / CardVisual own the glow objects inside the prefab instances.
    /// </summary>
    private void RefreshTurnGlow()
    {
        if (GameManager.Instance == null || NetworkManager.Singleton == null)
            return;

        // Re-cache if needed (e.g. scene objects reload)
        if (cardHandUI == null)
            cardHandUI = FindFirstObjectByType<CardHandUI>();

        // If the game hasn't started yet, turn glows off
        if (!GameManager.Instance.gameStarted.Value)
        {
            // If you add a helper later like cardHandUI.ClearGlow(), call it here.
            // For now, just try to set "not my turn" and the CardHandUI will handle nulls.
            cardHandUI?.ShowMessage(""); // optional, harmless
            return;
        }

        ulong myId = NetworkManager.Singleton.LocalClientId;
        int activeTurn = GameManager.Instance.currentTurn.Value;
        bool isMyTurn = (myId == (ulong)activeTurn);

        // Prefer a dedicated method on CardHandUI to toggle the glows
        // If you don't have it yet, add it (shown below).
        cardHandUI?.UpdateTurnGlow(isMyTurn);
    }

    private void CheckIfIMarkedReady()
    {
        if (GameManager.Instance == null || NetworkManager.Singleton == null) return;

        bool amIP1 = NetworkManager.Singleton.LocalClientId == 0;
        bool alreadyReady = amIP1
            ? GameManager.Instance.p1ReadyToRestart.Value
            : GameManager.Instance.p2ReadyToRestart.Value;

        foreach (Button btn in rematchButtons)
        {
            if (btn != null) btn.interactable = !alreadyReady;
        }
    }

    public void RequestDeal()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.DealCardsServerRpc();

            // Hide button after dealing so it can't be clicked twice
            if (dealButton != null)
            {
                ShowHideButton(dealButton.GetComponent<CanvasGroup>(), 0f, false);
                //dealButton.gameObject.SetActive(false);
            }
        }
    }

    private void ShowHideButton(CanvasGroup g, float targetAlpha, bool enableRaycasts, float fadeDuration = 0.2f)
    {
        if (g == null) return;

        g.DOKill();
        g.blocksRaycasts = enableRaycasts;
        g.interactable = enableRaycasts;

        g.DOFade(targetAlpha, fadeDuration);
        g.transform.DOScale(targetAlpha > 0 ? 1f : 0.9f, fadeDuration);
    }

    // This can remain for backwards compatibility if something else calls it
    public void ChangeHandOutline(bool isMyTurn)
    {
        // Old outline objects no longer used.
        // Forward to CardHandUI glow instead.
        if (cardHandUI == null) cardHandUI = FindFirstObjectByType<CardHandUI>();
        cardHandUI?.UpdateTurnGlow(isMyTurn);
    }

    public void OpenCenterPanel(bool showVictory)
    {
        if (showVictory)
        {
            victoryPanel.SetActive(true);
            losePanel.SetActive(false);
        }
        else
        {
            victoryPanel.SetActive(false);
            losePanel.SetActive(true);
        }

        centerPanelGO?.OpenPanel();
    }

    public void CloseCenterPanel()
    {
        centerPanelGO?.ClosePanel();

        victoryPanel.SetActive(false);
        losePanel.SetActive(false);
    }

    public void QuitGame()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.MarkIntentionalShutdown();
            GameManager.Instance.SetGameUIBridge(null);
        }

        if (NetworkManager.Singleton != null)
            NetworkManager.Singleton.Shutdown();

        SceneManager.LoadScene("MenuScene");
    }

    public void PlayAgain()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.RequestRestartServerRpc();
    }
}

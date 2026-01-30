using System.Collections;
using TMPro;
using Unity.Netcode;
using UnityEngine;

public class CardHandUI : NetworkBehaviour
{
    [Header("Prefabs")]
    [SerializeField] private GameObject cardPrefab;

    // Hand parents (assigned via Find once)
    private Transform myHandParent;
    private Transform opponentHandParent;

    [Header("Draw Pile UI")]
    private GameObject drawPileVisual;
    private TextMeshProUGUI drawCountText;

    [Header("Cards Left UI")]
    private GameObject cardsLeftVisual;
    private TextMeshProUGUI myCardsLeftText;
    private TextMeshProUGUI oppCardsLeftText;

    [Header("Info Text UI")]
    private TextMeshProUGUI infoTextVisual;
    private Coroutine infoRoutine;

    // Cached visuals (one per slot)
    private NewCardGO myCardVisual;
    private NewCardGO oppCardVisual;

    // Track last top-card IDs so we only update when it actually changes
    private int lastMyTopId = -1;
    private int lastOppTopId = -1;

    private void OnEnable()
    {
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "GameScene") return;
        InitializeHandUI();
    }

    private void OnDisable()
    {
        if (GameManager.Instance == null) return;

        GameManager.Instance.player1Deck.OnListChanged -= HandleDeckChanged;
        GameManager.Instance.player2Deck.OnListChanged -= HandleDeckChanged;
        GameManager.Instance.drawDeck.OnListChanged -= HandleDeckChanged;
    }

    public void InitializeHandUI()
    {
        // Find once (consider wiring these via inspector later)
        var myHandObj = GameObject.Find("myHandParent");
        var oppHandObj = GameObject.Find("opponentHandParent");

        drawPileVisual = GameObject.Find("DrawPile_Visual");
        cardsLeftVisual = GameObject.Find("CardsLeft_Visual");
        infoTextVisual = GameObject.Find("InfoTextVisual")?.GetComponent<TextMeshProUGUI>();

        if (drawPileVisual != null)
        {
            // Prefer GetComponentInChildren rather than hard-coded name, but keep your current if you want.
            drawCountText = GameObject.Find("DrawPile_Text")?.GetComponent<TextMeshProUGUI>();
        }

        if (cardsLeftVisual != null)
        {
            var myT = cardsLeftVisual.transform.Find("MyCardsLeftText");
            var oppT = cardsLeftVisual.transform.Find("OppCardsLeftText");
            if (myT != null) myCardsLeftText = myT.GetComponent<TextMeshProUGUI>();
            if (oppT != null) oppCardsLeftText = oppT.GetComponent<TextMeshProUGUI>();
        }

        if (myHandObj == null || oppHandObj == null || GameManager.Instance == null) return;

        myHandParent = myHandObj.transform;
        opponentHandParent = oppHandObj.transform;

        // Subscribe once
        GameManager.Instance.player1Deck.OnListChanged -= HandleDeckChanged;
        GameManager.Instance.player2Deck.OnListChanged -= HandleDeckChanged;
        GameManager.Instance.drawDeck.OnListChanged -= HandleDeckChanged;

        GameManager.Instance.player1Deck.OnListChanged += HandleDeckChanged;
        GameManager.Instance.player2Deck.OnListChanged += HandleDeckChanged;
        GameManager.Instance.drawDeck.OnListChanged += HandleDeckChanged;

        // Ensure we have one visual instance per slot
        EnsureCardInstances();

        // Force a full refresh
        lastMyTopId = -1;
        lastOppTopId = -1;
        RefreshUI(forceUpdateCards: true);
    }

    private void HandleDeckChanged(NetworkListEvent<int> changeEvent)
    {
        RefreshUI(forceUpdateCards: false);
    }

    private void EnsureCardInstances()
    {
        if (myHandParent != null && myCardVisual == null)
            myCardVisual = CreateCardInstance(myHandParent);

        if (opponentHandParent != null && oppCardVisual == null)
            oppCardVisual = CreateCardInstance(opponentHandParent);
    }

    private NewCardGO CreateCardInstance(Transform parent)
    {
        // Clear any existing children once (optional safety)
        foreach (Transform child in parent)
            Destroy(child.gameObject);

        var go = Instantiate(cardPrefab, parent);

        // Stretch to parent
        var rect = go.GetComponent<RectTransform>();
        if (rect != null)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }

        return go.GetComponent<NewCardGO>();
    }

    private void RefreshUI(bool forceUpdateCards)
    {
        if (myHandParent == null || opponentHandParent == null) return;
        if (GameManager.Instance == null || NetworkManager.Singleton == null) return;

        EnsureCardInstances();

        var myDeck = (NetworkManager.Singleton.LocalClientId == 0)
            ? GameManager.Instance.player1Deck
            : GameManager.Instance.player2Deck;

        var oppDeck = (NetworkManager.Singleton.LocalClientId == 0)
            ? GameManager.Instance.player2Deck
            : GameManager.Instance.player1Deck;

        // Update cards (only if top card changed)
        UpdateCardVisual(myCardVisual, myDeck, isFaceUp: true, ref lastMyTopId, forceUpdateCards);
        UpdateCardVisual(oppCardVisual, oppDeck, isFaceUp: false, ref lastOppTopId, forceUpdateCards);

        // Turn glow (use the overload with no args)
        UpdateTurnGlow();

        // Draw pile count
        if (drawCountText != null && GameManager.Instance.drawDeck != null)
        {
            int drawCount = GameManager.Instance.drawDeck.Count;
            drawCountText.text = drawCount.ToString();
        }

        // Cards left
        if (myCardsLeftText != null) myCardsLeftText.text = $"You\n{myDeck.Count}";
        if (oppCardsLeftText != null) oppCardsLeftText.text = $"Opp\n{oppDeck.Count}";
    }

    private void UpdateCardVisual(NewCardGO visual, NetworkList<int> deck, bool isFaceUp, ref int lastTopId, bool force)
    {
        if (visual == null) return;

        // No cards -> hide
        if (deck == null || deck.Count == 0)
        {
            visual.gameObject.SetActive(false);
            lastTopId = -1;
            return;
        }

        int topId = deck[0];

        if (!force && topId == lastTopId)
        {
            // Nothing changed, keep current visuals and animation state
            visual.gameObject.SetActive(true);
            return;
        }

        lastTopId = topId;

        visual.gameObject.SetActive(true);

        // Grab card data
        var selectedDeck = GameManager.Instance.selectedDeck;
        if (selectedDeck == null || selectedDeck.Cards == null) return;
        if (topId < 0 || topId >= selectedDeck.Cards.Length) return;

        Card cardData = selectedDeck.Cards[topId];
        visual.SetLayout(cardData.Deck.LayoutIndex);
        visual.InitCard(cardData, isFaceUp);
    }

    /// <summary>
    /// Flip opponent’s card face-up (use when a round ends, etc).
    /// </summary>
    public void RevealOpponentCard()
    {
        //if (oppCardVisual != null)
        //    oppCardVisual.PlayFlipAnimation(true);
        oppCardVisual.Play();
    }

    public void ShowMessage(string message, float duration = 10f)
    {
        if (infoRoutine != null) StopCoroutine(infoRoutine);
        infoRoutine = StartCoroutine(ShowInfoTextRoutine(message, duration));
    }

    private IEnumerator ShowInfoTextRoutine(string message, float duration)
    {
        if (infoTextVisual != null)
        {
            infoTextVisual.text = message;
            yield return new WaitForSeconds(duration);
            infoTextVisual.text = "";
        }
        infoRoutine = null;
    }

    /// <summary>
    /// Auto-calculate whose turn it is and apply glow.
    /// </summary>
    public void UpdateTurnGlow()
    {
        if (GameManager.Instance == null || NetworkManager.Singleton == null) return;
        int activeTurn = GameManager.Instance.currentTurn.Value;
        bool isMyTurn = (NetworkManager.Singleton.LocalClientId == (ulong)activeTurn);
        UpdateTurnGlow(isMyTurn);
    }

    /// <summary>
    /// Apply glow based on isMyTurn.
    /// </summary>
    public void UpdateTurnGlow(bool isMyTurn)
    {
        myCardVisual?.glowVisual.SetActive(isMyTurn);
        oppCardVisual?.glowVisual.SetActive(!isMyTurn);
    }
}

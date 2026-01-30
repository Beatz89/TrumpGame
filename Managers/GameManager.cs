using Unity.Netcode;
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class GameManager : NetworkBehaviour
{
    public static GameManager Instance;
    private GameSceneUI uiBridge;
    private GamePanelGO gamePanelBridge;
    public void SetGamePanelBridge(GamePanelGO bridge) { gamePanelBridge = bridge; }
    private MenuManager menuManager;

    [Header("Deck Configuration")]
    public Deck selectedDeck;

    [Header("Network Variables")]
    [Header("Deck Selection")]
    public NetworkVariable<int> p1ChosenDeckIndex = new NetworkVariable<int>(0);
    public NetworkVariable<int> p2ChosenDeckIndex = new NetworkVariable<int>(0);
    public NetworkVariable<int> currentDeck = new NetworkVariable<int>(0);
    public NetworkVariable<int> currentTurn = new NetworkVariable<int>(0);
    public NetworkList<int> player1Deck = new NetworkList<int>();
    public NetworkList<int> player2Deck = new NetworkList<int>();
    public NetworkList<int> drawDeck = new NetworkList<int>();

    [Header("Game State")]
    public bool isSinglePlayer = false;
    public NetworkVariable<bool> gameStarted = new NetworkVariable<bool>(false);
    private bool isAIThinking = false;
    public string localPlayerName = "Player 1";

    [Header("Rematch State")]
    public NetworkVariable<bool> p1ReadyToRestart = new NetworkVariable<bool>(false);
    public NetworkVariable<bool> p2ReadyToRestart = new NetworkVariable<bool>(false);

    [Header("PopUp")]
    public GameObject popUpPanel;
    public Animator popUpAnimator;

    [Header("Reconnection Settings")]
    public float reconnectGracePeriod = 20f;
    private bool isWaitingForReconnect = false;
    private Coroutine reconnectTimerCoroutine;
    private bool _intentionalShutdown = false;
    private bool _unexpectedDisconnect = false;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 120;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        LoadSettings();
        ShowPopUpMessage("Welcome " + localPlayerName + "!", 2.0f);
    }

    private void Update()
    {
        // Don't let the AI or Turn Timers run if we are waiting for a player
        if (!IsServer || !gameStarted.Value || isWaitingForReconnect) return;

        if (isSinglePlayer && currentTurn.Value == 1 && !isAIThinking && player2Deck.Count > 0)
        {
            StartCoroutine(RunAITurn());
        }
    }

    public override void OnNetworkDespawn()
    {
        // Unsubscribe to prevent memory leaks
        if (NetworkManager.Singleton != null)
            NetworkManager.Singleton.OnClientDisconnectCallback -= HandleDisconnect;

        ResetGameManagerData();
        base.OnNetworkDespawn();
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void SetChosenDeckServerRpc(int index, RpcParams rpcParams = default)
    {
        if (rpcParams.Receive.SenderClientId == 0)
            p1ChosenDeckIndex.Value = index;
        else
            p2ChosenDeckIndex.Value = index;
    }

    private void ResetGameManagerData()
    {
        if (IsServer && NetworkManager.Singleton.IsListening)
        {
            gameStarted.Value = false;
            currentTurn.Value = 0;
            p1ReadyToRestart.Value = false;
            p2ReadyToRestart.Value = false;
            player1Deck.Clear();
            player2Deck.Clear();
            drawDeck.Clear();
        }

        isAIThinking = false;
        isSinglePlayer = false;
        if (uiBridge != null && _intentionalShutdown && !_unexpectedDisconnect)
        {
            uiBridge.CloseCenterPanel();
        }
    }

    public void ShowPopUpMessage(string Message, float timeout)
    {
        if (gameObject.activeInHierarchy) StartCoroutine(ShowPopUpRoutine(Message, timeout));
    }

    private IEnumerator ShowPopUpRoutine(string Message, float timeout)
    {
        Canvas canvas = FindAnyObjectByType<Canvas>();
        if (canvas == null) yield break;

        GameObject obj = Instantiate(popUpPanel, canvas.transform);
        TextMeshProUGUI text = obj.GetComponentInChildren<TextMeshProUGUI>();
        Animator anim = obj.GetComponent<Animator>();

        if (text != null) text.text = Message;
        if (anim != null) anim.Play("popUpPanelShow");

        yield return new WaitForSeconds(timeout);

        if (anim != null) anim.Play("popUpPanelHide");
        yield return new WaitForSeconds(1f);
        Destroy(obj);
    }

    // --- REMATCH LOGIC WITH AI DELAY ---

    // Change [ServerRpc] to [Rpc(SendTo.Server)] to support RpcParams
    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void RequestRestartServerRpc(RpcParams rpcParams = default)
    {
        if (!IsServer) return;

        ulong senderId = rpcParams.Receive.SenderClientId;

        // 1. Mark the sender as ready
        if (senderId == 0) p1ReadyToRestart.Value = true;
        else p2ReadyToRestart.Value = true;

        // 2. Handle AI Auto-Ready with a delay
        if (isSinglePlayer && senderId == 0) // If Human (P1) is ready
        {
            Invoke(nameof(SetAIReady), 0.7f);
        }

        // 3. Check if both are ready
        if (p1ReadyToRestart.Value && p2ReadyToRestart.Value)
        {
            StartCoroutine(ExecuteRestartSequence());
        }
    }

    private void SetAIReady()
    {
        // This is called by Invoke on the server
        p2ReadyToRestart.Value = true;

        // Re-check if we can start (in case AI was the last one needed)
        if (p1ReadyToRestart.Value && p2ReadyToRestart.Value)
        {
            StartCoroutine(ExecuteRestartSequence());
        }
    }

    private IEnumerator ExecuteRestartSequence()
    {
        //UpdateInfoTextClientRpc("Both players ready! Restarting...", 4.0f);
        yield return new WaitForSeconds(1.5f);

        gameStarted.Value = false;
        player1Deck.Clear();
        player2Deck.Clear();
        drawDeck.Clear();

        p1ReadyToRestart.Value = false;
        p2ReadyToRestart.Value = false;

        NotifyRestartClientRpc();

        yield return new WaitForSeconds(1);

        DealCardsServerRpc();
    }

    // --- GAMEPLAY LOGIC ---

    private IEnumerator RunAITurn()
    {
        isAIThinking = true;
        yield return new WaitForSeconds(2.0f);

        if (player2Deck.Count > 0)
        {
            int topCardId = player2Deck[0];
            Card aiCard = selectedDeck.Cards[topCardId];
            int bestStatIndex = GetHighestStatIndex(aiCard);

            ResolveBattle(bestStatIndex);
        }
    }

    private int GetHighestStatIndex(Card card)
    {
        int bestIndex = 0;
        float highestVal = -1f;
        for (int i = 0; i < card.Stats.Length; i++)
        {
            if (card.Stats[i].Value > highestVal)
            {
                highestVal = card.Stats[i].Value;
                bestIndex = i;
            }
        }
        return bestIndex;
    }

    [ClientRpc]
    private void NotifyRestartClientRpc()
    {
        isAIThinking = false;
        if (uiBridge != null)
        {
            uiBridge.CloseCenterPanel();

            // Clear all P1 ticks
            foreach (GameObject tick in uiBridge.p1ReadyTicks)
                if (tick != null) tick.SetActive(false);

            // Clear all P2 ticks
            foreach (GameObject tick in uiBridge.p2ReadyTicks)
                if (tick != null) tick.SetActive(false);

            // Re-enable all Play Again buttons
            foreach (Button btn in uiBridge.rematchButtons)
                if (btn != null) btn.interactable = true;

            var handUI = FindLocalHandUI();
            if (handUI != null)
            {
                handUI.UpdateTurnGlow(false); // or handUI.UpdateTurnGlow();
            }
        }
    }

    [ClientRpc]
    private void DisableRematchClientRpc()
    {
        if (uiBridge != null)
        {
            foreach (Button btn in uiBridge.rematchButtons)
            {
                if (btn != null)
                {
                    btn.interactable = false;
                    // Optional: Change the button text
                    btn.GetComponentInChildren<TextMeshProUGUI>().text = "Opponent Left";
                }
            }
        }
    }

    private string GetNameForPlayer(int playerNum)
    {
        if (isSinglePlayer && playerNum == 1) return "CPU";

        ulong clientId = (ulong)playerNum;
        if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var networkClient))
        {
            var identity = networkClient.PlayerObject?.GetComponent<PlayerIdentity>();
            if (identity != null) return identity.PlayerName.Value.ToString();
        }
        return $"Player {playerNum + 1}";
    }

    public override void OnNetworkSpawn()
    {
        // Subscribe to disconnects for BOTH Host and Client
        NetworkManager.Singleton.OnClientDisconnectCallback += HandleDisconnect;

        if (NetworkManager.Singleton?.SceneManager != null)
            NetworkManager.Singleton.SceneManager.OnLoadEventCompleted += OnAllPlayersLoaded;

        currentDeck.OnValueChanged += (_, newVal) =>
        {
            selectedDeck = GetDeckByIndex(newVal);
        };

        selectedDeck = GetDeckByIndex(currentDeck.Value);
    }

    private void HandleDisconnect(ulong clientId)
    {
        if (!gameStarted.Value) return;

        // SERVER / HOST
        if (IsServer)
        {
            if (reconnectTimerCoroutine != null) StopCoroutine(reconnectTimerCoroutine);
            reconnectTimerCoroutine = StartCoroutine(ReconnectTimerRoutine(clientId));

            DisableRematchUI();

            // Host sees it immediately (reliable)
            ShowPopUpMessage("Player disconnected. Waiting 20s for them to return...", 2.5f);

            // Clients still get it if the server is alive
            UpdateInfoTextClientRpc("Opponent disconnected. Waiting 20s for them to return...", 20f);

            return;
        }

        // CLIENT
        DisableRematchUI();

        // Make sure the end/center panel stays open so Quit is always available
        if (uiBridge != null) uiBridge.OpenCenterPanel(false);

        // Use popup (doesn't rely on PlayerObject existing)
        ShowPopUpMessage("Host disconnected. Returning to menu is available.", 3.0f);
    }

    private IEnumerator ReconnectTimerRoutine(ulong disconnectedId)
    {
        isWaitingForReconnect = true;
        yield return new WaitForSeconds(reconnectGracePeriod);

        // If we are still waiting after 20 seconds, they didn't come back
        if (isWaitingForReconnect)
        {
            isWaitingForReconnect = false;
            string winnerName = disconnectedId == 0 ? GetNameForPlayer(1) : GetNameForPlayer(0);
            UpdateInfoTextClientRpc($"{winnerName} wins by forfeit!", 10f);

            // Force the win for the remaining player
            int winnerId = disconnectedId == 0 ? 1 : 0;
            OpenCenterPanelClientRpc(winnerId);
        }
    }

    private void DisableRematchUI()
    {
        if (uiBridge != null)
        {
            foreach (Button btn in uiBridge.rematchButtons)
            {
                if (btn != null)
                {
                    btn.interactable = false;
                    var btnText = btn.GetComponentInChildren<TextMeshProUGUI>();
                    if (btnText != null) btnText.text = "Opponent Left";
                }
            }
        }
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void DealCardsServerRpc()
    {
        if (!IsServer) return;

        // Logic: Pick between Host's deck and Client's deck
        int chosenIndex = (Random.value < 0.5f) ? p1ChosenDeckIndex.Value : p2ChosenDeckIndex.Value;
        currentDeck.Value = chosenIndex;
        selectedDeck = GetDeckByIndex(chosenIndex);

        if (selectedDeck == null) return;

        // Clear and Reset
        player1Deck.Clear();
        player2Deck.Clear();
        drawDeck.Clear();
        p1ReadyToRestart.Value = false;
        p2ReadyToRestart.Value = false;

        List<int> deckIndices = new List<int>();
        for (int i = 0; i < selectedDeck.Cards.Length; i++)
            if (selectedDeck.Cards[i] != null) deckIndices.Add(i);

        // Shuffle
        for (int i = 0; i < deckIndices.Count; i++)
        {
            int temp = deckIndices[i];
            int randomIndex = Random.Range(i, deckIndices.Count);
            deckIndices[i] = deckIndices[randomIndex];
            deckIndices[randomIndex] = temp;
        }

        for (int i = 0; i < deckIndices.Count; i++)
        {
            if (i % 2 == 0) player1Deck.Add(deckIndices[i]);
            else player2Deck.Add(deckIndices[i]);
        }

        currentTurn.Value = Random.Range(0, 2);
        gameStarted.Value = true;
        UpdateInfoTextClientRpc($"{GetNameForPlayer(currentTurn.Value)} starts!", 5f);
    }

    [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Everyone)]
    public void SelectStatServerRpc(int statIndex, RpcParams rpcParams = default)
    {
        // 1. Validation: Only the player whose turn it is can pick a stat
        if (rpcParams.Receive.SenderClientId != (ulong)currentTurn.Value)
        {
            Debug.LogWarning($"Player {rpcParams.Receive.SenderClientId} tried to pick a stat out of turn!");
            return;
        }

        // 2. Start the battle resolution
        ResolveBattle(statIndex);
    }

    private void ResolveBattle(int statIndex)
    {
        if (!IsServer || player1Deck.Count == 0 || player2Deck.Count == 0) return;

        int p1CardId = player1Deck[0];
        int p2CardId = player2Deck[0];
        Card p1Card = selectedDeck.Cards[p1CardId];
        Card p2Card = selectedDeck.Cards[p2CardId];
        Stat statRules = selectedDeck.Stats[statIndex];

        float val1 = p1Card.Stats[statIndex].Value;
        float val2 = p2Card.Stats[statIndex].Value;
        bool p1Wins = statRules.IsHigherBetter ? (val1 > val2) : (val1 < val2);
        bool isDraw = Mathf.Approximately(val1, val2);

        StartCoroutine(BattleSequenceRoutine(statIndex, p1Wins, isDraw, p1CardId, p2CardId));
    }

    private IEnumerator BattleSequenceRoutine(int statIndex, bool p1Wins, bool isDraw, int p1CardId, int p2CardId)
    {
        RevealCardsClientRpc();

        string p1Name = GetNameForPlayer(0);
        string p2Name = GetNameForPlayer(1);
        string statName = selectedDeck.Stats[statIndex].displayName;
        float p1Value = selectedDeck.Cards[p1CardId].Stats[statIndex].Value;
        float p2Value = selectedDeck.Cards[p2CardId].Stats[statIndex].Value;

        string finalMessage = isDraw ?
            $"DRAW! {p1Name} and {p2Name} both have {p1Value} {statName}" :
            $"{(p1Wins ? p1Name : p2Name)} wins! {p1Value} vs {p2Value} in {statName}";

        UpdateInfoTextClientRpc(finalMessage, 10.0f);
        yield return new WaitForSeconds(3.0f);

        player1Deck.RemoveAt(0);
        player2Deck.RemoveAt(0);

        if (isDraw)
        {
            drawDeck.Add(p1CardId);
            drawDeck.Add(p2CardId);
            isAIThinking = false;
        }
        else
        {
            currentTurn.Value = p1Wins ? 0 : 1;
            GiveCardsToWinner(p1Wins, p1CardId, p2CardId);
            isAIThinking = false;
        }

        CheckForGameEnd();
    }

    private void GiveCardsToWinner(bool p1Wins, int p1CardId, int p2CardId)
    {
        var winningDeck = p1Wins ? player1Deck : player2Deck;
        winningDeck.Add(p1CardId);
        winningDeck.Add(p2CardId);
        if (drawDeck.Count > 0)
        {
            foreach (int cardId in drawDeck) winningDeck.Add(cardId);
            drawDeck.Clear();
        }
    }

    private void CheckForGameEnd()
    {
        if (player1Deck.Count == 0)
        {
            //UpdateInfoTextClientRpc($"{GetNameForPlayer(1)} WINS THE GAME!", 0);
            UpdateInfoTextClientRpc("", 0);
            // Tell everyone Player 2 won
            OpenCenterPanelClientRpc(1);
        }
        else if (player2Deck.Count == 0)
        {
            //UpdateInfoTextClientRpc($"{GetNameForPlayer(0)} WINS THE GAME!", 0);
            UpdateInfoTextClientRpc("", 0);
            // Tell everyone Player 1 won
            OpenCenterPanelClientRpc(0);
        }
    }

    [ClientRpc]
    private void OpenCenterPanelClientRpc(int winnerId)
    {
        if (uiBridge != null)
        {
            // Check if the LOCAL player is the winner
            bool didIWin = (int)NetworkManager.Singleton.LocalClientId == winnerId;

            // Open the panel with the correct Victory/Lose state
            uiBridge.OpenCenterPanel(didIWin);
        }
    }

    [ClientRpc]
    private void UpdateInfoTextClientRpc(string message, float duration)
    {
        var handUI = FindLocalHandUI();
        if (handUI != null) handUI.ShowMessage(message, duration);
    }

    private CardHandUI FindLocalHandUI()
    {
        // Preferred: local player object if it exists
        if (NetworkManager.Singleton != null &&
            NetworkManager.Singleton.LocalClient != null &&
            NetworkManager.Singleton.LocalClient.PlayerObject != null)
        {
            var ui = NetworkManager.Singleton.LocalClient.PlayerObject.GetComponent<CardHandUI>();
            if (ui != null) return ui;
        }

        // Fallback: find in scene (works if CardHandUI isn't on player object)
        return FindFirstObjectByType<CardHandUI>();
    }

    [ClientRpc]
    private void RevealCardsClientRpc()
    {
        var handUI = FindLocalHandUI();
        if (handUI != null) handUI.RevealOpponentCard();
    }

    private void OnAllPlayersLoaded(string sceneName, UnityEngine.SceneManagement.LoadSceneMode loadSceneMode, List<ulong> clientsCompleted, List<ulong> clientsTimedOut)
    {
        if (sceneName == "GameScene") StartCoroutine(SetupUIAfterLoad());
    }

    private IEnumerator SetupUIAfterLoad()
    {
        yield return new WaitForEndOfFrame();
        var playerObj = NetworkManager.Singleton.LocalClient.PlayerObject;
        if (playerObj != null)
        {
            var handUI = playerObj.GetComponent<CardHandUI>();
            if (handUI != null) { handUI.enabled = true; handUI.InitializeHandUI(); }
        }

        GameObject canvas = GameObject.Find("Canvas");
        Button dealBtn = canvas?.transform.Find("DealCards_Button")?.GetComponent<Button>();

        UpdateInfoTextClientRpc("Using <b>" + selectedDeck.displayName + "</b> deck\nWaiting for Host to deal cards...", 30.0f);

        if (dealBtn != null)
        {
            dealBtn.gameObject.SetActive(IsServer);
            dealBtn.interactable = IsServer;
        }
    }

    public void SetGameUIBridge(GameSceneUI bridge) { uiBridge = bridge; /*UpdateUIOutlines();*/ }
    public void SetMenuUIBridge(MenuManager bridge) { menuManager = bridge; menuManager.UpdateVersionText(); }

    /*private void UpdateUIOutlines()
    {
        if (uiBridge != null)
        {
            bool isMyTurn = (NetworkManager.Singleton.LocalClientId == (ulong)currentTurn.Value);
            uiBridge.ChangeHandOutline(isMyTurn);
        }
    }*/

    private int GetSelectedDeckIndexForClient(ulong clientId)
    {
        if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var netClient))
        {
            var identity = netClient.PlayerObject?.GetComponent<PlayerIdentity>();
            if (identity != null) return identity.SelectedDeckIndex.Value;
        }

        // Fallback if something isn't spawned yet
        return SettingsManager.Instance != null ? SettingsManager.Instance.currentDeckIndex : 0;
    }

    private Deck GetDeckByIndex(int deckIndex)
    {
        if (SettingsManager.Instance == null || SettingsManager.Instance.allDecks == null) return null;

        deckIndex = Mathf.Clamp(deckIndex, 0, SettingsManager.Instance.allDecks.Length - 1);
        return SettingsManager.Instance.allDecks[deckIndex];
    }

    public void LoadSettings()
    {
        localPlayerName = UsernameGenerator.GetOrGenerateName();
    }

    public void MarkIntentionalShutdown()
    {
        _intentionalShutdown = true;
    }
}


public static class UsernameGenerator
{
    private static string[] adjectives = {
    "Swift", "Mighty", "Epic", "Turbo", "Mega", "Ultra", "Hyper", "Super", "Elite", "Prime",
    "Alpha", "Omega", "Cosmic", "Galactic", "Solar", "Lunar", "Stellar", "Astral", "Atomic", "Digital",
    "Cyber", "Neon", "Shadow", "Ghost", "Silent", "Hidden", "Ancient", "Mystic", "Fabled", "Legend",
    "Grand", "Royal", "Noble", "Golden", "Silver", "Iron", "Steel", "Crimson", "Azure", "Emerald",
    "Blazing", "Frozen", "Stormy", "Thunder", "Bolting", "Raging", "Savage", "Wild", "Fierce", "Brutal",
    "Dashing", "Flashy", "Radiant", "Gleaming", "Shining", "Bright", "Dark", "Gloomy", "Vivid", "Pale",
    "Heavy", "Light", "Quick", "Nimble", "Agile", "Steady", "Solid", "Sharp", "Keen", "Smart",
    "Cunning", "Crafty", "Sly", "Wily", "Sneaky", "Bold", "Brave", "Valiant", "Heroic", "Fearless",
    "Grim", "Stern", "Tough", "Hardy", "Rugged", "Sturdy", "Stable", "Forceful", "Potent", "Strong",
    "Lethal", "Deadly", "Fatal", "Venom", "Toxic", "Vicious", "Ruthless", "Cold", "Iron", "Static"
};
    private static string[] nouns = {
    "Ace", "King", "Queen", "Joker", "Knight", "Bishop", "Rook", "Pawn", "Dealer", "Shuffler",
    "Rider", "Walker", "Runner", "Hunter", "Stalker", "Seeker", "Watcher", "Guardian", "Sentry", "Warden",
    "Titan", "Giant", "Colossus", "Beast", "Monster", "Dragon", "Wyvern", "Griffin", "Phoenix", "Golem",
    "Hero", "Legend", "Champion", "Victor", "Master", "Lord", "Chief", "Captain", "Boss", "Duke",
    "Warrior", "Soldier", "Fighter", "Slayer", "Blazer", "Striker", "Gunner", "Sniper", "Archer", "Scout",
    "Wizard", "Mage", "Sorcerer", "Oracle", "Prophet", "Sage", "Scholar", "Monk", "Priest", "Druid",
    "Ninja", "Shinobi", "Samurai", "Ronin", "Rebel", "Outlaw", "Rogue", "Thief", "Pirate", "Viking",
    "Star", "Comet", "Meteor", "Planet", "Nova", "Nebula", "Galaxy", "Void", "Rift", "Nexus",
    "Blade", "Sword", "Shield", "Axe", "Hammer", "Spear", "Bow", "Wand", "Staff", "Orb",
    "Storm", "Flame", "Frost", "Bolt", "Spark", "Shadow", "Light", "Spirit", "Soul", "Heart"
};

    public static string GetOrGenerateName()
    {
        if (PlayerPrefs.HasKey("playerName"))
        {
            return PlayerPrefs.GetString("playerName");
        }

        // Pick randoms from our massive lists
        string adj = adjectives[Random.Range(0, adjectives.Length)];
        string noun = nouns[Random.Range(0, nouns.Length)];

        // Using a 3-digit number for extra uniqueness
        int num = Random.Range(100, 999);

        string generatedName = $"{adj}{noun}{num}";

        PlayerPrefs.SetString("playerName", generatedName);
        PlayerPrefs.Save();

        return generatedName;
    }
}
using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;
using TMPro;
using System;
using UnityEngine.UI;

public class MultiplayerMenu : MonoBehaviour
{
    public Sprite[] playerAvatars; // Array of avatar images

    [Header("UI Panels")]
    [SerializeField] private GameObject mainPanel;
    [SerializeField] private GameObject joinPanel;
    [SerializeField] private GameObject hostPanel; // The panel showing the code
    [SerializeField] private GameObject waitingPanel; // The client-side waiting screen

    [Header("UI References")]
    [SerializeField] private TMP_InputField inputField;
    [SerializeField] private TMP_InputField codeDisplay;
    [SerializeField] private Button startGameButton; // Only for Host
    [SerializeField] private Button joinGameButton;
    [SerializeField] private Button hostGameButton;

    [Header("Host Panel Name Slots")]
    [SerializeField] private TextMeshProUGUI hostPanel_P1Name;
    [SerializeField] private TextMeshProUGUI hostPanel_P2Name;
    [SerializeField] private Image hostPanel_P1Avatar;
    [SerializeField] private Image hostPanel_P2Avatar;
    [SerializeField] private TextMeshProUGUI hostPanel_P1Level;
    [SerializeField] private TextMeshProUGUI hostPanel_P2Level;

    [Header("Waiting Panel Name Slots")]
    [SerializeField] private TextMeshProUGUI waitingPanel_P1Name;
    [SerializeField] private TextMeshProUGUI waitingPanel_P2Name;
    [SerializeField] private Image waitingPanel_P1Avatar;
    [SerializeField] private Image waitingPanel_P2Avatar;
    [SerializeField] private TextMeshProUGUI waitingPanel_P1Level;
    [SerializeField] private TextMeshProUGUI waitingPanel_P2Level;

    [SerializeField] private Sprite defaultSilhouette;

    private UnityTransport _transport;

    private void OnDestroy()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= HandleClientConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= HandleClientDisconnect;
        }
    }

    // This is the method that was "missing"
    private void HandleClientConnected(ulong clientId)
    {
        Debug.Log($"Client connected: {clientId}");

        // --- NEW: DECK SYNC LOGIC ---
        // If the person who just connected is US (the local player), 
        // tell the server what deck we have selected.
        if (clientId == NetworkManager.Singleton.LocalClientId)
        {
            if (GameManager.Instance != null && SettingsManager.Instance != null)
            {
                int mySelectedDeck = SettingsManager.Instance.currentDeckIndex;
                GameManager.Instance.SetChosenDeckServerRpc(mySelectedDeck);
                Debug.Log($"Sent chosen deck index ({mySelectedDeck}) to server.");
            }
        }

        // --- EXISTING LOBBY LOGIC ---

        // CASE 1: We are a Client (not the host) and we just connected
        if (NetworkManager.Singleton.IsClient && !NetworkManager.Singleton.IsHost)
        {
            joinPanel.SetActive(false);
            waitingPanel.SetActive(true);
        }

        // CASE 2: We are the Host and someone else joined
        if (NetworkManager.Singleton.IsHost && clientId != NetworkManager.Singleton.LocalClientId)
        {
            // Enable the Start Game button now that an opponent is here
            if (startGameButton != null) startGameButton.interactable = true;
            Debug.Log("Opponent joined! Host can now start the game.");
        }

        UpdateAllLobbyNames();
    }

    private void HandleClientDisconnect(ulong clientId)
    {
        // Return to main menu on disconnect
        waitingPanel.SetActive(false);
        hostPanel.SetActive(false);
        mainPanel.SetActive(true);
        if (startGameButton != null) startGameButton.interactable = false;
    }

    async void Start()
    {
        // Ensure we have the NetworkManager
        if (NetworkManager.Singleton == null)
        {
            Debug.LogError("NetworkManager not found in scene!");
            return;
        }

        // Try to get transport, if it's null, wait a frame and try again
        _transport = NetworkManager.Singleton.GetComponent<UnityTransport>();

        // 1. Initialize Unity Services
        await UnityServices.InitializeAsync();

        // 2. Sign in Anonymously
        if (!AuthenticationService.Instance.IsSignedIn)
        {
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        NetworkManager.Singleton.OnClientConnectedCallback += HandleClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += HandleClientDisconnect;
    }

    public async void OnHostClicked()
    {
        hostGameButton.interactable = false;
        try
        {
            // Ask Relay for a 2-player slot
            Allocation allocation = await RelayService.Instance.CreateAllocationAsync(2);

            // Generate the human-readable Join Code
            string code = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
            if (codeDisplay != null) codeDisplay.text = code;

            // Set the transport to use Relay data
            _transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, "dtls"));

            // Start the actual Network Host
            NetworkManager.Singleton.StartHost();
            Debug.Log($"Host started! Code: {code}");
        }
        catch (RelayServiceException e)
        {
            Debug.LogError($"Relay Host Error: {e.Message}");
            hostGameButton.interactable = true;
        }
        hostGameButton.interactable = true;
    }

    public async void OnJoinClicked()
    {
        joinGameButton.interactable = false;

        // RE-VERIFY TRANSPORT HERE
        if (_transport == null)
            _transport = NetworkManager.Singleton.GetComponent<UnityTransport>();

        if (_transport == null)
        {
            Debug.LogError("STILL NO TRANSPORT! Check your NetworkManager object.");
            joinGameButton.interactable = true;
            return;
        }

        try
        {
            string joinCode = inputField.text;
            if (string.IsNullOrEmpty(joinCode)) return;

            JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(joinCode);

            // This is where the "No Transport Selected" error triggers 
            // if _transport is null or unassigned.
            _transport.SetRelayServerData(AllocationUtils.ToRelayServerData(joinAllocation, "dtls"));

            NetworkManager.Singleton.StartClient();
        }
        catch (RelayServiceException e)
        {
            Debug.LogError($"Relay Join Error: {e.Message}");
            joinGameButton.interactable = true;
        }

        joinGameButton.interactable = true;
    }

    public void StartSinglePlayer()
    {
        // 1. Tell GameManager it's single player mode
        GameManager.Instance.isSinglePlayer = true;

        // 2. Start as Host (No Relay needed for local)
        NetworkManager.Singleton.StartHost();

        // 3. Load the scene
        NetworkManager.Singleton.SceneManager.LoadScene("GameScene", UnityEngine.SceneManagement.LoadSceneMode.Single);
    }

    public void StartGame()
    {
        if (NetworkManager.Singleton.IsServer)
        {
            Debug.Log("Server starting scene transition to GameScene...");

            // Use the Netcode SceneManager, not the standard Unity one
            var status = NetworkManager.Singleton.SceneManager.LoadScene("GameScene", UnityEngine.SceneManagement.LoadSceneMode.Single);

            if (status != SceneEventProgressStatus.Started)
            {
                Debug.LogWarning($"Scene load failed to start: {status}");
            }
        }
    }

    public void CancelMatchmaking()
    {
        if (NetworkManager.Singleton != null)
        {
            // This shuts down the connection, stops the Relay allocation, 
            // and disconnects all connected clients if you are the host.
            NetworkManager.Singleton.Shutdown();

            // Reset your UI elements
            if (codeDisplay != null) codeDisplay.text = "JOIN CODE: -----";
            if (inputField != null) inputField.text = "";

            Debug.Log("Network Shutdown: Matchmaking cancelled or Host stopped.");
        }
    }

    public void UpdateAllLobbyNames()
    {
        // --- 1. SET DEFAULT / EMPTY STATES ---
        // These values are used if a player isn't found in the network list
        string p1Name = "Host";
        string p2Name = "Searching...";

        int p1_foundSprite = 0;
        int p2_foundSprite = -1; // -1 represents "No Player Found"

        int p1_foundLevel = 0;
        int p2_foundLevel = 0;

        bool dataIsMissing = false;

        // --- 2. COLLECT DATA FROM THE NETWORK ---
        // Loop through all connected clients to find their Identity data
        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            if (client.PlayerObject == null)
            {
                dataIsMissing = true;
                continue;
            }

            var identity = client.PlayerObject.GetComponent<PlayerIdentity>();
            if (identity == null) continue;

            // Extract data from the NetworkVariables
            string foundName = identity.PlayerName.Value.ToString();
            int foundSprite = identity.PlayerAvatarIndex.Value;
            int foundLevel = identity.PlayerLevel.Value;

            // Safety: Don't update names if they are still in the "Connecting..." phase
            if (string.IsNullOrEmpty(foundName) || foundName == "Connecting...") continue;

            if (client.ClientId == 0) // Host Logic
            {
                p1Name = foundName;
                p1_foundSprite = foundSprite;
                p1_foundLevel = foundLevel;
            }
            else // Client Logic (Player 2)
            {
                p2Name = foundName;
                p2_foundSprite = foundSprite;
                p2_foundLevel = foundLevel;
            }
        }

        if (dataIsMissing && NetworkManager.Singleton.IsHost)
        {
            CancelInvoke(nameof(UpdateAllLobbyNames));
            Invoke(nameof(UpdateAllLobbyNames), 0.5f);
        }

        // --- 3. APPLY NAMES & LEVELS TO UI ---
        // Update Host Panel (Visible to Host)
        if (hostPanel_P1Name != null) hostPanel_P1Name.text = p1Name;
        if (hostPanel_P2Name != null) hostPanel_P2Name.text = p2Name;
        if (hostPanel_P1Level != null) hostPanel_P1Level.text = "Level: " + p1_foundLevel;
        if (hostPanel_P2Level != null) hostPanel_P2Level.text = p2Name == "Searching..." ? "Level: --" : "Level: " + p2_foundLevel;

        // Update Waiting Panel (Visible to Client)
        if (waitingPanel_P1Name != null) waitingPanel_P1Name.text = p1Name;
        if (waitingPanel_P2Name != null) waitingPanel_P2Name.text = p2Name;
        if (waitingPanel_P1Level != null) waitingPanel_P1Level.text = "Level: " + p1_foundLevel;
        if (waitingPanel_P2Level != null) waitingPanel_P2Level.text = p2Name == "Searching..." ? "Level: --" : "Level: " + p2_foundLevel;

        // --- 4. UPDATE AVATARS WITH SAFEGUARDS ---

        // Process Player 1 Avatar
        if (p1_foundSprite >= 0 && p1_foundSprite < playerAvatars.Length)
        {
            Sprite s = playerAvatars[p1_foundSprite];
            if (hostPanel_P1Avatar != null) hostPanel_P1Avatar.sprite = s;
            if (waitingPanel_P1Avatar != null) waitingPanel_P1Avatar.sprite = s;
        }

        // Process Player 2 Avatar
        if (p2_foundSprite != -1 && p2_foundSprite < playerAvatars.Length)
        {
            // Player 2 is actually in the lobby
            Sprite s = playerAvatars[p2_foundSprite];
            if (hostPanel_P2Avatar != null) hostPanel_P2Avatar.sprite = s;
            if (waitingPanel_P2Avatar != null) waitingPanel_P2Avatar.sprite = s;
        }
        else
        {
            // Player 2 slot is empty - show silhouette
            if (hostPanel_P2Avatar != null) hostPanel_P2Avatar.sprite = defaultSilhouette;
            if (waitingPanel_P2Avatar != null) waitingPanel_P2Avatar.sprite = defaultSilhouette;
        }
    }

    // Helpers to copy/paste code to/from clipboard
    public void CopyCodeToClipboard()
    {
        if (codeDisplay != null)
        {
            GUIUtility.systemCopyBuffer = codeDisplay.text;
            Debug.Log("Join code copied to clipboard!");
        }
    }

    public void PasteCodeFromClipboard()
    {
        if (inputField != null)
        {
            inputField.text = GUIUtility.systemCopyBuffer;
            Debug.Log("Join code pasted from clipboard!");
        }
    }
}
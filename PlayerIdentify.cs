using Unity.Netcode;
using Unity.Collections;
using TMPro;
using UnityEngine;

public class PlayerIdentity : NetworkBehaviour
{
    public readonly NetworkVariable<FixedString32Bytes> PlayerName =
        new("Connecting...", NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    public readonly NetworkVariable<int> PlayerLevel =
        new(1, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    public readonly NetworkVariable<int> PlayerAvatarIndex =
        new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    // Instead of player1SelectedDeck + player2SelectedDeck on every player object:
    public readonly NetworkVariable<int> SelectedDeckIndex =
        new(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    [SerializeField] private TextMeshProUGUI p1Text;
    [SerializeField] private TextMeshProUGUI p2Text;

    private MultiplayerMenu cachedMenu;

    public override void OnNetworkSpawn()
    {
        cachedMenu = FindFirstObjectByType<MultiplayerMenu>();

        if (IsOwner)
        {
            InitialiseLocalOwnerValues();
        }

        // Subscribe using named handlers (so we can unsubscribe)
        PlayerName.OnValueChanged += OnAnyIdentityValueChanged;
        PlayerLevel.OnValueChanged += OnAnyIdentityValueChanged;
        PlayerAvatarIndex.OnValueChanged += OnAnyIdentityValueChanged;
        SelectedDeckIndex.OnValueChanged += OnAnyIdentityValueChanged;

        // Refresh once now (no Invoke needed in most cases)
        RefreshLobbyUI();
    }

    public override void OnNetworkDespawn()
    {
        // Always unsubscribe
        PlayerName.OnValueChanged -= OnAnyIdentityValueChanged;
        PlayerLevel.OnValueChanged -= OnAnyIdentityValueChanged;
        PlayerAvatarIndex.OnValueChanged -= OnAnyIdentityValueChanged;
        SelectedDeckIndex.OnValueChanged -= OnAnyIdentityValueChanged;
    }

    private void InitialiseLocalOwnerValues()
{
    PlayerLevel.Value = Random.Range(1, 101);
    PlayerAvatarIndex.Value = Random.Range(0, 15);

    if (SettingsManager.Instance != null)
        SelectedDeckIndex.Value = SettingsManager.Instance.currentDeckIndex;

    if (GameManager.Instance != null && GameManager.Instance.isSinglePlayer && !IsHost)
    {
        PlayerName.Value = "CPU";
    }
    else
    {
        string savedName = PlayerPrefs.GetString("playerName", IsHost ? "Player 1" : "Player 2");
        PlayerName.Value = savedName;
    }

    // Force a local refresh so the person who just set their name sees it immediately
    RefreshLobbyUI(); 
}

    private void OnAnyIdentityValueChanged<T>(T oldValue, T newValue)
    {
        RefreshLobbyUI();
    }

    private void RefreshLobbyUI()
    {
        if (cachedMenu == null)
            cachedMenu = FindFirstObjectByType<MultiplayerMenu>();

        if (cachedMenu != null)
            cachedMenu.UpdateAllLobbyNames();
    }
}
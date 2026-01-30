using Unity.Netcode;
using UnityEngine;
using TMPro;

public class LobbyManager : NetworkBehaviour
{
    //public TextMeshProUGUI playerCountText;

    public override void OnNetworkSpawn()
    {
        NetworkManager.Singleton.OnClientConnectedCallback += UpdatePlayerCount;
        NetworkManager.Singleton.OnClientDisconnectCallback += UpdatePlayerCount;

        UpdatePlayerCount(0);
    }

    private void UpdatePlayerCount(ulong id)
    {
        int count = NetworkManager.Singleton.ConnectedClients.Count;
        //playerCountText.text = $"Players in Lobby: {count} / 2";

        MultiplayerMenu menu = FindFirstObjectByType<MultiplayerMenu>();
        if (menu != null) menu.UpdateAllLobbyNames();

        Debug.Log($"Lobby Update: {count} players currently connected.");
    }

    public override void OnNetworkDespawn()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= UpdatePlayerCount;
            NetworkManager.Singleton.OnClientDisconnectCallback -= UpdatePlayerCount;
        }
    }
}
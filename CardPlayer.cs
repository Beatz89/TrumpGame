using Unity.Netcode;
using UnityEngine;
using System.Collections;

public class CardPlayer : NetworkBehaviour
{
    public bool isAI = false;
    
    // This is called automatically when the player/AI joins the game
    public override void OnNetworkSpawn()
    {
        if (IsServer && isAI)
        {
            StartCoroutine(AIThinkRoutine());
        }
    }

    // A simple method for UI buttons (Human) or AI logic to call
    public void SelectStat(int statIndex)
    {
        if (!IsOwner && !isAI) return; // Only the owner can click their own buttons
        
        SubmitMoveServerRpc(statIndex);
    }

    [Rpc(SendTo.Server)]
    public void SubmitMoveServerRpc(int statIndex)
    {
        // Tell the Game Manager that this player has made a move
        GameManager.Instance.SelectStatServerRpc(statIndex);
    }

    private IEnumerator AIThinkRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(2f); // Wait for the "thinking" feel
            
            // If it's the AI's turn, pick a random stat (index 0, 1, or 2)
            if ((ulong)GameManager.Instance.currentTurn.Value == OwnerClientId)
            {
                SelectStat(Random.Range(0, 3));
            }
        }
    }
}
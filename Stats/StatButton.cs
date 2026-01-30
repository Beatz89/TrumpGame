using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class StatButton : MonoBehaviour
{
    [Header("Data Reference")]
    public Stat Stat; // The ScriptableObject for this specific stat
    public int statIndex; // 0, 1, 2, or 3

    [Header("UI Component References")]
    [SerializeField] private Button statButton;
    [SerializeField] private TextMeshProUGUI statNameText;
    [SerializeField] private TextMeshProUGUI statValueText;
    [SerializeField] private TextMeshProUGUI statPrefixText;
    [SerializeField] private GameObject selectedImage;

    // Public getters if other scripts need to access these
    public Button StatsButton => statButton;
    public TextMeshProUGUI StatNameText => statNameText;
    public TextMeshProUGUI StatValueText => statValueText;

    private void Start()
    {
        if (statButton != null)
        {
            statButton.onClick.AddListener(OnButtonClicked);
        }
    }

    private void OnButtonClicked()
    {
        // 1. Check if the NetworkManager is active
        if (NetworkManager.Singleton == null) return;

        // 2. Check if it's actually our turn 
        // We compare the GameManager's currentTurn to our LocalClientId
        int myID = (int)NetworkManager.Singleton.LocalClientId;
        int activeTurn = GameManager.Instance.currentTurn.Value;

        if (myID == activeTurn)
        {
            Debug.Log($"Requesting Battle for stat: {Stat.DisplayName} (Index: {statIndex})");
            
            // 3. Tell the Server which stat we picked
            GameManager.Instance.SelectStatServerRpc(statIndex);
        }
        else
        {
            Debug.Log("It's not your turn! You cannot select a stat.");
        }
    }

    /// <summary>
    /// Call this from your CardVisual script to fill the button with data
    /// </summary>
    public void Setup(Stat statData, float value, int index)
    {
        Stat = statData;
        statIndex = index;

        if (statNameText != null) statNameText.text = statData.DisplayName;
        if (statValueText != null) statValueText.text = value.ToString();
        
        // Hide selection highlight by default
        if (selectedImage != null) selectedImage.SetActive(false);
    }
}
using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class MenuManager : MonoBehaviour
{
    public TextMeshProUGUI gameVersionText;

    [Header("Buttons")]
    public Button singlePlayerButton;
    public Button multiplayerButton;
    public Button deckSelectButton;
    public Button settingsButton;

    [Header("Panels")]
    public GameObject multiplayerPanel;
    public GameObject settingsPanel;
    public GameObject HostPanel;
    public GameObject joinPanel;
    public GameObject deckSelectPanel;
    public GameObject joinPanel_Waiting;
    public GameObject pinPanel;
    public GameObject createAccountPanel;

    [Header("Deck Selection Panel")]
    public TextMeshProUGUI currentDeckTitle_Text;
    public TextMeshProUGUI currentDeckCost;
    public Image currentDeck_Image;

    void Start()
    {
        Application.targetFrameRate = 120;
        if (GameManager.Instance != null)
        {
            GameManager.Instance.SetMenuUIBridge(this);
        }

        UpdateDeckSelections();
    }

    void Update()
    {

    }

    public void UpdateVersionText()
    {
        gameVersionText.text = "Logged in as " + GameManager.Instance.localPlayerName + "\nGame Version: " + Application.version + " development build";
    }

    public void UpdateDeckSelections()
    {
        deckSelectButton.image.sprite = SettingsManager.Instance.allDecks[SettingsManager.Instance.currentDeckIndex].Icon;
    }

    public void EnableMenuButtons()
    {
        singlePlayerButton.interactable = true;
        multiplayerButton.interactable = true;
        deckSelectButton.interactable = true;
        settingsButton.interactable = true;
    }

    public void DisableMenuButtons()
    {
        singlePlayerButton.interactable = false;
        multiplayerButton.interactable = false;
        deckSelectButton.interactable = false;
        settingsButton.interactable = false;
    }

    public void ShowDeckSelectPanel()
    {
        deckSelectPanel.SetActive(true);
        currentDeckTitle_Text.text = SettingsManager.Instance.allDecks[SettingsManager.Instance.currentDeckIndex].displayName;
        currentDeck_Image.sprite = SettingsManager.Instance.allDecks[SettingsManager.Instance.currentDeckIndex].Icon;
        if (SettingsManager.Instance.allDecks[SettingsManager.Instance.currentDeckIndex].deckOwned)
        {
            currentDeckCost.text = "Owned";
        }
        else
        {
            currentDeckCost.text = "Cost: " + SettingsManager.Instance.allDecks[SettingsManager.Instance.currentDeckIndex].deckCost.ToString("F2") + " Coins";
        }
    }

    public void DeckSelect_Next()
    {
        SettingsManager.Instance.currentDeckIndex++;

        // If index is equal to or greater than length, go back to 0
        if (SettingsManager.Instance.currentDeckIndex >= SettingsManager.Instance.allDecks.Length)
        {
            SettingsManager.Instance.currentDeckIndex = 0;
        }

        UpdateDeckUI();
    }

    public void DeckSelect_Previous()
    {
        SettingsManager.Instance.currentDeckIndex--;

        // If index is less than 0, go to the last index in the array
        if (SettingsManager.Instance.currentDeckIndex < 0)
        {
            SettingsManager.Instance.currentDeckIndex = SettingsManager.Instance.allDecks.Length - 1;
        }

        UpdateDeckUI();
    }

    // Optimization: Put the UI updates in one place to avoid repeating code
    private void UpdateDeckUI()
    {
        var selectedDeck = SettingsManager.Instance.allDecks[SettingsManager.Instance.currentDeckIndex];
        currentDeckCost.text = selectedDeck.deckOwned ? "Owned" : "Cost: " + selectedDeck.deckCost.ToString() + " Coins";
        currentDeckTitle_Text.text = selectedDeck.displayName;
        currentDeck_Image.sprite = selectedDeck.Icon;

        UpdateDeckSelections();
    }
}

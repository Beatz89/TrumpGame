using System.Linq;
using UnityEngine;

public class SettingsManager : MonoBehaviour
{
    public static SettingsManager Instance;

    public int currentDeckIndex = 0;
    public Deck[] allDecks;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }

        LoadDecks();

        LoadSettings();
    }

    public void LoadSettings()
    {
        currentDeckIndex = PlayerPrefs.GetInt("currentDeckIndex", 0);
        if (allDecks != null && allDecks.Length > 0)
        {
            currentDeckIndex = Mathf.Clamp(currentDeckIndex, 0, allDecks.Length - 1);
            allDecks[currentDeckIndex] = allDecks[currentDeckIndex];
        }
        Debug.Log("Settings loaded.");
    }

    public void SaveSettings()
    {
        PlayerPrefs.SetInt("currentDeckIndex", currentDeckIndex);
        PlayerPrefs.Save();
        Debug.Log("Settings saved.");
    }

    public void LoadDecks()
    {
        Deck[] loadedDecks = Resources.LoadAll<Deck>("CurrentDecks");

        allDecks = loadedDecks.OrderBy(d => d.deckIndex).ToArray();

        Debug.Log($"Loaded and sorted {allDecks.Length} decks.");
    }
}

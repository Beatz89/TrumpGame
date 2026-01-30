using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

[CreateAssetMenu(fileName = "Card", menuName = "ScriptableObjects/Card", order = 1)]
public class Card : ScriptableObject
{
    public string DisplayName { get { return displayName; } }
    public string Description { get { return description; } }
    public Sprite Icon { get { return icon; } }
    public StatValue[] Stats { get { return stats; } }
    public Deck Deck { get { return deck; } }
    public int LayoutIndex => deck != null ? deck.LayoutIndex : 0;

    [SerializeField] public string displayName;
    [SerializeField] public string description;
    [SerializeField] public Sprite icon;
    [SerializeField] public Deck deck;
    [SerializeField] public StatValue[] stats = new StatValue[4];

    public Dictionary<string, float> DynamicProperties { get; private set; } = new Dictionary<string, float>();

    public void InitializeStats()
    {
        stats = new StatValue[deck.Stats.Length];

        for (int i = 0; i < stats.Length; i++)
        {
            stats[i] = new StatValue
            {
                stat = deck.Stats[i], // You might want to initialize Stat properties here.
                Value = 0f // Set your desired default value here.
            };
        }
    }


    public void SaveCard()
    {
        deck.SaveCard(this);
    }
}

[System.Serializable]
public struct StatValue
{
    public Stat stat;

    [SerializeField]
    private float statValue;

    public float Value
    {
        get { return statValue; }
        set { statValue = Mathf.Clamp(value, stat.MinValue, stat.MaxValue); }
    }
}

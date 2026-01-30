using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

[CreateAssetMenu(fileName = "Deck", menuName = "ScriptableObjects/Deck", order = 1)]
public class Deck : ScriptableObject
{
    public int DeckIndex => deckIndex;
    public string DisplayName => displayName;
    public string Description => description;
    public float DeckCost => deckCost;
    public bool DeckOwned => deckOwned;
    public int LayoutIndex => layoutIndex;
    public Stat[] Stats => stats;
    public Card[] Cards => cards;
    public Sprite Icon => icon;
    public Sprite CardBack => cardBack;
    public Sprite CardFront => cardFront;
    public TMP_FontAsset Font => font;
    public bool IsActive => isActive;
    public string[] Tags => tags;

    [SerializeField] public int deckIndex;
    [SerializeField] public string displayName;
    [SerializeField] public string description;
    [SerializeField] private int layoutIndex;
    [SerializeField] public float deckCost;
    [SerializeField] public bool deckOwned;
    [SerializeField] public bool isActive;
    [SerializeField] public string[] tags;
    [SerializeField] public Stat[] stats = new Stat[4];
    [SerializeField] public Card[] cards = new Card[30];
    [SerializeField] public Sprite icon;
    [SerializeField] public Sprite cardBack;
    [SerializeField] public Sprite cardFront;
    [SerializeField] public TMP_FontAsset font;

    public void SaveCard(Card card)
    {
        // Find an empty slot in the array and save the card
        for (int i = 0; i < cards.Length; i++)
        {
            if (cards[i] == null || cards[i] == card)
            {
                cards[i] = card;
                return; // Exit the loop once a slot is found
            }
        }
    }
}
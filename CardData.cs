using UnityEngine;

[CreateAssetMenu(fileName = "NewCard", menuName = "Card Clash/Card")]
public class CardData : ScriptableObject
{
    public string cardName;
    public Sprite cardArt;
    public int strength;
    public int speed;
    public int intelligence;
    // Add any other stats you need here
}
using TMPro;
using UnityEngine;

public class CardUIElement : MonoBehaviour 
{
    public TextMeshProUGUI cardNameText;

    public void SetCardData(string name) 
    {
        cardNameText.text = name;
    }
}
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class CardGOLayoutRefs : MonoBehaviour
{
    [Header("UI Refs for this layout")]
    [SerializeField] private TextMeshProUGUI cardNameText;
    [SerializeField] private Image cardArtworkImage;
    [SerializeField] private Image cardFrontImage;
    [SerializeField] private Image cardBackImage;
    [SerializeField] private StatButton[] statButtons = new StatButton[4];

    public TextMeshProUGUI NameText => cardNameText;
    public Image ArtworkImage => cardArtworkImage;
    public Image FrontImage => cardFrontImage;
    public Image BackImage => cardBackImage;
    public StatButton[] StatButtons => statButtons;
}

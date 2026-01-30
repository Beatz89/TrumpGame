using UnityEngine;
using DG.Tweening;
using Unity.VisualScripting;

public class GamePanelGO : MonoBehaviour
{
    [Header("UI Panel (must be a RectTransform)")]
    [SerializeField] private RectTransform panel;

    [Header("Heights (UI units)")]
    [SerializeField] private float closedHeight = 340f;
    [SerializeField] private float openHeight = 1200f;

    [Header("Tween")]
    [SerializeField] private float openDuration = 0.35f;
    [SerializeField] private float closeDuration = 0.25f;
    [SerializeField] private Ease openEase = Ease.OutBack;
    [SerializeField] private Ease closeEase = Ease.InBack;

    [Header("UI Elements")]
    public CanvasGroup drawPanel;
    public CanvasGroup cardsLeftPanel;
    public CanvasGroup playerCardPanel;
    public CanvasGroup opponentCardPanel;

    private void Awake()
    {
        // Start closed (optional)
        if (panel != null)
            panel.sizeDelta = new Vector2(panel.sizeDelta.x, closedHeight);
    }

    private void Update()
    {
        // Used for TESTING only
        if (UnityEngine.InputSystem.Keyboard.current.oKey.wasPressedThisFrame)
        {
            OpenPanel();
        }
        if (UnityEngine.InputSystem.Keyboard.current.cKey.wasPressedThisFrame)
        {
            ClosePanel();
        }
    }

    public void OpenPanel()
    {
        if (panel == null) return;

        panel.DOKill();
        panel.gameObject.SetActive(true);

        FadeGroup(playerCardPanel, 0f, false, 0.2f);
        FadeGroup(opponentCardPanel, 0f, false, 0.2f);

        panel.DOSizeDelta(new Vector2(panel.sizeDelta.x, openHeight), openDuration)
             .SetEase(openEase);

        FadeGroup(cardsLeftPanel, 0f, true, 0.2f);
        FadeGroup(drawPanel, 0f, true, 0.2f);
    }

    public void ClosePanel()
    {
        if (panel == null) return;

        panel.DOKill();

        panel.DOSizeDelta(new Vector2(panel.sizeDelta.x, closedHeight), closeDuration)
             .SetEase(closeEase);
        // If you want it hidden after closing, add:
        // .OnComplete(() => panel.gameObject.SetActive(false));

        FadeGroup(cardsLeftPanel, 1f, false);
        FadeGroup(drawPanel, 1f, false);
        FadeGroup(playerCardPanel, 1f, false, 0.5f);
        FadeGroup(opponentCardPanel, 1f, false, 0.5f);
    }

    public void CloseInstant()
    {
        if (panel == null) return;
        panel.DOKill();
        panel.sizeDelta = new Vector2(panel.sizeDelta.x, closedHeight);
    }

    private void FadeGroup(CanvasGroup g, float targetAlpha, bool enableRaycasts, float fadeDuration = 0.2f)
    {
        if (g == null) return;

        g.DOKill();
        g.blocksRaycasts = enableRaycasts;
        g.interactable = enableRaycasts;

        g.DOFade(targetAlpha, fadeDuration);
        g.transform.DOScale(targetAlpha > 0 ? 1f : 0.9f, fadeDuration);
    }
}

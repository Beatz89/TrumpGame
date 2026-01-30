using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class NewCardGO : MonoBehaviour
{
    public enum FlipAnimation { Flip, FlipPop, FlipSway, FlipSnap, YoYo, DealDrop, SpinReveal, LoseShake }
    [SerializeField] private FlipAnimation flipAnimation;

    [Header("Layouts")]
    [SerializeField] private CardGOLayoutRefs[] layouts;  // drag all layout root objects here
    [SerializeField] private int defaultLayoutIndex = 0;

    public GameObject glowVisual;
    private CardGOLayoutRefs active;
    private bool isFlipped;
    private Tween activeTween;

    private void Awake()
    {
        SetLayout(defaultLayoutIndex);
    }

    /// <summary>
    /// Call this based on deck selection (enum -> int) before InitCard.
    /// </summary>
    public void SetLayout(int index)
    {
        if (layouts == null || layouts.Length == 0) return;

        index = Mathf.Clamp(index, 0, layouts.Length - 1);

        for (int i = 0; i < layouts.Length; i++)
        {
            if (layouts[i] != null)
                layouts[i].gameObject.SetActive(i == index);
        }

        active = layouts[index];
    }

    public void InitCard(Card card, bool isFaceUp)
    {
        if (active == null) return;

        // Face-up = 0deg, face-down = 180deg
        transform.localRotation = Quaternion.Euler(0, isFaceUp ? 0f : 180f, 0);
        isFlipped = isFaceUp;

        if (active.NameText) active.NameText.text = card.DisplayName;
        if (active.ArtworkImage) active.ArtworkImage.sprite = card.Icon;
        if (active.BackImage) active.BackImage.sprite = card.Deck.CardBack;
        if (active.FrontImage) active.FrontImage.sprite = card.Deck.CardFront;

        var buttons = active.StatButtons;
        for (int i = 0; i < buttons.Length; i++)
            if (buttons[i] && i < card.stats.Length)
                buttons[i].Setup(card.Deck.Stats[i], card.stats[i].Value, i);
    }

    public void Play() => Play(flipAnimation);

    public void Play(FlipAnimation anim, Vector3 dealOffset = default)
    {
        activeTween?.Kill();

        // toggle for flip-style anims (not for all)
        bool ToggleFlip() => (isFlipped = !isFlipped);

        activeTween = anim switch
        {
            FlipAnimation.Flip =>
                transform.DORotate(new Vector3(0, ToggleFlip() ? 0 : 180, 0), 0.25f),

            FlipAnimation.YoYo =>
                transform.DORotate(new Vector3(0, 180, 0), 0.25f).SetLoops(2, LoopType.Yoyo),

            FlipAnimation.FlipSnap =>
                transform.DORotate(new Vector3(0, ToggleFlip() ? 0 : 180, 0), 0.18f).SetEase(Ease.OutBack),

            FlipAnimation.FlipPop =>
                DOTween.Sequence()
                    .Append(transform.DOScale(1.08f, 0.12f))
                    .Join(transform.DORotate(new Vector3(0, ToggleFlip() ? 0 : 180, 0), 0.25f))
                    .Append(transform.DOScale(1f, 0.12f)),

            FlipAnimation.FlipSway =>
                DOTween.Sequence()
                    .Append(transform.DORotate(new Vector3(0, ToggleFlip() ? 0 : 180, 0), 0.3f).SetEase(Ease.InOutSine))
                    .Join(transform.DORotate(new Vector3(0, 0, isFlipped ? 6 : -6), 0.15f))
                    .Append(transform.DORotate(Vector3.zero, 0.15f)),

            FlipAnimation.DealDrop =>
                DOTween.Sequence()
                    .AppendCallback(() => { transform.localPosition += dealOffset; transform.localScale = Vector3.one * 0.8f; })
                    .Append(transform.DOLocalMove(Vector3.zero, 0.35f).SetEase(Ease.OutCubic))
                    .Join(transform.DOScale(1f, 0.35f))
                    .Append(transform.DORotate(new Vector3(0, 180, 0), 0.25f)),

            FlipAnimation.SpinReveal =>
                DOTween.Sequence()
                    .AppendCallback(() => isFlipped = true)
                    .Append(transform.DORotate(new Vector3(0, 360, 0), 0.35f, RotateMode.FastBeyond360))
                    .Append(transform.DORotate(Vector3.zero, 0.2f)),

            FlipAnimation.LoseShake =>
                DOTween.Sequence()
                    .Append(transform.DOShakePosition(0.3f, 12f, 20))
                    .Append(transform.DOScale(0.9f, 0.2f)),

            _ => null
        };
    }
}

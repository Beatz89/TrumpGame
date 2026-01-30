using UnityEngine;
using UnityEngine.UI;
using DG.Tweening;

[ExecuteAlways]
[RequireComponent(typeof(Image))]
public class CardGlow : MonoBehaviour
{
    [Header("Glow Look")]
    public Color glowColor = new Color(0.2f, 1f, 0.4f, 0.8f);

    [Header("Pulse")]
    public float pulseScale = 1.08f;
    public float pulseDuration = 0.6f;
    public float minAlpha = 0.3f;

    [Header("Rotation")]
    public bool rotate = true;
    public float rotationDuration = 6f;

    private Image glowImage;
    private Vector3 baseScale;

    private void Awake()
    {
        glowImage = GetComponent<Image>();
        baseScale = transform.localScale;
    }

    private void OnEnable()
    {
        StartGlow();
    }

    private void OnDisable()
    {
        StopGlow();
    }

    private void StartGlow()
    {
        if (glowImage == null) return;

        glowImage.color = glowColor;
        glowImage.DOKill();
        transform.DOKill();

        // Alpha pulse
        glowImage.DOFade(minAlpha, pulseDuration)
                 .SetLoops(-1, LoopType.Yoyo)
                 .SetEase(Ease.InOutSine);

        // Scale pulse
        transform.DOScale(baseScale * pulseScale, pulseDuration)
                 .SetLoops(-1, LoopType.Yoyo)
                 .SetEase(Ease.InOutSine);

        // Slow rotation (optional but sexy)
        if (rotate)
        {
            transform.DORotate(new Vector3(0, 0, 360f), rotationDuration, RotateMode.FastBeyond360)
                     .SetLoops(-1)
                     .SetEase(Ease.Linear);
        }
    }

    private void StopGlow()
    {
        if (glowImage == null) return;

        glowImage.DOKill();
        transform.DOKill();

        // Reset visuals so next enable starts clean
        glowImage.color = new Color(glowColor.r, glowColor.g, glowColor.b, 0f);
        transform.localScale = baseScale;
        transform.localRotation = Quaternion.identity;
    }
}

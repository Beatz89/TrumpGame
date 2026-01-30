using UnityEngine;

public class LoadingSpinner : MonoBehaviour
{
    [Header("Rotation Settings")]
    [Tooltip("Degrees per second. Positive is anti-clockwise, negative is clockwise.")]
    [SerializeField] private float rotationSpeed = 180f;

    void Update()
    {
        // Rotate around the Z axis (forward)
        // Multiplying by Time.deltaTime ensures smooth rotation regardless of frame rate
        transform.Rotate(0, 0, rotationSpeed * Time.deltaTime);
    }
}
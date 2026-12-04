using UnityEngine;

public class HubBookFloat : MonoBehaviour
{
    [Header("Floating Settings")]
    [SerializeField] private float floatHeight = 0.2f;
    [SerializeField] private float floatSpeed = 1.5f;

    [Header("Sway Settings")]
    [SerializeField] private float swayAngle = 10f;
    [SerializeField] private float swaySpeed = 1f;

    private Vector3 startPosition;
    private Quaternion startRotation;

    private void Start()
    {
        startPosition = transform.localPosition;
        startRotation = transform.localRotation;
    }

    private void Update()
    {
        float newY = Mathf.Sin(Time.time * floatSpeed)
                     * floatHeight;

        transform.localPosition = startPosition
                                   + Vector3.up * newY;

        float sway = Mathf.Sin(Time.time * swaySpeed)
                     * swayAngle;

        transform.localRotation = startRotation
            * Quaternion.Euler(0f, sway, 0f);
    }
}

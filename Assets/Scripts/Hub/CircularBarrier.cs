using UnityEngine;

public class CircularBarrier : MonoBehaviour
{
    [Header("Barrier Settings")]
    [SerializeField] private float radius = 7.5f;
    [SerializeField] private float height = 10f;
    [SerializeField] private float thickness = 0.5f;
    [SerializeField] private int segments = 24;

    [ContextMenu("Generate Barrier")]
    public void GenerateBarrier()
    {
        // Prevent duplicate colliders.
        if (transform.childCount > 0)
        {
            Debug.LogWarning(
                "Remove existing barrier segments first.");
            return;
        }

        int count = Mathf.Max(3, segments);
        float angleStep = 360f / count;

        // Calculate wall width with a small overlap.
        float width = 2f * radius *
            Mathf.Tan(Mathf.PI / count) + 0.1f;

        for (int i = 0; i < count; i++)
        {
            float angle = i * angleStep;
            float radians = angle * Mathf.Deg2Rad;

            GameObject wall = new GameObject(
                $"Barrier_{i + 1:00}");

            wall.transform.SetParent(transform, false);

            wall.transform.localPosition = new Vector3(
                Mathf.Sin(radians) * radius,
                height / 2f - 0.1f,
                Mathf.Cos(radians) * radius
            );

            wall.transform.localRotation =
                Quaternion.Euler(0f, angle, 0f);

            BoxCollider collider =
                wall.AddComponent<BoxCollider>();

            collider.size = new Vector3(
                width,
                height,
                thickness
            );

            collider.isTrigger = false;
        }

        Debug.Log("Circular barrier generated.");
    }
}

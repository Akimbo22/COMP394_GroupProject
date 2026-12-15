using UnityEngine;

// Put one on the wrapper for each physical collectible. Do not put it on
// a common parent that contains several different collectible books.
[DisallowMultipleComponent]
public class BookPickupOnce : MonoBehaviour
{
    public BookColor bookColor;
    [Tooltip("Assign the existing BookCollection that owns the HUD.")]
    public BookCollection collector;
    private bool collected;

    public BookPickupOnce GetOwningPickup()
    {
        BookPickupOnce owner = this;
        Transform parent = transform.parent;
        while (parent != null)
        {
            BookPickupOnce candidate = parent.GetComponent<BookPickupOnce>();
            if (candidate != null) owner = candidate;
            parent = parent.parent;
        }
        return owner;
    }

    private void OnTriggerEnter(Collider other) { TryCollect(other); }

    public void TryCollect(Collider other)
    {
        BookPickupOnce owner = GetOwningPickup();
        if (owner != this)
        {
            owner.TryCollect(other);
            return;
        }
        if (collected || !isActiveAndEnabled || other == null) return;
        PlayerHealth player = other.GetComponentInParent<PlayerHealth>();
        if (player == null || player.IsDead) return;

        BookCollection target = collector;
        if (target == null) target = player.GetComponentInChildren<BookCollection>();
        if (target == null)
        {
            foreach (BookCollection candidate in FindObjectsByType<BookCollection>())
            {
                if (!candidate.isActiveAndEnabled) continue;
                if (target != null)
                {
                    Debug.LogWarning("[Books] Multiple collectors. Assign Collector on " + name, this);
                    return;
                }
                target = candidate;
            }
        }
        if (target == null || !target.isActiveAndEnabled)
        {
            Debug.LogWarning("[Books] No active collector assigned for " + name, this);
            return;
        }

        // Lock before calling anything else, including feedback and UI.
        collected = true;
        if (!target.CollectBook(bookColor, gameObject))
        {
            collected = false;
            return;
        }
        foreach (Collider c in GetComponentsInChildren<Collider>(true)) c.enabled = false;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}

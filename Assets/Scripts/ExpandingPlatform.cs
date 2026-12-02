using UnityEngine;

public class ExpandingPlatform : MonoBehaviour
{
    public float speed = 3;
    public float maxScale = 2;
    public Vector3 originalScale;

    void Start()
    {
        originalScale = this.transform.localScale;
    }
    void FixedUpdate()
    {
        if (maxScale > 0)
        {
            var newScale = Mathf.PingPong(Time.fixedTime * speed, maxScale);
            this.transform.localScale = originalScale + new Vector3(newScale, newScale, newScale);
        }
    }
}

using UnityEngine;

public class MovingPlatform : MonoBehaviour
{
    public float speed = 5; // m/sec
    public float maxHorizontalDistance = 4; // m
    public float verticalSpeed = 3; // m/sec
    public float maxVerticalDistance = 5; // m
    public Vector3 originalPos;
    public bool isXDir;

    void Start()
    {
        originalPos = this.transform.position;
    }
    void FixedUpdate()
    {
        if (maxHorizontalDistance > 0)
        {
            if (isXDir)
            {
                var newX = Mathf.PingPong(Time.fixedTime * speed, maxHorizontalDistance);
                this.transform.position = originalPos + new Vector3(newX, 0, 0);
            }
            if(!isXDir)
            {
                var newZ = Mathf.PingPong(Time.fixedTime * speed, maxHorizontalDistance);
                this.transform.position = originalPos + new Vector3(0, 0, newZ);
            }
        }
        else if (maxVerticalDistance > 0)
        {
            var newY = Mathf.PingPong(Time.fixedTime * verticalSpeed, maxVerticalDistance);
            this.transform.position = originalPos + new Vector3(0, newY, 0);
        }
    }
}

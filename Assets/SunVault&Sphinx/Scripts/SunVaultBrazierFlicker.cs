using UnityEngine;
[RequireComponent(typeof(Light))]
public sealed class SunVaultBrazierFlicker : MonoBehaviour
{
    [Range(0, 0.5f)] public float variation = 0.13f;
    [Range(0.1f, 8f)] public float speed = 2.7f;
    Light source; float original, phase;
    void OnEnable() { source=GetComponent<Light>(); original=source.intensity; phase=Mathf.Abs(transform.position.x*1.73f+transform.position.z*3.17f); }
    void Update() { if(source)source.intensity=original*(1f+variation*(Mathf.PerlinNoise(phase,Time.time*speed)*2f-1f)); }
    void OnDisable() { if(source)source.intensity=original; }
}

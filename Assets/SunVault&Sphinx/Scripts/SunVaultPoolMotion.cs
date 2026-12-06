using UnityEngine;

// A subtle moving pool surface. Uses the native Lit material and its reflection support,
// rather than requiring a separate render-pipeline-specific water shader.
[DisallowMultipleComponent]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class SunVaultPoolMotion : MonoBehaviour
{
    [Tooltip("Maximum height of small ripples in local metres.")]
    [Range(0f, 0.07f)] public float rippleHeight = 0.018f;
    [Range(0f, 3f)] public float rippleSpeed = 0.7f;
    public Vector2 textureFlow = new Vector2(0.033f, 0.021f);
    MeshFilter filter;
    MeshRenderer meshRenderer;
    Mesh original, animated;
    Vector3[] baseline, vertices;
    MaterialPropertyBlock properties;
    Vector4 initialST;
    float elapsed, lastMeshUpdate;

    void OnEnable()
    {
        if (!Application.isPlaying) return;
        filter = GetComponent<MeshFilter>(); meshRenderer = GetComponent<MeshRenderer>();
        original = filter.sharedMesh;
        if (original == null || meshRenderer.sharedMaterial == null) return;
        animated = Instantiate(original); animated.name = original.name + " (Water Instance)"; animated.MarkDynamic();
        filter.sharedMesh = animated; baseline = animated.vertices; vertices = new Vector3[baseline.Length];
        properties = new MaterialPropertyBlock();
        var mat = meshRenderer.sharedMaterial;
        string tex = mat.HasProperty("_BaseMap") ? "_BaseMap" : "_MainTex";
        Vector2 scale = mat.GetTextureScale(tex), offset = mat.GetTextureOffset(tex);
        initialST = new Vector4(scale.x, scale.y, offset.x, offset.y);
        elapsed = 0; lastMeshUpdate = -1;
    }
    void Update()
    {
        if (animated == null || properties == null) return;
        elapsed += Time.deltaTime;
        Vector4 st = initialST; st.z = Mathf.Repeat(st.z + elapsed * textureFlow.x, 1f); st.w = Mathf.Repeat(st.w + elapsed * textureFlow.y, 1f);
        meshRenderer.GetPropertyBlock(properties);
        properties.SetVector("_BaseMap_ST", st); properties.SetVector("_MainTex_ST", st); properties.SetVector("_BumpMap_ST", st);
        meshRenderer.SetPropertyBlock(properties);
        if (elapsed - lastMeshUpdate < 1f / 30f) return;
        lastMeshUpdate = elapsed;
        for (int i = 0; i < vertices.Length; ++i)
        {
            Vector3 p = baseline[i];
            float edge = Mathf.Clamp01((3.99f - Mathf.Abs(p.x)) * 2f) * Mathf.Clamp01((7.59f - Mathf.Abs(p.z)) * 2f);
            float h = Mathf.Sin(p.x * 3.1f + p.z * 1.8f + elapsed * 2.3f * rippleSpeed) * 0.60f;
            h += Mathf.Sin(p.x * -4.6f + p.z * 3.3f - elapsed * 1.7f * rippleSpeed) * 0.40f;
            p.y += rippleHeight * edge * h; vertices[i] = p;
        }
        animated.vertices = vertices;
        animated.RecalculateNormals(); animated.RecalculateTangents(); animated.RecalculateBounds();
    }
    void OnDisable()
    {
        if (animated == null) return;
        if (filter != null) filter.sharedMesh = original;
        if (meshRenderer != null) meshRenderer.SetPropertyBlock(null);
        Destroy(animated); animated = null;
    }
}

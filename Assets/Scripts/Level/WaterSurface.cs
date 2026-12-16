using UnityEngine;

/// <summary>
/// SPRINT OR SHIFT - makes a flooded cell's water look alive: the ripple texture
/// drifts slowly and the surface bobs a few millimetres. Neighbouring cells share
/// the same world-based motion, so the pool reads as one body of water.
/// Setup: on each water surface (the level builder adds it).
/// </summary>
public class WaterSurface : MonoBehaviour
{
    public Vector2 drift = new(0.03f, 0.018f);
    public float bob = 0.006f;

    static readonly int BaseMapST = Shader.PropertyToID("_BaseMap_ST");
    Renderer rend;
    MaterialPropertyBlock block;
    Vector3 start;
    Vector2 tiling;

    void Start()
    {
        rend = GetComponent<Renderer>();
        block = new MaterialPropertyBlock();
        start = transform.position;
        tiling = rend.sharedMaterial.GetTextureScale("_BaseMap");
    }

    void Update()
    {
        // Offset by world position so the pattern lines up across cells.
        Vector2 cellOffset = new Vector2(start.x, start.z) / transform.lossyScale.x * tiling.x;
        Vector2 offset = cellOffset + drift * Time.time;
        block.SetVector(BaseMapST, new Vector4(tiling.x, tiling.y, offset.x, offset.y));
        rend.SetPropertyBlock(block);
        transform.position = start + Vector3.up * Mathf.Sin(Time.time * 0.8f + start.x * 0.3f) * bob;
    }
}

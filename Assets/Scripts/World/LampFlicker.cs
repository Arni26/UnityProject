using UnityEngine;

public class LampFlicker : MonoBehaviour
{
    public Color baseColor = new Color(1f, 0.9f, 0.65f, 0.5f);
    SpriteRenderer sr;
    float phase;

    void Awake() { sr = GetComponent<SpriteRenderer>(); phase = Random.Range(0f, 100f); }

    void Update()
    {
        if (sr == null) return;
        float n = Mathf.PerlinNoise(Time.time * 6.5f, phase);
        float drop = n < 0.22f ? 0.28f : 1f;
        float k = (0.72f + n * 0.35f) * drop;
        sr.color = new Color(baseColor.r, baseColor.g, baseColor.b, baseColor.a * k);
    }
}

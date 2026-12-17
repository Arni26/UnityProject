using UnityEngine;

public class Corpse : MonoBehaviour
{
    public Sprite[] fallFrames, deadFrames;
    public bool flipX, tiltOnDead;
    public Color tint = Color.white;
    SpriteRenderer sr;
    float t;
    const float FallDur = 0.38f;
    bool settled;

    void Awake() { sr = GetComponent<SpriteRenderer>(); }

    void Update()
    {
        if (settled || sr == null) return;
        t += Time.deltaTime;
        float targetAng = tiltOnDead ? (flipX ? -82f : 82f) : 0f;
        if (t < FallDur)
        {
            if (fallFrames != null && fallFrames.Length > 0)
            {
                int idx = Mathf.Min(fallFrames.Length - 1, Mathf.FloorToInt((t / FallDur) * fallFrames.Length));
                sr.sprite = fallFrames[idx];
            }
            if (tiltOnDead)
                transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, targetAng, t / FallDur));
            sr.flipX = flipX;
            sr.color = tint;
        }
        else
        {
            settled = true;
            if (deadFrames != null && deadFrames.Length > 0)
                sr.sprite = deadFrames[Random.Range(0, deadFrames.Length)];
            if (tiltOnDead) transform.rotation = Quaternion.Euler(0f, 0f, targetAng);
            sr.flipX = flipX;
            sr.color = tint * 0.9f;
            sr.sortingOrder = -120;
        }
    }
}

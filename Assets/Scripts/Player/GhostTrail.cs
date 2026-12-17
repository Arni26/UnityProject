using UnityEngine;

public class GhostTrail : MonoBehaviour
{
    SpriteRenderer sr;
    Color col;
    float life = 0.22f, maxLife = 0.22f;

    public static void Spawn(Sprite spr, bool flipX, Vector3 pos, Vector3 scale, int sortOrder)
    {
        var g = new GameObject("ghost");
        g.transform.position = pos;
        g.transform.localScale = scale;
        var gt = g.AddComponent<GhostTrail>();
        gt.sr = g.AddComponent<SpriteRenderer>();
        gt.sr.sprite = spr;
        gt.sr.flipX = flipX;
        gt.sr.sortingOrder = sortOrder - 1;
        gt.col = new Color(0.45f, 0.85f, 1f, 0.55f);
        gt.sr.color = gt.col;
    }

    void Update()
    {
        life -= Time.deltaTime;
        if (life <= 0f) { Destroy(gameObject); return; }
        sr.color = new Color(col.r, col.g, col.b, col.a * (life / maxLife));
    }
}

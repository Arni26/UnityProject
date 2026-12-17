using UnityEngine;

public class Bullet : MonoBehaviour
{
    public Vector2 dir;
    public float dmg;
    public float life = 0.6f;
    public float speed = 26f;
    public float radius = 0.12f;

    void Update()
    {
        Vector2 pos = transform.position;
        float step = speed * Time.deltaTime;

        float wallDistance = float.MaxValue;
        Vector2 wallPoint = Vector2.zero;
        int mask = ~((1 << Game.LEnemy) | (1 << Game.LHitbox) | (1 << 2));
        foreach (RaycastHit2D hit in Physics2D.CircleCastAll(pos, radius, dir, step, mask))
        {
            if (hit.collider.isTrigger) continue;
            if (hit.collider.GetComponent<Player>() != null) continue;
            if (hit.distance < wallDistance)
            {
                wallDistance = hit.distance;
                wallPoint = hit.point;
            }
        }

        Zombie target = null;
        float zombieDistance = float.MaxValue;
        Ray ray = new Ray(new Vector3(pos.x, pos.y, 0f), new Vector3(dir.x, dir.y, 0f));
        foreach (Zombie z in Zombie.Active)
        {
            if (z == null) continue;
            Bounds b = z.HitBounds();
            b.center = new Vector3(b.center.x, b.center.y, 0f);
            b.size = new Vector3(b.size.x + radius * 2f, b.size.y + radius * 2f, 1f);

            float distance;
            if (b.IntersectRay(ray, out distance) && distance <= step && distance < zombieDistance)
            {
                zombieDistance = distance;
                target = z;
            }
        }

        if (target != null && zombieDistance <= wallDistance)
        {
            target.Hurt(dmg, dir * 4.5f);
            Destroy(gameObject);
            return;
        }
        if (wallDistance <= step)
        {
            Player.Flash(wallPoint, 0.32f, new Color(1f, 0.85f, 0.45f, 0.7f), 0.06f);
            Destroy(gameObject);
            return;
        }

        transform.position += (Vector3)(dir * step);
        life -= Time.deltaTime;
        if (life <= 0f) Destroy(gameObject);
    }
}

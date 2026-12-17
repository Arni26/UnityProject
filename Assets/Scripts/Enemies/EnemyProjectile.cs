using UnityEngine;

public class EnemyProjectile : MonoBehaviour
{
    public Vector2 direction;
    public float speed = 6f;
    public float damage = 10f;
    public float lifeTime = 2.5f;
    public bool spin;
    public Color splashColor = Color.green;

    public static void Spawn(string sprite, Vector2 position, Vector2 direction, float speed, float damage, bool spin, Color splashColor)
    {
        GameObject obj = new GameObject("enemy_projectile");
        obj.transform.position = position;
        SpriteRenderer sr = obj.AddComponent<SpriteRenderer>();
        sr.sprite = Sprites.Get(sprite);
        sr.sortingOrder = 2100;

        EnemyProjectile p = obj.AddComponent<EnemyProjectile>();
        p.direction = direction.normalized;
        p.speed = speed;
        p.damage = damage;
        p.spin = spin;
        p.splashColor = splashColor;
    }

    void Update()
    {
        Game game = Game.I;
        if (game == null || game.state != GState.Play) return;

        float step = speed * Time.deltaTime;
        int mask = ~((1 << Game.LEnemy) | (1 << 2));
        RaycastHit2D hit = Physics2D.Raycast(transform.position, direction, step, mask);

        if (hit.collider != null)
        {
            Player player = hit.collider.GetComponent<Player>();
            if (player != null) player.Hurt(damage);
            Explode(hit.point);
            return;
        }

        transform.position += (Vector3)(direction * step);
        if (spin) transform.Rotate(0f, 0f, 540f * Time.deltaTime);

        lifeTime -= Time.deltaTime;
        if (lifeTime <= 0f) Explode(transform.position);
    }

    void Explode(Vector2 point)
    {
        Player.Flash(point, 0.6f, splashColor, 0.2f);
        Sfx.PlayAt("splat", point, 0.6f);
        Destroy(gameObject);
    }
}

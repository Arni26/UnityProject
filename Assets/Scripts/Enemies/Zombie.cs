using System.Collections.Generic;
using UnityEngine;

public class Zombie : MonoBehaviour
{
    public static readonly List<Zombie> Active = new List<Zombie>();

    public string id;
    public ZombieType type;
    public ZombieStats stats;
    public AnimSet set;
    public bool faceLeft;

    float health;
    float sight = 6f;

    Rigidbody2D rb;
    Transform gfx;
    SpriteRenderer sr;
    BoxCollider2D hitbox;

    bool aggro;
    bool attacking;
    float attackStart;
    float windup;
    float lostTime;
    float nextAttack;
    float flashTime;
    float wanderTime;
    float nextGroan;
    float animPhase;
    float strafeSign = 1f;
    Vector2 wanderDir;
    Vector2 knockback;
    Vector2 moveVelocity;

    void OnEnable() { Active.Add(this); }
    void OnDisable() { Active.Remove(this); }

    public void Setup(ZombieType zombieType, string zombieId, float sightRange)
    {
        type = zombieType;
        id = zombieId;
        sight = sightRange;
        stats = ZombieStats.Get(type);
        health = stats.health;
        gameObject.layer = Game.LEnemy;

        GameObject shadow = new GameObject("shadow");
        shadow.transform.SetParent(transform, false);
        shadow.transform.localPosition = new Vector3(0f, -0.32f, 0f);
        shadow.transform.localScale = new Vector3(0.7f, 0.7f, 1f) * stats.scale;
        SpriteRenderer shadowRenderer = shadow.AddComponent<SpriteRenderer>();
        shadowRenderer.sprite = Sprites.Get("shadow");
        shadowRenderer.sortingOrder = -100;

        gfx = new GameObject("gfx").transform;
        gfx.SetParent(transform, false);
        gfx.localPosition = new Vector3(0f, -0.32f, 0f);
        sr = gfx.gameObject.AddComponent<SpriteRenderer>();

        float spriteScale = 1f;
        if (Sheets.ZSets != null && Sheets.ZSets.Length > 0)
        {
            set = Sheets.ZSets[stats.spriteSet % Sheets.ZSets.Length];
            sr.sprite = set.idle[0];
            spriteScale = set.scale;
        }
        else
        {
            sr.sprite = Sprites.Get("zombie");
        }
        gfx.localScale = Vector3.one * spriteScale * stats.scale;

        rb = gameObject.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.mass = type == ZombieType.Brute ? 6f : 1f;

        CircleCollider2D body = gameObject.AddComponent<CircleCollider2D>();
        body.radius = stats.bodyRadius;

        CreateHitbox();

        animPhase = Random.value * 4f;
        wanderTime = Random.Range(0f, 2f);
        nextGroan = Time.time + Random.Range(2f, 8f);
        strafeSign = Random.value < 0.5f ? -1f : 1f;
    }

    static readonly Dictionary<Sprite, Rect> bodyRects = new Dictionary<Sprite, Rect>();

    void CreateHitbox()
    {
        GameObject box = new GameObject("hitbox");
        box.layer = Game.LHitbox;
        box.transform.SetParent(transform, false);
        hitbox = box.AddComponent<BoxCollider2D>();
        hitbox.isTrigger = true;
        UpdateHitbox();
    }

    void UpdateHitbox()
    {
        if (hitbox == null || sr.sprite == null) return;

        Rect body = BodyRect(sr.sprite);
        float scale = gfx.localScale.x;

        float centerX = body.center.x * scale;
        if (sr.flipX) centerX = -centerX;
        float centerY = gfx.localPosition.y + body.center.y * scale;

        hitbox.offset = new Vector2(centerX, centerY);
        hitbox.size = new Vector2(body.width * scale + 0.1f, body.height * scale + 0.1f);
    }

    static Rect BodyRect(Sprite sprite)
    {
        Rect cached;
        if (bodyRects.TryGetValue(sprite, out cached)) return cached;

        Rect result = new Rect(sprite.bounds.min.x * 0.6f, sprite.bounds.min.y, sprite.bounds.size.x * 0.6f, sprite.bounds.size.y);
        if (sprite.texture.isReadable) result = OpaqueRect(sprite);

        bodyRects[sprite] = result;
        return result;
    }

    static Rect OpaqueRect(Sprite sprite)
    {
        Rect r = sprite.rect;
        int w = (int)r.width;
        int h = (int)r.height;
        Color32[] pixels = sprite.texture.GetPixels32();
        int texW = sprite.texture.width;

        int[] columns = new int[w];
        int[] rows = new int[h];
        int maxColumn = 0;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                Color32 c = pixels[((int)r.y + y) * texW + (int)r.x + x];
                if (c.a < 100) continue;
                columns[x]++;
                rows[y]++;
            }
        }
        for (int x = 0; x < w; x++) maxColumn = Mathf.Max(maxColumn, columns[x]);

        int left = 0;
        int right = w - 1;
        int limit = Mathf.Max(1, maxColumn / 5);
        while (left < right && columns[left] < limit) left++;
        while (right > left && columns[right] < limit) right--;

        int bottom = 0;
        int top = h - 1;
        while (bottom < top && rows[bottom] == 0) bottom++;
        while (top > bottom && rows[top] == 0) top--;

        float ppu = sprite.pixelsPerUnit;
        Vector2 pivot = sprite.pivot;
        float minX = (left - pivot.x) / ppu;
        float maxX = (right + 1 - pivot.x) / ppu;
        float minY = (bottom - pivot.y) / ppu;
        float maxY = (top + 1 - pivot.y) / ppu;
        return Rect.MinMaxRect(minX, minY, maxX, maxY);
    }

    public Bounds HitBounds()
    {
        Vector3 center = transform.position + (Vector3)hitbox.offset;
        center.z = 0f;
        return new Bounds(center, new Vector3(hitbox.size.x, hitbox.size.y, 1f));
    }

    public bool ContainsPoint(Vector2 point)
    {
        if (hitbox == null) return false;
        Bounds b = HitBounds();
        return point.x >= b.min.x && point.x <= b.max.x && point.y >= b.min.y && point.y <= b.max.y;
    }

    public static List<Zombie> InCircle(Vector2 center, float radius)
    {
        List<Zombie> result = new List<Zombie>();
        foreach (Zombie z in Active)
        {
            if (z == null || z.hitbox == null) continue;
            Bounds b = z.HitBounds();
            Vector2 closest = new Vector2(Mathf.Clamp(center.x, b.min.x, b.max.x), Mathf.Clamp(center.y, b.min.y, b.max.y));
            if (Vector2.Distance(closest, center) <= radius) result.Add(z);
        }
        return result;
    }

    public void Hurt(float damage, Vector2 push)
    {
        health -= damage;
        aggro = true;
        lostTime = Time.time + 8f;
        flashTime = 0.22f;
        if (type == ZombieType.Brute) push *= 0.3f;
        knockback += push;
        Sfx.PlayHit();
        Player.Flash((Vector2)transform.position + Random.insideUnitCircle * 0.2f, 0.45f, new Color(0.85f, 0.08f, 0.08f, 0.85f), 0.14f);

        if (health <= 0f)
        {
            Sfx.PlayAt("zdeath", transform.position, 0.8f);
            Game.I.OnZombieDeath(this);
            Destroy(gameObject);
        }
    }

    void Update()
    {
        Game game = Game.I;
        UpdateColor(game);
        sr.sortingOrder = DepthSort.Order(transform.position.y - 0.32f);

        if (game.state != GState.Play)
        {
            moveVelocity = Vector2.zero;
            return;
        }

        Vector2 myPos = transform.position;
        Vector2 playerPos = game.player.transform.position;
        float distance = Vector2.Distance(myPos, playerPos);
        bool canSee = !Physics2D.Linecast(myPos, playerPos, 1 << Game.LWall);

        if (distance < sight && canSee)
        {
            aggro = true;
            lostTime = Time.time + 6f;
        }
        if (aggro && Time.time > lostTime) aggro = false;

        if (aggro && distance < 10f && Time.time > nextGroan)
        {
            nextGroan = Time.time + Random.Range(4f, 9f);
            Sfx.PlayAt("groan", myPos, 0.5f);
        }

        Vector2 move;
        float speed = stats.speed;

        if (attacking)
        {
            UpdateAttack(game, distance, playerPos);
            move = Vector2.zero;
        }
        else if (!aggro)
        {
            move = Wander();
            speed = stats.speed * 0.35f;
        }
        else if (stats.ranged)
        {
            move = RangedMove(game, myPos, playerPos, distance, canSee);
        }
        else
        {
            move = MeleeMove(game, myPos, playerPos, distance, canSee);
        }

        if (aggro && !attacking && Time.time > nextAttack) TryAttack(distance, canSee);

        knockback = Vector2.Lerp(knockback, Vector2.zero, 8f * Time.deltaTime);
        moveVelocity = move * speed + Separation(myPos) + knockback;

        if (aggro || move.sqrMagnitude < 0.01f) faceLeft = playerPos.x < myPos.x;
        else faceLeft = move.x < 0f;

        UpdateAnim(move);
    }

    void FixedUpdate()
    {
        if (rb != null) rb.linearVelocity = moveVelocity;
    }

    Vector2 Wander()
    {
        if (Time.time > wanderTime)
        {
            wanderTime = Time.time + Random.Range(1.5f, 3.5f);
            if (Random.value < 0.4f) wanderDir = Vector2.zero;
            else wanderDir = Random.insideUnitCircle.normalized;
        }
        return wanderDir;
    }

    Vector2 MeleeMove(Game game, Vector2 myPos, Vector2 playerPos, float distance, bool canSee)
    {
        if (distance < 2.2f && canSee) return (playerPos - myPos).normalized;
        Vector2 next;
        if (game.NextStep(myPos, out next)) return (next - myPos).normalized;
        return Vector2.zero;
    }

    Vector2 RangedMove(Game game, Vector2 myPos, Vector2 playerPos, float distance, bool canSee)
    {
        Vector2 toPlayer = (playerPos - myPos).normalized;

        if (!canSee || distance > stats.attackRange - 0.5f)
        {
            Vector2 next;
            if (game.NextStep(myPos, out next)) return (next - myPos).normalized;
            return toPlayer;
        }

        if (distance < 2.6f) return -toPlayer;

        Vector2 side = new Vector2(-toPlayer.y, toPlayer.x) * strafeSign;
        if (Random.value < 0.005f) strafeSign = -strafeSign;
        return side * 0.4f;
    }

    Vector2 Separation(Vector2 myPos)
    {
        Vector2 result = Vector2.zero;
        foreach (Zombie other in Active)
        {
            if (other == null || other == this) continue;
            Vector2 diff = myPos - (Vector2)other.transform.position;
            float dist = diff.magnitude;
            float minDist = 0.65f * Mathf.Max(stats.scale, other.stats != null ? other.stats.scale : 1f);
            if (dist > 0.001f && dist < minDist)
                result += diff / dist * ((minDist - dist) / minDist * 1.8f);
        }
        return result;
    }

    void TryAttack(float distance, bool canSee)
    {
        bool closeEnough = distance < stats.attackRange;
        if (stats.ranged)
        {
            closeEnough = canSee && distance < stats.attackRange;
            if (distance < 1.1f) closeEnough = true;
        }
        if (!closeEnough) return;

        attacking = true;
        attackStart = Time.time;
        windup = stats.ranged && distance >= 1.1f ? 0.45f : 0.25f;
        if (type == ZombieType.Brute) windup = 0.4f;
    }

    void UpdateAttack(Game game, float distance, Vector2 playerPos)
    {
        if (Time.time < attackStart + windup) return;

        attacking = false;
        nextAttack = Time.time + stats.attackCooldown;
        float damage = stats.damage * game.EnemyDamageMultiplier();

        if (!stats.ranged || distance < 1.1f)
        {
            float meleeDamage = stats.ranged ? 5f * game.EnemyDamageMultiplier() : damage;
            if (distance < stats.attackRange + 0.25f || (stats.ranged && distance < 1.35f))
                game.player.Hurt(meleeDamage);
            return;
        }

        Vector2 mouth = (Vector2)transform.position + new Vector2(0f, 0.35f * stats.scale);
        if (type == ZombieType.Spitter)
        {
            Vector2 dir = playerPos - mouth;
            EnemyProjectile.Spawn("spit", mouth, dir, 6.5f, damage, false, new Color(0.5f, 1f, 0.3f, 0.8f));
            Sfx.PlayAt("spit", mouth, 0.8f);
        }
        else
        {
            float flyTime = distance / 8f;
            Vector2 target = playerPos + game.player.rb.linearVelocity * flyTime * 0.5f;
            EnemyProjectile.Spawn("brick", mouth, target - mouth, 8f, damage, true, new Color(0.8f, 0.6f, 0.45f, 0.8f));
            Sfx.PlayAt("throw", mouth, 0.8f);
        }
    }

    void UpdateColor(Game game)
    {
        Color baseColor = game.def.tint * stats.tint;
        baseColor.a = 1f;

        if (flashTime > 0f)
        {
            flashTime -= Time.deltaTime;
            sr.color = Color.Lerp(baseColor, Color.red, 0.8f);
        }
        else if (attacking)
        {
            float blink = Mathf.PingPong(Time.time * 10f, 1f);
            sr.color = Color.Lerp(baseColor, new Color(1f, 1f, 0.6f), blink * 0.6f);
        }
        else
        {
            sr.color = baseColor;
        }
    }

    void UpdateAnim(Vector2 move)
    {
        sr.flipX = faceLeft;
        if (set == null)
        {
            UpdateHitbox();
            return;
        }

        float baseScale = set.scale * stats.scale;
        Sprite[] clip;
        float rate;

        if (flashTime > 0f && set.hurt != null)
        {
            clip = set.hurt;
            rate = 8f;
            gfx.localRotation = Quaternion.Euler(0f, 0f, faceLeft ? -14f : 14f);
            gfx.localScale = Vector3.one * baseScale;
        }
        else if (attacking && set.attack != null)
        {
            clip = set.attack;
            rate = 8f;
            gfx.localRotation = Quaternion.Euler(0f, 0f, faceLeft ? 12f : -12f);
            gfx.localScale = Vector3.one * baseScale * 1.07f;
        }
        else
        {
            gfx.localRotation = Quaternion.identity;
            gfx.localScale = Vector3.one * baseScale;
            if (move.sqrMagnitude > 0.01f)
            {
                bool running = aggro && set.run != null && set.run.Length > 0;
                clip = running ? set.run : set.walk;
                rate = aggro ? 7f : 4.5f;
                if (type == ZombieType.Runner) rate = 10f;
            }
            else
            {
                clip = set.idle != null ? set.idle : set.walk;
                rate = 2f;
            }
        }

        if (clip != null && clip.Length > 0)
            sr.sprite = clip[(int)(Time.time * rate + animPhase) % clip.Length];
        UpdateHitbox();
    }
}

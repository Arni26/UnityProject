using System.Collections;
using UnityEngine;

public class Player : MonoBehaviour
{
    public static readonly string[] WNames = { "Дубинка", "Пистолет", "Дробовик", "Автомат" };
    static readonly float[] Cd = { 0.42f, 0.32f, 0.85f, 0.10f };

    public Rigidbody2D rb;
    public Vector2 aim = Vector2.right;

    Transform gfx, flashlight;
    SpriteRenderer sr, flashSr;
    Vector2 moveInput, dashDir;
    bool running, faceLeft;
    float nextAtk, nextGren, nextDash, dashUntil, invUntil, stepT, walkAnimT, ghostT;

    AnimClip clipKind;
    float clipStart = -10f, clipDur;

    void Awake()
    {
        var sh = new GameObject("shadow");
        sh.transform.SetParent(transform, false);
        sh.transform.localPosition = new Vector3(0, -0.32f, 0);
        sh.transform.localScale = new Vector3(0.72f, 0.72f, 1f);
        var ssr = sh.AddComponent<SpriteRenderer>();
        ssr.sprite = Sprites.Get("shadow");
        ssr.sortingOrder = -100;

        flashlight = new GameObject("flashlight").transform;
        flashlight.SetParent(transform, false);
        flashlight.localPosition = new Vector3(0, -0.05f, 0);
        flashSr = flashlight.gameObject.AddComponent<SpriteRenderer>();
        flashSr.sprite = Sprites.Get("cone");
        flashSr.sortingOrder = -85;
        flashSr.color = new Color(1f, 0.95f, 0.8f, 0.85f);

        gfx = new GameObject("gfx").transform;
        gfx.SetParent(transform, false);
        gfx.localPosition = new Vector3(0, -0.32f, 0);
        sr = gfx.gameObject.AddComponent<SpriteRenderer>();
        var set = Sheets.PlayerForWeapon(0);
        if (set != null) { sr.sprite = set.idle[0]; gfx.localScale = Vector3.one * set.scale; }
        else sr.sprite = Sprites.Get("player");

        rb = gameObject.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.mass = 2f;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        var cc = gameObject.AddComponent<CircleCollider2D>();
        cc.radius = 0.28f;
    }

    public void PlayClip(AnimClip clip, float dur)
    {
        clipKind = clip;
        clipStart = Time.time;
        clipDur = dur;
    }

    public void Hurt(float d)
    {
        var g = Game.I;
        if (g.state != GState.Play || Time.time < invUntil || Time.time < dashUntil) return;
        if (g.armor) d *= 0.5f;
        g.hp -= d;
        g.hurtFlash = 0.35f;
        invUntil = Time.time + 0.25f;
        PlayClip(AnimClip.Hurt, 0.28f);
        Sfx.PlayBite();
        Sfx.PlayHurt();
        g.Shake(0.14f);
        if (g.hp <= 0f) g.Die();
    }

    void Update()
    {
        var g = Game.I;
        sr.sortingOrder = DepthSort.Order(transform.position.y - 0.32f);
        sr.color = g.def != null ? g.def.tint : Color.white;
        if (flashSr != null) flashSr.enabled = g.state == GState.Play || g.state == GState.Dead;

        if (g.state != GState.Play)
        {
            moveInput = Vector2.zero;
            running = false;
            g.prompt = "";
            UpdateAnim(Vector2.zero);
            return;
        }

        float hx = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                 - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
        float hy = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                 - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
        if (hx == 0f) hx = Input.GetAxisRaw("Horizontal");
        if (hy == 0f) hy = Input.GetAxisRaw("Vertical");

        moveInput = new Vector2(hx, hy);
        if (moveInput.sqrMagnitude > 1f) moveInput.Normalize();

        Vector3 m = g.cam.ScreenToWorldPoint(Input.mousePosition);
        Vector2 toM = (Vector2)m - (Vector2)transform.position;
        if (toM.sqrMagnitude > 0.01f) aim = toM.normalized;

        if (flashlight != null)
            flashlight.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);

        if (Mathf.Abs(aim.x) > 0.08f) faceLeft = aim.x < 0f;
        else if (Mathf.Abs(moveInput.x) > 0.05f) faceLeft = moveInput.x < 0f;

        bool shiftDown = Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift);
        bool shiftHeld = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        running = !g.dash && shiftHeld && moveInput.sqrMagnitude > 0.01f;

        if (g.dash && shiftDown && Time.time > nextDash && moveInput.sqrMagnitude > 0.01f)
        {
            dashUntil = Time.time + 0.16f;
            nextDash = Time.time + 1.1f;
            dashDir = moveInput;
            ghostT = 0f;
            Sfx.PlayBat();
        }

        if (Time.time < dashUntil)
        {
            ghostT -= Time.deltaTime;
            if (ghostT <= 0f)
            {
                ghostT = 0.035f;
                GhostTrail.Spawn(sr.sprite, sr.flipX, gfx.position, gfx.localScale, sr.sortingOrder);
            }
        }

        UpdateAnim(moveInput);

        if (moveInput.sqrMagnitude > 0.01f && Time.time >= dashUntil)
        {
            stepT -= Time.deltaTime;
            if (stepT <= 0f)
            {
                stepT = running ? 0.22f : 0.30f;
                Sfx.PlayStep();
                Flash((Vector2)transform.position + new Vector2(Random.Range(-0.12f, 0.12f), -0.30f),
                    0.22f, new Color(0.85f, 0.8f, 0.7f, 0.35f), 0.25f);
            }
        }
        else stepT = 0.05f;

        for (int i = 0; i < 4; i++)
            if (Input.GetKeyDown(KeyCode.Alpha1 + i) && g.hasW[i]) g.cur = i;
        float sc = Input.mouseScrollDelta.y;
        if (sc != 0f)
        {
            int n = g.cur;
            for (int k = 0; k < 4; k++)
            {
                n = (n + (sc > 0f ? 1 : 3)) % 4;
                if (g.hasW[n]) { g.cur = n; break; }
            }
        }

        if ((Input.GetMouseButtonDown(1) || Input.GetKeyDown(KeyCode.F)) && Time.time > nextAtk) MeleeSwing(transform.position);
        bool fire = g.cur == 3 ? Input.GetMouseButton(0) : Input.GetMouseButtonDown(0);
        if (GUIUtility.hotControl != 0) fire = false;
        if (fire && Time.time > nextAtk) Attack();
        if (Input.GetKeyDown(KeyCode.G)) Grenade();
        if (Input.GetKeyDown(KeyCode.H)) g.UseMedkit();

        Interactable best = null;
        float bd = float.MaxValue;
        foreach (var it in g.inters)
        {
            if (it == null) continue;
            float d = Vector2.Distance(it.transform.position, transform.position);
            if (d < it.range && d < bd) { bd = d; best = it; }
        }
        g.prompt = best != null ? "E — " + best.prompt : "";
        if (best != null && Input.GetKeyDown(KeyCode.E) && best.use != null) best.use();
    }

    void FixedUpdate()
    {
        if (rb == null) return;
        var g = Game.I;
        if (g == null || g.state != GState.Play) { rb.linearVelocity = Vector2.zero; return; }
        if (Time.time < dashUntil) { rb.linearVelocity = dashDir * 12f; return; }
        float spd = running ? 4.9f : 3.8f;
        rb.linearVelocity = Vector2.MoveTowards(rb.linearVelocity, moveInput * spd, 34f * Time.fixedDeltaTime);
    }

    void UpdateAnim(Vector2 mv)
    {
        var set = Sheets.PlayerForWeapon(Game.I != null ? Game.I.cur : 0);
        sr.flipX = faceLeft;
        if (set == null) return;

        float bob = 1f;
        Sprite spr = null;

        if (Time.time < clipStart + clipDur)
        {
            Sprite[] arr = null;
            switch (clipKind)
            {
                case AnimClip.Pickup: arr = set.pickup; break;
                case AnimClip.Attack: arr = set.attack; break;
                case AnimClip.Shoot: arr = set.shoot; break;
                case AnimClip.Victory: arr = set.victory; break;
                case AnimClip.Hurt: arr = set.hurt; break;
                case AnimClip.Fall: arr = set.fall; break;
                case AnimClip.Dead: arr = set.dead; break;
            }
            if (arr != null && arr.Length > 0)
            {
                float u = Mathf.Clamp01((Time.time - clipStart) / Mathf.Max(0.01f, clipDur));
                int idx = Mathf.Min(arr.Length - 1, (int)(u * arr.Length));
                spr = arr[idx];
            }
        }
        else if (mv.sqrMagnitude > 0.01f)
        {
            walkAnimT += Time.deltaTime * (running ? 13f : 9.5f);
            var walkArr = (running && set.run != null && set.run.Length > 0) ? set.run : set.walk;
            if (walkArr != null && walkArr.Length > 0) spr = walkArr[(int)walkAnimT % walkArr.Length];
        }
        else
        {
            walkAnimT = 0f;
            var idleArr = set.idle ?? set.walk;
            if (idleArr != null && idleArr.Length > 0) spr = idleArr[(int)(Time.time * 2.5f) % idleArr.Length];
            bob = 1f + Mathf.Sin(Time.time * 3.2f) * 0.025f;
        }

        if (spr != null) sr.sprite = spr;
        gfx.localScale = new Vector3(set.scale, set.scale * bob, 1f);
    }

    void MeleeSwing(Vector2 p)
    {
        nextAtk = Time.time + Cd[0];
        PlayClip(AnimClip.Attack, 0.38f);
        Sfx.PlayBat();

        var slash = new GameObject("slash");
        slash.transform.position = p + aim * 0.42f;
        slash.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);
        var ssr = slash.AddComponent<SpriteRenderer>();
        ssr.sprite = Sprites.Get("slash");
        ssr.sortingOrder = sr.sortingOrder + 2;
        Destroy(slash, 0.12f);

        bool landed = false;
        foreach (Zombie z in Zombie.InCircle(p + aim * 0.65f, 0.9f))
        {
            Vector2 toZombie = (Vector2)z.HitBounds().center - p;
            if (toZombie.magnitude < 0.6f || Vector2.Angle(aim, toZombie) < 80f)
            {
                z.Hurt(1.6f, aim * 6.5f);
                landed = true;
            }
        }
        if (landed) Game.I.Shake(0.08f);
    }

    void Attack()
    {
        var g = Game.I;
        int w = g.cur;
        Vector2 p = transform.position;

        if (w == 0) { MeleeSwing(p); return; }

        int cost = w == 2 ? 2 : 1;
        if (g.ammo < cost)
        {
            if (w == 2 && g.ammo >= 1 && g.hasW[1])
            {
                g.cur = 1; w = 1; cost = 1;
                g.Msg("Мало патронов для дробовика — переключено на пистолет!", 2f);
            }
            else
            {
                g.cur = 0;
                g.Msg("Патроны закончились — переключено на дубинку (рукопашка)!", 2.5f);
                MeleeSwing(p);
                return;
            }
        }

        nextAtk = Time.time + Cd[w];
        g.ammo -= cost;
        PlayClip(AnimClip.Shoot, 0.18f);
        Sfx.PlayShot(w);
        g.Shake(w == 2 ? 0.16f : 0.06f);

        int n = w == 2 ? 6 : 1;
        float spread = w == 2 ? 16f : (w == 3 ? 6f : 1.5f);
        float dmg = w == 1 ? 2.2f : 1.25f;
        for (int i = 0; i < n; i++)
        {
            float a = Random.Range(-spread, spread);
            Vector2 dir = Quaternion.Euler(0f, 0f, a) * aim;
            var b = new GameObject("bullet");
            b.transform.position = p + aim * 0.45f;
            b.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            b.transform.localScale = new Vector3(2.5f, 1f, 1f);
            var s = b.AddComponent<SpriteRenderer>();
            s.sprite = Sprites.Get("dot");
            s.sortingOrder = 2100;
            var bl = b.AddComponent<Bullet>();
            bl.dir = dir;
            bl.dmg = dmg;
        }
        Flash(p + aim * 0.55f, 0.7f, new Color(1f, 0.9f, 0.5f, 0.85f), 0.05f);

        if (g.ammo <= 0)
        {
            g.cur = 0;
            g.Msg("Патроны закончились — в руках снова дубинка!", 2.5f);
        }
    }

    void Grenade()
    {
        var g = Game.I;
        if (g.grenades <= 0 || Time.time < nextGren) return;
        g.grenades--;
        nextGren = Time.time + 1f;
        Vector3 m = g.cam.ScreenToWorldPoint(Input.mousePosition);
        Vector2 p = transform.position;
        float dist = Mathf.Min(6.5f, Vector2.Distance(m, p));
        var hit = Physics2D.Raycast(p, aim, dist, 1 << Game.LWall);
        if (hit.collider != null) dist = Mathf.Max(0.5f, hit.distance - 0.4f);
        g.StartCoroutine(Boom(p + aim * dist));
    }

    IEnumerator Boom(Vector2 at)
    {
        Flash(at, 0.5f, Color.green, 0.9f);
        yield return new WaitForSeconds(0.9f);
        Sfx.PlayBoom();
        Game.I.Shake(0.32f);
        Flash(at, 5.4f, new Color(1f, 0.6f, 0.1f, 0.85f), 0.25f);
        foreach (Zombie z in Zombie.InCircle(at, 2.7f))
            z.Hurt(8.5f, ((Vector2)z.transform.position - at).normalized * 8.5f);
        if (Vector2.Distance(at, transform.position) < 1.8f) { invUntil = 0f; Hurt(25f); }
    }

    public static GameObject Flash(Vector2 pos, float scale, Color col, float life)
    {
        var f = new GameObject("fx");
        f.transform.position = pos;
        f.transform.localScale = Vector3.one * scale;
        var s = f.AddComponent<SpriteRenderer>();
        s.sprite = Sprites.Get("blob");
        s.color = col;
        s.sortingOrder = 2200;
        Destroy(f, life);
        return f;
    }
}

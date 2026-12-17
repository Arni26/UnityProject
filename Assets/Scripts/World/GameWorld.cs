using System;
using System.Collections.Generic;
using UnityEngine;

public partial class Game
{
    Vector2 P(int c, int r) => new Vector2(c, def.H - 1 - r);
    char At(int c, int r) => (c < 0 || r < 0 || c >= def.W || r >= def.H) ? ' ' : def.map[r][c];

    GameObject Spawn(string spr, Vector2 pos, int order, bool solid = false, Color? col = null)
    {
        var g = new GameObject(spr);
        g.transform.SetParent(root);
        g.transform.position = pos;
        var sr = g.AddComponent<SpriteRenderer>();
        sr.sprite = Sprites.Get(spr);
        sr.sortingOrder = order;
        sr.color = col ?? def.tint;
        if (solid) { var bc = g.AddComponent<BoxCollider2D>(); bc.size = new Vector2(0.86f, 0.86f); }
        return g;
    }

    Interactable Inter(GameObject g, string pr, Action use)
    {
        var it = g.AddComponent<Interactable>();
        it.prompt = pr;
        it.use = use;
        inters.Add(it);
        return it;
    }

    PState GetPS(AreaDef a)
    {
        if (pst.TryGetValue(a.key, out var s)) return s;
        s = new PState();

        if (a.needSafe)
        {
            s.safeTargets = new[] { rng.Next(4, 19), rng.Next(22, 39), rng.Next(41, 57) };
        }
        if (a.needWord)
        {
            var spec = a.wordGroup == "final" ? FinalWord : PfWords[rng.Next(PfWords.Length)];
            s.wordAnswer = spec.answer;
            s.wordAccepts = spec.accepts;
            s.wordClues = spec.clues;
        }
        if (a.seqLen > 0)
        {
            s.seq = new int[a.seqLen];
            for (int i = 0; i < a.seqLen; i++) s.seq[i] = rng.Next(0, 4);
        }
        pst[a.key] = s;
        return s;
    }

    Vector2 FindSpawn(string from)
    {
        for (int r = 0; r < def.H; r++) for (int c = 0; c < def.W; c++)
            {
                char ch = At(c, r);
                bool match = from == null ? ch == 'P' : (def.portals.TryGetValue(ch, out var t) && t == from);
                if (!match) continue;
                if (from == null) return P(c, r);
                int[] dx = { 0, 0, 1, -1 }, dy = { 1, -1, 0, 0 };
                for (int k = 0; k < 4; k++)
                {
                    char n = At(c + dx[k], r + dy[k]);
                    if (n != ' ' && !def.portals.ContainsKey(n) && Areas.SolidChars.IndexOf(n) < 0)
                        return P(c + dx[k], r + dy[k]);
                }
            }
        return new Vector2(def.W * 0.5f, def.H * 0.5f);
    }

    int WallVariant(int c, int r)
    {
        bool nearPortal = def.portals.ContainsKey(At(c - 1, r)) || def.portals.ContainsKey(At(c + 1, r));
        if (def.wallTheme == "conc")
        {
            if (c % 5 == 2) return 2;
            return (c * 11 + r * 7) % 3;
        }
        if (nearPortal) return 6;
        if (c % 6 == 3) return 7;
        if (def.isClassroom && (c + r * 3) % 7 == 0) return 3;
        int[] pool = { 0, 0, 1, 2, 4, 5 };
        return pool[(int)(Sprites.N(c, r, def.seed + 19) * pool.Length) % pool.Length];
    }

    Color TileTint(int c, int r)
    {
        Color t = def.tint;
        if (def.key != "hub") return t;
        if (c < 10) return Color.Lerp(t, new Color(1f, 0.94f, 0.68f), 0.30f);
        if (c > 37) return Color.Lerp(t, new Color(1f, 0.72f, 0.72f), 0.28f);
        if (r > 23) return Color.Lerp(t, new Color(0.75f, 0.85f, 1f), 0.28f);
        if (r < 6) return Color.Lerp(t, new Color(0.78f, 0.96f, 0.82f), 0.26f);
        return t;
    }

    public void Enter(string key, string from)
    {
        if (root != null) Destroy(root.gameObject);
        def = Areas.Get(key);
        lastFrom = from;
        root = new GameObject("Area_" + key).transform;
        inters.Clear(); labels.Clear(); crates.Clear(); plates.Clear();
        pass = new bool[def.W, def.H]; flow = null; flowT = 0f;

        ps = def.puzzle > 0 ? GetPS(def) : null;
        bool active = ps != null && !ps.done;
        cardDone = ps != null && ps.done;
        wordDone = ps != null && ps.done;
        safeDone = ps != null && ps.done;
        fusesDone = ps != null && ps.done;
        cratesDone = ps != null && ps.done;
        seqDone = ps != null && ps.done;
        seqProg = 0; fusesHeld = 0; fusesIn = 0;
        fuseTotal = def.lockerHasFuse ? 1 : 0;
        seqShowUntil = 0f; platesOn = 0;
        wordInput = ""; wordErr = ""; safeErr = "";

        var floorTiles = new List<Vector2Int>();
        string[] wingNames = { "Красный (PF)", "Зелёный (KB)", "Синий (TB)", "Жёлтый (AB)" };

        for (int r = 0; r < def.H; r++)
            for (int c = 0; c < def.W; c++)
            {
                char ch = def.map[r][c];
                Vector2 pos = P(c, r);

                if (ch == ' ')
                {
                    bool near = false;
                    for (int j = -1; j <= 1 && !near; j++)
                        for (int i = -1; i <= 1; i++)
                            if (At(c + i, r + j) != ' ') { near = true; break; }
                    if (near)
                    {
                        bool front = At(c, r + 1) != ' ';
                        if (front)
                        {
                            int wv = WallVariant(c, r);
                            var w = Spawn($"wall_{def.wallTheme}_{wv}", pos, DepthSort.Order(pos.y - 0.48f), true, def.tint * 0.96f);
                            w.layer = LWall;
                            w.GetComponent<BoxCollider2D>().size = Vector2.one;
                            if ((def.wallTheme == "beige" && wv == 7) || (def.wallTheme == "conc" && wv == 2))
                            {
                                var gl = Spawn("glow", pos + new Vector2(0f, -0.05f), 2150, false, new Color(1f, 0.9f, 0.62f, 0.44f));
                                var lf = gl.AddComponent<LampFlicker>();
                                lf.baseColor = new Color(1f, 0.9f, 0.62f, 0.44f);
                            }
                        }
                        else
                        {
                            var w = Spawn("top", pos, DepthSort.Order(pos.y), true, def.tint);
                            w.layer = LWall;
                            w.GetComponent<BoxCollider2D>().size = Vector2.one;
                        }
                    }
                    continue;
                }

                if (def.portals.TryGetValue(ch, out var target)) { MakePortal(target, pos); continue; }

                pass[c, r] = true;
                Color tt = TileTint(c, r);
                Spawn($"floor_{def.floorTheme}_{(c * 7 + r * 13) % 6}", pos, -500, false, tt);
                if (At(c, r - 1) == ' ') Spawn("wshadow", pos, -480, false, Color.white);

                if (ch == '.')
                {
                    floorTiles.Add(new Vector2Int(c, r));
                    float roll = Sprites.N(c, r, def.seed + 77);
                    int dv = (c + r * 5) % 3;
                    if (roll < 0.045f) Spawn($"decal_blood_{dv}", pos, -450, false, tt);
                    else if (roll < 0.09f) Spawn($"decal_paper_{dv}", pos, -450, false, tt);
                    else if (roll < 0.13f) Spawn($"decal_debris_{dv}", pos, -450, false, tt);
                    else if (roll < 0.145f) Spawn($"decal_glass_{dv % 2}", pos, -450, false, tt);
                    else if (def.key == "bunker" && roll < 0.19f) Spawn("decal_can_0", pos, -450, false, tt);
                    continue;
                }

                Vector2 propPos = pos + new Vector2(0f, -0.45f);
                int pOrder = DepthSort.Order(propPos.y);
                string id = $"{def.key}:{c},{r}";

                switch (ch)
                {
                    case 'Z':
                        if (!(def.key == "hub" && taken.Contains(id))) SpawnZombie(pos, id);
                        break;
                    case 'm': case 'A': case 'K':
                        {
                            char pk = ch == 'A' ? 'a' : ch;
                            if (!taken.Contains(id) && !(ch == 'K' && hasKey)) MakePickup(pk, pos, id);
                            break;
                        }
                    case 'y':
                        if (active && !ps.hasLockerKey && !ps.lockerOpened)
                        {
                            var lk = Spawn("lkey", pos, -150, false, Color.white);
                            Inter(lk, "взять ключ от шкафчика", () =>
                            {
                                player.PlayClip(AnimClip.Pickup, 0.6f);
                                Sfx.PlayPickup();
                                ps.hasLockerKey = true;
                                Msg("Взят ключ от металлического шкафчика!", 3f);
                                Destroy(lk);
                            });
                        }
                        break;
                    case 'L':
                        {
                            bool open = ps != null && (ps.lockerOpened || ps.done);
                            var lr = Spawn(open ? "locker" : "lockerL", propPos, pOrder, true, tt);
                            lr.GetComponent<BoxCollider2D>().offset = new Vector2(0f, 0.45f);
                            if (active)
                                Inter(lr, "открыть запертый шкаф", () =>
                                {
                                    if (ps.lockerOpened || ps.done) { Msg("Внутри больше ничего нет.", 2f); return; }
                                    if (!ps.hasLockerKey) { Sfx.PlayError(); Msg("Шкафчик заперт на замок. Найди ключ!", 3f); return; }
                                    ps.lockerOpened = true;
                                    player.PlayClip(AnimClip.Pickup, 0.7f);
                                    Sfx.PlayUnlock();
                                    lr.GetComponent<SpriteRenderer>().sprite = Sprites.Get("locker");
                                    if (def.lockerHasFuse)
                                    {
                                        fusesHeld++;
                                        Msg($"Шкафчик открыт! Найден 3-й предохранитель ({fusesIn + fusesHeld}/{fuseTotal}).", 3.5f);
                                    }
                                    else
                                    {
                                        ps.hasCard = true;
                                        Msg("Шкафчик открыт! Получена магнитная карта доступа!", 3.5f);
                                    }
                                });
                            break;
                        }
                    case 'R':
                        {
                            var rd = Spawn("reader", propPos, pOrder, true, tt);
                            rd.GetComponent<BoxCollider2D>().offset = new Vector2(0f, 0.45f);
                            Spawn("glow", pos + new Vector2(0f, 0.1f), 2140, false, active ? new Color(1f, 0.35f, 0.3f, 0.35f) : new Color(0.35f, 1f, 0.45f, 0.35f));
                            if (active && def.needKeyCard)
                                Inter(rd, "приложить магнитную карту", () =>
                                {
                                    if (cardDone) return;
                                    if (!ps.hasCard) { Sfx.PlayError(); Msg("Нужна магнитная карта из запертого шкафа.", 3f); return; }
                                    cardDone = true;
                                    Sfx.PlayUnlock();
                                    Msg("Карта доступа принята! Сектор 1 разблокирован!", 3.5f);
                                    CheckComplete();
                                });
                            break;
                        }
                    case 'V':
                        {
                            var tm = Spawn("terminal", propPos, pOrder, true, tt);
                            tm.GetComponent<BoxCollider2D>().offset = new Vector2(0f, 0.45f);
                            Spawn("glow", pos + new Vector2(0f, 0.25f), 2140, false, new Color(0.3f, 1f, 0.48f, 0.36f));
                            if (active && def.needWord)
                                Inter(tm, "ввести ответ на терминале", () =>
                                {
                                    if (wordDone) return;
                                    if (def.needFuses && !fusesDone)
                                    {
                                        Sfx.PlayError();
                                        Msg("Нет питания! Сначала вставь все предохранители в щиток.", 3.5f);
                                        return;
                                    }
                                    Sfx.PlayClick();
                                    state = GState.Word;
                                    wordInput = ""; wordErr = "";
                                    modalLock = Time.unscaledTime + 0.15f;
                                });
                            break;
                        }
                    case 'Q':
                        {
                            var sf = Spawn("safe", propPos, pOrder, true, tt);
                            sf.GetComponent<BoxCollider2D>().offset = new Vector2(0f, 0.45f);
                            if (active && def.needSafe)
                                Inter(sf, "взломать сейф (лимб)", () =>
                                {
                                    if (safeDone) return;
                                    Sfx.PlayClick();
                                    state = GState.Safe;
                                    safeStep = 0; safeErr = "";
                                    modalLock = Time.unscaledTime + 0.15f;
                                });
                            break;
                        }
                    case 'q': case 'w': case 'e': case 'o':
                        {
                            int ci = "qweo".IndexOf(ch);
                            if (active && (def.needWord || def.needSafe) && ci < 3)
                            {
                                var nt = Spawn("note", pos, -140, false, Color.white);
                                Inter(nt, "прочитать записку", () =>
                                {
                                    player.PlayClip(AnimClip.Pickup, 0.55f);
                                    Sfx.PlayPickup();
                                    ps.known[ci] = true;
                                    if (def.needSafe)
                                        Msg($"Записка №{ci + 1}: деление лимба сейфа = {ps.safeTargets[ci]:D2}", 5f);
                                    else if (def.needWord && ps.wordClues != null && ci < ps.wordClues.Length)
                                        Msg(ps.wordClues[ci], 6f);
                                });
                            }
                            break;
                        }
                    case 'f':
                        if (active && def.needFuses)
                        {
                            fuseTotal++;
                            var fu = Spawn("fuse", pos, -140, false, Color.white);
                            Inter(fu, "взять предохранитель", () =>
                            {
                                player.PlayClip(AnimClip.Pickup, 0.6f);
                                Sfx.PlayPickup();
                                fusesHeld++;
                                Msg($"Предохранитель взят ({fusesIn + fusesHeld}/{fuseTotal}).", 2.5f);
                                Destroy(fu);
                            });
                        }
                        break;
                    case 'u':
                        {
                            var fb = Spawn("fusebox", propPos, pOrder, true, tt);
                            fb.GetComponent<BoxCollider2D>().offset = new Vector2(0f, 0.45f);
                            if (active && def.needFuses)
                                Inter(fb, "вставить предохранители", () =>
                                {
                                    if (fusesDone) { Msg("Щиток уже под напряжением.", 2f); return; }
                                    if (fusesHeld == 0) { Sfx.PlayError(); Msg($"Нужны предохранители: {fusesIn}/{fuseTotal}", 2.5f); return; }
                                    fusesIn += fusesHeld; fusesHeld = 0;
                                    if (fusesIn >= fuseTotal)
                                    {
                                        fusesDone = true; Sfx.PlayUnlock();
                                        Msg("Щиток заработал! Питание подано!", 3.5f);
                                        CheckComplete();
                                    }
                                    else { Sfx.PlayClick(); Msg($"Вставлено {fusesIn}/{fuseTotal}.", 2.5f); }
                                });
                            break;
                        }
                    case 'c': if (active && def.needCrates) MakeCrate(pos, propPos); break;
                    case 'p': if (active && def.needCrates) { Spawn("plate", pos, -400, false, Color.white); plates.Add(pos); } break;
                    case 'r': case 'g': case 't': case 'j':
                        if (active && def.seqLen > 0)
                        {
                            int ci = "rgtj".IndexOf(ch);
                            var sw = Spawn("lever", propPos, pOrder, false, ColorOf(ci));
                            Inter(sw, "нажать рычаг: " + wingNames[ci], () => SeqPress(ci));
                        }
                        break;
                    case 'n':
                        if (active && def.seqLen > 0)
                        {
                            var cn = Spawn("console", propPos, pOrder, true, tt);
                            cn.GetComponent<BoxCollider2D>().offset = new Vector2(0f, 0.45f);
                            Inter(cn, "изучить консоль", () =>
                            {
                                Sfx.PlayClick();
                                seqShowUntil = Time.time + (def.flash ? 4.5f : 20f);
                                Msg(def.flash ? "Запоминай последовательность блоков!" : "Порядок рычагов на экране.", 3f);
                            });
                        }
                        break;
                    case 'h':
                        {
                            var sh = Spawn("shelf", propPos, pOrder, true, tt);
                            sh.GetComponent<BoxCollider2D>().offset = new Vector2(0f, 0.45f);
                            Inter(sh, "осмотреть консервы", () =>
                            {
                                if (taken.Contains(id)) { Msg("Пусто. Остались пустые жестянки.", 2f); return; }
                                taken.Add(id); hp = Mathf.Min(maxHp, hp + 15f);
                                player.PlayClip(AnimClip.Pickup, 0.6f); Sfx.PlayPickup();
                                Msg("Ты съел банку тушёнки. +15 HP", 2.5f);
                            });
                            break;
                        }
                    case 's':
                        {
                            var so = Spawn("sofa", propPos, pOrder, true, tt);
                            so.GetComponent<BoxCollider2D>().offset = new Vector2(0f, 0.45f);
                            Inter(so, "отдохнуть на диване", () => { hp = maxHp; Sfx.PlayPickup(); Msg("Ты перевёл дух на диване. HP восстановлено.", 2.5f); });
                            break;
                        }
                    case 'N': SpawnSurvivor(pos, propPos, pOrder, c); break;
                    case 'D': { var dsk = Spawn("desk", propPos, pOrder, true, tt); dsk.GetComponent<BoxCollider2D>().offset = new Vector2(0f, 0.45f); break; }
                    case 'H': { var bk = Spawn("books", propPos, pOrder, true, tt); bk.GetComponent<BoxCollider2D>().offset = new Vector2(0f, 0.45f); break; }
                    case 'l': { var lk = Spawn("locker", propPos, pOrder, true, tt); lk.GetComponent<BoxCollider2D>().offset = new Vector2(0f, 0.45f); break; }
                    case 'T': { var tb = Spawn("table", propPos, pOrder, true, tt); tb.GetComponent<BoxCollider2D>().offset = new Vector2(0f, 0.45f); break; }
                    case 'i': Spawn("chair", propPos, pOrder, false, tt); break;
                    case 'I': Spawn("chairF", propPos, pOrder, false, tt); break;
                    case 'v': Spawn("plant", propPos, pOrder, false, tt); break;
                    case 'W':
                        {
                            var bd = Spawn("board", propPos, pOrder, true, Color.white);
                            bd.GetComponent<BoxCollider2D>().offset = new Vector2(0f, 0.45f);
                            Inter(bd, "смотреть карту КБТУ", () => { Sfx.PlayClick(); state = GState.Map; });
                            break;
                        }
                    case 'M':
                        {
                            var dn = Spawn("note", pos, -140, false, new Color(0.75f, 0.95f, 1f));
                            Inter(dn, "прочитать журнал", () =>
                            {
                                player.PlayClip(AnimClip.Pickup, 0.55f); Sfx.PlayPickup();
                                Msg(string.IsNullOrEmpty(def.dossier) ? def.hint : def.dossier, 7f);
                            });
                            break;
                        }
                }
            }

        if (def.randZ + def.randAmmo + def.randMed > 0)
        {
            var rr2 = new System.Random(def.seed);
            for (int i = floorTiles.Count - 1; i > 0; i--) { int j = rr2.Next(i + 1); var t = floorTiles[i]; floorTiles[i] = floorTiles[j]; floorTiles[j] = t; }
            var bunker = new Vector2(-100, -100);
            var pPos = new List<Vector2>();
            for (int r = 0; r < def.H; r++) for (int c = 0; c < def.W; c++)
                    if (def.portals.ContainsKey(def.map[r][c])) { pPos.Add(P(c, r)); if (def.portals[def.map[r][c]] == "bunker") bunker = P(c, r); }
            var used = new List<Vector2>(); int idx = 0, z = 0, am = 0, md = 0;
            foreach (var t in floorTiles)
            {
                Vector2 pos = P(t.x, t.y); bool ok = true;
                foreach (var q in pPos) if (Vector2.Distance(q, pos) < 3f) { ok = false; break; }
                if (!ok || Vector2.Distance(bunker, pos) < 9f) continue;
                foreach (var q in used) if (Vector2.Distance(q, pos) < 2.5f) { ok = false; break; }
                if (!ok) continue;
                used.Add(pos); idx++;
                string rid = def.key + ":r" + idx;
                if (z < def.randZ) { z++; if (!(def.key == "hub" && taken.Contains(rid))) SpawnZombie(pos, rid); }
                else if (am < def.randAmmo) { am++; if (!taken.Contains(rid)) MakePickup('a', pos, rid); }
                else if (md < def.randMed) { md++; if (!taken.Contains(rid)) MakePickup('m', pos, rid); }
                else break;
            }
        }

        foreach (var l in def.labels) labels.Add((new Vector2(l.c, def.H - 1 - l.r), l.t));
        player.transform.position = FindSpawn(from);
        player.rb.linearVelocity = Vector2.zero;
        cam.transform.position = new Vector3(player.transform.position.x, player.transform.position.y, -10f);
        portalLock = Time.time + 0.45f;
        Sfx.SetAlarm(def.alarm && state == GState.Play);
        if (state == GState.Play)
        {
            Msg(def.title + (string.IsNullOrEmpty(def.hint) ? "" : "\n" + def.hint), 5.5f);
            SaveGame();
        }
    }

    void SpawnSurvivor(Vector2 pos, Vector2 propPos, int pOrder, int col)
    {
        Color[] coats = { new Color(1f, 0.78f, 0.55f), new Color(0.68f, 0.88f, 1f), new Color(0.85f, 0.95f, 0.72f) };
        Spawn("shadow", propPos + new Vector2(0f, 0.08f), -100, false, Color.white).transform.localScale = new Vector3(0.7f, 0.7f, 1f);
        var nn = Spawn("player", propPos, pOrder, true, coats[col % coats.Length]);
        nn.GetComponent<BoxCollider2D>().offset = new Vector2(0f, 0.45f);
        nn.GetComponent<BoxCollider2D>().size = new Vector2(0.65f, 0.7f);
        Inter(nn, "поговорить с выжившим", () =>
        {
            Sfx.PlayClick();
            Msg(SurvivorDialogue(col), 5.5f);
        });
    }

    string SurvivorDialogue(int idx)
    {
        if (hasKey) return "Выживший: «Ключ от туннеля у тебя! Беги к выходу в нижнем левом углу 0 этажа!»";
        if (completed >= 7) return "Выживший: «Все 7 этапов пройдены! Секьюрити вверху справа на 0 этаже открыта — забери ключ!»";
        switch (idx % 3)
        {
            case 0:
                return completed == 0
                    ? "Выживший: «Те, кто вышел наверх, не вернулись... В 157 кабинете слева (AB) заперта магнитная карта.»"
                    : $"Выживший: «Следующая цель — {Areas.TitleOf("p" + (completed + 1))}. Будь осторожен.»";
            case 1:
                return "Выживший: «Синие коридоры — Толе би, жёлтые — Абылай хана, красные — Панфилова, зелёные — Казыбек би. Жми Tab для карты.»";
            default:
                return "Выживший: «Ранен? Отдохни здесь на диване или поешь консервов. Осторожнее в кабинетах 305, 162 и 25 — там полно зомби.»";
        }
    }

    static Color ColorOf(int i)
    {
        switch (i)
        {
            case 0: return new Color(0.95f, 0.25f, 0.25f);
            case 1: return new Color(0.22f, 0.9f, 0.35f);
            case 2: return new Color(0.28f, 0.55f, 1f);
            default: return new Color(1f, 0.88f, 0.22f);
        }
    }

    void MakePortal(string target, Vector2 pos)
    {
        bool ok = CanEnter(target, out string reason);
        string spr = ok ? (target == "tunnel" ? "gate" : "door") : (target == "tunnel" ? "gate" : "doorL");
        var g = Spawn(spr, pos, DepthSort.Order(pos.y), false, ok ? Color.white : new Color(0.92f, 0.55f, 0.55f));
        if (ok)
        {
            var bc = g.AddComponent<BoxCollider2D>();
            bc.isTrigger = true;
            bc.size = new Vector2(0.88f, 0.88f);
            g.AddComponent<Portal>().target = target;
        }
        else
        {
            var bc = g.AddComponent<BoxCollider2D>();
            bc.size = new Vector2(0.9f, 0.9f);
            Inter(g, "закрыто", () => { Sfx.PlayError(); Msg(reason, 3.5f); });
        }
        labels.Add((pos + new Vector2(0f, 1.08f), Areas.TitleOf(target) + (ok ? "" : "  [закрыто]")));
    }

    bool CanEnter(string t, out string reason)
    {
        reason = "";
        if (t.Length == 2 && t[0] == 'p' && char.IsDigit(t[1]))
        {
            int n = t[1] - '0';
            if (n > completed + 1) { reason = $"Сначала пройди этап {completed + 1}/7."; return false; }
        }
        if (t == "sec" && completed < 7) { reason = "Секьюрити заперта: нужно пройти все 7 головоломок."; return false; }
        if (t == "tunnel" && !hasKey) { reason = "Туннель заперт. Нужен ключ из Секьюрити (вверху справа)."; return false; }
        return true;
    }

    public void TryGo(string target)
    {
        if (Time.time < portalLock || state != GState.Play) return;
        if (!CanEnter(target, out string reason)) { Sfx.PlayError(); Msg(reason, 3f); return; }
        Sfx.PlayDoor();
        if (target == "tunnel")
        {
            Sfx.SetAlarm(false);
            Sfx.PlayUnlock();
            state = GState.Win;
            SaveSystem.Delete();
            PlayerPrefs.SetInt("wins", PlayerPrefs.GetInt("wins", 0) + 1);
            PlayerPrefs.Save();
            return;
        }
        Enter(target, def.key);
    }

    void SpawnZombie(Vector2 pos, string id)
    {
        var g = new GameObject("zombie");
        g.transform.SetParent(root);
        g.transform.position = pos;
        var z = g.AddComponent<Zombie>();
        ZombieType type = ZombieStats.Choose(id, completed);
        z.Setup(type, id, def.sight);
    }

    public void OnZombieDeath(Zombie z)
    {
        if (def.key == "hub") taken.Add(z.id);
        Spawn("decal_blood_" + UnityEngine.Random.Range(0, 3), z.transform.position + new Vector3(0f, -0.25f, 0f), -450, false, def.tint);
        if (z.set != null)
        {
            var c = new GameObject("corpse");
            c.transform.SetParent(root);
            c.transform.position = z.transform.position + new Vector3(0f, -0.32f, 0f);
            c.transform.localScale = Vector3.one * z.set.scale;
            var sr = c.AddComponent<SpriteRenderer>();
            sr.sortingOrder = DepthSort.Order(z.transform.position.y - 0.32f);
            var cp = c.AddComponent<Corpse>();
            cp.fallFrames = z.set.fall;
            cp.deadFrames = z.set.dead;
            cp.flipX = z.faceLeft;
            cp.tiltOnDead = z.set.tiltOnDead;
            cp.tint = def.tint;
        }
        kills++;
        bool bigDrop = z.type == ZombieType.Brute;
        if (bigDrop || UnityEngine.Random.value < 0.25f) MakePickup('a', z.transform.position, null);
    }

    void MakePickup(char kind, Vector2 pos, string id)
    {
        string spr = kind == 'm' ? "medkit" : (kind == 'a' ? "ammo" : "key");
        var g = Spawn(spr, pos, -140, false, Color.white);
        var bc = g.AddComponent<BoxCollider2D>();
        bc.isTrigger = true;
        bc.size = new Vector2(0.8f, 0.8f);
        var p = g.AddComponent<Pickup>();
        p.kind = kind;
        p.id = id;
    }

    public void Collect(char kind, string id)
    {
        if (id != null) taken.Add(id);
        player.PlayClip(AnimClip.Pickup, 0.6f);
        Sfx.PlayPickup();
        if (kind == 'm') { medkits++; Msg("Аптечка +1" + (heal ? "" : " (лечение откроется после этапа 2)"), 2.5f); }
        else if (kind == 'a') { ammo += 8; Msg("Патроны +8" + (hasW[1] ? (cur == 0 ? " (нажми 2–4 или колесо для огнестрела)" : "") : " (огнестрел скоро откроется)"), 2.5f); }
        else
        {
            hasKey = true;
            Sfx.PlayUnlock();
            Msg("КЛЮЧ ОТ ТУННЕЛЯ! Беги к выходу на 0 этаже (внизу слева)!", 6f);
            SaveGame();
        }
    }

    void MakeCrate(Vector2 pos, Vector2 propPos)
    {
        var g = Spawn("crate", propPos, DepthSort.Order(propPos.y), true);
        var bc = g.GetComponent<BoxCollider2D>();
        bc.size = new Vector2(0.88f, 0.88f);
        bc.offset = new Vector2(0f, 0.45f);
        var rb = g.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f; rb.freezeRotation = true; rb.mass = 2.5f; rb.linearDamping = 14f;
        g.layer = LCrate;
        crates.Add(g);
    }

    Vector2Int TileOf(Vector2 p) => new Vector2Int(Mathf.RoundToInt(p.x), def.H - 1 - Mathf.RoundToInt(p.y));

    void RecomputeFlow()
    {
        if (flow == null) flow = new int[def.W, def.H];
        for (int x = 0; x < def.W; x++) for (int y = 0; y < def.H; y++) flow[x, y] = -1;
        var t = TileOf(player.transform.position);
        if (t.x < 0 || t.y < 0 || t.x >= def.W || t.y >= def.H) return;
        var q = new Queue<Vector2Int>();
        flow[t.x, t.y] = 0; q.Enqueue(t);
        int[] dx = { 1, -1, 0, 0 }, dy = { 0, 0, 1, -1 };
        while (q.Count > 0)
        {
            var p = q.Dequeue();
            for (int k = 0; k < 4; k++)
            {
                int x = p.x + dx[k], y = p.y + dy[k];
                if (x < 0 || y < 0 || x >= def.W || y >= def.H || flow[x, y] >= 0 || !pass[x, y]) continue;
                flow[x, y] = flow[p.x, p.y] + 1;
                q.Enqueue(new Vector2Int(x, y));
            }
        }
    }

    public bool NextStep(Vector2 pos, out Vector2 target)
    {
        target = pos;
        if (flow == null) return false;
        var t = TileOf(pos);
        if (t.x < 0 || t.y < 0 || t.x >= def.W || t.y >= def.H || flow[t.x, t.y] < 0) return false;
        int best = flow[t.x, t.y]; Vector2Int bt = t; bool found = false;
        for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
            {
                if (i == 0 && j == 0) continue;
                int x = t.x + i, y = t.y + j;
                if (x < 0 || y < 0 || x >= def.W || y >= def.H || flow[x, y] < 0) continue;
                if (i != 0 && j != 0 && (!pass[t.x + i, t.y] || !pass[t.x, t.y + j])) continue;
                if (flow[x, y] < best) { best = flow[x, y]; bt = new Vector2Int(x, y); found = true; }
            }
        if (!found) return false;
        target = P(bt.x, bt.y);
        return true;
    }
}

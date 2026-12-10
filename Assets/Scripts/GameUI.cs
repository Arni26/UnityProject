using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// In-game UI: themed panels/buttons, HUD with hotbar, inventory screen and the KBTU floor-0 map.
/// Everything is IMGUI drawn in a 720px-tall virtual space (see Game.OnGUI scaling).
/// </summary>
public partial class Game
{
    // ================= theme =================
    static readonly Color UiBg = new Color(0.055f, 0.06f, 0.07f, 0.90f);
    static readonly Color UiBg2 = new Color(0.10f, 0.11f, 0.125f, 0.96f);
    static readonly Color UiSlot = new Color(0.14f, 0.15f, 0.17f, 0.95f);
    static readonly Color UiLine = new Color(0.30f, 0.32f, 0.35f, 1f);
    static readonly Color UiAmber = new Color(1f, 0.78f, 0.28f);
    static readonly Color UiText = new Color(0.92f, 0.92f, 0.90f);
    static readonly Color UiDim = new Color(0.58f, 0.60f, 0.63f);
    static readonly Color UiGood = new Color(0.42f, 0.88f, 0.48f);
    static readonly Color UiBad = new Color(0.92f, 0.26f, 0.22f);

    // KBTU wings: 0 KB (green, top), 1 AB (yellow, left), 2 PF (red, right), 3 TB (blue, bottom)
    static readonly Color[] WingCol = {
        new Color(0.26f, 0.66f, 0.34f), new Color(0.88f, 0.70f, 0.20f),
        new Color(0.84f, 0.27f, 0.24f), new Color(0.28f, 0.47f, 0.86f)
    };
    static readonly string[] WingName = { "KB", "AB", "PF", "TB" };

    static readonly string[] WIcons = { "baton", "i_pistol", "i_shotgun", "i_rifle" };
    static readonly string[] WDesc = {
        "Ближний бой. Не тратит патроны.\nЛКМ / ПКМ / F — удар.",
        "Точный одиночный выстрел. Хорош против одиночных зомби.",
        "Веер дроби — сносит толпу вблизи, но медленно перезаряжается.",
        "Очень высокая скорострельность, быстро тратит патроны."
    };
    static readonly int[] WStage = { 0, 1, 3, 5 };

    GUIStyle sUi, sUiB, sTiny, sHead, sCap;
    Texture2D hubTex;
    float hpLag = 100f;

    /// <summary>
    /// Only request a font that is actually installed: asking for a missing one (e.g. Consolas on macOS)
    /// gives a broken font in Unity 6.3 and IMGUI then draws garbage/cached strings ("Gizmos") instead of our text.
    /// Plain .ttf fonts with Cyrillic are preferred; .ttc collections (Menlo, Helvetica) often fail to load.
    /// </summary>
    static Font PickOSFont()
    {
        string[] wanted = { "Consolas", "Courier New", "Segoe UI", "Arial", "Verdana", "Tahoma" };
        try
        {
            var installed = new HashSet<string>(Font.GetOSInstalledFontNames());
            foreach (var n in wanted)
            {
                if (!installed.Contains(n)) continue;
                var f = Font.CreateDynamicFontFromOSFont(n, 18);
                if (f != null) return f;
            }
        }
        catch { }
        return null; // fall back to Unity's built-in GUI font
    }

    void StyleGUI()
    {
        sUi = new GUIStyle(sTxt) { fontSize = 15 };
        sUiB = new GUIStyle(sUi) { fontStyle = FontStyle.Bold };
        sTiny = new GUIStyle(sTxt) { fontSize = 12, wordWrap = false };
        sHead = new GUIStyle(sTxt) { fontSize = 13, fontStyle = FontStyle.Bold, wordWrap = false };
        sCap = new GUIStyle(sTxt) { fontSize = 12, fontStyle = FontStyle.Bold, wordWrap = false, alignment = TextAnchor.MiddleCenter };

        ApplyBtn(sBtn,
            Tex9(new Color(0.16f, 0.17f, 0.19f), new Color(0.38f, 0.40f, 0.44f), new Color(0.24f, 0.25f, 0.28f)),
            Tex9(new Color(0.22f, 0.20f, 0.14f), UiAmber, new Color(0.34f, 0.30f, 0.18f)),
            Tex9(new Color(0.42f, 0.32f, 0.10f), UiAmber, new Color(0.52f, 0.40f, 0.14f)));
        sBtn.normal.textColor = UiText; sBtn.hover.textColor = UiAmber;
        sBtn.active.textColor = Color.white; sBtn.focused.textColor = UiText;
        sBtn.fontSize = 15;

        var fld = Tex9(new Color(0.03f, 0.05f, 0.04f), new Color(0.30f, 0.62f, 0.36f), new Color(0.03f, 0.05f, 0.04f));
        ApplyBtn(sFld, fld, fld, fld);
        sFld.normal.textColor = sFld.focused.textColor = sFld.hover.textColor = new Color(0.6f, 1f, 0.68f);
    }

    static Texture2D Tex9(Color fill, Color edge, Color top)
    {
        const int n = 12;
        var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                bool corner = (x == 0 || x == n - 1) && (y == 0 || y == n - 1);
                Color c = corner ? Color.clear
                    : (x == 0 || y == 0 || x == n - 1 || y == n - 1) ? edge
                    : y == n - 2 ? top : fill;
                t.SetPixel(x, y, c);
            }
        t.Apply();
        return t;
    }

    static void ApplyBtn(GUIStyle st, Texture2D normal, Texture2D hover, Texture2D active)
    {
        st.border = new RectOffset(3, 3, 3, 3);
        foreach (var (s, tx) in new[] { (st.normal, normal), (st.hover, hover), (st.active, active), (st.focused, normal),
                                         (st.onNormal, active), (st.onHover, active), (st.onActive, active), (st.onFocused, active) })
        {
            s.background = tx;
            s.scaledBackgrounds = new Texture2D[0];
        }
    }

    // ================= primitives =================
    void RFill(Rect r, Color c, float radius = 6f)
    {
        GUI.DrawTexture(r, white, ScaleMode.StretchToFill, true, 0f, c, 0f, radius);
    }

    void RLine(Rect r, Color c, float width = 1.5f, float radius = 6f)
    {
        GUI.DrawTexture(r, white, ScaleMode.StretchToFill, true, 0f, c, width, radius);
    }

    void Panel(Rect r, Color? bg = null, Color? accent = null)
    {
        RFill(new Rect(r.x + 3, r.y + 4, r.width, r.height), new Color(0, 0, 0, 0.35f), 8f);
        RFill(r, bg ?? UiBg, 8f);
        RLine(r, UiLine, 1.5f, 8f);
        if (accent.HasValue) RFill(new Rect(r.x + 10, r.y, r.width - 20, 3), accent.Value, 1.5f);
    }

    void Header(float x, float y, string t, Color accent)
    {
        RFill(new Rect(x, y + 3, 3, 13), accent, 1f);
        Txt(new Rect(x + 9, y, 400, 20), t, sHead, accent);
    }

    void KeyCap(Rect r, string k, bool active = true)
    {
        RFill(r, active ? new Color(0.85f, 0.85f, 0.82f) : new Color(0.32f, 0.33f, 0.35f), 3f);
        RFill(new Rect(r.x, r.yMax - 3, r.width, 3), new Color(0, 0, 0, 0.35f), 2f);
        GUI.color = active ? new Color(0.08f, 0.08f, 0.09f) : new Color(0.7f, 0.7f, 0.7f);
        var old = sCap.alignment; sCap.alignment = TextAnchor.MiddleCenter;
        GUI.Label(new Rect(r.x, r.y - 1, r.width, r.height), k, sCap);
        sCap.alignment = old; GUI.color = Color.white;
    }

    float CapW(string k) => Mathf.Max(20f, sCap.CalcSize(new GUIContent(k)).x + 10f);

    void Icon(Rect r, string key, Color tint) => DrawSprite(r, Sprites.Get(key), tint);

    void DrawSprite(Rect r, Sprite sp, Color tint)
    {
        if (sp == null || sp.texture == null) return;
        var tr = sp.textureRect; var tex = sp.texture;
        float k = Mathf.Min(r.width / tr.width, r.height / tr.height);
        if (k >= 1f) k = Mathf.Floor(k); // crisp integer pixel scale
        var d = new Rect(0, 0, tr.width * k, tr.height * k);
        d.center = r.center;
        var uv = new Rect(tr.x / tex.width, tr.y / tex.height, tr.width / tex.width, tr.height / tex.height);
        GUI.color = tint; GUI.DrawTextureWithTexCoords(d, tex, uv); GUI.color = Color.white;
    }

    void Bar(Rect r, float t, float lag, Color c)
    {
        RFill(r, new Color(0.03f, 0.03f, 0.035f, 0.95f), 3f);
        var inner = new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4);
        if (lag > t) RFill(new Rect(inner.x, inner.y, inner.width * Mathf.Clamp01(lag), inner.height), new Color(1f, 0.92f, 0.75f, 0.85f), 2f);
        if (t > 0.001f)
        {
            var f = new Rect(inner.x, inner.y, Mathf.Max(3f, inner.width * Mathf.Clamp01(t)), inner.height);
            RFill(f, c, 2f);
            Fill(new Rect(f.x + 1, f.y + 1, f.width - 2, Mathf.Max(1f, f.height * 0.3f)), new Color(1, 1, 1, 0.22f));
        }
        for (int i = 1; i < 10; i++) Fill(new Rect(inner.x + inner.width * i / 10f, inner.y, 1, inner.height), new Color(0, 0, 0, 0.35f));
    }

    static float Pulse(float speed = 4f) => 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * speed);

    bool Hover(Rect r) => r.Contains(Event.current.mousePosition);

    void Chip(Rect r, string t, Color text, Color? bg = null)
    {
        RFill(r, bg ?? new Color(0, 0, 0, 0.6f), 5f);
        Txt(r, t, sUi, text, TextAnchor.MiddleCenter);
    }

    // ================= HUD =================
    void DrawHud(float vw, float sh, float s)
    {
        if (Event.current.type == EventType.Repaint)
            hpLag = hp > hpLag ? hp : Mathf.MoveTowards(hpLag, hp, Time.unscaledDeltaTime * 25f);

        bool modal = state == GState.Map || state == GState.Inventory;

        // ---- Vitals (top-left) ----
        float hpT = Mathf.Clamp01(hp / maxHp);
        Panel(new Rect(14, 12, 316, 66));
        bool low = hpT < 0.3f;
        float beat = low ? 1f + 0.12f * Pulse(9f) : 1f;
        var hr = new Rect(24, 20, 26, 24);
        hr = new Rect(hr.center.x - 13 * beat, hr.center.y - 12 * beat, 26 * beat, 24 * beat);
        Icon(hr, "i_heart", Color.white);
        Color hc = Color.Lerp(new Color(0.85f, 0.16f, 0.14f), new Color(0.36f, 0.82f, 0.36f), Mathf.InverseLerp(0.25f, 0.85f, hpT));
        if (low) hc = Color.Lerp(hc, new Color(1f, 0.5f, 0.45f), Pulse(9f) * 0.5f);
        Bar(new Rect(58, 22, 200, 20), hpT, Mathf.Clamp01(hpLag / maxHp), hc);
        Txt(new Rect(262, 20, 62, 24), Mathf.CeilToInt(Mathf.Max(0f, hp)).ToString(), sUiB, low ? UiBad : UiText, TextAnchor.MiddleLeft);

        float cx = 24;
        cx = StatusChip(cx, 50, "i_armor", "БРОНЯ", armor);
        cx = StatusChip(cx, 50, "i_dash", "РЫВОК", dash);
        cx = StatusChip(cx, 50, "medkit", "ЛЕЧЕНИЕ", heal);
        if (!armor && !dash && !heal) Txt(new Rect(24, 50, 290, 22), "Навыки откроются за этапы", sTiny, UiDim, TextAnchor.MiddleLeft);

        // ---- Area title (top-center) ----
        string at = def.title;
        float tw = sUiB.CalcSize(new GUIContent(at)).x + (def.alarm ? 120 : 36);
        var tr = new Rect(vw * 0.5f - tw * 0.5f, 12, tw, 32);
        Panel(tr);
        if (def.alarm)
        {
            float p = Pulse(6f);
            RFill(new Rect(tr.x + 12, tr.y + 11, 10, 10), new Color(1f, 0.2f, 0.18f, 0.4f + 0.6f * p), 5f);
            Txt(new Rect(tr.x + 26, tr.y, 80, 32), "ТРЕВОГА", sHead, new Color(1f, 0.4f, 0.35f), TextAnchor.MiddleLeft);
            Txt(new Rect(tr.x + 100, tr.y, tw - 110, 32), at, sUiB, UiText, TextAnchor.MiddleCenter);
        }
        else Txt(tr, at, sUiB, UiText, TextAnchor.MiddleCenter);

        // ---- Objective (top-right) ----
        string obj = hasKey ? "Ключ у тебя! Беги к туннелю — 0 этаж, TB внизу слева."
            : completed >= 7 ? "Все 7 этапов пройдены! Иди в Секьюрити — 0 этаж, KB вверху справа."
            : Areas.TitleOf("p" + (completed + 1));
        var orr = new Rect(vw - 14 - 380, 12, 380, 78);
        Panel(orr, null, UiGood);
        Header(orr.x + 14, orr.y + 10, "ЦЕЛЬ", UiGood);
        for (int i = 0; i < 7; i++)
        {
            var pr = new Rect(orr.xMax - 14 - (7 - i) * 25 + 3, orr.y + 15, 22, 7);
            Color pc = i < completed ? UiGood : i == completed && !hasKey && completed < 7 ? Color.Lerp(UiAmber * 0.6f, UiAmber, Pulse()) : new Color(0.22f, 0.23f, 0.25f);
            RFill(pr, pc, 3f);
        }
        Txt(new Rect(orr.x + 14, orr.y + 32, orr.width - 28, 42), obj, sUi, UiText);

        // ---- Puzzle tasks (left) ----
        DrawTasks();

        // ---- Lever sequence flash ----
        if (def.seqLen > 0 && !seqDone && Time.time < seqShowUntil)
        {
            float w = ps.seq.Length * 64 + 24, x0 = vw * 0.5f - w * 0.5f;
            Panel(new Rect(x0, 56, w, 96), null, UiAmber);
            Txt(new Rect(x0, 62, w, 20), "ЗАПОМНИ ПОСЛЕДОВАТЕЛЬНОСТЬ", sHead, UiAmber, TextAnchor.MiddleCenter);
            for (int i = 0; i < ps.seq.Length; i++)
            {
                var rr = new Rect(x0 + 16 + i * 64, 88, 56, 52);
                RFill(rr, ColorOf(ps.seq[i]), 6f);
                Fill(new Rect(rr.x + 4, rr.y + 4, rr.width - 8, 6), new Color(1, 1, 1, 0.25f));
                Txt(new Rect(rr.x, rr.yMax - 18, rr.width, 16), (i + 1).ToString(), sTiny, new Color(0, 0, 0, 0.6f), TextAnchor.MiddleCenter);
            }
        }

        // ---- World door / wing labels ----
        if (!modal)
            foreach (var l in labels)
            {
                if (Vector2.Distance(l.p, player.transform.position) > 13f) continue;
                Vector3 sp = cam.WorldToScreenPoint(l.p);
                if (sp.z < 0f) continue;
                bool locked = l.t.EndsWith("[закрыто]");
                float lw = sTiny.CalcSize(new GUIContent(l.t)).x + 16;
                var lr = new Rect(sp.x / s - lw * 0.5f, (sh - sp.y) / s - 11, lw, 22);
                RFill(lr, new Color(0, 0, 0, 0.62f), 4f);
                RFill(new Rect(lr.x, lr.y, 3, lr.height), locked ? UiBad : UiAmber, 1.5f);
                Txt(lr, l.t, sTiny, locked ? new Color(1f, 0.7f, 0.65f) : new Color(1f, 0.95f, 0.7f), TextAnchor.MiddleCenter);
            }

        // ---- Hotbar (bottom-center) ----
        if (!modal) DrawHotbar(vw);

        // ---- Interaction prompt ----
        if (!string.IsNullOrEmpty(prompt) && state == GState.Play)
        {
            string k = null, t = prompt;
            if (prompt.Length > 4 && prompt.StartsWith("E — ")) { k = "E"; t = prompt.Substring(4); }
            float pw = sUiB.CalcSize(new GUIContent(t)).x + (k != null ? 60 : 30);
            var r = new Rect(vw * 0.5f - pw * 0.5f, 560, pw, 34);
            Panel(r, new Color(0.06f, 0.06f, 0.07f, 0.92f), UiAmber);
            float tx = r.x + 14;
            if (k != null) { KeyCap(new Rect(tx, r.y + 7, 22, 20), k); tx += 32; }
            Txt(new Rect(tx, r.y, r.width - (tx - r.x), r.height), t, sUiB, new Color(1f, 0.96f, 0.72f), TextAnchor.MiddleLeft);
        }

        // ---- Message box ----
        if (Time.time < msgUntil && state != GState.Dead && !modal)
        {
            float mw = Mathf.Min(820f, vw - 40f);
            float mh = sUi.CalcHeight(new GUIContent(msgText), mw - 40) + 22;
            var mr = new Rect(vw * 0.5f - mw * 0.5f, 548 - mh, mw, mh);
            float a = Mathf.Clamp01((msgUntil - Time.time) * 3f);
            GUI.color = new Color(1, 1, 1, a);
            Panel(mr, new Color(0.05f, 0.05f, 0.06f, 0.88f), new Color(0.9f, 0.9f, 0.85f, 0.6f));
            Txt(new Rect(mr.x + 20, mr.y + 11, mr.width - 40, mr.height - 22), msgText, sUi, new Color(1, 1, 1, a), TextAnchor.MiddleCenter);
            GUI.color = Color.white;
        }

        // ---- Hints (bottom-right) ----
        if (!modal)
        {
            float hx = vw - 16;
            hx = HintKey(hx, 694, "F8", "звук");
            hx = HintKey(hx, 694, "I", "инвентарь");
            HintKey(hx, 694, "Tab", "карта");
        }

        if (state == GState.Dead)
        {
            Fill(new Rect(0, 0, vw, 720), new Color(0.32f, 0, 0, 0.62f));
            Fill(new Rect(0, 290, vw, 120), new Color(0, 0, 0, 0.55f));
            Txt(new Rect(0, 296, vw, 60), "ТЕБЯ УКУСИЛИ", sBig, new Color(1f, 0.35f, 0.3f), TextAnchor.MiddleCenter);
            Txt(new Rect(0, 356, vw, 40), "Возврат на предыдущий этап...", sMed, UiText, TextAnchor.MiddleCenter);
        }
    }

    float StatusChip(float x, float y, string icon, string name, bool on)
    {
        if (!on) return x;
        float w = sTiny.CalcSize(new GUIContent(name)).x + 30;
        RFill(new Rect(x, y, w, 20), new Color(1, 1, 1, 0.07f), 4f);
        Icon(new Rect(x + 3, y + 2, 16, 16), icon, Color.white);
        Txt(new Rect(x + 22, y, w - 22, 20), name, sTiny, UiText, TextAnchor.MiddleLeft);
        return x + w + 6;
    }

    float HintKey(float right, float y, string key, string label)
    {
        float lw = sTiny.CalcSize(new GUIContent(label)).x, kw = CapW(key);
        float x = right - lw;
        Txt(new Rect(x, y, lw + 4, 20), label, sTiny, UiDim, TextAnchor.MiddleLeft);
        x -= kw + 6;
        KeyCap(new Rect(x, y, kw, 19), key);
        return x - 16;
    }

    void DrawTasks()
    {
        if (def.puzzle <= 0 || ps == null || ps.done) return;
        var rows = new List<(string t, bool ok)>();
        if (def.needKeyCard)
        {
            rows.Add(("Найди ключ от шкафа", ps.hasLockerKey || ps.hasCard));
            rows.Add(("Открой шкаф — забери карту", ps.hasCard));
            rows.Add(("Приложи карту к считывателю", cardDone));
        }
        if (def.needFuses)
        {
            if (def.lockerHasFuse) rows.Add(("Открой шкаф ключом", ps.lockerOpened));
            rows.Add(($"Предохранители в щитке {fusesIn}/{fuseTotal}" + (fusesHeld > 0 ? $"  (в руках {fusesHeld})" : ""), fusesDone));
        }
        if (def.needWord && (!def.needFuses || fusesDone))
        {
            int k = 0; for (int i = 0; i < 3; i++) if (ps.known[i]) k++;
            rows.Add(($"Записки с подсказками {k}/3", k >= 3));
            rows.Add(("Введи пароль на терминале", wordDone));
        }
        if (def.needSafe)
        {
            string cs = "";
            for (int i = 0; i < 3; i++) cs += (ps.known[i] ? ps.safeTargets[i].ToString("D2") : "??") + (i < 2 ? " · " : "");
            rows.Add(("Код сейфа: " + cs, ps.known[0] && ps.known[1] && ps.known[2]));
            rows.Add(("Открой сейф", safeDone));
        }
        if (def.needCrates) rows.Add(($"Ящики на плитах {platesOn}/{plates.Count}", cratesDone));
        if (def.seqLen > 0) rows.Add(($"Кодовые рычаги {seqProg}/{ps.seq.Length}", seqDone));
        if (rows.Count == 0) return;

        var r = new Rect(14, 88, 316, 40 + rows.Count * 24);
        Panel(r, null, UiAmber);
        Header(r.x + 14, r.y + 10, "ГОЛОВОЛОМКА · ЭТАП " + def.puzzle, UiAmber);
        float y = r.y + 34;
        foreach (var (t, ok) in rows)
        {
            var b = new Rect(r.x + 16, y + 4, 14, 14);
            if (ok) { RFill(b, UiGood, 3f); Fill(new Rect(b.x + 4, b.y + 4, 6, 6), new Color(0.05f, 0.2f, 0.08f)); }
            else RLine(b, UiDim, 1.5f, 3f);
            Txt(new Rect(r.x + 38, y, r.width - 46, 22), t, sUi, ok ? new Color(0.6f, 0.75f, 0.6f) : UiText, TextAnchor.MiddleLeft);
            y += 24;
        }
    }

    void DrawHotbar(float vw)
    {
        const float S = 58f, G = 6f, GG = 18f;
        float total = 4 * S + 3 * G + GG + 3 * S + 2 * G;
        float x0 = vw * 0.5f - total * 0.5f, y = 720 - 16 - S;

        // current weapon caption
        string cap = Player.WNames[cur].ToUpper() + (cur > 0 ? $"   ·   {ammo} патр." : "");
        float cw = sUiB.CalcSize(new GUIContent(cap)).x + 24;
        float selX = x0 + cur * (S + G) + S * 0.5f;
        var crr = new Rect(Mathf.Clamp(selX - cw * 0.5f, x0, x0 + total - cw), y - 30, cw, 24);
        Chip(crr, cap, cur > 0 && ammo == 0 ? UiBad : UiAmber);

        Panel(new Rect(x0 - 8, y - 6, total + 16, S + 12), new Color(0.04f, 0.045f, 0.05f, 0.82f));

        for (int i = 0; i < 4; i++)
        {
            var r = new Rect(x0 + i * (S + G), y, S, S);
            bool own = hasW[i], sel = own && cur == i;
            string cnt = own && i > 0 ? ammo.ToString() : null;
            Slot(r, WIcons[i], (i + 1).ToString(), own, sel, cnt, own && i > 0 && ammo == 0);
        }
        float xi = x0 + 4 * S + 3 * G + GG;
        Fill(new Rect(xi - GG * 0.5f, y + 8, 1, S - 16), UiLine);
        Slot(new Rect(xi, y, S, S), "medkit", "H", heal, false, heal ? medkits.ToString() : null, heal && medkits == 0);
        Slot(new Rect(xi + S + G, y, S, S), "i_grenade", "G", grenades > 0 || completed >= 7, false, grenades > 0 || completed >= 7 ? grenades.ToString() : null, completed >= 7 && grenades == 0);
        Slot(new Rect(xi + 2 * (S + G), y, S, S), "key", null, hasKey, hasKey, null, false);
    }

    void Slot(Rect r, string icon, string key, bool own, bool sel, string count, bool countBad)
    {
        RFill(r, sel ? new Color(0.24f, 0.21f, 0.12f, 0.98f) : UiSlot, 6f);
        if (sel) { RLine(r, UiAmber, 2f, 6f); RFill(new Rect(r.x + 8, r.yMax - 3, r.width - 16, 3), UiAmber, 1.5f); }
        else RLine(r, new Color(1, 1, 1, 0.08f), 1f, 6f);
        var ir = new Rect(r.x + 7, r.y + 9, r.width - 14, r.height - 20);
        if (own) Icon(ir, icon, Color.white);
        else
        {
            Icon(ir, icon, new Color(0f, 0f, 0f, 0.55f));
            Icon(new Rect(r.center.x - 6, r.center.y - 4, 12, 14), "i_lock", new Color(1, 1, 1, 0.55f));
        }
        if (key != null) KeyCap(new Rect(r.x + 3, r.y + 3, Mathf.Max(16f, CapW(key) - 4), 16), key, own);
        if (count != null) Txt(new Rect(r.x, r.yMax - 19, r.width - 5, 18), count, sHead, countBad ? UiBad : UiText, TextAnchor.LowerRight);
    }

    // ================= Journal (map + inventory) =================
    Rect JournalFrame(float vw, int tab)
    {
        Fill(new Rect(0, 0, vw, 720), new Color(0, 0, 0, 0.62f));
        float W = Mathf.Min(1160f, vw - 24f), H = 676f, x = (vw - W) * 0.5f, y = 22f;
        Panel(new Rect(x, y, W, H), new Color(0.05f, 0.055f, 0.065f, 0.97f));

        string[] names = { "КАРТА КБТУ", "ИНВЕНТАРЬ" }; string[] keys = { "M", "I" };
        for (int i = 0; i < 2; i++)
        {
            var tr = new Rect(x + 16 + i * 186, y + 14, 176, 36);
            bool act = i == tab, hov = !act && Hover(tr);
            RFill(tr, act ? UiAmber : hov ? new Color(0.2f, 0.2f, 0.22f) : UiBg2, 6f);
            KeyCap(new Rect(tr.x + 12, tr.y + 9, 20, 18), keys[i], !act);
            Txt(new Rect(tr.x + 40, tr.y, tr.width - 44, tr.height), names[i], sUiB, act ? new Color(0.1f, 0.08f, 0.03f) : UiText, TextAnchor.MiddleLeft);
            if (!act && GUI.Button(tr, GUIContent.none, GUIStyle.none)) { Sfx.PlayClick(); state = i == 0 ? GState.Map : GState.Inventory; }
        }
        Txt(new Rect(x + 400, y + 14, W - 560, 36), "ЖУРНАЛ ВЫЖИВШЕГО", sHead, UiDim, TextAnchor.MiddleCenter);
        if (GUI.Button(new Rect(x + W - 146, y + 14, 130, 36), "ЗАКРЫТЬ  Esc", sBtn)) { Sfx.PlayClick(); state = GState.Play; }
        Fill(new Rect(x + 16, y + 60, W - 32, 1), UiLine);

        string ctl = "WASD — ходьба   ЛКМ — огонь/удар   ПКМ/F — дубинка   E — действие   1-4/колесо — оружие   Shift — бег/рывок   H — аптечка   G — граната   R — сброс комнаты";
        Fill(new Rect(x + 16, y + H - 36, W - 32, 1), UiLine);
        Txt(new Rect(x + 16, y + H - 32, W - 32, 26), ctl, sTiny, UiDim, TextAnchor.MiddleCenter);
        return new Rect(x + 20, y + 74, W - 40, H - 74 - 44);
    }

    // ---------- Inventory ----------
    struct InvItem { public string icon, name, desc, count, hotkey; }

    List<InvItem> BackpackItems()
    {
        var l = new List<InvItem>();
        l.Add(new InvItem { icon = "ammo", name = "Патроны", count = ammo.ToString(), desc = "Общий боезапас для пистолета, дробовика и автомата. Выпадают из зомби и лежат в кабинетах." });
        if (heal || medkits > 0)
            l.Add(new InvItem { icon = "medkit", name = "Аптечка", count = medkits.ToString(), hotkey = "H", desc = "Восстанавливает 40 HP." + (heal ? "" : "\nНавык лечения откроется после этапа 2.") });
        if (grenades > 0 || completed >= 7)
            l.Add(new InvItem { icon = "i_grenade", name = "Граната", count = grenades.ToString(), hotkey = "G", desc = "Бросок в сторону прицела. Взрыв раскидывает всех зомби вокруг." });
        if (hasKey)
            l.Add(new InvItem { icon = "key", name = "Ключ от туннеля", desc = "Золотой ключ с поста охраны. Открывает подземный туннель на 0 этаже (TB, внизу слева)." });
        if (ps != null && def.puzzle > 0 && !ps.done)
        {
            if (ps.hasLockerKey && ((def.needKeyCard && !ps.hasCard) || (def.lockerHasFuse && !ps.lockerOpened)))
                l.Add(new InvItem { icon = "lkey", name = "Ключ от шкафчика", desc = "Маленький стальной ключ. Подходит к запертому металлическому шкафу в этой комнате." });
            if (ps.hasCard && !cardDone)
                l.Add(new InvItem { icon = "card", name = "Карта доступа", desc = "Магнитная карта сотрудника КБТУ. Приложи к считывателю у выхода." });
            if (fusesHeld > 0)
                l.Add(new InvItem { icon = "fuse", name = "Предохранитель", count = fusesHeld.ToString(), desc = $"Вставь в электрощиток. В щитке уже {fusesIn}/{fuseTotal}." });
            if (def.needWord || def.needSafe)
            {
                int k = 0; string txt = "";
                for (int i = 0; i < 3; i++)
                    if (ps.known[i])
                    {
                        k++;
                        txt += "\n• " + (def.needSafe ? $"Число {i + 1}: {ps.safeTargets[i]:D2}" : (ps.wordClues != null && i < ps.wordClues.Length ? ps.wordClues[i] : ""));
                    }
                if (k > 0) l.Add(new InvItem { icon = "note", name = "Записки", count = $"{k}/3", desc = "Найденные подсказки:" + txt });
            }
        }
        return l;
    }

    void DrawJournalInventory(float vw)
    {
        var c = JournalFrame(vw, 1);
        InvItem? focus = null;

        // ---- Column 1: survivor ----
        var c1 = new Rect(c.x, c.y, 300, c.height);
        Header(c1.x, c1.y, "ВЫЖИВШИЙ", UiAmber);
        var pr = new Rect(c1.x, c1.y + 26, c1.width, 180);
        RFill(pr, UiBg2, 8f);
        for (int i = 0; i < 6; i++) Fill(new Rect(pr.x + 8, pr.y + 30 + i * 24, pr.width - 16, 1), new Color(1, 1, 1, 0.03f));
        RFill(new Rect(pr.center.x - 46, pr.yMax - 30, 92, 14), new Color(0, 0, 0, 0.45f), 7f);
        var set = Sheets.PlayerForWeapon(cur);
        var psp = set != null && set.idle != null && set.idle.Length > 0 ? set.idle[(int)(Time.unscaledTime * 3f) % set.idle.Length] : Sprites.Get("player");
        DrawSprite(new Rect(pr.x + 20, pr.y + 8, pr.width - 40, pr.height - 20), psp, Color.white);
        Txt(new Rect(pr.x + 12, pr.y + 8, 200, 20), "Студент КБТУ", sTiny, UiDim);

        float y = pr.yMax + 12;
        Icon(new Rect(c1.x, y, 22, 20), "i_heart", Color.white);
        Bar(new Rect(c1.x + 28, y + 1, 200, 18), Mathf.Clamp01(hp / maxHp), Mathf.Clamp01(hpLag / maxHp), new Color(0.85f, 0.2f, 0.18f));
        Txt(new Rect(c1.x + 234, y - 1, 70, 22), $"{Mathf.CeilToInt(Mathf.Max(0, hp))}/{Mathf.CeilToInt(maxHp)}", sUiB, UiText, TextAnchor.MiddleLeft);
        y += 28;
        Txt(new Rect(c1.x, y, 300, 22), $"Этапов пройдено: {completed}/7", sUi, UiText); y += 22;
        Txt(new Rect(c1.x, y, 300, 22), armor ? "Урон от укусов: 50% (броня)" : "Урон от укусов: 100%", sUi, armor ? UiGood : UiDim); y += 32;

        Header(c1.x, y, "НАВЫКИ", UiAmber); y += 26;
        var skills = new (string icon, string name, string key, bool on, int stage, string desc)[] {
            ("medkit", "Лечение", "H", heal, 2, "Использовать аптечку: +40 HP."),
            ("i_dash", "Рывок", "Shift", dash, 4, "Короткий рывок с неуязвимостью."),
            ("i_armor", "Броня", null, armor, 6, "Укусы наносят вдвое меньше урона."),
            ("i_grenade", "Гранаты", "G", completed >= 7, 7, "Бросок гранаты по прицелу.")
        };
        foreach (var sk in skills)
        {
            var r = new Rect(c1.x, y, c1.width, 40);
            bool hv = Hover(r);
            RFill(r, hv ? new Color(0.17f, 0.18f, 0.2f) : UiBg2, 6f);
            Icon(new Rect(r.x + 8, r.y + 7, 26, 26), sk.icon, sk.on ? Color.white : new Color(0.3f, 0.3f, 0.3f, 0.8f));
            Txt(new Rect(r.x + 44, r.y, 130, 40), sk.name, sUiB, sk.on ? UiText : UiDim, TextAnchor.MiddleLeft);
            if (sk.on)
            {
                if (sk.key != null) { float kw = CapW(sk.key); KeyCap(new Rect(r.xMax - 10 - kw, r.y + 11, kw, 18), sk.key); }
                else Txt(new Rect(r.xMax - 110, r.y, 100, 40), "пассивно", sTiny, UiGood, TextAnchor.MiddleRight);
            }
            else
            {
                Icon(new Rect(r.xMax - 90, r.y + 13, 12, 14), "i_lock", new Color(1, 1, 1, 0.6f));
                Txt(new Rect(r.xMax - 74, r.y, 64, 40), $"этап {sk.stage}", sTiny, UiDim, TextAnchor.MiddleRight);
            }
            if (hv) focus = new InvItem { icon = sk.icon, name = "Навык: " + sk.name, hotkey = sk.key, desc = sk.desc + (sk.on ? "" : $"\nОткроется после этапа {sk.stage}.") };
            y += 44;
        }

        // ---- Column 3: details ----
        float c3w = 280;
        var c3 = new Rect(c.xMax - c3w, c.y, c3w, c.height);

        // ---- Column 2: weapons + backpack ----
        var c2 = new Rect(c1.xMax + 24, c.y, c3.x - c1.xMax - 48, c.height);
        Header(c2.x, c2.y, "ОРУЖИЕ", UiAmber);
        float ws = Mathf.Min(110f, (c2.width - 30) / 4f);
        for (int i = 0; i < 4; i++)
        {
            var r = new Rect(c2.x + i * (ws + 10), c2.y + 26, ws, ws + 26);
            bool own = hasW[i], sel = own && cur == i, hv = Hover(r);
            RFill(r, sel ? new Color(0.24f, 0.21f, 0.12f) : hv ? new Color(0.18f, 0.19f, 0.21f) : UiSlot, 8f);
            if (sel) RLine(r, UiAmber, 2f, 8f);
            var ir = new Rect(r.x + 10, r.y + 12, r.width - 20, ws - 24);
            if (own) Icon(ir, WIcons[i], Color.white);
            else { Icon(ir, WIcons[i], new Color(0, 0, 0, 0.6f)); Icon(new Rect(ir.center.x - 8, ir.center.y - 9, 16, 18), "i_lock", new Color(1, 1, 1, 0.6f)); }
            KeyCap(new Rect(r.x + 6, r.y + 6, 18, 17), (i + 1).ToString(), own);
            Txt(new Rect(r.x, r.yMax - 30, r.width, 24), own ? Player.WNames[i] : "???", sTiny, sel ? UiAmber : own ? UiText : UiDim, TextAnchor.MiddleCenter);
            if (own && i > 0) Txt(new Rect(r.x, r.y + 4, r.width - 8, 18), ammo.ToString(), sHead, ammo == 0 ? UiBad : UiText, TextAnchor.MiddleRight);
            if (hv)
            {
                focus = new InvItem { icon = WIcons[i], name = own ? Player.WNames[i] : "Оружие не найдено", hotkey = (i + 1).ToString(),
                    count = own && i > 0 ? ammo + " патр." : null,
                    desc = own ? WDesc[i] + (sel ? "\n\nЭкипировано." : "\n\nКлик — взять в руки.") : $"Награда за этап {WStage[i]}." };
                if (own && !sel && GUI.Button(r, GUIContent.none, GUIStyle.none)) { Sfx.PlayClick(); cur = i; }
            }
        }

        float by = c2.y + 26 + ws + 26 + 24;
        Header(c2.x, by, "РЮКЗАК", UiAmber);
        var items = BackpackItems();
        const int cols = 5;
        float gs = Mathf.Min(86f, (c2.width - (cols - 1) * 8) / cols);
        for (int i = 0; i < 10; i++)
        {
            var r = new Rect(c2.x + (i % cols) * (gs + 8), by + 26 + (i / cols) * (gs + 8), gs, gs);
            bool has = i < items.Count, hv = has && Hover(r);
            RFill(r, hv ? new Color(0.2f, 0.21f, 0.23f) : UiSlot, 7f);
            RLine(r, hv ? UiAmber : new Color(1, 1, 1, 0.06f), hv ? 2f : 1f, 7f);
            if (!has) continue;
            var it = items[i];
            Icon(new Rect(r.x + 12, r.y + 12, r.width - 24, r.height - 28), it.icon, Color.white);
            if (it.count != null) Txt(new Rect(r.x, r.yMax - 22, r.width - 7, 20), it.count, sHead, UiText, TextAnchor.LowerRight);
            if (it.hotkey != null) KeyCap(new Rect(r.x + 5, r.y + 5, CapW(it.hotkey) - 4, 16), it.hotkey);
            if (hv) focus = it;
        }

        float oy = by + 26 + 2 * (gs + 8) + 10;
        if (oy + 70 < c2.yMax)
        {
            Header(c2.x, oy, "ТЕКУЩАЯ ЦЕЛЬ", UiGood);
            string obj = hasKey ? "Беги к туннелю — 0 этаж, TB внизу слева."
                : completed >= 7 ? "Иди в Секьюрити — 0 этаж, KB вверху справа."
                : Areas.TitleOf("p" + (completed + 1));
            Txt(new Rect(c2.x, oy + 24, c2.width, 44), obj, sUi, UiText);
        }

        // details panel
        if (focus == null)
            focus = new InvItem { icon = WIcons[cur], name = Player.WNames[cur], hotkey = (cur + 1).ToString(), count = cur > 0 ? ammo + " патр." : null, desc = WDesc[cur] + "\n\nЭкипировано." };
        var f = focus.Value;
        RFill(c3, UiBg2, 8f);
        Header(c3.x + 16, c3.y + 14, "ОПИСАНИЕ", UiAmber);
        var big = new Rect(c3.x + 40, c3.y + 46, c3.width - 80, 140);
        RFill(big, new Color(0, 0, 0, 0.3f), 8f);
        Icon(new Rect(big.x + 20, big.y + 16, big.width - 40, big.height - 32), f.icon, Color.white);
        float dy = big.yMax + 14;
        Txt(new Rect(c3.x + 16, dy, c3.width - 32, 28), f.name, sMed, UiText); dy += 32;
        if (f.count != null) { Txt(new Rect(c3.x + 16, dy, c3.width - 32, 22), "Количество: " + f.count, sUi, UiAmber); dy += 24; }
        if (f.hotkey != null)
        {
            Txt(new Rect(c3.x + 16, dy, 80, 22), "Клавиша", sUi, UiDim, TextAnchor.MiddleLeft);
            KeyCap(new Rect(c3.x + 90, dy + 2, CapW(f.hotkey), 18), f.hotkey);
            dy += 28;
        }
        Fill(new Rect(c3.x + 16, dy + 2, c3.width - 32, 1), UiLine);
        Txt(new Rect(c3.x + 16, dy + 10, c3.width - 32, c3.yMax - dy - 20), f.desc, sUi, new Color(0.8f, 0.82f, 0.84f));
    }

    // ---------- Map ----------
    static readonly string MapMarks = "1234567SXBabc";

    static int WingAt(int c, int r) => r <= 5 ? 0 : r >= 24 ? 3 : c <= 5 ? 1 : 2;

    Texture2D HubTex()
    {
        if (hubTex != null) return hubTex;
        var a = Areas.Get("hub");
        int W = a.W, H = a.H;
        hubTex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var px = new Color[W * H];
        var wall = new Color(0.36f, 0.33f, 0.27f, 1f);
        for (int r = 0; r < H; r++)
            for (int c = 0; c < W; c++)
            {
                char ch = a.map[r][c];
                Color col = Color.clear;
                if (ch != ' ')
                {
                    col = Color.Lerp(WingCol[WingAt(c, r)], new Color(0.10f, 0.10f, 0.11f), 0.5f);
                    if (((c + r) & 1) == 0) col = Color.Lerp(col, Color.black, 0.07f);
                    if (a.portals.ContainsKey(ch)) col = Color.Lerp(col, Color.white, 0.4f);
                    else if (Areas.SolidChars.IndexOf(ch) >= 0 || "vIWM".IndexOf(ch) >= 0) col = Color.Lerp(col, Color.black, 0.35f);
                    col.a = 1f;
                }
                else if (r >= 8 && r <= 21 && c >= 8 && c <= 39)
                {
                    col = new Color(0.16f, 0.17f, 0.19f, 1f);
                    bool table = (r - 9) % 3 == 0 && (c - 10) % 4 < 2 && r <= 20 && c <= 37;
                    if (table) col = new Color(0.25f, 0.26f, 0.28f, 1f);
                }
                else
                {
                    bool near = false;
                    for (int dy = -1; dy <= 1 && !near; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int rr = r + dy, cc = c + dx;
                            if (rr >= 0 && cc >= 0 && rr < H && cc < W && a.map[rr][cc] != ' ') { near = true; break; }
                        }
                    if (near) col = wall;
                }
                px[(H - 1 - r) * W + c] = col;
            }
        hubTex.SetPixels(px);
        hubTex.Apply();
        return hubTex;
    }

    // 0 done, 1 current target, 2 locked, 3 open (neutral), 4 danger
    int MarkStatus(char ch)
    {
        if (ch >= '1' && ch <= '7') { int n = ch - '0'; return n <= completed ? 0 : n == completed + 1 ? 1 : 2; }
        if (ch == 'S') return hasKey ? 0 : completed >= 7 ? 1 : 2;
        if (ch == 'X') return hasKey ? 1 : 2;
        if (ch == 'B') return 3;
        return 4;
    }

    static string StatusText(int st) => st == 0 ? "пройдено" : st == 1 ? "цель" : st == 2 ? "закрыто" : st == 4 ? "опасно" : "открыто";

    Color MarkColor(int st) => st == 0 ? UiGood : st == 1 ? UiAmber : st == 2 ? new Color(0.36f, 0.37f, 0.40f) : st == 4 ? new Color(0.62f, 0.16f, 0.14f) : new Color(0.55f, 0.62f, 0.72f);

    static string MarkLabel(char ch) => ch == 'a' || ch == 'b' || ch == 'c' ? "!" : ch.ToString();

    void DrawJournalMap(float vw)
    {
        var c = JournalFrame(vw, 0);
        var hub = Areas.Get("hub");
        float legendW = 300;
        var mr = new Rect(c.x, c.y, c.width - legendW - 20, c.height);

        RFill(mr, new Color(0.07f, 0.085f, 0.11f, 1f), 8f);
        for (float gx = mr.x + 20; gx < mr.xMax; gx += 20) Fill(new Rect(gx, mr.y + 4, 1, mr.height - 8), new Color(0.4f, 0.6f, 1f, 0.04f));
        for (float gy = mr.y + 20; gy < mr.yMax; gy += 20) Fill(new Rect(mr.x + 4, gy, mr.width - 8, 1), new Color(0.4f, 0.6f, 1f, 0.04f));

        float ts = Mathf.Floor(Mathf.Min((mr.width - 90) / hub.W, (mr.height - 90) / hub.H));
        float mw = hub.W * ts, mh = hub.H * ts;
        float mx = Mathf.Round(mr.x + (mr.width - mw) * 0.5f), my = Mathf.Round(mr.y + (mr.height - mh) * 0.5f);
        Vector2 TileC(float col, float row) => new Vector2(mx + (col + 0.5f) * ts, my + (row + 0.5f) * ts);

        // street names around the building
        Txt(new Rect(mx, my - 30, mw, 22), "ул. КАЗЫБЕК БИ", sHead, new Color(0.6f, 0.7f, 0.85f, 0.8f), TextAnchor.MiddleCenter);
        Txt(new Rect(mx, my + mh + 8, mw, 22), "ул. ТОЛЕ БИ  ·  главный фасад", sHead, new Color(0.6f, 0.7f, 0.85f, 0.8f), TextAnchor.MiddleCenter);
        var m0 = GUI.matrix;
        GUIUtility.RotateAroundPivot(-90f, m0.MultiplyPoint3x4(new Vector3(mx - 22, my + mh * 0.5f, 0f)));
        Txt(new Rect(mx - 22 - mh * 0.5f, my + mh * 0.5f - 11, mh, 22), "пр. АБЫЛАЙ ХАНА", sHead, new Color(0.6f, 0.7f, 0.85f, 0.8f), TextAnchor.MiddleCenter);
        GUI.matrix = m0;
        GUIUtility.RotateAroundPivot(90f, m0.MultiplyPoint3x4(new Vector3(mx + mw + 22, my + mh * 0.5f, 0f)));
        Txt(new Rect(mx + mw + 22 - mh * 0.5f, my + mh * 0.5f - 11, mh, 22), "ул. ПАНФИЛОВА", sHead, new Color(0.6f, 0.7f, 0.85f, 0.8f), TextAnchor.MiddleCenter);
        GUI.matrix = m0;

        // floor plan
        GUI.DrawTexture(new Rect(mx + 3, my + 4, mw, mh), white, ScaleMode.StretchToFill, true, 0f, new Color(0, 0, 0, 0.35f), 0f, 4f);
        GUI.DrawTexture(new Rect(mx, my, mw, mh), HubTex(), ScaleMode.StretchToFill, true);

        // wing captions
        for (int w = 0; w < 4; w++)
        {
            Vector2 p = w == 0 ? TileC(31, 3.5f) : w == 3 ? TileC(23.5f, 25.5f) : w == 1 ? TileC(3.5f, 5.5f + 2) : TileC(43.5f, 5.5f + 2);
            string t = WingName[w];
            Color wc = Color.Lerp(WingCol[w], Color.white, 0.35f);
            if (w == 0 || w == 3)
            {
                string full = w == 0 ? "KB · ЗЕЛЁНЫЙ БЛОК" : "TB · СИНИЙ БЛОК";
                Txt(new Rect(p.x - 120, p.y - 11, 240, 22), full, sHead, wc, TextAnchor.MiddleCenter);
            }
            else Txt(new Rect(p.x - 30, p.y + ts * 4, 60, 22), t, sMed, wc, TextAnchor.MiddleCenter);
        }
        var cc = TileC(23.5f, 14.5f);
        Txt(new Rect(cc.x - 160, cc.y - 22, 320, 22), "СТОЛОВАЯ / COWORKING", sHead, new Color(0.75f, 0.76f, 0.78f), TextAnchor.MiddleCenter);
        Txt(new Rect(cc.x - 160, cc.y, 320, 20), "внутренний двор — прохода нет", sTiny, UiDim, TextAnchor.MiddleCenter);

        // markers
        char hoverMark = '\0'; Vector2 hoverPos = Vector2.zero;
        char hereMark = '\0';
        var marks = new List<(char ch, Vector2 p)>();
        for (int r = 0; r < hub.H; r++)
            for (int col = 0; col < hub.W; col++)
            {
                char ch = hub.map[r][col];
                if (MapMarks.IndexOf(ch) >= 0 && hub.portals.ContainsKey(ch))
                {
                    marks.Add((ch, TileC(col, r)));
                    if (hub.portals[ch] == def.key) hereMark = ch;
                }
            }

        float br = Mathf.Max(11f, ts * 0.85f);
        foreach (var (ch, p) in marks)
        {
            int st = MarkStatus(ch);
            Color mc = MarkColor(st);
            var rr = new Rect(p.x - br, p.y - br, br * 2, br * 2);
            if (st == 1)
            {
                float k = Pulse(4f);
                float g = br + 4 + 6 * k;
                RFill(new Rect(p.x - g, p.y - g, g * 2, g * 2), new Color(mc.r, mc.g, mc.b, 0.35f * (1 - k)), g);
            }
            RFill(new Rect(rr.x - 2, rr.y - 2, rr.width + 4, rr.height + 4), new Color(0.03f, 0.03f, 0.04f, 1f), br + 2);
            RFill(rr, mc, br);
            Txt(rr, MarkLabel(ch), sHead, st == 2 ? new Color(0.75f, 0.75f, 0.75f) : new Color(0.06f, 0.06f, 0.07f), TextAnchor.MiddleCenter);
            if (st == 1) Chip(new Rect(p.x - 26, rr.y - 24, 52, 18), "ЦЕЛЬ", new Color(0.1f, 0.08f, 0.02f), UiAmber);
            if (Hover(new Rect(rr.x - 3, rr.y - 3, rr.width + 6, rr.height + 6))) { hoverMark = ch; hoverPos = p; }
        }

        // you are here
        Vector2? here = null;
        if (def.key == "hub" && player != null)
        {
            var wp = player.transform.position;
            here = TileC(wp.x, hub.H - 1 - wp.y);
        }
        else if (hereMark != '\0') foreach (var (ch, p) in marks) if (ch == hereMark) here = p;
        if (here.HasValue)
        {
            var p = here.Value;
            float k = Pulse(5f);
            float g = 8 + 10 * k;
            RFill(new Rect(p.x - g, p.y - g, g * 2, g * 2), new Color(0.4f, 0.9f, 1f, 0.45f * (1 - k)), g);
            RFill(new Rect(p.x - 7, p.y - 7, 14, 14), new Color(0.02f, 0.05f, 0.08f), 7f);
            RFill(new Rect(p.x - 5, p.y - 5, 10, 10), new Color(0.45f, 0.92f, 1f), 5f);
            Chip(new Rect(p.x - 44, p.y + 12, 88, 18), "ТЫ ЗДЕСЬ", new Color(0.02f, 0.1f, 0.14f), new Color(0.45f, 0.92f, 1f));
        }

        // compass
        var cp = new Vector2(mr.xMax - 34, mr.y + 34);
        RFill(new Rect(cp.x - 18, cp.y - 18, 36, 36), new Color(0, 0, 0, 0.4f), 18f);
        Txt(new Rect(cp.x - 18, cp.y - 18, 36, 36), "С", sHead, UiAmber, TextAnchor.UpperCenter);
        Fill(new Rect(cp.x - 1, cp.y - 4, 2, 14), new Color(1, 1, 1, 0.5f));

        // ---- legend ----
        var lg = new Rect(mr.xMax + 20, c.y, legendW, c.height);
        Header(lg.x, lg.y, "ЭТАПЫ", UiAmber);
        Txt(new Rect(lg.x + 120, lg.y, legendW - 120, 20), $"{completed}/7", sHead, UiText, TextAnchor.MiddleRight);
        Bar(new Rect(lg.x, lg.y + 24, legendW, 12), completed / 7f, 0f, UiGood);
        float y = lg.y + 46;
        string rowsOrder = "1234567SX";
        foreach (char ch in rowsOrder)
        {
            string key = hub.portals[ch];
            int st = MarkStatus(ch);
            var rr = new Rect(lg.x, y, legendW, 34);
            bool hv = Hover(rr) || hoverMark == ch;
            RFill(rr, hv ? new Color(0.17f, 0.18f, 0.2f) : st == 1 ? new Color(0.2f, 0.17f, 0.08f) : UiBg2, 6f);
            var b = new Rect(rr.x + 8, rr.y + 7, 20, 20);
            RFill(b, MarkColor(st), 10f);
            Txt(b, MarkLabel(ch), sCap, st == 2 ? new Color(0.8f, 0.8f, 0.8f) : new Color(0.06f, 0.06f, 0.07f), TextAnchor.MiddleCenter);
            string title = Areas.TitleOf(key);
            int ci = title.IndexOf(": ");
            if (title.StartsWith("Этап") && ci > 0) title = title.Substring(ci + 2);
            Txt(new Rect(rr.x + 36, rr.y, legendW - 110, 34), title, sTiny, st == 2 ? UiDim : UiText, TextAnchor.MiddleLeft);
            Txt(new Rect(rr.xMax - 80, rr.y, 72, 34), StatusText(st), sTiny, MarkColor(st), TextAnchor.MiddleRight);
            y += 38;
        }

        y += 6;
        Header(lg.x, y, "ОБОЗНАЧЕНИЯ", UiAmber); y += 24;
        void Lg(float lx, float ly, Color col, string t, bool round)
        {
            RFill(new Rect(lx, ly + 4, 12, 12), col, round ? 6f : 2f);
            Txt(new Rect(lx + 18, ly, 130, 20), t, sTiny, UiText, TextAnchor.MiddleLeft);
        }
        for (int w = 0; w < 4; w++) Lg(lg.x + (w % 2) * 150, y + (w / 2) * 20, Color.Lerp(WingCol[w], new Color(0.1f, 0.1f, 0.11f), 0.3f), $"{WingName[w]} блок", false);
        y += 44;
        Lg(lg.x, y, new Color(0.45f, 0.92f, 1f), "ты здесь", true);
        Lg(lg.x + 150, y, MarkColor(4), "опасные кабинеты", true);
        Lg(lg.x, y + 20, MarkColor(3), "бункер (−1 этаж)", true);
        Lg(lg.x + 150, y + 20, MarkColor(2), "закрыто", true);

        // tooltip
        if (hoverMark != '\0')
        {
            string key = hub.portals[hoverMark];
            int st = MarkStatus(hoverMark);
            string t = Areas.TitleOf(key);
            string sub = StatusText(st).ToUpper() + (hoverMark == hereMark ? "  ·  ТЫ ЗДЕСЬ" : "");
            float tw = Mathf.Max(sUiB.CalcSize(new GUIContent(t)).x, sTiny.CalcSize(new GUIContent(sub)).x) + 28;
            var r = new Rect(hoverPos.x + 18, hoverPos.y - 24, tw, 48);
            if (r.xMax > mr.xMax) r.x = hoverPos.x - 18 - tw;
            Panel(r, new Color(0.04f, 0.04f, 0.05f, 0.97f), MarkColor(st));
            Txt(new Rect(r.x + 14, r.y + 5, tw - 20, 22), t, sUiB, UiText, TextAnchor.MiddleLeft);
            Txt(new Rect(r.x + 14, r.y + 25, tw - 20, 18), sub, sTiny, MarkColor(st), TextAnchor.MiddleLeft);
        }
    }
}

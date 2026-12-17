using System.Collections.Generic;
using UnityEngine;

public partial class Game
{
    static readonly string[] WeaponIcons = { "baton", "i_pistol", "i_shotgun", "i_rifle" };

    float hpLag = 100f;

    class TaskRow
    {
        public string text;
        public bool done;

        public TaskRow(string text, bool done)
        {
            this.text = text;
            this.done = done;
        }
    }

    void DrawHud(float scale)
    {
        if (Event.current.type == EventType.Repaint)
        {
            if (hp > hpLag) hpLag = hp;
            else hpLag = Mathf.MoveTowards(hpLag, hp, Time.unscaledDeltaTime * 25f);
        }

        bool overlay = state != GState.Play && state != GState.Dead;

        DrawVitals();
        DrawAreaTitle();
        DrawObjective();
        DrawTasks();
        DrawSequenceFlash();

        if (!overlay)
        {
            DrawWorldLabels(scale);
            DrawHotbar();
            DrawPrompt();
            DrawMessage();
            DrawHints();
        }

        if (state == GState.Play) DrawCrosshair();

        if (state == GState.Dead)
        {
            Fill(new Rect(0, 0, uiW, uiH), new Color(0.32f, 0, 0, 0.62f));
            float cy = uiH * 0.5f;
            Fill(new Rect(0, cy - 70, uiW, 120), new Color(0, 0, 0, 0.55f));
            Txt(new Rect(0, cy - 64, uiW, 60), "ТЕБЯ УКУСИЛИ", sBig, new Color(1f, 0.35f, 0.3f), TextAnchor.MiddleCenter);
            Txt(new Rect(0, cy - 4, uiW, 40), "Возврат на предыдущий этап...", sMed, UiText, TextAnchor.MiddleCenter);
        }
    }

    void DrawVitals()
    {
        float hpPart = Mathf.Clamp01(hp / maxHp);
        bool low = hpPart < 0.3f;
        Panel(new Rect(14, 12, 316, 66));

        float beat = low ? 1f + 0.12f * Pulse(9f) : 1f;
        Rect heart = new Rect(37 - 13 * beat, 32 - 12 * beat, 26 * beat, 24 * beat);
        Icon(heart, "i_heart", Color.white);

        Color hpColor = Color.Lerp(new Color(0.85f, 0.16f, 0.14f), new Color(0.36f, 0.82f, 0.36f), Mathf.InverseLerp(0.25f, 0.85f, hpPart));
        if (low) hpColor = Color.Lerp(hpColor, new Color(1f, 0.5f, 0.45f), Pulse(9f) * 0.5f);
        Bar(new Rect(58, 22, 200, 20), hpPart, Mathf.Clamp01(hpLag / maxHp), hpColor);
        Txt(new Rect(262, 20, 62, 24), Mathf.CeilToInt(Mathf.Max(0f, hp)).ToString(), sUiB, low ? UiBad : UiText, TextAnchor.MiddleLeft);

        float x = 24;
        x = StatusChip(x, 50, "i_armor", "БРОНЯ", armor);
        x = StatusChip(x, 50, "i_dash", "РЫВОК", dash);
        x = StatusChip(x, 50, "medkit", "ЛЕЧЕНИЕ", heal);
        if (!armor && !dash && !heal)
            Txt(new Rect(24, 50, 290, 22), "Навыки откроются за этапы", sTiny, UiDim, TextAnchor.MiddleLeft);
    }

    float StatusChip(float x, float y, string icon, string name, bool on)
    {
        if (!on) return x;
        float w = TextWidth(name, sTiny) + 30;
        RFill(new Rect(x, y, w, 20), new Color(1, 1, 1, 0.07f), 4f);
        Icon(new Rect(x + 3, y + 2, 16, 16), icon, Color.white);
        Txt(new Rect(x + 22, y, w - 22, 20), name, sTiny, UiText, TextAnchor.MiddleLeft);
        return x + w + 6;
    }

    void DrawAreaTitle()
    {
        string title = def.title;
        float w = TextWidth(title, sUiB) + (def.alarm ? 120 : 36);
        float y = uiW < 1180f ? 96f : 12f;
        Rect r = new Rect(uiW * 0.5f - w * 0.5f, y, w, 32);
        Panel(r);

        if (def.alarm)
        {
            RFill(new Rect(r.x + 12, r.y + 11, 10, 10), new Color(1f, 0.2f, 0.18f, 0.4f + 0.6f * Pulse(6f)), 5f);
            Txt(new Rect(r.x + 26, r.y, 80, 32), "ТРЕВОГА", sHead, new Color(1f, 0.4f, 0.35f), TextAnchor.MiddleLeft);
            Txt(new Rect(r.x + 100, r.y, w - 110, 32), title, sUiB, UiText, TextAnchor.MiddleCenter);
        }
        else
        {
            Txt(r, title, sUiB, UiText, TextAnchor.MiddleCenter);
        }
    }

    string ObjectiveText()
    {
        if (hasKey) return "Ключ у тебя! Беги к туннелю — 0 этаж, TB внизу слева.";
        if (completed >= 7) return "Все 7 этапов пройдены! Иди в Секьюрити — 0 этаж, KB вверху справа.";
        return Areas.TitleOf("p" + (completed + 1));
    }

    void DrawObjective()
    {
        Rect r = new Rect(uiW - 14 - 380, 12, 380, 78);
        Panel(r, UiBg, UiGood);
        Header(r.x + 14, r.y + 10, "ЦЕЛЬ", UiGood);

        for (int i = 0; i < 7; i++)
        {
            Rect pip = new Rect(r.xMax - 14 - (7 - i) * 25 + 3, r.y + 15, 22, 7);
            Color c = new Color(0.22f, 0.23f, 0.25f);
            if (i < completed) c = UiGood;
            else if (i == completed && !hasKey && completed < 7) c = Color.Lerp(UiAmber * 0.6f, UiAmber, Pulse());
            RFill(pip, c, 3f);
        }
        Txt(new Rect(r.x + 14, r.y + 32, r.width - 28, 42), ObjectiveText(), sUi, UiText);

        string threat = "Урон врагов x" + EnemyDamageMultiplier().ToString("0.00");
        float tw = TextWidth(threat, sTiny) + 20;
        Rect tr = new Rect(r.xMax - tw, r.yMax + 6, tw, 20);
        RFill(tr, new Color(0.3f, 0.05f, 0.05f, 0.75f), 4f);
        Txt(tr, threat, sTiny, new Color(1f, 0.6f, 0.55f), TextAnchor.MiddleCenter);
    }

    List<TaskRow> CurrentTasks()
    {
        List<TaskRow> rows = new List<TaskRow>();
        if (def.puzzle <= 0 || ps == null || ps.done) return rows;

        if (def.needKeyCard)
        {
            rows.Add(new TaskRow("Найди ключ от шкафа", ps.hasLockerKey || ps.hasCard));
            rows.Add(new TaskRow("Открой шкаф — забери карту", ps.hasCard));
            rows.Add(new TaskRow("Приложи карту к считывателю", cardDone));
        }
        if (def.needFuses)
        {
            if (def.lockerHasFuse) rows.Add(new TaskRow("Открой шкаф ключом", ps.lockerOpened));
            string fuseText = "Предохранители в щитке " + fusesIn + "/" + fuseTotal;
            if (fusesHeld > 0) fuseText += "  (в руках " + fusesHeld + ")";
            rows.Add(new TaskRow(fuseText, fusesDone));
        }
        if (def.needWord && (!def.needFuses || fusesDone))
        {
            int found = 0;
            for (int i = 0; i < 3; i++) if (ps.known[i]) found++;
            rows.Add(new TaskRow("Записки с вопросами " + found + "/3", found >= 3));
            rows.Add(new TaskRow("Введи ответ на терминале", wordDone));
        }
        if (def.needSafe)
        {
            string code = "";
            for (int i = 0; i < 3; i++)
            {
                code += ps.known[i] ? ps.safeTargets[i].ToString("D2") : "??";
                if (i < 2) code += " · ";
            }
            rows.Add(new TaskRow("Код сейфа: " + code, ps.known[0] && ps.known[1] && ps.known[2]));
            rows.Add(new TaskRow("Открой сейф", safeDone));
        }
        if (def.needCrates) rows.Add(new TaskRow("Ящики на плитах " + platesOn + "/" + plates.Count, cratesDone));
        if (def.seqLen > 0) rows.Add(new TaskRow("Кодовые рычаги " + seqProg + "/" + ps.seq.Length, seqDone));
        return rows;
    }

    void DrawTasks()
    {
        List<TaskRow> rows = CurrentTasks();
        if (rows.Count == 0) return;

        Rect r = new Rect(14, 88, 316, 40 + rows.Count * 24);
        Panel(r, UiBg, UiAmber);
        Header(r.x + 14, r.y + 10, "ГОЛОВОЛОМКА · ЭТАП " + def.puzzle, UiAmber);

        float y = r.y + 34;
        foreach (TaskRow row in rows)
        {
            Rect box = new Rect(r.x + 16, y + 4, 14, 14);
            if (row.done)
            {
                RFill(box, UiGood, 3f);
                Fill(new Rect(box.x + 4, box.y + 4, 6, 6), new Color(0.05f, 0.2f, 0.08f));
            }
            else
            {
                RLine(box, UiDim, 1.5f, 3f);
            }
            Txt(new Rect(r.x + 38, y, r.width - 46, 22), row.text, sUi, row.done ? new Color(0.6f, 0.75f, 0.6f) : UiText, TextAnchor.MiddleLeft);
            y += 24;
        }
    }

    void DrawSequenceFlash()
    {
        if (def.seqLen <= 0 || seqDone || Time.time >= seqShowUntil) return;

        float w = ps.seq.Length * 64 + 24;
        float x0 = uiW * 0.5f - w * 0.5f;
        Panel(new Rect(x0, 136, w, 96), UiBg, UiAmber);
        Txt(new Rect(x0, 142, w, 20), "ЗАПОМНИ ПОСЛЕДОВАТЕЛЬНОСТЬ", sHead, UiAmber, TextAnchor.MiddleCenter);
        for (int i = 0; i < ps.seq.Length; i++)
        {
            Rect cell = new Rect(x0 + 16 + i * 64, 168, 56, 52);
            RFill(cell, ColorOf(ps.seq[i]), 6f);
            Fill(new Rect(cell.x + 4, cell.y + 4, cell.width - 8, 6), new Color(1, 1, 1, 0.25f));
            Txt(new Rect(cell.x, cell.yMax - 18, cell.width, 16), (i + 1).ToString(), sTiny, new Color(0, 0, 0, 0.6f), TextAnchor.MiddleCenter);
        }
    }

    void DrawWorldLabels(float scale)
    {
        foreach (var label in labels)
        {
            if (Vector2.Distance(label.p, player.transform.position) > 13f) continue;
            Vector3 sp = cam.WorldToScreenPoint(label.p);
            if (sp.z < 0f) continue;

            bool locked = label.t.EndsWith("[закрыто]");
            float w = TextWidth(label.t, sTiny) + 16;
            Rect r = new Rect(sp.x / scale - w * 0.5f, (Screen.height - sp.y) / scale - 11, w, 22);
            RFill(r, new Color(0, 0, 0, 0.62f), 4f);
            RFill(new Rect(r.x, r.y, 3, r.height), locked ? UiBad : UiAmber, 1.5f);
            Txt(r, label.t, sTiny, locked ? new Color(1f, 0.7f, 0.65f) : new Color(1f, 0.95f, 0.7f), TextAnchor.MiddleCenter);
        }
    }

    void DrawHotbar()
    {
        float size = 58f;
        float gap = 6f;
        float groupGap = 18f;
        float total = 4 * size + 3 * gap + groupGap + 3 * size + 2 * gap;
        float x0 = uiW * 0.5f - total * 0.5f;
        float y = uiH - 16 - size;

        string caption = Player.WNames[cur].ToUpper();
        if (cur > 0) caption += "   ·   " + ammo + " патр.";
        float cw = TextWidth(caption, sUiB) + 24;
        float selX = x0 + cur * (size + gap) + size * 0.5f;
        Rect capRect = new Rect(Mathf.Clamp(selX - cw * 0.5f, x0, x0 + total - cw), y - 30, cw, 24);
        Chip(capRect, caption, cur > 0 && ammo == 0 ? UiBad : UiAmber, new Color(0, 0, 0, 0.6f));

        Panel(new Rect(x0 - 8, y - 6, total + 16, size + 12), new Color(0.04f, 0.045f, 0.05f, 0.82f), Color.clear);

        for (int i = 0; i < 4; i++)
        {
            Rect r = new Rect(x0 + i * (size + gap), y, size, size);
            bool owned = hasW[i];
            string count = owned && i > 0 ? ammo.ToString() : null;
            Slot(r, WeaponIcons[i], (i + 1).ToString(), owned, owned && cur == i, count, owned && i > 0 && ammo == 0);
        }

        float xi = x0 + 4 * size + 3 * gap + groupGap;
        Fill(new Rect(xi - groupGap * 0.5f, y + 8, 1, size - 16), UiLine);

        Slot(new Rect(xi, y, size, size), "medkit", "H", heal, false, heal ? medkits.ToString() : null, heal && medkits == 0);

        bool grenadesOpen = grenades > 0 || completed >= 7;
        Slot(new Rect(xi + size + gap, y, size, size), "i_grenade", "G", grenadesOpen, false, grenadesOpen ? grenades.ToString() : null, completed >= 7 && grenades == 0);

        Slot(new Rect(xi + 2 * (size + gap), y, size, size), "key", null, hasKey, hasKey, null, false);
    }

    void Slot(Rect r, string icon, string key, bool owned, bool selected, string count, bool countBad)
    {
        RFill(r, selected ? new Color(0.24f, 0.21f, 0.12f, 0.98f) : UiSlot, 6f);
        if (selected)
        {
            RLine(r, UiAmber, 2f, 6f);
            RFill(new Rect(r.x + 8, r.yMax - 3, r.width - 16, 3), UiAmber, 1.5f);
        }
        else
        {
            RLine(r, new Color(1, 1, 1, 0.08f), 1f, 6f);
        }

        Rect iconRect = new Rect(r.x + 7, r.y + 9, r.width - 14, r.height - 20);
        if (owned)
        {
            Icon(iconRect, icon, Color.white);
        }
        else
        {
            Icon(iconRect, icon, new Color(0f, 0f, 0f, 0.55f));
            Icon(new Rect(r.center.x - 6, r.center.y - 4, 12, 14), "i_lock", new Color(1, 1, 1, 0.55f));
        }

        if (key != null) KeyCap(new Rect(r.x + 3, r.y + 3, Mathf.Max(16f, KeyWidth(key) - 4), 16), key, owned);
        if (count != null) Txt(new Rect(r.x, r.yMax - 19, r.width - 5, 18), count, sHead, countBad ? UiBad : UiText, TextAnchor.LowerRight);
    }

    void DrawPrompt()
    {
        if (string.IsNullOrEmpty(prompt) || state != GState.Play) return;

        string key = null;
        string text = prompt;
        if (prompt.StartsWith("E — "))
        {
            key = "E";
            text = prompt.Substring(4);
        }

        float w = TextWidth(text, sUiB) + (key != null ? 60 : 30);
        Rect r = new Rect(uiW * 0.5f - w * 0.5f, uiH - 160, w, 34);
        Panel(r, new Color(0.06f, 0.06f, 0.07f, 0.92f), UiAmber);

        float tx = r.x + 14;
        if (key != null)
        {
            KeyCap(new Rect(tx, r.y + 7, 22, 20), key);
            tx += 32;
        }
        Txt(new Rect(tx, r.y, r.width - (tx - r.x), r.height), text, sUiB, new Color(1f, 0.96f, 0.72f), TextAnchor.MiddleLeft);
    }

    void DrawMessage()
    {
        if (Time.time >= msgUntil || state == GState.Dead) return;

        float w = Mathf.Min(820f, uiW - 40f);
        float h = sUi.CalcHeight(new GUIContent(msgText), w - 40) + 22;
        Rect r = new Rect(uiW * 0.5f - w * 0.5f, uiH - 172 - h, w, h);
        float alpha = Mathf.Clamp01((msgUntil - Time.time) * 3f);

        GUI.color = new Color(1, 1, 1, alpha);
        Panel(r, new Color(0.05f, 0.05f, 0.06f, 0.88f), new Color(0.9f, 0.9f, 0.85f, 0.6f));
        GUI.color = Color.white;
        Txt(new Rect(r.x + 20, r.y + 11, r.width - 40, r.height - 22), msgText, sUi, new Color(1, 1, 1, alpha), TextAnchor.MiddleCenter);
    }

    void DrawHints()
    {
        float x = uiW - 16;
        float y = uiH - 26;
        x = HintKey(x, y, "Esc", "пауза");
        x = HintKey(x, y, "I", "инвентарь");
        HintKey(x, y, "Tab", "карта");
    }

    float HintKey(float right, float y, string key, string label)
    {
        float lw = TextWidth(label, sTiny);
        float kw = KeyWidth(key);
        float x = right - lw;
        Txt(new Rect(x, y, lw + 4, 20), label, sTiny, UiDim, TextAnchor.MiddleLeft);
        x -= kw + 6;
        KeyCap(new Rect(x, y, kw, 19), key);
        return x - 16;
    }

    void DrawCrosshair()
    {
        Vector2 m = Event.current.mousePosition;
        Vector2 world = cam.ScreenToWorldPoint(Input.mousePosition);

        bool onEnemy = false;
        foreach (Zombie z in Zombie.Active)
        {
            if (z != null && z.ContainsPoint(world))
            {
                onEnemy = true;
                break;
            }
        }

        Color c = onEnemy ? new Color(1f, 0.3f, 0.25f) : new Color(1f, 1f, 1f, 0.9f);
        float gap = onEnemy ? 4f : 6f;
        float len = 8f;
        Color shadow = new Color(0, 0, 0, 0.6f);

        Fill(new Rect(m.x - gap - len - 1, m.y - 2, len + 2, 4), shadow);
        Fill(new Rect(m.x + gap - 1, m.y - 2, len + 2, 4), shadow);
        Fill(new Rect(m.x - 2, m.y - gap - len - 1, 4, len + 2), shadow);
        Fill(new Rect(m.x - 2, m.y + gap - 1, 4, len + 2), shadow);

        Fill(new Rect(m.x - gap - len, m.y - 1, len, 2), c);
        Fill(new Rect(m.x + gap, m.y - 1, len, 2), c);
        Fill(new Rect(m.x - 1, m.y - gap - len, 2, len), c);
        Fill(new Rect(m.x - 1, m.y + gap, 2, len), c);
        RFill(new Rect(m.x - 1.5f, m.y - 1.5f, 3, 3), c, 1.5f);
    }

    void DrawSaveIndicator()
    {
        float time = Time.unscaledTime - saveShownAt;
        if (time > 2.6f) return;

        float alpha = Mathf.Clamp01((2.6f - time) * 2f);
        bool saving = time < 0.6f && !saveFailed;
        Color accent = saveFailed ? UiBad : UiGood;
        if (saving) accent = UiAmber;

        string text = saving ? "Сохранение" : saveLabel;
        if (saving)
        {
            int dots = (int)(time * 6f) % 4;
            text += new string('.', dots);
        }

        float w = Mathf.Max(200f, TextWidth(saveLabel, sUiB) + 70f);
        float slide = Mathf.Clamp01(time * 6f);
        Rect r = new Rect(14 - (1f - slide) * 40f, uiH - 62, w, 44);

        GUI.color = new Color(1, 1, 1, alpha);
        Panel(r, new Color(0.05f, 0.055f, 0.065f, 0.92f), accent);
        DrawFloppy(new Rect(r.x + 14, r.y + 10, 24, 24), accent, saving);
        GUI.color = Color.white;

        Color textColor = new Color(UiText.r, UiText.g, UiText.b, alpha);
        Txt(new Rect(r.x + 48, r.y, w - 56, r.height), text, sUiB, textColor, TextAnchor.MiddleLeft);
    }

    void DrawFloppy(Rect r, Color color, bool blink)
    {
        Color body = color;
        if (blink) body.a *= 0.5f + 0.5f * Pulse(10f);
        Color dark = new Color(0.05f, 0.055f, 0.065f, GUI.color.a);

        RFill(r, body, 3f);
        Fill(new Rect(r.x + 5, r.y + 2, r.width - 10, 8), dark);
        Fill(new Rect(r.x + r.width - 10, r.y + 3, 3, 6), body);
        Fill(new Rect(r.x + 4, r.y + 13, r.width - 8, r.height - 15), new Color(0.92f, 0.92f, 0.9f, GUI.color.a));
        Fill(new Rect(r.x + 7, r.y + 16, r.width - 14, 1), dark);
        Fill(new Rect(r.x + 7, r.y + 19, r.width - 14, 1), dark);
    }

    void DrawHitboxes(float scale)
    {
        Color boxColor = new Color(0.2f, 1f, 0.3f, 0.9f);
        foreach (Zombie z in Zombie.Active)
        {
            if (z == null) continue;
            Bounds b = z.HitBounds();
            Vector3 min = cam.WorldToScreenPoint(b.min);
            Vector3 max = cam.WorldToScreenPoint(b.max);
            Rect r = Rect.MinMaxRect(min.x / scale, (Screen.height - max.y) / scale, max.x / scale, (Screen.height - min.y) / scale);
            RLine(r, boxColor, 1.5f, 0f);
            Txt(new Rect(r.x, r.y - 16, 120, 16), z.stats.name, sTiny, boxColor);
        }
        Txt(new Rect(14, uiH - 84, 300, 18), "F3 — хитбоксы видны", sTiny, boxColor);
    }
}

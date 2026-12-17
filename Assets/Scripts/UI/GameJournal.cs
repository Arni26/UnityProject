using System.Collections.Generic;
using UnityEngine;

public partial class Game
{
    static readonly Color[] WingColors =
    {
        new Color(0.26f, 0.66f, 0.34f),
        new Color(0.88f, 0.70f, 0.20f),
        new Color(0.84f, 0.27f, 0.24f),
        new Color(0.28f, 0.47f, 0.86f)
    };
    static readonly string[] WingNames = { "KB", "AB", "PF", "TB" };

    static readonly string[] WeaponDescriptions =
    {
        "Ближний бой. Не тратит патроны.\nЛКМ / ПКМ / F — удар.",
        "Точный одиночный выстрел. Хорош против одиночных зомби.",
        "Веер дроби — сносит толпу вблизи, но медленно стреляет.",
        "Очень высокая скорострельность, быстро тратит патроны."
    };
    static readonly int[] WeaponStage = { 0, 1, 3, 5 };

    static readonly string MapMarks = "1234567SXBabc";

    Texture2D hubTex;

    class InvItem
    {
        public string icon;
        public string name;
        public string desc;
        public string count;
        public string hotkey;
    }

    class MapMark
    {
        public char symbol;
        public Vector2 position;
    }

    Rect JournalFrame(int tab)
    {
        Fill(new Rect(0, 0, uiW, uiH), new Color(0, 0, 0, 0.62f));
        float w = Mathf.Min(1160f, uiW - 24f);
        float h = Mathf.Min(676f, uiH - 24f);
        float x = (uiW - w) * 0.5f;
        float y = (uiH - h) * 0.5f;
        Panel(new Rect(x, y, w, h), new Color(0.05f, 0.055f, 0.065f, 0.97f), Color.clear);

        string[] names = { "КАРТА КБТУ", "ИНВЕНТАРЬ" };
        string[] keys = { "M", "I" };
        for (int i = 0; i < 2; i++)
        {
            Rect tabRect = new Rect(x + 16 + i * 186, y + 14, 176, 36);
            bool active = i == tab;
            bool hover = !active && Hover(tabRect);
            Color bg = UiBg2;
            if (active) bg = UiAmber;
            else if (hover) bg = new Color(0.2f, 0.2f, 0.22f);
            RFill(tabRect, bg, 6f);
            KeyCap(new Rect(tabRect.x + 12, tabRect.y + 9, 20, 18), keys[i], !active);
            Color textColor = active ? new Color(0.1f, 0.08f, 0.03f) : UiText;
            Txt(new Rect(tabRect.x + 40, tabRect.y, tabRect.width - 44, tabRect.height), names[i], sUiB, textColor, TextAnchor.MiddleLeft);

            if (!active && GUI.Button(tabRect, GUIContent.none, GUIStyle.none))
            {
                Sfx.PlayClick();
                state = i == 0 ? GState.Map : GState.Inventory;
            }
        }

        if (w > 900f) Txt(new Rect(x + 400, y + 14, w - 560, 36), "ЖУРНАЛ ВЫЖИВШЕГО", sHead, UiDim, TextAnchor.MiddleCenter);
        if (SmallButton(new Rect(x + w - 146, y + 14, 130, 36), "ЗАКРЫТЬ  Esc"))
        {
            Sfx.PlayClick();
            state = GState.Play;
        }
        Fill(new Rect(x + 16, y + 60, w - 32, 1), UiLine);

        return new Rect(x + 20, y + 74, w - 40, h - 74 - 20);
    }

    List<InvItem> BackpackItems()
    {
        List<InvItem> list = new List<InvItem>();

        InvItem ammoItem = new InvItem();
        ammoItem.icon = "ammo";
        ammoItem.name = "Патроны";
        ammoItem.count = ammo.ToString();
        ammoItem.desc = "Общий боезапас для пистолета, дробовика и автомата. Выпадают из зомби и лежат в кабинетах.";
        list.Add(ammoItem);

        if (heal || medkits > 0)
        {
            InvItem item = new InvItem();
            item.icon = "medkit";
            item.name = "Аптечка";
            item.count = medkits.ToString();
            item.hotkey = "H";
            item.desc = "Восстанавливает 40 HP.";
            if (!heal) item.desc += "\nНавык лечения откроется после этапа 2.";
            list.Add(item);
        }

        if (grenades > 0 || completed >= 7)
        {
            InvItem item = new InvItem();
            item.icon = "i_grenade";
            item.name = "Граната";
            item.count = grenades.ToString();
            item.hotkey = "G";
            item.desc = "Бросок в сторону прицела. Взрыв раскидывает всех зомби вокруг.";
            list.Add(item);
        }

        if (hasKey)
        {
            InvItem item = new InvItem();
            item.icon = "key";
            item.name = "Ключ от туннеля";
            item.desc = "Золотой ключ с поста охраны. Открывает подземный туннель на 0 этаже (TB, внизу слева).";
            list.Add(item);
        }

        if (ps == null || def.puzzle <= 0 || ps.done) return list;

        bool keyNeeded = (def.needKeyCard && !ps.hasCard) || (def.lockerHasFuse && !ps.lockerOpened);
        if (ps.hasLockerKey && keyNeeded)
        {
            InvItem item = new InvItem();
            item.icon = "lkey";
            item.name = "Ключ от шкафчика";
            item.desc = "Маленький стальной ключ. Подходит к запертому металлическому шкафу в этой комнате.";
            list.Add(item);
        }

        if (ps.hasCard && !cardDone)
        {
            InvItem item = new InvItem();
            item.icon = "card";
            item.name = "Карта доступа";
            item.desc = "Магнитная карта сотрудника КБТУ. Приложи к считывателю у выхода.";
            list.Add(item);
        }

        if (fusesHeld > 0)
        {
            InvItem item = new InvItem();
            item.icon = "fuse";
            item.name = "Предохранитель";
            item.count = fusesHeld.ToString();
            item.desc = "Вставь в электрощиток. В щитке уже " + fusesIn + "/" + fuseTotal + ".";
            list.Add(item);
        }

        if (def.needWord || def.needSafe)
        {
            int found = 0;
            string text = "";
            for (int i = 0; i < 3; i++)
            {
                if (!ps.known[i]) continue;
                found++;
                if (def.needSafe) text += "\n• Число " + (i + 1) + ": " + ps.safeTargets[i].ToString("D2");
                else if (ps.wordClues != null && i < ps.wordClues.Length) text += "\n• " + ps.wordClues[i];
            }
            if (found > 0)
            {
                InvItem item = new InvItem();
                item.icon = "note";
                item.name = "Записки";
                item.count = found + "/3";
                item.desc = (def.needSafe ? "Найденные числа:" : "Найденные вопросы:") + text;
                list.Add(item);
            }
        }
        return list;
    }

    void DrawJournalInventory()
    {
        Rect c = JournalFrame(1);
        InvItem focus = null;

        Rect col1 = new Rect(c.x, c.y, 300, c.height);
        float detailsWidth = c.width > 1000 ? 280 : 230;
        Rect col3 = new Rect(c.xMax - detailsWidth, c.y, detailsWidth, c.height);
        Rect col2 = new Rect(col1.xMax + 24, c.y, col3.x - col1.xMax - 48, c.height);

        InvItem skillFocus = DrawSurvivorColumn(col1);
        if (skillFocus != null) focus = skillFocus;

        InvItem itemFocus = DrawEquipmentColumn(col2);
        if (itemFocus != null) focus = itemFocus;

        if (focus == null)
        {
            focus = new InvItem();
            focus.icon = WeaponIcons[cur];
            focus.name = Player.WNames[cur];
            focus.hotkey = (cur + 1).ToString();
            if (cur > 0) focus.count = ammo + " патр.";
            focus.desc = WeaponDescriptions[cur] + "\n\nЭкипировано.";
        }
        DrawDetails(col3, focus);
    }

    InvItem DrawSurvivorColumn(Rect col)
    {
        InvItem focus = null;
        Header(col.x, col.y, "ВЫЖИВШИЙ", UiAmber);

        Rect portrait = new Rect(col.x, col.y + 26, col.width, 170);
        RFill(portrait, UiBg2, 8f);
        RFill(new Rect(portrait.center.x - 46, portrait.yMax - 30, 92, 14), new Color(0, 0, 0, 0.45f), 7f);
        AnimSet set = Sheets.PlayerForWeapon(cur);
        Sprite sprite = Sprites.Get("player");
        if (set != null && set.idle != null && set.idle.Length > 0)
            sprite = set.idle[(int)(Time.unscaledTime * 3f) % set.idle.Length];
        DrawSprite(new Rect(portrait.x + 20, portrait.y + 8, portrait.width - 40, portrait.height - 20), sprite, Color.white);
        Txt(new Rect(portrait.x + 12, portrait.y + 8, 200, 20), "Студент КБТУ", sTiny, UiDim);

        float y = portrait.yMax + 12;
        Icon(new Rect(col.x, y, 22, 20), "i_heart", Color.white);
        Bar(new Rect(col.x + 28, y + 1, 200, 18), Mathf.Clamp01(hp / maxHp), Mathf.Clamp01(hpLag / maxHp), new Color(0.85f, 0.2f, 0.18f));
        Txt(new Rect(col.x + 234, y - 1, 70, 22), Mathf.CeilToInt(Mathf.Max(0, hp)) + "/" + Mathf.CeilToInt(maxHp), sUiB, UiText, TextAnchor.MiddleLeft);
        y += 28;
        Txt(new Rect(col.x, y, 300, 22), "Этапов пройдено: " + completed + "/7   ·   убито: " + kills, sUi, UiText);
        y += 22;
        Txt(new Rect(col.x, y, 300, 22), armor ? "Урон от укусов: 50% (броня)" : "Урон от укусов: 100%", sUi, armor ? UiGood : UiDim);
        y += 32;

        Header(col.x, y, "НАВЫКИ", UiAmber);
        y += 26;

        string[] icons = { "medkit", "i_dash", "i_armor", "i_grenade" };
        string[] names = { "Лечение", "Рывок", "Броня", "Гранаты" };
        string[] keys = { "H", "Shift", null, "G" };
        bool[] unlocked = { heal, dash, armor, completed >= 7 };
        int[] stages = { 2, 4, 6, 7 };
        string[] descs =
        {
            "Использовать аптечку: +40 HP.",
            "Короткий рывок с неуязвимостью.",
            "Укусы наносят вдвое меньше урона.",
            "Бросок гранаты по прицелу."
        };

        for (int i = 0; i < 4; i++)
        {
            Rect r = new Rect(col.x, y, col.width, 40);
            bool hover = Hover(r);
            RFill(r, hover ? new Color(0.17f, 0.18f, 0.2f) : UiBg2, 6f);
            Icon(new Rect(r.x + 8, r.y + 7, 26, 26), icons[i], unlocked[i] ? Color.white : new Color(0.3f, 0.3f, 0.3f, 0.8f));
            Txt(new Rect(r.x + 44, r.y, 130, 40), names[i], sUiB, unlocked[i] ? UiText : UiDim, TextAnchor.MiddleLeft);

            if (unlocked[i])
            {
                if (keys[i] != null)
                {
                    float kw = KeyWidth(keys[i]);
                    KeyCap(new Rect(r.xMax - 10 - kw, r.y + 11, kw, 18), keys[i]);
                }
                else
                {
                    Txt(new Rect(r.xMax - 110, r.y, 100, 40), "пассивно", sTiny, UiGood, TextAnchor.MiddleRight);
                }
            }
            else
            {
                Icon(new Rect(r.xMax - 90, r.y + 13, 12, 14), "i_lock", new Color(1, 1, 1, 0.6f));
                Txt(new Rect(r.xMax - 74, r.y, 64, 40), "этап " + stages[i], sTiny, UiDim, TextAnchor.MiddleRight);
            }

            if (hover)
            {
                focus = new InvItem();
                focus.icon = icons[i];
                focus.name = "Навык: " + names[i];
                focus.hotkey = keys[i];
                focus.desc = descs[i];
                if (!unlocked[i]) focus.desc += "\nОткроется после этапа " + stages[i] + ".";
            }
            y += 44;
        }
        return focus;
    }

    InvItem DrawEquipmentColumn(Rect col)
    {
        InvItem focus = null;
        Header(col.x, col.y, "ОРУЖИЕ", UiAmber);

        float ws = Mathf.Min(110f, (col.width - 30) / 4f);
        for (int i = 0; i < 4; i++)
        {
            Rect r = new Rect(col.x + i * (ws + 10), col.y + 26, ws, ws + 26);
            bool owned = hasW[i];
            bool selected = owned && cur == i;
            bool hover = Hover(r);

            Color bg = UiSlot;
            if (selected) bg = new Color(0.24f, 0.21f, 0.12f);
            else if (hover) bg = new Color(0.18f, 0.19f, 0.21f);
            RFill(r, bg, 8f);
            if (selected) RLine(r, UiAmber, 2f, 8f);

            Rect iconRect = new Rect(r.x + 10, r.y + 12, r.width - 20, ws - 24);
            if (owned)
            {
                Icon(iconRect, WeaponIcons[i], Color.white);
            }
            else
            {
                Icon(iconRect, WeaponIcons[i], new Color(0, 0, 0, 0.6f));
                Icon(new Rect(iconRect.center.x - 8, iconRect.center.y - 9, 16, 18), "i_lock", new Color(1, 1, 1, 0.6f));
            }
            KeyCap(new Rect(r.x + 6, r.y + 6, 18, 17), (i + 1).ToString(), owned);

            Color nameColor = UiDim;
            if (selected) nameColor = UiAmber;
            else if (owned) nameColor = UiText;
            Txt(new Rect(r.x, r.yMax - 30, r.width, 24), owned ? Player.WNames[i] : "???", sTiny, nameColor, TextAnchor.MiddleCenter);
            if (owned && i > 0) Txt(new Rect(r.x, r.y + 4, r.width - 8, 18), ammo.ToString(), sHead, ammo == 0 ? UiBad : UiText, TextAnchor.MiddleRight);

            if (hover)
            {
                focus = new InvItem();
                focus.icon = WeaponIcons[i];
                focus.hotkey = (i + 1).ToString();
                if (owned)
                {
                    focus.name = Player.WNames[i];
                    if (i > 0) focus.count = ammo + " патр.";
                    focus.desc = WeaponDescriptions[i] + (selected ? "\n\nЭкипировано." : "\n\nКлик — взять в руки.");
                }
                else
                {
                    focus.name = "Оружие не найдено";
                    focus.desc = "Награда за этап " + WeaponStage[i] + ".";
                }

                if (owned && !selected && GUI.Button(r, GUIContent.none, GUIStyle.none))
                {
                    Sfx.PlayClick();
                    cur = i;
                }
            }
        }

        float by = col.y + 26 + ws + 26 + 24;
        Header(col.x, by, "РЮКЗАК", UiAmber);

        List<InvItem> items = BackpackItems();
        int columns = 5;
        float gs = Mathf.Min(86f, (col.width - (columns - 1) * 8) / columns);
        for (int i = 0; i < 10; i++)
        {
            Rect r = new Rect(col.x + (i % columns) * (gs + 8), by + 26 + (i / columns) * (gs + 8), gs, gs);
            bool hasItem = i < items.Count;
            bool hover = hasItem && Hover(r);
            RFill(r, hover ? new Color(0.2f, 0.21f, 0.23f) : UiSlot, 7f);
            RLine(r, hover ? UiAmber : new Color(1, 1, 1, 0.06f), hover ? 2f : 1f, 7f);
            if (!hasItem) continue;

            InvItem item = items[i];
            Icon(new Rect(r.x + 12, r.y + 12, r.width - 24, r.height - 28), item.icon, Color.white);
            if (item.count != null) Txt(new Rect(r.x, r.yMax - 22, r.width - 7, 20), item.count, sHead, UiText, TextAnchor.LowerRight);
            if (item.hotkey != null) KeyCap(new Rect(r.x + 5, r.y + 5, KeyWidth(item.hotkey) - 4, 16), item.hotkey);
            if (hover) focus = item;
        }

        float oy = by + 26 + 2 * (gs + 8) + 10;
        if (oy + 70 < col.yMax)
        {
            Header(col.x, oy, "ТЕКУЩАЯ ЦЕЛЬ", UiGood);
            Txt(new Rect(col.x, oy + 24, col.width, 44), ObjectiveText(), sUi, UiText);
        }
        return focus;
    }

    void DrawDetails(Rect col, InvItem item)
    {
        RFill(col, UiBg2, 8f);
        Header(col.x + 16, col.y + 14, "ОПИСАНИЕ", UiAmber);

        Rect big = new Rect(col.x + 30, col.y + 46, col.width - 60, 130);
        RFill(big, new Color(0, 0, 0, 0.3f), 8f);
        Icon(new Rect(big.x + 20, big.y + 16, big.width - 40, big.height - 32), item.icon, Color.white);

        float y = big.yMax + 14;
        Txt(new Rect(col.x + 16, y, col.width - 32, 28), item.name, sMed, UiText);
        y += 32;
        if (item.count != null)
        {
            Txt(new Rect(col.x + 16, y, col.width - 32, 22), "Количество: " + item.count, sUi, UiAmber);
            y += 24;
        }
        if (item.hotkey != null)
        {
            Txt(new Rect(col.x + 16, y, 80, 22), "Клавиша", sUi, UiDim, TextAnchor.MiddleLeft);
            KeyCap(new Rect(col.x + 90, y + 2, KeyWidth(item.hotkey), 18), item.hotkey);
            y += 28;
        }
        Fill(new Rect(col.x + 16, y + 2, col.width - 32, 1), UiLine);
        Txt(new Rect(col.x + 16, y + 10, col.width - 32, col.yMax - y - 20), item.desc, sUi, new Color(0.8f, 0.82f, 0.84f));
    }

    static int WingAt(int c, int r)
    {
        if (r <= 5) return 0;
        if (r >= 24) return 3;
        if (c <= 5) return 1;
        return 2;
    }

    Texture2D HubTexture()
    {
        if (hubTex != null) return hubTex;

        AreaDef hub = Areas.Get("hub");
        hubTex = new Texture2D(hub.W, hub.H, TextureFormat.RGBA32, false);
        hubTex.filterMode = FilterMode.Point;
        hubTex.wrapMode = TextureWrapMode.Clamp;
        Color wall = new Color(0.36f, 0.33f, 0.27f, 1f);

        for (int r = 0; r < hub.H; r++)
        {
            for (int c = 0; c < hub.W; c++)
            {
                char ch = hub.map[r][c];
                Color col = Color.clear;

                if (ch != ' ')
                {
                    col = Color.Lerp(WingColors[WingAt(c, r)], new Color(0.10f, 0.10f, 0.11f), 0.5f);
                    if ((c + r) % 2 == 0) col = Color.Lerp(col, Color.black, 0.07f);
                    if (hub.portals.ContainsKey(ch)) col = Color.Lerp(col, Color.white, 0.4f);
                    else if (Areas.SolidChars.IndexOf(ch) >= 0 || "vIWM".IndexOf(ch) >= 0) col = Color.Lerp(col, Color.black, 0.35f);
                    col.a = 1f;
                }
                else if (r >= 8 && r <= 21 && c >= 8 && c <= 39)
                {
                    col = new Color(0.16f, 0.17f, 0.19f, 1f);
                    bool table = (r - 9) % 3 == 0 && (c - 10) % 4 < 2 && r <= 20 && c <= 37;
                    if (table) col = new Color(0.25f, 0.26f, 0.28f, 1f);
                }
                else if (NearFloor(hub, c, r))
                {
                    col = wall;
                }

                hubTex.SetPixel(c, hub.H - 1 - r, col);
            }
        }
        hubTex.Apply();
        return hubTex;
    }

    static bool NearFloor(AreaDef area, int c, int r)
    {
        for (int dy = -1; dy <= 1; dy++)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                int rr = r + dy;
                int cc = c + dx;
                if (rr < 0 || cc < 0 || rr >= area.H || cc >= area.W) continue;
                if (area.map[rr][cc] != ' ') return true;
            }
        }
        return false;
    }

    int MarkStatus(char ch)
    {
        if (ch >= '1' && ch <= '7')
        {
            int n = ch - '0';
            if (n <= completed) return 0;
            if (n == completed + 1) return 1;
            return 2;
        }
        if (ch == 'S')
        {
            if (hasKey) return 0;
            if (completed >= 7) return 1;
            return 2;
        }
        if (ch == 'X') return hasKey ? 1 : 2;
        if (ch == 'B') return 3;
        return 4;
    }

    static string StatusText(int status)
    {
        switch (status)
        {
            case 0: return "пройдено";
            case 1: return "цель";
            case 2: return "закрыто";
            case 4: return "опасно";
            default: return "открыто";
        }
    }

    Color MarkColor(int status)
    {
        switch (status)
        {
            case 0: return UiGood;
            case 1: return UiAmber;
            case 2: return new Color(0.36f, 0.37f, 0.40f);
            case 4: return new Color(0.62f, 0.16f, 0.14f);
            default: return new Color(0.55f, 0.62f, 0.72f);
        }
    }

    static string MarkLabel(char ch)
    {
        if (ch == 'a' || ch == 'b' || ch == 'c') return "!";
        return ch.ToString();
    }

    void DrawJournalMap()
    {
        Rect c = JournalFrame(0);
        AreaDef hub = Areas.Get("hub");
        float legendWidth = c.width > 900 ? 300 : 240;
        Rect mapRect = new Rect(c.x, c.y, c.width - legendWidth - 20, c.height);

        RFill(mapRect, new Color(0.07f, 0.085f, 0.11f, 1f), 8f);
        for (float gx = mapRect.x + 20; gx < mapRect.xMax; gx += 20)
            Fill(new Rect(gx, mapRect.y + 4, 1, mapRect.height - 8), new Color(0.4f, 0.6f, 1f, 0.04f));
        for (float gy = mapRect.y + 20; gy < mapRect.yMax; gy += 20)
            Fill(new Rect(mapRect.x + 4, gy, mapRect.width - 8, 1), new Color(0.4f, 0.6f, 1f, 0.04f));

        float tile = Mathf.Floor(Mathf.Min((mapRect.width - 90) / hub.W, (mapRect.height - 90) / hub.H));
        float mw = hub.W * tile;
        float mh = hub.H * tile;
        float mx = Mathf.Round(mapRect.x + (mapRect.width - mw) * 0.5f);
        float my = Mathf.Round(mapRect.y + (mapRect.height - mh) * 0.5f);

        DrawStreetNames(mx, my, mw, mh);

        GUI.DrawTexture(new Rect(mx + 3, my + 4, mw, mh), white, ScaleMode.StretchToFill, true, 0f, new Color(0, 0, 0, 0.35f), 0f, 4f);
        GUI.DrawTexture(new Rect(mx, my, mw, mh), HubTexture(), ScaleMode.StretchToFill, true);

        DrawWingCaptions(mx, my, tile);

        List<MapMark> marks = new List<MapMark>();
        char hereMark = '\0';
        for (int r = 0; r < hub.H; r++)
        {
            for (int col = 0; col < hub.W; col++)
            {
                char ch = hub.map[r][col];
                if (MapMarks.IndexOf(ch) < 0 || !hub.portals.ContainsKey(ch)) continue;
                MapMark mark = new MapMark();
                mark.symbol = ch;
                mark.position = TileCenter(mx, my, tile, col, r);
                marks.Add(mark);
                if (hub.portals[ch] == def.key) hereMark = ch;
            }
        }

        MapMark hovered = DrawMapMarks(marks, tile);
        DrawYouAreHere(marks, hereMark, hub, mx, my, tile);

        Vector2 compass = new Vector2(mapRect.xMax - 34, mapRect.y + 34);
        RFill(new Rect(compass.x - 18, compass.y - 18, 36, 36), new Color(0, 0, 0, 0.4f), 18f);
        Txt(new Rect(compass.x - 18, compass.y - 18, 36, 36), "С", sHead, UiAmber, TextAnchor.UpperCenter);
        Fill(new Rect(compass.x - 1, compass.y - 4, 2, 14), new Color(1, 1, 1, 0.5f));

        DrawMapLegend(new Rect(mapRect.xMax + 20, c.y, legendWidth, c.height), hub, hovered);

        if (hovered != null) DrawMapTooltip(hovered, hereMark, hub, mapRect);
    }

    static Vector2 TileCenter(float mx, float my, float tile, float col, float row)
    {
        return new Vector2(mx + (col + 0.5f) * tile, my + (row + 0.5f) * tile);
    }

    void DrawStreetNames(float mx, float my, float mw, float mh)
    {
        Color streetColor = new Color(0.6f, 0.7f, 0.85f, 0.8f);
        Txt(new Rect(mx, my - 30, mw, 22), "ул. КАЗЫБЕК БИ", sHead, streetColor, TextAnchor.MiddleCenter);
        Txt(new Rect(mx, my + mh + 8, mw, 22), "ул. ТОЛЕ БИ  ·  главный фасад", sHead, streetColor, TextAnchor.MiddleCenter);

        Matrix4x4 saved = GUI.matrix;
        Vector3 leftPivot = saved.MultiplyPoint3x4(new Vector3(mx - 22, my + mh * 0.5f, 0f));
        GUIUtility.RotateAroundPivot(-90f, leftPivot);
        Txt(new Rect(mx - 22 - mh * 0.5f, my + mh * 0.5f - 11, mh, 22), "пр. АБЫЛАЙ ХАНА", sHead, streetColor, TextAnchor.MiddleCenter);
        GUI.matrix = saved;

        Vector3 rightPivot = saved.MultiplyPoint3x4(new Vector3(mx + mw + 22, my + mh * 0.5f, 0f));
        GUIUtility.RotateAroundPivot(90f, rightPivot);
        Txt(new Rect(mx + mw + 22 - mh * 0.5f, my + mh * 0.5f - 11, mh, 22), "ул. ПАНФИЛОВА", sHead, streetColor, TextAnchor.MiddleCenter);
        GUI.matrix = saved;
    }

    void DrawWingCaptions(float mx, float my, float tile)
    {
        Vector2 top = TileCenter(mx, my, tile, 31, 3.5f);
        Vector2 bottom = TileCenter(mx, my, tile, 23.5f, 25.5f);
        Vector2 left = TileCenter(mx, my, tile, 3.5f, 7.5f);
        Vector2 right = TileCenter(mx, my, tile, 43.5f, 7.5f);

        Txt(new Rect(top.x - 120, top.y - 11, 240, 22), "KB · ЗЕЛЁНЫЙ БЛОК", sHead, Color.Lerp(WingColors[0], Color.white, 0.35f), TextAnchor.MiddleCenter);
        Txt(new Rect(bottom.x - 120, bottom.y - 11, 240, 22), "TB · СИНИЙ БЛОК", sHead, Color.Lerp(WingColors[3], Color.white, 0.35f), TextAnchor.MiddleCenter);
        Txt(new Rect(left.x - 30, left.y + tile * 4, 60, 22), "AB", sMed, Color.Lerp(WingColors[1], Color.white, 0.35f), TextAnchor.MiddleCenter);
        Txt(new Rect(right.x - 30, right.y + tile * 4, 60, 22), "PF", sMed, Color.Lerp(WingColors[2], Color.white, 0.35f), TextAnchor.MiddleCenter);

        Vector2 center = TileCenter(mx, my, tile, 23.5f, 14.5f);
        Txt(new Rect(center.x - 160, center.y - 22, 320, 22), "СТОЛОВАЯ / COWORKING", sHead, new Color(0.75f, 0.76f, 0.78f), TextAnchor.MiddleCenter);
        Txt(new Rect(center.x - 160, center.y, 320, 20), "внутренний двор — прохода нет", sTiny, UiDim, TextAnchor.MiddleCenter);
    }

    MapMark DrawMapMarks(List<MapMark> marks, float tile)
    {
        MapMark hovered = null;
        float radius = Mathf.Max(11f, tile * 0.85f);

        foreach (MapMark mark in marks)
        {
            int status = MarkStatus(mark.symbol);
            Color color = MarkColor(status);
            Vector2 p = mark.position;
            Rect r = new Rect(p.x - radius, p.y - radius, radius * 2, radius * 2);

            if (status == 1)
            {
                float k = Pulse(4f);
                float g = radius + 4 + 6 * k;
                RFill(new Rect(p.x - g, p.y - g, g * 2, g * 2), new Color(color.r, color.g, color.b, 0.35f * (1 - k)), g);
            }
            RFill(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), new Color(0.03f, 0.03f, 0.04f, 1f), radius + 2);
            RFill(r, color, radius);
            Color labelColor = status == 2 ? new Color(0.75f, 0.75f, 0.75f) : new Color(0.06f, 0.06f, 0.07f);
            Txt(r, MarkLabel(mark.symbol), sHead, labelColor, TextAnchor.MiddleCenter);

            if (status == 1) Chip(new Rect(p.x - 26, r.y - 24, 52, 18), "ЦЕЛЬ", new Color(0.1f, 0.08f, 0.02f), UiAmber);
            if (Hover(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6))) hovered = mark;
        }
        return hovered;
    }

    void DrawYouAreHere(List<MapMark> marks, char hereMark, AreaDef hub, float mx, float my, float tile)
    {
        bool found = false;
        Vector2 p = Vector2.zero;

        if (def.key == "hub" && player != null)
        {
            Vector3 wp = player.transform.position;
            p = TileCenter(mx, my, tile, wp.x, hub.H - 1 - wp.y);
            found = true;
        }
        else
        {
            foreach (MapMark mark in marks)
            {
                if (mark.symbol == hereMark)
                {
                    p = mark.position;
                    found = true;
                }
            }
        }
        if (!found) return;

        float k = Pulse(5f);
        float g = 8 + 10 * k;
        Color cyan = new Color(0.45f, 0.92f, 1f);
        RFill(new Rect(p.x - g, p.y - g, g * 2, g * 2), new Color(0.4f, 0.9f, 1f, 0.45f * (1 - k)), g);
        RFill(new Rect(p.x - 7, p.y - 7, 14, 14), new Color(0.02f, 0.05f, 0.08f), 7f);
        RFill(new Rect(p.x - 5, p.y - 5, 10, 10), cyan, 5f);
        Chip(new Rect(p.x - 44, p.y + 12, 88, 18), "ТЫ ЗДЕСЬ", new Color(0.02f, 0.1f, 0.14f), cyan);
    }

    void DrawMapLegend(Rect r, AreaDef hub, MapMark hovered)
    {
        Header(r.x, r.y, "ЭТАПЫ", UiAmber);
        Txt(new Rect(r.x + 120, r.y, r.width - 120, 20), completed + "/7", sHead, UiText, TextAnchor.MiddleRight);
        Bar(new Rect(r.x, r.y + 24, r.width, 12), completed / 7f, 0f, UiGood);

        float y = r.y + 46;
        string order = "1234567SX";
        foreach (char ch in order)
        {
            int status = MarkStatus(ch);
            Rect row = new Rect(r.x, y, r.width, 34);
            bool hover = Hover(row) || (hovered != null && hovered.symbol == ch);

            Color bg = UiBg2;
            if (hover) bg = new Color(0.17f, 0.18f, 0.2f);
            else if (status == 1) bg = new Color(0.2f, 0.17f, 0.08f);
            RFill(row, bg, 6f);

            Rect badge = new Rect(row.x + 8, row.y + 7, 20, 20);
            RFill(badge, MarkColor(status), 10f);
            Color badgeText = status == 2 ? new Color(0.8f, 0.8f, 0.8f) : new Color(0.06f, 0.06f, 0.07f);
            Txt(badge, MarkLabel(ch), sCap, badgeText, TextAnchor.MiddleCenter);

            string title = Areas.TitleOf(hub.portals[ch]);
            int colon = title.IndexOf(": ");
            if (title.StartsWith("Этап") && colon > 0) title = title.Substring(colon + 2);
            Txt(new Rect(row.x + 36, row.y, r.width - 110, 34), title, sTiny, status == 2 ? UiDim : UiText, TextAnchor.MiddleLeft);
            Txt(new Rect(row.xMax - 80, row.y, 72, 34), StatusText(status), sTiny, MarkColor(status), TextAnchor.MiddleRight);
            y += 38;
        }

        y += 6;
        if (y + 90 > r.yMax) return;
        Header(r.x, y, "ОБОЗНАЧЕНИЯ", UiAmber);
        y += 24;
        float half = r.width * 0.5f;
        for (int w = 0; w < 4; w++)
        {
            Color wingColor = Color.Lerp(WingColors[w], new Color(0.1f, 0.1f, 0.11f), 0.3f);
            LegendItem(r.x + (w % 2) * half, y + (w / 2) * 20, wingColor, WingNames[w] + " блок", false);
        }
        y += 44;
        LegendItem(r.x, y, new Color(0.45f, 0.92f, 1f), "ты здесь", true);
        LegendItem(r.x + half, y, MarkColor(4), "опасные кабинеты", true);
        LegendItem(r.x, y + 20, MarkColor(3), "бункер (−1 этаж)", true);
        LegendItem(r.x + half, y + 20, MarkColor(2), "закрыто", true);
    }

    void LegendItem(float x, float y, Color color, string text, bool round)
    {
        RFill(new Rect(x, y + 4, 12, 12), color, round ? 6f : 2f);
        Txt(new Rect(x + 18, y, 130, 20), text, sTiny, UiText, TextAnchor.MiddleLeft);
    }

    void DrawMapTooltip(MapMark mark, char hereMark, AreaDef hub, Rect mapRect)
    {
        int status = MarkStatus(mark.symbol);
        string title = Areas.TitleOf(hub.portals[mark.symbol]);
        string sub = StatusText(status).ToUpper();
        if (mark.symbol == hereMark) sub += "  ·  ТЫ ЗДЕСЬ";

        float w = Mathf.Max(TextWidth(title, sUiB), TextWidth(sub, sTiny)) + 28;
        Rect r = new Rect(mark.position.x + 18, mark.position.y - 24, w, 48);
        if (r.xMax > mapRect.xMax) r.x = mark.position.x - 18 - w;

        Panel(r, new Color(0.04f, 0.04f, 0.05f, 0.97f), MarkColor(status));
        Txt(new Rect(r.x + 14, r.y + 5, w - 20, 22), title, sUiB, UiText, TextAnchor.MiddleLeft);
        Txt(new Rect(r.x + 14, r.y + 25, w - 20, 18), sub, sTiny, MarkColor(status), TextAnchor.MiddleLeft);
    }
}

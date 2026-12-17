using UnityEngine;

public partial class Game
{
    string menuSaveInfo;

    static readonly string[] ControlsList =
    {
        "WASD / Стрелки", "движение",
        "Мышь + ЛКМ", "прицел и выстрел",
        "ПКМ / F", "удар дубинкой",
        "E", "действие",
        "1–4 / Колесо", "смена оружия",
        "Shift", "бег / рывок",
        "H / G", "аптечка / граната",
        "Tab / M, I", "карта, инвентарь",
        "Esc", "пауза"
    };

    void OnGUI()
    {
        if (sTxt == null) InitGUI();

        float screenW = Screen.width;
        float screenH = Screen.height;
        float scale = Mathf.Min(screenH / 720f, screenW / 960f);
        uiW = screenW / scale;
        uiH = screenH / scale;
        Rect full = new Rect(0, 0, screenW, screenH);

        bool menuScreen = state == GState.Title || state == GState.Intro || state == GState.Win;
        bool settingsFromMenu = state == GState.Settings && settingsReturn == GState.Title;

        if (!menuScreen && !settingsFromMenu)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(full, vign);
            if (def != null && def.alarm) Fill(full, new Color(1, 0, 0, Pulse(3f) * 0.09f));
            if (hurtFlash > 0f) Fill(full, new Color(0.85f, 0, 0, Mathf.Clamp01(hurtFlash) * 0.7f));
        }

        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

        if (state == GState.Title)
        {
            DrawMainMenu();
            return;
        }
        if (settingsFromMenu)
        {
            DrawMenuBackground();
            DrawSettings();
            return;
        }
        if (state == GState.Intro)
        {
            DrawIntro();
            return;
        }
        if (state == GState.Win)
        {
            DrawWin();
            return;
        }

        DrawHud(scale);
        if (state == GState.Word) DrawWordTerminal();
        if (state == GState.Safe) DrawSafeModal();
        if (state == GState.Map) DrawJournalMap();
        if (state == GState.Inventory) DrawJournalInventory();
        if (state == GState.Pause) DrawPause();
        if (state == GState.Settings) DrawSettings();
        DrawSaveIndicator();
        if (showHitboxes) DrawHitboxes(scale);
    }

    void DrawStoryTex(Texture2D tex, float dim)
    {
        Fill(new Rect(0, 0, uiW, uiH), Color.black);
        if (tex == null) return;
        GUI.color = new Color(dim, dim, dim, 1f);
        GUI.DrawTexture(new Rect(0, 0, uiW, uiH), tex, ScaleMode.ScaleAndCrop);
        GUI.color = Color.white;
    }

    void DrawMenuBackground()
    {
        DrawStoryTex(storyTex[0], 0.55f);
        for (int i = 0; i < 40; i++)
        {
            float a = 0.85f * (1f - i / 40f);
            Fill(new Rect(i * 14f, 0, 14f, uiH), new Color(0, 0, 0, a));
        }
    }

    void DrawMainMenu()
    {
        DrawMenuBackground();

        float x = 70f;
        float y = uiH * 0.5f - 250f;
        Txt(new Rect(x, y, 600, 60), "KBTU", sBig, UiAmber, TextAnchor.MiddleLeft);
        Txt(new Rect(x + 2, y + 52, 600, 40), "O U T B R E A K", sMed, UiText, TextAnchor.MiddleLeft);
        Txt(new Rect(x + 2, y + 96, 420, 44), "2D survival horror в университете КБТУ.\n7 этапов, 7 головоломок и побег через туннель.", sUi, UiDim);

        float by = y + 170;
        float bw = 330f;
        bool hasSave = SaveSystem.HasSave();
        if (hasSave && menuSaveInfo == null) menuSaveInfo = SaveInfo();

        if (MenuButton(new Rect(x, by, bw, 56), "ПРОДОЛЖИТЬ", hasSave ? menuSaveInfo : "Сохранений пока нет", hasSave))
            LoadGame();
        by += 66;

        if (MenuButton(new Rect(x, by, bw, 48), "НОВАЯ ИГРА"))
        {
            if (hasSave) confirmNewGame = true;
            else StartNewGame();
        }
        by += 58;

        if (MenuButton(new Rect(x, by, bw, 48), "НАСТРОЙКИ")) OpenSettings(GState.Title);
        by += 58;

        if (MenuButton(new Rect(x, by, bw, 48), "ВЫХОД")) QuitGame();

        if (uiW > 1000f) DrawControlsCard(new Rect(uiW - 380, uiH * 0.5f - 200, 320, 330));

        int wins = PlayerPrefs.GetInt("wins", 0);
        string footer = "Версия " + Application.version + "   ·   Побегов из КБТУ: " + wins;
        Txt(new Rect(uiW - 520, uiH - 34, 500, 24), footer, sTiny, UiDim, TextAnchor.MiddleRight);
        Txt(new Rect(20, uiH - 34, 400, 24), "KBTU Game Dev · 2026", sTiny, UiDim, TextAnchor.MiddleLeft);

        if (confirmNewGame) DrawConfirmNewGame();
    }

    void DrawControlsCard(Rect r)
    {
        Panel(r, new Color(0.05f, 0.055f, 0.065f, 0.88f), UiAmber);
        Header(r.x + 18, r.y + 16, "УПРАВЛЕНИЕ", UiAmber);
        float y = r.y + 46;
        for (int i = 0; i < ControlsList.Length; i += 2)
        {
            Txt(new Rect(r.x + 18, y, 140, 26), ControlsList[i], sUiB, UiText, TextAnchor.MiddleLeft);
            Txt(new Rect(r.x + 160, y, r.width - 170, 26), ControlsList[i + 1], sUi, UiDim, TextAnchor.MiddleLeft);
            y += 30;
        }
    }

    void DrawConfirmNewGame()
    {
        Fill(new Rect(0, 0, uiW, uiH), new Color(0, 0, 0, 0.6f));
        Rect r = new Rect(uiW * 0.5f - 230, uiH * 0.5f - 90, 460, 180);
        Panel(r, UiBg2, UiBad);
        Txt(new Rect(r.x + 20, r.y + 22, r.width - 40, 30), "Начать новую игру?", sMed, UiText, TextAnchor.MiddleCenter);
        Txt(new Rect(r.x + 20, r.y + 58, r.width - 40, 30), "Текущее сохранение будет удалено.", sUi, UiDim, TextAnchor.MiddleCenter);
        if (SmallButton(new Rect(r.x + 40, r.y + 112, 180, 42), "ДА, ЗАНОВО"))
        {
            confirmNewGame = false;
            StartNewGame();
        }
        if (SmallButton(new Rect(r.x + 240, r.y + 112, 180, 42), "ОТМЕНА"))
        {
            Sfx.PlayClick();
            confirmNewGame = false;
        }
    }

    void DrawIntro()
    {
        int idx = Mathf.Clamp(introPage, 0, IntroCaptions.Length - 1);
        DrawStoryTex(storyTex[idx], 0.92f);
        Fill(new Rect(0, 0, uiW, 44), new Color(0, 0, 0, 0.85f));
        Fill(new Rect(0, uiH - 180, uiW, 180), new Color(0, 0, 0, 0.86f));
        Txt(new Rect(24, 10, 300, 28), "ПРОЛОГ (" + (idx + 1) + "/" + IntroCaptions.Length + ")", sTxt, UiAmber);
        Txt(new Rect(90, uiH - 162, uiW - 180, 105), IntroCaptions[idx], sMed, Color.white, TextAnchor.MiddleCenter);
        Txt(new Rect(0, uiH - 42, uiW, 30), "Пробел / клик — далее    |    Esc — пропустить", sSmall, UiDim, TextAnchor.MiddleCenter);
    }

    void DrawWin()
    {
        DrawStoryTex(storyTex[5], 0.95f);
        Fill(new Rect(0, uiH - 250, uiW, 250), new Color(0, 0, 0, 0.84f));
        Txt(new Rect(90, uiH - 236, uiW - 180, 90),
            "ТЫ ВЫБРАЛСЯ ИЗ КБТУ!\nКлюч открыл затвор подземного туннеля. Все выжившие спасены!",
            sMed, new Color(1f, 0.94f, 0.72f), TextAnchor.MiddleCenter);
        int minutes = Mathf.FloorToInt(playTime / 60f);
        int seconds = Mathf.FloorToInt(playTime % 60f);
        string stats = "Время: " + minutes + " мин " + seconds + " сек   ·   Убито зомби: " + kills;
        Txt(new Rect(0, uiH - 136, uiW, 30), stats, sUiB, UiText, TextAnchor.MiddleCenter);
        if (MenuButton(new Rect(uiW * 0.5f - 140, uiH - 90, 280, 48), "В ГЛАВНОЕ МЕНЮ"))
            NewRun(GState.Title);
    }

    void DrawPause()
    {
        Fill(new Rect(0, 0, uiW, uiH), new Color(0, 0, 0, 0.65f));
        Rect r = new Rect(uiW * 0.5f - 200, uiH * 0.5f - 240, 400, 480);
        Panel(r, new Color(0.05f, 0.055f, 0.065f, 0.97f), UiAmber);
        Txt(new Rect(r.x, r.y + 18, r.width, 40), "ПАУЗА", sBig, UiAmber, TextAnchor.MiddleCenter);

        int minutes = Mathf.FloorToInt(playTime / 60f);
        string info = "Этап " + completed + "/7  ·  " + minutes + " мин  ·  убито " + kills;
        Txt(new Rect(r.x, r.y + 62, r.width, 22), info, sUi, UiDim, TextAnchor.MiddleCenter);
        Txt(new Rect(r.x, r.y + 84, r.width, 22), "Урон врагов: x" + EnemyDamageMultiplier().ToString("0.00"), sUi, UiBad, TextAnchor.MiddleCenter);
        Txt(new Rect(r.x, r.yMax - 52, r.width, 20), LastSaveText(), sTiny, saveFailed ? UiBad : UiGood, TextAnchor.MiddleCenter);

        float bx = r.x + 40;
        float by = r.y + 124;
        float bw = r.width - 80;

        if (MenuButton(new Rect(bx, by, bw, 46), "ПРОДОЛЖИТЬ")) state = GState.Play;
        by += 56;
        if (MenuButton(new Rect(bx, by, bw, 46), "НАСТРОЙКИ")) OpenSettings(GState.Pause);
        by += 56;
        if (MenuButton(new Rect(bx, by, bw, 46), "СОХРАНИТЬ ИГРУ"))
        {
            GState old = state;
            state = GState.Play;
            SaveGame("Игра сохранена");
            state = old;
        }
        by += 56;
        if (MenuButton(new Rect(bx, by, bw, 46), "ГЛАВНОЕ МЕНЮ"))
        {
            state = GState.Play;
            ExitToMenu();
        }
        by += 56;
        if (MenuButton(new Rect(bx, by, bw, 46), "ВЫЙТИ ИЗ ИГРЫ"))
        {
            state = GState.Play;
            SaveGame();
            QuitGame();
        }

        Txt(new Rect(r.x, r.yMax - 30, r.width, 20), "Версия " + Application.version, sTiny, UiDim, TextAnchor.MiddleCenter);
    }

    void DrawSettings()
    {
        Fill(new Rect(0, 0, uiW, uiH), new Color(0, 0, 0, 0.55f));
        Rect r = new Rect(uiW * 0.5f - 290, uiH * 0.5f - 230, 580, 460);
        Panel(r, new Color(0.05f, 0.055f, 0.065f, 0.97f), UiAmber);
        Txt(new Rect(r.x, r.y + 16, r.width, 40), "НАСТРОЙКИ", sBig, UiAmber, TextAnchor.MiddleCenter);

        float y = r.y + 80;

        string modeText = GameSettings.fullscreen ? "Полный экран" : "В окне";
        if (SettingsArrows(r, y, "Режим экрана", modeText) != 0)
        {
            GameSettings.fullscreen = !GameSettings.fullscreen;
        }
        y += 52;

        int resStep = SettingsArrows(r, y, "Разрешение", GameSettings.ResolutionText());
        if (resStep != 0) GameSettings.NextResolution(resStep);
        y += 52;

        int musicStep = SettingsVolume(r, y, "Музыка", GameSettings.musicVolume);
        if (musicStep != 0)
        {
            GameSettings.musicVolume = Mathf.Clamp01(GameSettings.musicVolume + musicStep * 0.1f);
            Sfx.ApplyVolume();
            GameSettings.Save();
        }
        y += 52;

        int sfxStep = SettingsVolume(r, y, "Звуки", GameSettings.sfxVolume);
        if (sfxStep != 0)
        {
            GameSettings.sfxVolume = Mathf.Clamp01(GameSettings.sfxVolume + sfxStep * 0.1f);
            Sfx.ApplyVolume();
            Sfx.PlayClick();
            GameSettings.Save();
        }
        y += 52;

        string shakeText = GameSettings.screenShake ? "Включена" : "Выключена";
        if (SettingsArrows(r, y, "Тряска экрана", shakeText) != 0)
        {
            GameSettings.screenShake = !GameSettings.screenShake;
            GameSettings.Save();
        }
        y += 60;

        Txt(new Rect(r.x, y, r.width, 20), "Режим и разрешение применяются кнопкой «Применить»", sTiny, UiDim, TextAnchor.MiddleCenter);

        if (SmallButton(new Rect(r.x + 60, r.yMax - 70, 210, 46), "ПРИМЕНИТЬ"))
        {
            Sfx.PlayClick();
            GameSettings.ApplyScreen();
            GameSettings.Save();
        }
        if (SmallButton(new Rect(r.xMax - 270, r.yMax - 70, 210, 46), "НАЗАД (Esc)")) CloseSettings();
    }

    int SettingsArrows(Rect panel, float y, string label, string value)
    {
        Txt(new Rect(panel.x + 40, y, 200, 40), label, sUiB, UiText, TextAnchor.MiddleLeft);
        float vx = panel.x + 250;
        int result = 0;
        if (SmallButton(new Rect(vx, y + 2, 40, 36), "<")) result = -1;
        RFill(new Rect(vx + 48, y + 2, 196, 36), UiSlot, 5f);
        Txt(new Rect(vx + 48, y + 2, 196, 36), value, sUiB, UiAmber, TextAnchor.MiddleCenter);
        if (SmallButton(new Rect(vx + 252, y + 2, 40, 36), ">")) result = 1;
        if (result != 0) Sfx.PlayClick();
        return result;
    }

    int SettingsVolume(Rect panel, float y, string label, float value)
    {
        Txt(new Rect(panel.x + 40, y, 200, 40), label, sUiB, UiText, TextAnchor.MiddleLeft);
        float vx = panel.x + 250;
        int result = 0;
        if (SmallButton(new Rect(vx, y + 2, 40, 36), "-")) result = -1;
        Bar(new Rect(vx + 48, y + 10, 140, 20), value, 0f, UiAmber);
        Txt(new Rect(vx + 192, y + 2, 52, 36), Mathf.RoundToInt(value * 100) + "%", sUiB, UiText, TextAnchor.MiddleCenter);
        if (SmallButton(new Rect(vx + 252, y + 2, 40, 36), "+")) result = 1;
        return result;
    }

    void DrawWordTerminal()
    {
        float x = uiW * 0.5f - 300f;
        float y = uiH * 0.5f - 230f;
        Fill(new Rect(0, 0, uiW, uiH), new Color(0, 0, 0, 0.55f));
        Panel(new Rect(x, y, 600, 460), new Color(0.03f, 0.07f, 0.04f, 0.97f), new Color(0.25f, 0.6f, 0.32f));
        RFill(new Rect(x + 8, y + 8, 584, 38), new Color(0.1f, 0.3f, 0.14f), 5f);
        Txt(new Rect(x + 16, y + 12, 568, 30), "ТЕРМИНАЛ ДОСТУПА КБТУ — ВИКТОРИНА", sMed, new Color(0.55f, 1f, 0.65f), TextAnchor.MiddleCenter);
        Txt(new Rect(x + 22, y + 54, 556, 22), "Все три вопроса имеют один общий ответ:", sUi, new Color(0.6f, 0.8f, 0.6f));

        float cy = y + 80;
        for (int i = 0; i < 3; i++)
        {
            bool known = ps.known[i] && ps.wordClues != null && i < ps.wordClues.Length;
            string clue = known ? ps.wordClues[i] : "Вопрос " + (i + 1) + ": [записка ещё не найдена]";
            Txt(new Rect(x + 22, cy, 556, 46), clue, sUi, known ? new Color(0.85f, 1f, 0.85f) : new Color(0.55f, 0.55f, 0.55f));
            cy += 50;
        }

        Event e = Event.current;
        bool enterPressed = e.type == EventType.KeyDown && (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter);
        if (enterPressed && Time.unscaledTime >= modalLock)
        {
            SubmitWord();
            e.Use();
        }
        else
        {
            GUI.SetNextControlName("answer");
            wordInput = GUI.TextField(new Rect(x + 100, y + 244, 400, 52), wordInput, 20, sFld);
            GUI.FocusControl("answer");
        }

        Txt(new Rect(x + 20, y + 304, 560, 30), wordErr, sUi, new Color(1f, 0.42f, 0.42f), TextAnchor.MiddleCenter);
        if (SmallButton(new Rect(x + 130, y + 360, 160, 44), "ВВОД (Enter)")) SubmitWord();
        if (SmallButton(new Rect(x + 310, y + 360, 160, 44), "ОТМЕНА (Esc)")) state = GState.Play;
    }

    void DrawSafeModal()
    {
        float x = uiW * 0.5f - 280f;
        float y = uiH * 0.5f - 215f;
        Fill(new Rect(0, 0, uiW, uiH), new Color(0, 0, 0, 0.55f));
        Panel(new Rect(x, y, 560, 430), new Color(0.09f, 0.10f, 0.12f, 0.97f), UiAmber);
        RFill(new Rect(x + 8, y + 8, 544, 38), new Color(0.2f, 0.22f, 0.25f), 5f);
        Txt(new Rect(x + 16, y + 12, 520, 30), "СЕЙФ ПРЕСС-ЦЕНТРА — ШАГ " + (safeStep + 1) + "/3", sMed, new Color(1f, 0.88f, 0.48f), TextAnchor.MiddleCenter);

        for (int i = 0; i < 3; i++)
        {
            float sx = x + 95 + i * 130;
            bool ok = i < safeStep;
            RFill(new Rect(sx, y + 66, 110, 58), ok ? new Color(0.16f, 0.42f, 0.22f) : new Color(0.06f, 0.06f, 0.08f), 6f);
            string label = "??";
            if (ok) label = ps.safeTargets[i].ToString("D2");
            else if (ps.known[i]) label = "(" + ps.safeTargets[i].ToString("D2") + ")";
            Txt(new Rect(sx, y + 72, 110, 46), label, sMed, ok ? new Color(0.55f, 1f, 0.6f) : new Color(0.85f, 0.85f, 0.85f), TextAnchor.MiddleCenter);
        }

        RFill(new Rect(x + 185, y + 148, 190, 74), new Color(0.05f, 0.05f, 0.06f), 6f);
        Txt(new Rect(x + 185, y + 154, 190, 62), safeDial.ToString("D2"), sBig, new Color(1f, 0.92f, 0.55f), TextAnchor.MiddleCenter);
        RFill(new Rect(x + 60, y + 236, 440, 14), new Color(0.05f, 0.05f, 0.06f), 4f);
        RFill(new Rect(x + 60 + (safeDial / 59f) * 428f, y + 232, 12, 22), new Color(1f, 0.82f, 0.25f), 3f);

        if (SmallButton(new Rect(x + 70, y + 270, 88, 42), "-5")) TurnDial(-5);
        if (SmallButton(new Rect(x + 170, y + 270, 88, 42), "-1 (A)")) TurnDial(-1);
        if (SmallButton(new Rect(x + 302, y + 270, 88, 42), "+1 (D)")) TurnDial(1);
        if (SmallButton(new Rect(x + 402, y + 270, 88, 42), "+5")) TurnDial(5);

        Txt(new Rect(x + 20, y + 326, 520, 28), safeErr, sTxt, new Color(1f, 0.72f, 0.45f), TextAnchor.MiddleCenter);
        if (SmallButton(new Rect(x + 70, y + 364, 260, 44), "ЗАФИКСИРОВАТЬ (Пробел)")) TestDial();
        if (SmallButton(new Rect(x + 350, y + 364, 140, 44), "ВЫХОД (Esc)")) state = GState.Play;
    }
}

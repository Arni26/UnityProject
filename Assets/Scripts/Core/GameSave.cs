using System.Collections.Generic;
using UnityEngine;

public partial class Game
{
    float saveShownAt = -100f;
    float lastSaveTime = -1f;
    bool saveFailed;
    string saveLabel = "";

    void SaveGame()
    {
        SaveGame("Автосохранение");
    }

    void SaveGame(string label)
    {
        if (state == GState.Title || state == GState.Intro || state == GState.Win) return;

        SaveData data = new SaveData();
        data.completed = completed;
        data.hp = Mathf.Max(1f, hp);
        data.ammo = ammo;
        data.grenades = grenades;
        data.medkits = medkits;
        data.currentWeapon = cur;
        data.dash = dash;
        data.armor = armor;
        data.heal = heal;
        data.hasKey = hasKey;
        data.kills = kills;
        data.playTime = playTime;
        for (int i = 0; i < hasW.Length; i++) data.weapons[i] = hasW[i];
        data.taken = new List<string>(taken);

        bool ok = SaveSystem.Save(data);
        menuSaveInfo = null;
        saveFailed = !ok;
        saveLabel = ok ? label : "Ошибка сохранения!";
        saveShownAt = Time.unscaledTime;
        if (ok) lastSaveTime = Time.unscaledTime;
    }

    void LoadGame()
    {
        SaveData data = SaveSystem.Load();
        if (data == null)
        {
            StartNewGame();
            return;
        }

        NewRun(GState.Title);

        completed = data.completed;
        hp = data.hp > 0f ? data.hp : maxHp;
        ammo = data.ammo;
        grenades = data.grenades;
        medkits = data.medkits;
        dash = data.dash;
        armor = data.armor;
        heal = data.heal;
        hasKey = data.hasKey;
        kills = data.kills;
        playTime = data.playTime;

        for (int i = 0; i < hasW.Length; i++)
        {
            if (data.weapons != null && i < data.weapons.Length) hasW[i] = data.weapons[i];
        }
        hasW[0] = true;
        cur = hasW[data.currentWeapon] ? data.currentWeapon : 0;

        foreach (string id in data.taken) taken.Add(id);

        for (int i = 1; i <= completed; i++)
        {
            PState done = new PState();
            done.done = true;
            pst["p" + i] = done;
        }

        state = GState.Play;
        if (completed == 0 && !hasKey) Enter("bunker", null);
        else if (hasKey) Enter("hub", "sec");
        else Enter("hub", "p" + completed);

        Sfx.PlayDoor();
        Msg("Игра загружена. Пройдено этапов: " + completed + "/7", 4f);
    }

    string LastSaveText()
    {
        if (lastSaveTime < 0f) return "Игра ещё не сохранялась";
        int seconds = Mathf.FloorToInt(Time.unscaledTime - lastSaveTime);
        if (seconds < 10) return "Сохранено только что";
        if (seconds < 60) return "Сохранено " + seconds + " сек назад";
        return "Сохранено " + (seconds / 60) + " мин назад";
    }

    string SaveInfo()
    {
        SaveData data = SaveSystem.Load();
        if (data == null) return "";
        int minutes = Mathf.FloorToInt(data.playTime / 60f);
        return "Этап " + data.completed + "/7  ·  " + minutes + " мин  ·  " + data.savedAt;
    }
}

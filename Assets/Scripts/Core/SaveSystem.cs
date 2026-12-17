using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

[Serializable]
public class SaveData
{
    public int completed;
    public float hp;
    public int ammo;
    public int grenades;
    public int medkits;
    public int currentWeapon;
    public bool[] weapons = new bool[4];
    public bool dash;
    public bool armor;
    public bool heal;
    public bool hasKey;
    public int kills;
    public float playTime;
    public string savedAt;
    public List<string> taken = new List<string>();
}

public static class SaveSystem
{
    static string FilePath
    {
        get { return Path.Combine(Application.persistentDataPath, "kbtu_save.json"); }
    }

    public static bool HasSave()
    {
        return File.Exists(FilePath);
    }

    public static bool Save(SaveData data)
    {
        data.savedAt = DateTime.Now.ToString("dd.MM.yyyy HH:mm");
        try
        {
            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(FilePath, json);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("Не удалось сохранить игру: " + e.Message);
            return false;
        }
    }

    public static SaveData Load()
    {
        if (!HasSave()) return null;
        try
        {
            string json = File.ReadAllText(FilePath);
            return JsonUtility.FromJson<SaveData>(json);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Не удалось загрузить сохранение: " + e.Message);
            return null;
        }
    }

    public static void Delete()
    {
        if (HasSave()) File.Delete(FilePath);
    }
}

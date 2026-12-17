using System.Collections.Generic;
using UnityEngine;

public static class GameSettings
{
    public static float musicVolume = 0.6f;
    public static float sfxVolume = 0.8f;
    public static bool fullscreen = true;
    public static bool screenShake = true;
    public static int resolutionIndex = -1;

    public static List<Vector2Int> resolutions = new List<Vector2Int>();

    public static void Load()
    {
        FindResolutions();

        musicVolume = PlayerPrefs.GetFloat("musicVolume", 0.6f);
        sfxVolume = PlayerPrefs.GetFloat("sfxVolume", 0.8f);
        fullscreen = PlayerPrefs.GetInt("fullscreen", 1) == 1;
        screenShake = PlayerPrefs.GetInt("screenShake", 1) == 1;
        resolutionIndex = PlayerPrefs.GetInt("resolution", -1);

        if (resolutionIndex < 0 || resolutionIndex >= resolutions.Count)
            resolutionIndex = FindCurrentResolution();
    }

    public static void Save()
    {
        PlayerPrefs.SetFloat("musicVolume", musicVolume);
        PlayerPrefs.SetFloat("sfxVolume", sfxVolume);
        PlayerPrefs.SetInt("fullscreen", fullscreen ? 1 : 0);
        PlayerPrefs.SetInt("screenShake", screenShake ? 1 : 0);
        PlayerPrefs.SetInt("resolution", resolutionIndex);
        PlayerPrefs.Save();
    }

    public static void ApplyScreen()
    {
        if (resolutions.Count == 0) return;
        Vector2Int res = resolutions[resolutionIndex];
        FullScreenMode mode = fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
        Screen.SetResolution(res.x, res.y, mode);
    }

    public static string ResolutionText()
    {
        if (resolutions.Count == 0) return "—";
        Vector2Int res = resolutions[resolutionIndex];
        return res.x + " x " + res.y;
    }

    public static void NextResolution(int step)
    {
        if (resolutions.Count == 0) return;
        resolutionIndex += step;
        if (resolutionIndex < 0) resolutionIndex = resolutions.Count - 1;
        if (resolutionIndex >= resolutions.Count) resolutionIndex = 0;
    }

    static void FindResolutions()
    {
        resolutions.Clear();
        foreach (Resolution r in Screen.resolutions)
        {
            if (r.height < 600) continue;
            Vector2Int size = new Vector2Int(r.width, r.height);
            if (!resolutions.Contains(size)) resolutions.Add(size);
        }

        if (resolutions.Count == 0)
        {
            resolutions.Add(new Vector2Int(1280, 720));
            resolutions.Add(new Vector2Int(1600, 900));
            resolutions.Add(new Vector2Int(1920, 1080));
        }

        resolutions.Sort((a, b) => (a.x * a.y).CompareTo(b.x * b.y));
    }

    static int FindCurrentResolution()
    {
        for (int i = 0; i < resolutions.Count; i++)
        {
            if (resolutions[i].x == Screen.width && resolutions[i].y == Screen.height) return i;
        }
        return resolutions.Count - 1;
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

// Keeps the existing gameplay keys. A reset retires legacy progress without touching settings.
public static class StoryProgress
{
    private const string Prefix = "RedDust.Progress.";
    private const string KeyIndex = Prefix + "Keys";
    private const string IgnoreLegacy = Prefix + "IgnoreLegacy";
    private const string Checkpoint = Prefix + "Checkpoint";
    private static readonly Dictionary<string, int> testValues = new Dictionary<string, int>();
    private static readonly HashSet<string> writtenKeys = new HashSet<string>();
    private static bool indexLoaded;

    public static bool IsTestSession
    {
        get
        {
#if UNITY_EDITOR
            return true;
#else
            return false;
#endif
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        testValues.Clear();
        writtenKeys.Clear();
        indexLoaded = false;
    }

    public static int GetInt(string key, int fallback = 0)
    {
        if (IsTestSession)
            return testValues.TryGetValue(key, out int value) ? value : fallback;
        if (PlayerPrefs.HasKey(Prefix + key))
            return PlayerPrefs.GetInt(Prefix + key, fallback);
        return PlayerPrefs.GetInt(IgnoreLegacy) == 0 ? PlayerPrefs.GetInt(key, fallback) : fallback;
    }

    public static void SetInt(string key, int value)
    {
        if (IsTestSession)
        {
            testValues[key] = value;
            return;
        }
        LoadIndex();
        if (writtenKeys.Add(key))
            PlayerPrefs.SetString(KeyIndex, string.Join("\n", writtenKeys));
        PlayerPrefs.SetInt(Prefix + key, value);
    }

    public static void Remove(string key) => SetInt(key, 0);

    public static void Save()
    {
        if (IsTestSession) return;
        NewGameBootstrap.SaveCheckpoint();
        PlayerPrefs.Save();
    }

    internal static void ClearForNewGame()
    {
        if (IsTestSession)
        {
            testValues.Clear();
            return;
        }
        LoadIndex();
        foreach (string key in writtenKeys)
            PlayerPrefs.DeleteKey(Prefix + key);
        writtenKeys.Clear();
        PlayerPrefs.DeleteKey(KeyIndex);
        PlayerPrefs.DeleteKey(Checkpoint);
        PlayerPrefs.SetInt(IgnoreLegacy, 1);
        PlayerPrefs.Save();
    }

    internal static bool HasStoredProgress => !IsTestSession &&
        (PlayerPrefs.HasKey(Checkpoint) || PlayerPrefs.HasKey(KeyIndex));

    internal static string ReadCheckpoint() => IsTestSession ? "" : PlayerPrefs.GetString(Checkpoint);
    internal static void WriteCheckpoint(string data) => PlayerPrefs.SetString(Checkpoint, data);
    internal static bool CanReadLegacy => !IsTestSession && PlayerPrefs.GetInt(IgnoreLegacy) == 0;

    private static void LoadIndex()
    {
        if (indexLoaded) return;
        indexLoaded = true;
        writtenKeys.UnionWith(PlayerPrefs.GetString(KeyIndex).Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries));
    }
}

using System;
using System.IO;
using UnityEngine;

/// <summary>Dados salvos em disco (JSON). Serialização e persistência local de dados.</summary>
[Serializable]
public sealed class SaveData
{
    public int unlockedLevels = 1;          // quantas fases já estão liberadas
    public float[] bestTimes = new float[0]; // melhor tempo por fase (0 = ainda não concluída)
    public int[] bestDeaths = new int[0];    // menos mortes por fase
    public int character;                    // personagem escolhido
    public bool muted;
    public float musicVolume = .6f;          // 0 a 1
    public float sfxVolume = .8f;            // 0 a 1
    public bool hardMode;                    // sem checkpoints, armadilhas mais rápidas
    public float[] bestTimesHard = new float[0];
}

public static class SaveSystem
{
    private static SaveData data;
    private static string FilePath { get { return Path.Combine(Application.persistentDataPath, "fruit-rush-save.json"); } }

    public static SaveData Data
    {
        get
        {
            if (data == null) Load();
            return data;
        }
    }

    public static void Load()
    {
        try
        {
            data = File.Exists(FilePath) ? JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath)) : new SaveData();
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Não foi possível ler o save, começando do zero: " + exception.Message);
            data = new SaveData();
        }
        if (data == null) data = new SaveData();
        EnsureSize(LevelData.Levels.Length);
    }

    public static void Save()
    {
        try { File.WriteAllText(FilePath, JsonUtility.ToJson(Data, true)); }
        catch (Exception exception) { Debug.LogWarning("Não foi possível salvar: " + exception.Message); }
    }

    /// <summary>Registra a conclusão de uma fase. Retorna true se foi um novo recorde de tempo.</summary>
    public static bool RegisterLevelComplete(int levelIndex, float time, int deaths)
    {
        EnsureSize(LevelData.Levels.Length);
        float[] times = data.hardMode ? data.bestTimesHard : data.bestTimes;
        bool record = times[levelIndex] <= 0f || time < times[levelIndex];
        if (record) times[levelIndex] = time;
        if (data.bestDeaths[levelIndex] < 0 || deaths < data.bestDeaths[levelIndex]) data.bestDeaths[levelIndex] = deaths;
        data.unlockedLevels = Mathf.Clamp(Mathf.Max(data.unlockedLevels, levelIndex + 2), 1, LevelData.Levels.Length);
        Save();
        return record;
    }

    public static void ResetProgress()
    {
        SaveData old = Data;
        data = new SaveData { muted = old.muted, character = old.character, musicVolume = old.musicVolume, sfxVolume = old.sfxVolume, hardMode = old.hardMode };
        EnsureSize(LevelData.Levels.Length);
        Save();
    }

    private static void EnsureSize(int levels)
    {
        if (data.bestTimes == null || data.bestTimes.Length != levels) Array.Resize(ref data.bestTimes, levels);
        if (data.bestTimesHard == null || data.bestTimesHard.Length != levels) Array.Resize(ref data.bestTimesHard, levels);
        if (data.bestDeaths == null || data.bestDeaths.Length != levels)
        {
            int old = data.bestDeaths == null ? 0 : data.bestDeaths.Length;
            Array.Resize(ref data.bestDeaths, levels);
            for (int i = old; i < levels; i++) data.bestDeaths[i] = -1;
        }
        data.unlockedLevels = Mathf.Clamp(data.unlockedLevels, 1, levels);
    }

    public static string FormatTime(float seconds)
    {
        int s = Mathf.FloorToInt(seconds);
        return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
    }
}

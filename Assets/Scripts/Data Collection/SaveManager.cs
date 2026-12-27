using System;
using System.IO;
using UnityEngine;

[Serializable]
public class SaveData
{
    public int version = 1;
    public double playTimeSeconds;
    public int encounters;
}

public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }
    public SaveData Data { get; private set; } = new SaveData();

    const float AutosaveInterval = 60f;
    string path;
    float sinceLastSave;

    void Awake()
    {
        if (Instance != null) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        path = Path.Combine(Application.persistentDataPath, "save.json");
        Load();
    }

    void Update()
    {
        // Clamp so a long hitch (e.g. resuming from sleep) doesn't add minutes at once.
        float dt = Mathf.Min(Time.unscaledDeltaTime, 1f);
        Data.playTimeSeconds += dt;
        sinceLastSave += dt;
        if (sinceLastSave >= AutosaveInterval) Save();
    }

    public void RegisterEncounter()
    {
        Data.encounters++;
        Save();
    }

    public string PlayTimeText()
    {
        var t = TimeSpan.FromSeconds(Data.playTimeSeconds);
        return $"{(int)t.TotalHours}:{t.Minutes:00}:{t.Seconds:00}";
    }

    void Load()
    {
        try
        {
            if (File.Exists(path))
                Data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path)) ?? new SaveData();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Save file unreadable, starting fresh: {e.Message}");
            Data = new SaveData();
        }
    }

    public void Save()
    {
        sinceLastSave = 0f;
        try
        {
            // Write to a temp file first so a crash mid-write can't corrupt the real save.
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(Data));
            if (File.Exists(path)) File.Replace(tmp, path, null);
            else File.Move(tmp, path);
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Save failed: {e.Message}");
        }
    }

    void OnApplicationPause(bool paused) { if (paused) Save(); }
    void OnApplicationQuit() { Save(); }
}
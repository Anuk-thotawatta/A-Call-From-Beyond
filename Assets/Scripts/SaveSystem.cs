using System;
using System.IO;
using UnityEngine;

[Serializable]
public class SaveData
{
    public int version = 1;
    public GameStateData state;
    public bool hasPosition;
    public Vector3 position;
    public float yaw;
}

public static class SaveSystem
{
    // Set by Continue / Retry, consumed by SaveManager in the Game scene
    public static SaveData Pending;

    static string PathFile => Path.Combine(Application.persistentDataPath, "save.json");

    public static bool HasSave => File.Exists(PathFile);

    public static void Write(SaveData data)
    {
        try
        {
            string tmp = PathFile + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(data, true));
            if (File.Exists(PathFile)) File.Delete(PathFile);
            File.Move(tmp, PathFile);   // write-then-swap so a crash can't leave a half-written save
        }
        catch (Exception e) { Debug.LogError("Save failed: " + e.Message); }
    }

    public static bool TryRead(out SaveData data)
    {
        data = null;
        try
        {
            if (!File.Exists(PathFile)) return false;
            data = JsonUtility.FromJson<SaveData>(File.ReadAllText(PathFile));
            return data != null && data.state != null;
        }
        catch (Exception e) { Debug.LogError("Load failed: " + e.Message); return false; }
    }

    public static void Delete()
    {
        Pending = null;
        if (File.Exists(PathFile)) File.Delete(PathFile);
    }
}
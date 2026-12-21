using System.IO;
using UnityEngine;

public class DataSaver
{
#if UNITY_WEBGL && !UNITY_EDITOR
    private const string WebSaveKey = "IdleChill.GameData";
#endif

    public void SaveGameData(SaveData saveData)
    {
        GameData gameData = new GameData(saveData);
        string json = JsonUtility.ToJson(gameData, true);

#if UNITY_WEBGL && !UNITY_EDITOR
        // PlayerPrefs writes Web saves to the browser's persistent storage.
        PlayerPrefs.SetString(WebSaveKey, json);
        PlayerPrefs.Save();
#else
        File.WriteAllText(GetSavePath(), json);
#endif
    }

    public GameData LoadGameData()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (PlayerPrefs.HasKey(WebSaveKey))
            return JsonUtility.FromJson<GameData>(PlayerPrefs.GetString(WebSaveKey));

        // Read saves made by the older Web build if they are available.
        string oldPath = Path.Combine("idbfs", Application.productName, "saveAntData");
        if (File.Exists(oldPath))
            return JsonUtility.FromJson<GameData>(File.ReadAllText(oldPath));
#else
        string path = GetSavePath();
        if (File.Exists(path))
            return JsonUtility.FromJson<GameData>(File.ReadAllText(path));
#endif
        SaveData newSave = new SaveData();
        SaveGameData(newSave);
        return new GameData(newSave);
    }

    public void ResetData()
    {
        SaveGameData(new SaveData());
    }

#if !UNITY_WEBGL || UNITY_EDITOR
    private string GetSavePath()
    {
        return Path.Combine(Application.persistentDataPath, "gameData.json");
    }
#endif
}

[System.Serializable]
public class GameData
{
    public SaveData SaveData;

    public GameData(SaveData saveData)
    {
        SaveData = saveData;
    }
}

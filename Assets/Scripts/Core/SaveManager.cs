using System.IO;
using UnityEngine;

public class SaveManager : MonoBehaviour
{
    public static SaveManager Instance { get; private set; }

    public PlayerData PlayerData { get; private set; }

    private string savePath;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        savePath = Path.Combine(Application.persistentDataPath, "player.json");
        Load(); // Данные подгружаются сразу при инициализации синглтона!
    }

    public void Load()
    {
        if (File.Exists(savePath))
        {
            try
            {
                string json = File.ReadAllText(savePath);
                PlayerData = JsonUtility.FromJson<PlayerData>(json);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"Ошибка чтения файла сохранения: {e.Message}");
                PlayerData = null;
            }
        }

        if (PlayerData == null)
        {
            PlayerData = new PlayerData();
            Save();
        }
    }

    public void Save()
    {
        if (PlayerData == null)
            PlayerData = new PlayerData();

        string json = JsonUtility.ToJson(PlayerData, true);
        File.WriteAllText(savePath, json);
    }

    public bool HasNickname()
    {
        return PlayerData != null && !string.IsNullOrWhiteSpace(PlayerData.Nickname);
    }
}
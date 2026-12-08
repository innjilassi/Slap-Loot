using System;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;
public static class JsonFile
{
    private static readonly JsonSerializerSettings Settings = new JsonSerializerSettings
    {
        Formatting = Formatting.Indented,
        NullValueHandling = NullValueHandling.Ignore,
        ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
        Converters = { new Newtonsoft.Json.Converters.StringEnumConverter() }
    };

    /* ---------------------------- WRITE ---------------------------- */

    /// <summary>Writes an object to a JSON file. Creates directories if needed.</summary>
    public static void Write<T>(string filePath, T data)
    {
        if (string.IsNullOrEmpty(filePath)) throw new ArgumentException(nameof(filePath));
        if (data == null) throw new ArgumentNullException(nameof(data));

        string dir = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

        File.WriteAllText(filePath, JsonConvert.SerializeObject(data, Settings));
    }

    /// <summary>Serializes an object to a JSON string.</summary>
    public static string ToJson<T>(T data, bool pretty = false)
    {
        if (data == null) return null;
        return JsonConvert.SerializeObject(data, pretty ? Formatting.Indented : Formatting.None);
    }

    /* ---------------------------- READ ---------------------------- */

    /// <summary>Reads a JSON file into type T. Returns defaultValue if missing/invalid.</summary>
    public static T Read<T>(string filePath, T defaultValue = default)
    {
        if (string.IsNullOrEmpty(filePath)) throw new ArgumentException(nameof(filePath));
        if (!File.Exists(filePath)) return defaultValue;

        try
        {
            string json = File.ReadAllText(filePath);
            if (string.IsNullOrWhiteSpace(json)) return defaultValue;

            return JsonConvert.DeserializeObject<T>(json, Settings);
        }
        catch (Exception ex)
        {
            Debug.LogError($"[JsonFile] Read failed '{filePath}': {ex.Message}");
            return defaultValue;
        }
    }

    /// <summary>Deserializes a JSON string into type T.</summary>
    public static T FromJson<T>(string json, T defaultValue = default)
    {
        if (string.IsNullOrWhiteSpace(json)) return defaultValue;
        try { return JsonConvert.DeserializeObject<T>(json, Settings); }
        catch (Exception ex)
        {
            Debug.LogError($"[JsonFile] Parse failed: {ex.Message}");
            return defaultValue;
        }
    }

    /* ---------------------------- HELPERS ---------------------------- */

    /// <summary>Combines a filename with Application.persistentDataPath.</summary>
    public static string PersistentPath(string fileName)
        => Path.Combine(Application.persistentDataPath, fileName);
}
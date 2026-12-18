using System.Text.Json.Nodes;

namespace Masar.Desktop;

/// <summary>
/// The settings that belong to this machine rather than to his progress: the
/// PDF chosen for each level's printed book, and the reminder. They live in
/// their own file so the progress file stays exactly the phone's format.
/// </summary>
public sealed class DesktopSettings
{
    private readonly string _path;

    public DesktopSettings(string? path = null)
    {
        _path = path ?? Path.Combine(Masar.Core.FileStorage.DefaultDirectory, "desktop-settings.json");
        Load();
    }

    public Dictionary<string, string> BookPaths { get; } = new();
    public string ReminderTime { get; set; } = "19:00";
    public bool ReminderEnabled { get; set; }
    public bool IpaFontOn { get; set; } = true;

    private void Load()
    {
        try
        {
            if (!File.Exists(_path)) return;
            var root = JsonNode.Parse(File.ReadAllText(_path)) as JsonObject;
            if (root is null) return;
            if (root["books"] is JsonObject books)
                foreach (var (key, value) in books)
                    if (value is not null) BookPaths[key] = value.ToString();
            ReminderTime = root["reminder"]?.ToString() ?? ReminderTime;
            ReminderEnabled = root["reminderOn"]?.GetValue<bool>() ?? false;
        }
        catch
        {
            // A settings file that cannot be read falls back to the defaults.
        }
    }

    public void Save()
    {
        var books = new JsonObject();
        foreach (var (key, value) in BookPaths) books[key] = value;
        var root = new JsonObject
        {
            ["books"] = books,
            ["reminder"] = ReminderTime,
            ["reminderOn"] = ReminderEnabled,
        };
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        File.WriteAllText(_path, root.ToJsonString());
    }
}

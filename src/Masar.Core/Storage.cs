namespace Masar.Core;

/// <summary>Where the learner's progress is kept.</summary>
public interface IStorage
{
    string? Read();
    void Write(string data);
}

/// <summary>In memory, for tests.</summary>
public sealed class MemoryStorage : IStorage
{
    public MemoryStorage(string? value = null) => Value = value;

    public string? Value { get; set; }

    public string? Read() => Value;

    public void Write(string data) => Value = data;
}

/// <summary>
/// The real file: %APPDATA%\MasarGerman\progress.json on Windows. The JSON
/// inside is the same document the Android app writes, so a progress file can
/// move between the phone and the desktop unchanged.
/// </summary>
public sealed class FileStorage : IStorage
{
    public FileStorage(string? path = null) => Path = path ?? DefaultPath();

    public string Path { get; }

    public static string DefaultDirectory => System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MasarGerman");

    public static string DefaultPath() => System.IO.Path.Combine(DefaultDirectory, "progress.json");

    public string? Read() => File.Exists(Path) ? File.ReadAllText(Path) : null;

    public void Write(string data)
    {
        var directory = System.IO.Path.GetDirectoryName(Path);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);
        File.WriteAllText(Path, data);
    }
}

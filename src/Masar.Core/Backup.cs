using System.Text;
using System.Text.Json.Nodes;

namespace Masar.Core;

/// <summary>One backup, read back without applying it.</summary>
public sealed class BackupInfo
{
    public BackupInfo(DateTime? at, int words, int lessons, int version, string progress, bool wrapped)
    {
        At = at;
        Words = words;
        Lessons = lessons;
        Version = version;
        Progress = progress;
        Wrapped = wrapped;
    }

    public DateTime? At { get; }
    public int Words { get; }
    public int Lessons { get; }
    public int Version { get; }
    public string Progress { get; }
    public bool Wrapped { get; }

    /// <summary>Reads a backup file, or a plain progress file from an older export.</summary>
    public static BackupInfo Parse(string raw)
    {
        var decoded = Js.Parse(raw);
        if (decoded["masar_backup"] is not null)
        {
            if (decoded["progress"] is not JsonObject progress) throw new FormatException("الملف مش مكتمل");
            var body = progress.ToJsonString();
            var sum = Js.SN(decoded, "sum");
            if (sum is not null && sum != Backup.Checksum(body)) throw new FormatException("الملف اتغيّر أو ناقص، مش هيفتح");
            var peek = ProgressPeek.Of(body);
            return new BackupInfo(Js.Date(decoded["at"]), peek.Words, peek.Lessons, peek.Version, body, true);
        }
        var plain = ProgressPeek.Of(raw);
        return new BackupInfo(null, plain.Words, plain.Lessons, plain.Version, raw, false);
    }
}

/// <summary>
/// The backup file and the copies kept beside the progress file. A backup is
/// his progress inside a small envelope that also says when it was made, which
/// app version made it, what it holds, and a checksum over the progress.
/// </summary>
public static class Backup
{
    public const int Format = 1;

    /// <summary>A small non-cryptographic checksum (FNV-1a, 32 bit).</summary>
    public static string Checksum(string text)
    {
        uint hash = 0x811c9dc5;
        foreach (var b in Encoding.UTF8.GetBytes(text))
        {
            hash ^= b;
            hash = unchecked(hash * 0x01000193);
        }
        return hash.ToString("x8");
    }

    /// <summary>Wraps a progress file into a backup file.</summary>
    public static string Build(string progressJson, DateTime at, string appVersion)
    {
        var progress = Js.Parse(progressJson);
        var body = progress.ToJsonString();
        var peek = ProgressPeek.Of(body);
        var envelope = new JsonObject
        {
            ["masar_backup"] = Format,
            ["at"] = Js.Iso(at),
            ["app"] = appVersion,
            ["words"] = peek.Words,
            ["lessons"] = peek.Lessons,
            ["sum"] = Checksum(body),
            ["progress"] = progress.DeepClone(),
        };
        return envelope.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true });
    }

    /// <summary>masar-backup-20261218-172045.json</summary>
    public static string FileName(DateTime at) =>
        "masar-backup-" + at.ToString("yyyyMMdd-HHmmss") + ".json";

    /// <summary>One copy the app keeps on the machine.</summary>
    public sealed class Entry
    {
        public Entry(string name, DateTime at, long bytes, int words, int lessons)
        {
            Name = name;
            At = at;
            Bytes = bytes;
            Words = words;
            Lessons = lessons;
        }

        public string Name { get; }
        public DateTime At { get; }
        public long Bytes { get; }
        public int Words { get; }
        public int Lessons { get; }
    }

    /// <summary>The five rolling copies the app keeps, newest first.</summary>
    public const int KeepCopies = 5;

    public static string CopiesDirectory => Path.Combine(FileStorage.DefaultDirectory, "backups");

    public static List<Entry> Copies()
    {
        var directory = CopiesDirectory;
        if (!Directory.Exists(directory)) return new List<Entry>();
        var entries = new List<Entry>();
        foreach (var path in Directory.GetFiles(directory, "*.json"))
        {
            try
            {
                var info = BackupInfo.Parse(File.ReadAllText(path));
                entries.Add(new Entry(Path.GetFileName(path), info.At ?? File.GetLastWriteTime(path), new FileInfo(path).Length, info.Words, info.Lessons));
            }
            catch
            {
                // A broken copy is left out of the list rather than shown as if it worked.
            }
        }
        entries.Sort((a, b) => b.At.CompareTo(a.At));
        return entries;
    }

    /// <summary>Writes a copy and trims the old ones to five.</summary>
    public static string WriteCopy(string backupText, DateTime at)
    {
        Directory.CreateDirectory(CopiesDirectory);
        var path = Path.Combine(CopiesDirectory, FileName(at));
        File.WriteAllText(path, backupText);
        var copies = Copies();
        foreach (var old in copies.Skip(KeepCopies))
        {
            try
            {
                File.Delete(Path.Combine(CopiesDirectory, old.Name));
            }
            catch
            {
                // A copy that will not delete is not worth failing the backup for.
            }
        }
        return path;
    }

    public static string ReadCopy(string name) => File.ReadAllText(Path.Combine(CopiesDirectory, name));
}

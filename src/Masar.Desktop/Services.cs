using System.Diagnostics;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using Masar.Core;

namespace Masar.Desktop;

/// <summary>
/// The desktop stand-ins for the phone's own services: the German voice, the
/// file picker, the share sheet and the daily reminder.
/// </summary>
public sealed class Services
{
    private readonly Func<TopLevel?> _topLevel;

    public Services(Func<TopLevel?> topLevel) => _topLevel = topLevel;

    // ---- speech -----------------------------------------------------------

    /// <summary>
    /// Speaks German with the Windows voice. Returns false when the machine has
    /// no German voice, so the screen can say so instead of failing silently.
    /// </summary>
    public bool Say(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        try
        {
            var script = string.Join("; ", new[]
            {
                "Add-Type -AssemblyName System.Speech",
                "$s = New-Object System.Speech.Synthesis.SpeechSynthesizer",
                "$g = $s.GetInstalledVoices() | Where-Object { $_.VoiceInfo.Culture.Name -like 'de*' } | Select-Object -First 1",
                "if (-not $g) { exit 3 }",
                "$s.SelectVoice($g.VoiceInfo.Name)",
                "$s.Rate = -1",
                "$s.Speak([Console]::In.ReadToEnd())",
            });
            var start = new ProcessStartInfo("powershell", "-NoProfile -NonInteractive -Command \"" + script.Replace("\"", "\\\"") + "\"")
            {
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };
            using var process = Process.Start(start);
            if (process is null) return false;
            process.StandardInput.Write(text);
            process.StandardInput.Close();
            process.WaitForExit(30000);
            return process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    // ---- files ------------------------------------------------------------

    public async Task<string?> SaveText(string suggestedName, string text)
    {
        var top = _topLevel();
        if (top?.StorageProvider is null) return null;
        var file = await top.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "احفظ الملف",
            SuggestedFileName = suggestedName,
            DefaultExtension = System.IO.Path.GetExtension(suggestedName).TrimStart('.'),
            FileTypeChoices = new[]
            {
                new FilePickerFileType("ملف") { Patterns = new[] { "*" + System.IO.Path.GetExtension(suggestedName) } },
            },
        });
        if (file is null) return null;
        await using var stream = await file.OpenWriteAsync();
        await using var writer = new StreamWriter(stream);
        await writer.WriteAsync(text);
        return file.Path.LocalPath;
    }

    public async Task<(string Path, string Text)?> OpenText()
    {
        var top = _topLevel();
        if (top?.StorageProvider is null) return null;
        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "اختار ملف تقدم أو نسخة احتياطية",
            AllowMultiple = false,
            FileTypeFilter = new[]
            {
                new FilePickerFileType("JSON") { Patterns = new[] { "*.json" } },
            },
        });
        if (files.Count == 0) return null;
        var path = files[0].Path.LocalPath;
        return (path, await File.ReadAllTextAsync(path));
    }

    public async Task<string?> PickPdf()
    {
        var top = _topLevel();
        if (top?.StorageProvider is null) return null;
        var files = await top.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "اختار كتاب المستوى (PDF)",
            AllowMultiple = false,
            FileTypeFilter = new[] { new FilePickerFileType("PDF") { Patterns = new[] { "*.pdf" } } },
        });
        return files.Count == 0 ? null : files[0].Path.LocalPath;
    }

    public void OpenUrl(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch
        {
            // A machine with no browser is not a reason to crash the lesson page.
        }
    }

    public void OpenFile(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch
        {
            // Same as above: the file simply does not open.
        }
    }

    public void RevealInExplorer(string path)
    {
        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", "/select,\"" + path + "\"") { UseShellExecute = true });
        }
        catch
        {
            // Nothing to reveal on a machine without Explorer.
        }
    }

    public bool CopyToClipboard(string text)
    {
        try
        {
            var top = _topLevel();
            if (top?.Clipboard is null) return false;
            top.Clipboard.SetTextAsync(text).GetAwaiter();
            return true;
        }
        catch
        {
            return false;
        }
    }

    // ---- reminder ---------------------------------------------------------

    public const string TaskName = "MasarGermanReminder";

    /// <summary>
    /// The Windows equivalent of the phone's daily reminder: a Task Scheduler
    /// entry that starts the app at the chosen time, every day.
    /// </summary>
    public bool SetReminder(TimeSpan at, bool enabled)
    {
        try
        {
            var exe = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exe)) return false;
            if (!enabled)
            {
                Process.Start(new ProcessStartInfo("schtasks", "/Delete /TN " + TaskName + " /F")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                })?.WaitForExit(15000);
                return true;
            }
            var time = at.ToString(@"hh\:mm");
            var arguments = "/Create /F /SC DAILY /ST " + time + " /TN " + TaskName + " /TR \"\\\"" + exe + "\\\"\"";
            var process = Process.Start(new ProcessStartInfo("schtasks", arguments)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            });
            if (process is null) return false;
            process.WaitForExit(20000);
            return process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Whether the reminder task exists, read from the scheduler itself.</summary>
    public bool ReminderInstalled()
    {
        try
        {
            var process = Process.Start(new ProcessStartInfo("schtasks", "/Query /TN " + TaskName)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
            });
            if (process is null) return false;
            process.WaitForExit(15000);
            return process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }
}

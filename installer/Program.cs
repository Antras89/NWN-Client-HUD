using System.Diagnostics;
using System.IO.Compression;
using System.Net.Http.Headers;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Windows.Forms;

namespace NWNClientHUDInstaller;

internal static class Program
{
    private const string InstallRelativePath = "Programs\\NWN Client HUD";
    private const string Repo = "Antras89/NWN-Client-HUD";
    private static readonly string[] Files =
    [
        "NWN.ClientHUD.exe", "NWN.ClientHUD.dll", "NWN.ClientHUD.deps.json",
        "NWN.ClientHUD.runtimeconfig.json", "hud-icon.ico", "icons.json",
        "buff-durations.json", "learned-defaults.json"
    ];
    private static readonly string[] PreservedFiles = ["settings.json", "learned.json"];

    [STAThread]
    private static void Main(string[] args)
    {
        try
        {
            // Keep every Windows dialog and COM call on this STA thread. There is no
            // UI synchronization context here, so awaiting in Main would resume on MTA.
            if (args.Contains("--check-dialog-thread"))
            {
                Task.Delay(20).GetAwaiter().GetResult();
                if (Thread.CurrentThread.GetApartmentState() != ApartmentState.STA)
                    throw new InvalidOperationException("Installer dialogs require an STA thread.");
                return;
            }
            var target = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), InstallRelativePath);
#if UPDATE_MODE
            if (!Directory.Exists(target) || !File.Exists(Path.Combine(target, "NWN.ClientHUD.exe")))
                throw new InvalidOperationException("NWN Client HUD is not installed. Download and run Setup.exe first.");
            using var archive = DownloadLatestPackageAsync().GetAwaiter().GetResult();
            ApplyPackage(archive, target, installDefaults: false);
#else
            using var payload = Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip")
                ?? throw new InvalidOperationException("Installer payload is missing.");
            using var archive = new MemoryStream();
            payload.CopyTo(archive);
            archive.Position = 0;
            ApplyPackage(archive, target, installDefaults: true);
#endif
            ConfigureGameLog(target);
            Process.Start(new ProcessStartInfo(Path.Combine(target, "NWN.ClientHUD.exe")) { UseShellExecute = true, WorkingDirectory = target });
            MessageBox.Show("NWN Client HUD has been updated and started. If no character is selected, activate a skill and use Settings > Check character name.", "NWN Client HUD", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            if (!args.Contains("--check-dialog-thread")) MessageBox.Show(ex.Message, "NWN Client HUD", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Environment.ExitCode = 1;
        }
    }

#if UPDATE_MODE
    private static async Task<MemoryStream> DownloadLatestPackageAsync()
    {
        using var client = new HttpClient();
        client.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue("NWNClientHUDUpdater", "1.0"));
        client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        using var release = await client.GetStreamAsync($"https://api.github.com/repos/{Repo}/releases/latest");
        using var json = await JsonDocument.ParseAsync(release);
        var asset = json.RootElement.GetProperty("assets").EnumerateArray()
            .FirstOrDefault(x => x.GetProperty("name").GetString() == "NWN-HUD-Defensive-installer.zip");
        if (asset.ValueKind == JsonValueKind.Undefined)
            throw new InvalidOperationException("The latest release does not contain the HUD update package yet.");
        var url = asset.GetProperty("browser_download_url").GetString()
            ?? throw new InvalidOperationException("The update package URL is missing.");
        var bytes = await client.GetByteArrayAsync(url);
        return new MemoryStream(bytes, writable: false);
    }
#endif

    private static void ApplyPackage(Stream package, string target, bool installDefaults)
    {
        using var zip = new ZipArchive(package, ZipArchiveMode.Read, leaveOpen: true);
        var incoming = new Dictionary<string, ZipArchiveEntry>(StringComparer.OrdinalIgnoreCase);
        foreach (var entry in zip.Entries)
        {
            var relative = entry.FullName.Replace('/', '\\');
            if (Files.Contains(relative, StringComparer.OrdinalIgnoreCase) || PreservedFiles.Contains(relative, StringComparer.OrdinalIgnoreCase) || relative.StartsWith("icons\\", StringComparison.OrdinalIgnoreCase))
            {
                if (relative.Split('\\').Any(part => part == "..")) throw new InvalidDataException("Unsafe path in installer package.");
                incoming[relative] = entry;
            }
        }
        foreach (var name in Files)
            if (!incoming.ContainsKey(name)) throw new InvalidDataException($"Installer package is incomplete: {name}");
        if (!incoming.Keys.Any(name => name.StartsWith("icons\\", StringComparison.OrdinalIgnoreCase)))
            throw new InvalidDataException("Installer package does not contain the HUD icon directory.");

        Directory.CreateDirectory(target);
        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        var backup = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NWN Client HUD Backups", stamp);
        var exitExe = Path.Combine(target, "NWN.ClientHUD.exe");
        if (File.Exists(exitExe))
        {
            using var exit = Process.Start(new ProcessStartInfo(exitExe, "--exit") { UseShellExecute = false, CreateNoWindow = true });
            if (exit is not null && !exit.WaitForExit(10000)) throw new IOException("HUD did not close. No files were replaced.");
            foreach (var running in Process.GetProcessesByName("NWN.ClientHUD"))
            {
                using (running)
                    if (!running.WaitForExit(10000)) throw new IOException("HUD is still running. No files were replaced.");
            }
        }

        var changes = new List<(string path, string? backup, bool created)>();
        try
        {
            foreach (var (relative, entry) in incoming)
            {
                if (PreservedFiles.Contains(relative, StringComparer.OrdinalIgnoreCase)) continue;
                var destination = Path.GetFullPath(Path.Combine(target, relative));
                if (!destination.StartsWith(Path.GetFullPath(target) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Package path escapes the install folder.");
                Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
                using var source = entry.Open();
                using var buffer = new MemoryStream();
                source.CopyTo(buffer);
                var bytes = buffer.ToArray();
                if (File.Exists(destination) && HashMatches(destination, bytes)) continue;
                string? backupPath = null;
                if (File.Exists(destination))
                {
                    backupPath = Path.Combine(backup, relative);
                    Directory.CreateDirectory(Path.GetDirectoryName(backupPath)!);
                    File.Copy(destination, backupPath, overwrite: true);
                }
                changes.Add((destination, backupPath, backupPath is null));
                File.WriteAllBytes(destination, bytes);
            }

            if (installDefaults)
                foreach (var name in PreservedFiles)
                {
                    var destination = Path.Combine(target, name);
                    if (!File.Exists(destination) && incoming.TryGetValue(name, out var entry))
                    {
                        using var source = entry.Open();
                        using var file = File.Create(destination);
                        source.CopyTo(file);
                        changes.Add((destination, null, true));
                    }
                }
            CreateDesktopShortcut(exitExe, target);
        }
        catch
        {
            foreach (var change in changes.AsEnumerable().Reverse())
            {
                if (change.backup is not null) File.Copy(change.backup, change.path, overwrite: true);
                else if (change.created && File.Exists(change.path)) File.Delete(change.path);
            }
            throw;
        }
    }

    private static void ConfigureGameLog(string target)
    {
        var path = Path.Combine(target, "settings.json");
        System.Text.Json.Nodes.JsonObject settings;
        try { settings = LogConfiguration.Parse(File.Exists(path) ? File.ReadAllText(path) : "{}"); }
        catch (JsonException)
        {
            if (MessageBox.Show("settings.json is not valid. This can happen when a Windows path is typed directly into JSON. Create fresh settings and select your game log? Your existing file will be backed up and learned effect durations will be kept.",
                "NWN Client HUD - Repair settings", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                throw new InvalidOperationException("Settings were not changed. Run this installer again when you are ready to repair them.");
            settings = new System.Text.Json.Nodes.JsonObject { ["Character"] = "" };
        }
        var saved = settings["LogPath"]?.GetValue<string>();
        if (CanReadLog(saved)) return;
        var suggested = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Neverwinter Nights", "logs", "nwclientLog1.txt");
        using var picker = new OpenFileDialog
        {
            Title = "Select your active NWN game log (nwclientLog1.txt)",
            Filter = "Game logs (*.txt;*.log)|*.txt;*.log|All files (*.*)|*.*",
            CheckFileExists = true,
            FileName = File.Exists(suggested) ? suggested : "nwclientLog1.txt"
        };
        MessageBox.Show("Select the game log that contains your current effect messages. Logging may be enabled even when the HUD points to a different file.\n\nIf no log exists yet, start NWN, then run Setup or Update again.", "NWN Client HUD - Game log", MessageBoxButtons.OK, MessageBoxIcon.Information);
        if (picker.ShowDialog() != DialogResult.OK)
            throw new InvalidOperationException("The HUD files were updated, but game log selection was cancelled. Run Setup or Update again to finish configuration.");
        if (!CanReadLog(picker.FileName)) throw new IOException("The selected game log cannot be read. Check its permissions and run Setup or Update again.");
        var changed = LogConfiguration.Repair(settings, picker.FileName);
        var temp = path + ".setup-tmp";
        File.WriteAllText(temp, changed.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        if (File.Exists(path)) File.Replace(temp, path, path + ".before-log-repair-" + Guid.NewGuid().ToString("N"), true);
        else File.Move(temp, path);
    }

    private static bool CanReadLog(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return false;
        try { using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete); return true; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { return false; }
    }

    private static bool HashMatches(string existing, byte[] bytes)
    {
        using var stream = File.OpenRead(existing);
        return CryptographicOperations.FixedTimeEquals(SHA256.HashData(stream), SHA256.HashData(bytes));
    }

    private static void CreateDesktopShortcut(string exe, string target)
    {
        var desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        Directory.CreateDirectory(desktop);
        var shortcutPath = Path.Combine(desktop, "NWN Client HUD.lnk");
        var type = Type.GetTypeFromProgID("WScript.Shell") ?? throw new InvalidOperationException("Windows Script Host is unavailable.");
        dynamic shell = Activator.CreateInstance(type)!;
        try
        {
            dynamic shortcut = shell.CreateShortcut(shortcutPath);
            try
            {
                shortcut.TargetPath = exe;
                shortcut.WorkingDirectory = target;
                shortcut.IconLocation = Path.Combine(target, "hud-icon.ico");
                shortcut.Description = "Launch NWN Client HUD";
                shortcut.Save();
            }
            finally { Marshal.FinalReleaseComObject(shortcut); }
        }
        finally { Marshal.FinalReleaseComObject(shell); }
    }
}

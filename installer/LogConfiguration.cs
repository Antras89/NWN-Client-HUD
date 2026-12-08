using System.Text.Json.Nodes;

namespace NWNClientHUDInstaller;

internal static class LogConfiguration
{
    internal static JsonObject Repair(JsonObject settings, string selectedLog)
    {
        var result = (JsonObject)settings.DeepClone();
        // Migrate only the personal profile accidentally shipped in the original package.
        if (result["Character"]?.GetValue<string>() == "Blorn Soont" &&
            result["LogPath"]?.GetValue<string>() == @"F:\Moje dokumenty\Neverwinter Nights\logs\nwclientLog1.txt")
            result["Character"] = "";
        result["LogPath"] = selectedLog;
        return result;
    }
}

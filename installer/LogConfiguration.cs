using System.Text.Json.Nodes;

namespace NWNClientHUDInstaller;

internal static class LogConfiguration
{
    internal static JsonObject Parse(string text)
    {
        if (JsonNode.Parse(text) is not JsonObject settings)
            throw new System.Text.Json.JsonException("Settings must be a JSON object.");
        foreach (var name in new[] { "Character", "LogPath" })
            if (settings[name] is JsonNode value && (value is not JsonValue scalar || !scalar.TryGetValue<string>(out _)))
                throw new System.Text.Json.JsonException(name + " must be text.");
        return settings;
    }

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

using System.IO.Compression;
using System.Text.Json.Nodes;
using NWNClientHUDInstaller;

var settings = JsonNode.Parse("""{"Character":"Force1","LogPath":"missing.txt","Width":280,"CustomOption":true}""")!.AsObject();
var repaired = LogConfiguration.Repair(settings, @"D:\NWN\logs\nwclientLog1.txt");
if (repaired["Character"]!.GetValue<string>() != "Force1" || repaired["Width"]!.GetValue<int>() != 280 || !repaired["CustomOption"]!.GetValue<bool>()) throw new Exception("Lost user settings");
if (settings["LogPath"]!.GetValue<string>() != "missing.txt") throw new Exception("Input mutated");
settings["Character"] = "Blorn Soont";
settings["LogPath"] = @"F:\Moje dokumenty\Neverwinter Nights\logs\nwclientLog1.txt";
if (LogConfiguration.Repair(settings, "new.txt")["Character"]!.GetValue<string>() != "") throw new Exception("Leaked profile not migrated");
settings["LogPath"] = "personal.txt";
if (LogConfiguration.Repair(settings, "new.txt")["Character"]!.GetValue<string>() != "Blorn Soont") throw new Exception("Real character overwritten");
using var package = ZipFile.OpenRead("NWN-HUD-Defensive-installer.zip");
using var reader = new StreamReader(package.GetEntry("settings.json")!.Open());
var defaults = JsonNode.Parse(reader.ReadToEnd())!;
if (defaults["Character"]!.GetValue<string>() != "" || defaults["LogPath"]!.GetValue<string>() != "") throw new Exception("Personal defaults in package");
Console.WriteLine("Configuration migration, user settings preservation and package privacy checks passed.");

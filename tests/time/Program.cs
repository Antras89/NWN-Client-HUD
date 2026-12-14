using System.Globalization;
using ClientHud;

var zones = new[] { "Pacific Standard Time", "Eastern Standard Time", "GMT Standard Time", "Central European Standard Time", "India Standard Time", "AUS Eastern Standard Time", "New Zealand Standard Time" };
foreach (var zoneName in zones)
foreach (var month in new[] { 1, 7, 12 })
{
    var zone = TimeZoneInfo.FindSystemTimeZoneById(zoneName);
    var utc = new DateTimeOffset(2026, month, 8, 15, 0, 0, TimeSpan.Zero);
    var local = TimeZoneInfo.ConvertTime(utc, zone);
    string Line(int seconds, string body) => "[CHAT WINDOW TEXT] [" + local.AddSeconds(seconds).ToString("ddd MMM d HH:mm:ss", CultureInfo.InvariantCulture) + "] " + body;
    var tracker = new Tracker("Force1", logTimeZone: zone);
    tracker.Feed("Messages for: " + local.ToString("ddd MMM d HH:mm:ss yyyy", CultureInfo.InvariantCulture));
    tracker.BaseDurations["Danger Sense"] = new BuffDuration { Seconds = 30 };
    tracker.Feed(Line(0, "Force1 receives the effect of Danger Sense"));
    if (tracker.LastEvent != utc || !tracker.Active(utc.AddSeconds(1)).Any() || tracker.Active(utc.AddSeconds(30)).Any()) throw new Exception("Wrong expiry in " + zoneName);
    tracker.Feed(Line(10, "Force1 receives the effect of Danger Sense"));
    if (tracker.Effects["Danger Sense"].Ends != utc.AddSeconds(40)) throw new Exception("Wrong refresh");
    tracker.Feed(Line(11, "Status Effects:"));
    tracker.Feed(Line(11, "Danger Sense: 00:00:20"));
    if (tracker.Effects["Danger Sense"].Ends != utc.AddSeconds(31)) throw new Exception("Wrong report");
    tracker.Feed(Line(12, "Force1's Danger Sense effect has worn off."));
    if (tracker.Active(utc.AddSeconds(12)).Any()) throw new Exception("Removal ignored");
}
var now = DateTimeOffset.Now;
var defaultTracker = new Tracker("Force1");
defaultTracker.Feed("Messages for: " + now.ToString("ddd MMM d HH:mm:ss yyyy", CultureInfo.InvariantCulture));
defaultTracker.Feed("[CHAT WINDOW TEXT] [" + now.ToString("ddd MMM d HH:mm:ss", CultureInfo.InvariantCulture) + "] Force1 receives the effect of Unknown Effect");
if (defaultTracker.LastEvent is not {} actual || Math.Abs((actual - now).TotalSeconds) >= 1) throw new Exception("Default must use computer timezone");
if (!Tracker.IsDefensiveEffect("Danger Sense") || !Tracker.IsDefensiveEffect("Warden Wall Stance Aura")) throw new Exception("Defensive classification lost");
Console.WriteLine("PASS: application, expiry, refresh, reports and removal in 7 zones across winter/summer; default local timezone; defensive classification.");

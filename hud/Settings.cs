using System;
using System.IO;

namespace ClientHud;

public sealed class Settings
{
	public string Character { get; set; } = "";

	public string LogPath { get; set; } = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Personal), "Neverwinter Nights", "logs", "nwclientLog1.txt");

	public double Left { get; set; } = -1.0;

	public double Top { get; set; } = 145.0;

	public double Width { get; set; } = 230.0;

	public double Height { get; set; } = 460.0;

	public bool ShowDebuffs { get; set; } = true;

	public bool ShowStances { get; set; } = true;

	public bool TransparentBackground { get; set; } = true;

	public bool ShowDurationBars { get; set; } = true;

	public bool FullRowDurationBars { get; set; }

	public bool EstimateSilentBuffRefreshes { get; set; } = true;

	public bool HideStaleDebuffs { get; set; } = true;

	public bool CompactMode { get; set; }
}

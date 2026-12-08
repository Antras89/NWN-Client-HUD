using System;

namespace ClientHud;

public sealed class BuffDuration
{
	public double Seconds { get; set; }

	public bool Fixed { get; set; }

	public string Notes { get; set; } = "";

	public string[] Sources { get; set; } = Array.Empty<string>();
}

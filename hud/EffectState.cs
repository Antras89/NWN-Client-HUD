using System;

namespace ClientHud;

public sealed class EffectState
{
	public string Name { get; init; } = "";

	public DateTimeOffset Applied { get; set; }

	public DateTimeOffset? Ends { get; set; }

	public bool Permanent { get; set; }

	public bool Estimated { get; set; }

	public double DurationSeconds { get; set; }

	public string TimingSource { get; set; } = "No duration in log";

	public bool HasApplicationEvent { get; set; }

	public DateTimeOffset? LastConfirmed { get; set; }
}

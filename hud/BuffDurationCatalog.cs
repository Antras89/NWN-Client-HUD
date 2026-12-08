using System.Collections.Generic;

namespace ClientHud;

public sealed class BuffDurationCatalog
{
	public string Commit { get; set; } = "";

	public Dictionary<string, BuffDuration> Effects { get; set; } = new Dictionary<string, BuffDuration>();
}

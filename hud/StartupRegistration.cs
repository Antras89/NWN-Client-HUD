using System;
using Microsoft.Win32;

namespace ClientHud;

public static class StartupRegistration
{
	private const string KeyPath = "Software\\Microsoft\\Windows\\CurrentVersion\\Run";

	private const string ValueName = "NWNClientHUD";

	public static bool IsEnabled()
	{
		using RegistryKey registryKey = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run");
		return registryKey?.GetValue("NWNClientHUD") is string;
	}

	public static void SetEnabled(bool enabled)
	{
		using RegistryKey registryKey = Registry.CurrentUser.CreateSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Run", writable: true);
		if (enabled)
		{
			registryKey.SetValue("NWNClientHUD", "\"" + Environment.ProcessPath + "\" --watch", RegistryValueKind.String);
		}
		else
		{
			registryKey.DeleteValue("NWNClientHUD", throwOnMissingValue: false);
		}
	}
}

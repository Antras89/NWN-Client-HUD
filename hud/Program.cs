using System;
using System.IO;
using System.Threading;
using System.Windows;

namespace ClientHud;

public static class Program
{
	[STAThread]
	public static void Main(string[] args)
	{
		if (args.Contains("--exit"))
		{
			try
			{
				using EventWaitHandle eventWaitHandle = EventWaitHandle.OpenExisting("Local\\NWNClientHUD.Exit");
				eventWaitHandle.Set();
				return;
			}
			catch (WaitHandleCannotBeOpenedException)
			{
				return;
			}
		}
		bool flag = args.Contains("--preview");
		bool createdNew;
		using (new Mutex(initiallyOwned: true, "Local\\NWNClientHUD" + (flag ? "Preview" : ""), out createdNew))
		{
			if (!createdNew)
			{
				if (flag)
				{
					return;
				}
				try
				{
					using EventWaitHandle eventWaitHandle2 = EventWaitHandle.OpenExisting("Local\\NWNClientHUD.Show");
					eventWaitHandle2.Set();
					return;
				}
				catch (WaitHandleCannotBeOpenedException)
				{
					return;
				}
			}
			Application application = new Application();
			try
			{
				if (flag)
				{
					application.Run(new HudWindow(preview: true));
					return;
				}
				application.ShutdownMode = ShutdownMode.OnExplicitShutdown;
				GameWatcher watcher = new GameWatcher(application);
				application.Startup += delegate
				{
					watcher.Start();
				};
				application.Exit += delegate
				{
					watcher.Stop();
				};
				application.Run();
			}
			catch (Exception ex3)
			{
				try
				{
					File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "error.log"), ex3.ToString());
				}
				catch
				{
				}
				MessageBox.Show("Unable to start the overlay. Check settings.json and see error.log for details.", "NWN Client HUD");
			}
		}
	}
}

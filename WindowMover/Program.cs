using System.Runtime.InteropServices;
using Velopack;
using WindowMover.Classes;
using WindowMover.Classes.Managers;
using WindowMover.Localization;
using WindowMover.UIAutomation.Library;


namespace WindowMover;

static partial class Program
{
    private static bool restartRequested;

    internal static void Restart()
    {
        restartRequested = true;
        Application.Exit();
    }

    [STAThread]
    static void Main(string[] args)
    {
        VelopackApp.Build().Run();

        string GUID = "b01ef497-5e3e-4d5b-9d43-5115992ff61e";
        bool createdNew;
        using Mutex mutex = new Mutex(true, GUID, out createdNew);

        if (!createdNew)
        {
            Console.WriteLine("Application is already running!");
            return;
        }

        ApplicationConfiguration.Initialize();

        Settings.Instance.Load();
        JsonStringLocalizer.Instance.LoadTranslations(Settings.Instance.Language);

        Desktop desktop = new Desktop();
        RuleList ruleList = new RuleList();
        using PositioningScheduler scheduler = new PositioningScheduler(desktop, ruleList);
        using MeetingHotkeys meetingHotkeys = new MeetingHotkeys(desktop, ruleList, new AutomationClient());
        meetingHotkeys.Register(Settings.Instance);

        using (ProcessIcon processIcon = new ProcessIcon(desktop, ruleList, scheduler, meetingHotkeys))
        {
            if (args.Length > 0 && args[0] != null && args[0] == "debug")
                AllocConsole();

            processIcon.Display();
            // After the tray icon exists, so pass results come back on the UI thread.
            scheduler.Configure(Settings.Instance);
            Application.Run();
        }

        // Release before restarting, otherwise the new instance sees this one as still running.
        mutex.ReleaseMutex();
        if (restartRequested)
            System.Diagnostics.Process.Start(Application.ExecutablePath, args);
    }

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AllocConsole();
}

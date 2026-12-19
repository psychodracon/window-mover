using System.ComponentModel;

namespace WindowMover.Classes.Managers;

/// <summary>
/// Decides when positioning passes run and runs them on a background worker, one at a time: a
/// <see cref="PassKind.Once"/> pass when windows appear, and, if the settings ask for it, an
/// <see cref="PassKind.Enforce"/> pass on a timer. Every member must be called on the UI thread.
/// </summary>
public sealed class PositioningScheduler : IDisposable
{
    // Gives an app time to place its new window itself, and turns a burst of events into one pass.
    private const int AppearDelay = 250;
    private const int DefaultInterval = 2500;

    private sealed record Pass(List<Rule> Rules, PassKind Kind, bool Reset, List<nint> Shown);

    private readonly Desktop desktop;
    private readonly RuleList ruleList;
    private readonly Positioning positioning = new Positioning();
    private readonly BackgroundWorker worker = new BackgroundWorker();
    private readonly System.Windows.Forms.Timer appearTimer = new System.Windows.Forms.Timer { Interval = AppearDelay };
    private readonly System.Windows.Forms.Timer periodicTimer = new System.Windows.Forms.Timer();
    private WindowEvents? windowEvents;

    // Windows that showed since the last pass started: their rules apply again.
    private readonly HashSet<nint> shownWindows = new HashSet<nint>();

    // A pass asked for while one runs; requests meanwhile merge into it.
    private PassKind? pendingKind;
    private bool pendingReset;

    public PositioningScheduler(Desktop desktop, RuleList ruleList)
    {
        this.desktop = desktop;
        this.ruleList = ruleList;

        worker.DoWork += Worker_DoWork;
        worker.RunWorkerCompleted += Worker_RunWorkerCompleted;
        appearTimer.Tick += (_, _) =>
        {
            appearTimer.Stop();
            Request(PassKind.Once, reset: false);
        };
        periodicTimer.Tick += (_, _) =>
        {
            // A slow pass is not stacked up by the timer.
            if (!worker.IsBusy)
                Request(PassKind.Enforce, reset: false);
        };
    }

    /// <summary>
    /// Follows <see cref="Settings.Positioning"/>, <see cref="Settings.PeriodicPositioning"/> and the
    /// interval. Switching positioning on applies every rule once to the windows already open, as at
    /// startup.
    /// </summary>
    public void Configure(Settings settings)
    {
        if (settings.Positioning && windowEvents == null)
        {
            windowEvents = new WindowEvents();
            windowEvents.WindowAppeared += (_, e) =>
            {
                if (e.Shown)
                    shownWindows.Add(e.Handle);
                appearTimer.Start();
            };
            Request(PassKind.Once, reset: true);
        }
        else if (!settings.Positioning && windowEvents != null)
        {
            windowEvents.Dispose();
            windowEvents = null;
            appearTimer.Stop();
            shownWindows.Clear();
        }

        periodicTimer.Interval = settings.TimerSetPositionTimeout > 0 ? settings.TimerSetPositionTimeout : DefaultInterval;
        periodicTimer.Enabled = settings.Positioning && settings.PeriodicPositioning;
    }

    /// <summary>
    /// Applies rules that are new, edited or switched back on to the windows already open, and
    /// releases always-on-top that no rule asks for any more. Does nothing while positioning is off.
    /// </summary>
    public void ApplyChangedRules()
    {
        if (windowEvents != null)
            Request(PassKind.Once, reset: false);
    }

    /// <summary>Applies every rule now, even with positioning off, putting back windows that were moved.</summary>
    public void ApplyAllNow()
    {
        Request(PassKind.Enforce, reset: false);
    }

    public void Dispose()
    {
        windowEvents?.Dispose();
        windowEvents = null;
        appearTimer.Dispose();
        periodicTimer.Dispose();
        worker.Dispose();
    }

    private void Request(PassKind kind, bool reset)
    {
        if (worker.IsBusy)
        {
            pendingKind = pendingKind == PassKind.Enforce ? PassKind.Enforce : kind;
            pendingReset |= reset;
            return;
        }

        // Copied here, on the UI thread, so the pass never reads the list while Settings edits it.
        worker.RunWorkerAsync(new Pass(ruleList.GetRules(), kind, reset, shownWindows.ToList()));
        shownWindows.Clear();
    }

    private void Worker_DoWork(object? sender, DoWorkEventArgs e)
    {
        Pass pass = (Pass)e.Argument!;
        try
        {
            if (pass.Reset)
                positioning.Reset();
            foreach (nint handle in pass.Shown)
                positioning.Forget(handle);
            positioning.Apply(desktop, pass.Rules, pass.Kind);
        }
        catch (Exception exception)
        {
            Console.WriteLine(exception.Message);
        }
    }

    private void Worker_RunWorkerCompleted(object? sender, RunWorkerCompletedEventArgs e)
    {
        if (pendingKind is { } kind)
        {
            bool reset = pendingReset;
            pendingKind = null;
            pendingReset = false;
            Request(kind, reset);
        }
    }
}

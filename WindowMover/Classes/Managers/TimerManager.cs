using System.ComponentModel;

namespace WindowMover.Classes.Managers;

/// <summary>
/// Runs positioning passes on a background worker, on a timer and on request. Only one pass runs at
/// a time. Every member must be called on the UI thread.
/// </summary>
public class TimerManager
{
    private System.Windows.Forms.Timer setWindowPositionTimer = new System.Windows.Forms.Timer();
    private Desktop desktop;
    private RuleList ruleList;

    BackgroundWorker worker = new BackgroundWorker();
    private bool passRequested;

    public TimerManager(Desktop desktop, RuleList ruleList)
    {
        this.desktop = desktop;
        this.ruleList = ruleList;

        worker.DoWork += Worker_DoWork;
        worker.RunWorkerCompleted += Worker_RunWorkerCompleted;
        setWindowPositionTimer.Tick += SetWindowPositionTimer_Tick;
        if (Settings.Instance.Positioning)
        {
            EnableSetWindowPositionTimer();
        }
    }

    public void RestartSetWindowPositionTimer()
    {
        DisableSetWindowPositionTimer();
        EnableSetWindowPositionTimer();
    }

    public void EnableSetWindowPositionTimer()
    {
        if (Settings.Instance.TimerSetPositionTimeout > 0)
            setWindowPositionTimer.Interval = Settings.Instance.TimerSetPositionTimeout;
        else
            setWindowPositionTimer.Interval = 2500;

        setWindowPositionTimer.Enabled = true;
        setWindowPositionTimer.Start();
    }

    public void DisableSetWindowPositionTimer()
    {
        setWindowPositionTimer.Stop();
    }

    /// <summary>
    /// Runs a pass now, even with the timer off. If one is running, one more runs after it, so the
    /// latest rules are applied; further requests meanwhile add no extra pass.
    /// </summary>
    public void RunPassNow()
    {
        if (worker.IsBusy)
            passRequested = true;
        else
            StartPass();
    }

    private void SetWindowPositionTimer_Tick(object? sender, EventArgs e)
    {
        if (!worker.IsBusy)
            StartPass();
    }

    private void StartPass()
    {
        // Copied here, on the UI thread, so the pass never reads the list while the settings form edits it.
        worker.RunWorkerAsync(ruleList.GetRules());
    }

    private void Worker_DoWork(object? sender, DoWorkEventArgs e)
    {
        try
        {
            Positioning.Apply(desktop, (List<Rule>)e.Argument!);
        }
        catch (Exception exp)
        {
            Console.WriteLine(exp.Message);
        }
    }

    private void Worker_RunWorkerCompleted(object? sender, RunWorkerCompletedEventArgs e)
    {
        if (passRequested)
        {
            passRequested = false;
            StartPass();
        }
    }
}

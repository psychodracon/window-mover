using System.ComponentModel;

namespace WindowMover.Classes.Managers;

public class TimerManager
{
    private System.Windows.Forms.Timer setWindowPositionTimer = new System.Windows.Forms.Timer();
    private Desktop desktop;
    private WindowHandlerManager windowHandlerManager;

    BackgroundWorker worker = new BackgroundWorker();
    public TimerManager(Desktop desktop, WindowHandlerManager windowHandlerManager)
    {
        this.desktop = desktop;
        this.windowHandlerManager = windowHandlerManager;

        worker.DoWork += new DoWorkEventHandler(SetWindowPostionTimer_DoWork);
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

    private void SetWindowPositionTimer_Tick(object? sender, EventArgs e)
    {
        if (!worker.IsBusy)
            worker.RunWorkerAsync();
    }

    private void SetWindowPostionTimer_DoWork(object? sender, EventArgs e)
    {
        try
        {
            windowHandlerManager.SetPositions(desktop);
        }
        catch (Exception exp)
        {
            Console.WriteLine(exp.Message);
        }
    }
}

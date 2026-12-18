using WindowMover.Classes;
using WindowMover.Classes.Managers;
using WindowMover.Properties;

namespace WindowMover;

class ProcessIcon : IDisposable
{
    NotifyIcon notifyIcon;
    TimerManager timerManager;
    Desktop desktop;
    RuleList ruleList;
    HotkeyManager hotkeyManager;

    public ProcessIcon(Desktop desktop, RuleList ruleList, TimerManager timerManager, HotkeyManager hotkeyManager)
    {
        this.desktop = desktop;
        this.ruleList = ruleList;
        this.timerManager = timerManager;
        this.hotkeyManager = hotkeyManager;

        notifyIcon = new NotifyIcon();
    }

    public void Display()
    {
        string productVersion = Application.ProductVersion;
        productVersion = productVersion.Split('+')[0];

        notifyIcon.Icon = Resources.Tray;
        notifyIcon.Text = String.Format("Window Mover {0}", productVersion);
        notifyIcon.Visible = true;

        ContextMenus contextMenus = new ContextMenus(desktop, ruleList, timerManager, hotkeyManager);
        notifyIcon.ContextMenuStrip = contextMenus.Create();
        notifyIcon.DoubleClick += (_, _) => contextMenus.ShowSettings();
    }

    public void Dispose()
    {
        notifyIcon.Dispose();
    }
}
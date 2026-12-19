using WindowMover.Classes;
using WindowMover.Classes.Managers;
using WindowMover.Properties;

namespace WindowMover;

class ProcessIcon : IDisposable
{
    NotifyIcon notifyIcon;
    PositioningScheduler scheduler;
    Desktop desktop;
    RuleList ruleList;
    MeetingHotkeys meetingHotkeys;

    public ProcessIcon(Desktop desktop, RuleList ruleList, PositioningScheduler scheduler, MeetingHotkeys meetingHotkeys)
    {
        this.desktop = desktop;
        this.ruleList = ruleList;
        this.scheduler = scheduler;
        this.meetingHotkeys = meetingHotkeys;

        notifyIcon = new NotifyIcon();
    }

    public void Display()
    {
        string productVersion = Application.ProductVersion;
        productVersion = productVersion.Split('+')[0];

        notifyIcon.Icon = Resources.Tray;
        notifyIcon.Text = String.Format("Window Mover {0}", productVersion);
        notifyIcon.Visible = true;

        ContextMenus contextMenus = new ContextMenus(desktop, ruleList, scheduler, meetingHotkeys);
        notifyIcon.ContextMenuStrip = contextMenus.Create();
        notifyIcon.DoubleClick += (_, _) => contextMenus.ShowSettings();
    }

    public void Dispose()
    {
        notifyIcon.Dispose();
    }
}
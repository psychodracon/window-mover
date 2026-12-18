using System.ComponentModel;

namespace WindowMover.Classes.Managers;

public class WindowHandlerManager
{
    public BindingList<WindowHandler> windowHandlers = new BindingList<WindowHandler>();

    public WindowHandlerManager()
    {
        Load();
    }

    public void Add(WindowHandler handler)
    {
        if (CheckIfElementExists(handler))
            throw new WindowHandlerExists(handler.handlerName);
        else
            windowHandlers.Add(handler);
    }

    public void Update(WindowHandler handler)
    {
        WindowHandler? found = windowHandlers.Where(x => x.guid == handler.guid).FirstOrDefault();
        found?.CopyProperties(handler);
    }

    public bool CheckIfElementExists(WindowHandler handler)
    {
        WindowHandler? existing = windowHandlers.Where(x => x.handlerName == handler.handlerName).FirstOrDefault();
        return existing != null ? true : false;
    }

    public void Remove(WindowHandler handler)
    {
        WindowHandler? existing = windowHandlers.Where(x => x.handlerName == handler.handlerName).FirstOrDefault();
        if (existing != null)
            windowHandlers.Remove(handler);
    }


    public bool Save()
    {
        System.IO.Directory.CreateDirectory(Helpers.GetSettingsPath());
        byte[] arrayToSave = Helpers.ObjectToByteArray(windowHandlers);
        bool done = Helpers.ByteArrayToFile(String.Format("{0}\\data.dat", Helpers.GetSettingsPath()), arrayToSave);

        return done;
    }

    public bool Load()
    {
        if (System.IO.Directory.Exists(Helpers.GetSettingsPath()))
        {
            byte[]? arrayToSave = Helpers.FileToByteArray(String.Format("{0}\\data.dat", Helpers.GetSettingsPath()));
            if (arrayToSave != null)
                windowHandlers = Helpers.ByteArrayToObject<BindingList<WindowHandler>>(arrayToSave) ?? new BindingList<WindowHandler>();
            else
                return false;
        }
        return true;
    }

    public List<WindowHandler> GetWindowHandlers()
    {
        return windowHandlers.ToList();
    }

    public List<WindowHandler> ByteArrayToWindowHandler(byte[] data)
    {
        List<WindowHandler> windowHandlers = new List<WindowHandler>();

        windowHandlers = Helpers.ByteArrayToObject<List<WindowHandler>>(data) ?? new List<WindowHandler>();

        return windowHandlers;
    }

    public byte[] WindowHandlersToByteArray(List<WindowHandler> windowhandlers)
    {
        byte[] data = Helpers.ObjectToByteArray(windowhandlers);

        return data;
    }

    /// <summary>Applies every active rule once to the windows on screen.</summary>
    public void SetPositions(Desktop desktop)
    {
        IReadOnlyList<Window> snapshot = desktop.Snapshot();
        nint foregroundWindow = desktop.GetForegroundWindow();

        foreach (WindowHandler rule in windowHandlers.Where(x => x.handlerActive).ToList())
        {
            foreach (Window window in RuleMatcher.FindMatches(rule, snapshot))
            {
                if (rule.alwaysOnTop && foregroundWindow == window.Handle && !desktop.IsTopmost(window))
                    desktop.SetTopmost(window, true);

                if (rule.borderless)
                    desktop.SetBorderless(window);

                if (!rule.changePosition && !rule.changeSize)
                    continue;

                Point location = rule.changePosition ? new Point(rule.positionX, rule.positionY) : window.Bounds.Location;
                Size size = rule.changeSize ? new Size(rule.sizeX, rule.sizeY) : window.Bounds.Size;
                desktop.Move(window, new Rectangle(location, size));
            }
        }
    }
}

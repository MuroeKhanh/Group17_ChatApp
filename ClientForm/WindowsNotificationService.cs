using System.Drawing;
using System.Windows.Forms;

namespace ClientForm;

/// <summary>Hiển thị thông báo qua khay hệ thống Windows.</summary>
internal sealed class WindowsNotificationService : IDisposable
{
    private readonly NotifyIcon icon;
    private readonly System.Windows.Forms.Timer displayTimer = new() { Interval = 4500 };
    private readonly Queue<(string Title, string Text, Action Click, Func<bool>? CanShow)> queue = new();
    private Action? currentClick;

    public event Action<string>? RoomClicked;

    public WindowsNotificationService()
    {
        icon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "Zalu",
            Visible = true
        };
        icon.BalloonTipClicked += OnBalloonClicked;
        displayTimer.Tick += (_, _) =>
        {
            displayTimer.Stop();
            currentClick = null;
            ShowNext();
        };
    }

    public void Show(string roomId, string title, string preview, Func<bool>? canShow = null)
    {
        ShowAction(title, preview, () => RoomClicked?.Invoke(roomId), canShow);
    }

    public void ShowAction(string title, string preview, Action onClick, Func<bool>? canShow = null)
    {
        queue.Enqueue((title, preview, onClick, canShow));
        if (!displayTimer.Enabled) ShowNext();
    }

    private void ShowNext()
    {
        (string Title, string Text, Action Click, Func<bool>? CanShow) item;
        do
        {
            if (!queue.TryDequeue(out item)) return;
        } while (item.CanShow != null && !item.CanShow());
        currentClick = item.Click;
        string title = item.Title;
        string preview = item.Text;
        string heading = "Zalu - " + title;
        icon.BalloonTipTitle = heading.Length > 60 ? heading[..59] + "…" : heading;
        string text = preview.Replace('\r', ' ').Replace('\n', ' ').Trim();
        icon.BalloonTipText = text.Length > 200 ? text[..200] + "…" : text;
        icon.ShowBalloonTip(3000);
        displayTimer.Start();
    }

    private void OnBalloonClicked(object? sender, EventArgs e)
    {
        var click = currentClick;
        currentClick = null;
        click?.Invoke();
    }

    public void Dispose()
    {
        icon.BalloonTipClicked -= OnBalloonClicked;
        displayTimer.Stop();
        displayTimer.Dispose();
        queue.Clear();
        icon.Visible = false;
        icon.Dispose();
    }
}

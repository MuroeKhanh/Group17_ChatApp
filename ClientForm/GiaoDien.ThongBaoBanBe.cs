using ChatappZalu;

namespace ClientForm;

public partial class GiaoDien
{
    private readonly System.Windows.Forms.Timer friendNotificationTimer = new() { Interval = 5000 };
    private HashSet<string> receivedRequestNames = new(StringComparer.OrdinalIgnoreCase);
    private HashSet<string>? acceptedSentNames;
    private bool friendNotificationBaselineLoaded;
    private bool checkingFriendNotifications;

    private async Task BatDauThongBaoBanBeAsync()
    {
        friendNotificationTimer.Tick += FriendNotificationTimer_Tick;
        await KiemTraThongBaoBanBeAsync();
        if (!IsDisposed && !logoutRequestPending) friendNotificationTimer.Start();
    }

    private async void FriendNotificationTimer_Tick(object? sender, EventArgs e)
    {
        await KiemTraThongBaoBanBeAsync();
    }

    private async Task KiemTraThongBaoBanBeAsync()
    {
        if (checkingFriendNotifications || IsDisposed || logoutRequestPending) return;
        checkingFriendNotifications = true;
        try
        {
            var requests = await ApiClientManager.Api.GetFriendRequestsAsync();
            if (IsDisposed || logoutRequestPending) return;
            var received = requests.Received.Select(u => u.Username).ToHashSet(StringComparer.OrdinalIgnoreCase);
            var accepted = requests.AcceptedSent?.Select(u => u.Username).ToHashSet(StringComparer.OrdinalIgnoreCase);

            if (friendNotificationBaselineLoaded)
            {
                foreach (var user in requests.Received.Where(u => !receivedRequestNames.Contains(u.Username)))
                    notifications.ShowAction("Lời mời kết bạn mới", user.DisplayName, () => MoThongBaoBanBe(true));

                if (accepted != null && acceptedSentNames != null)
                    foreach (var user in requests.AcceptedSent!.Where(u => !acceptedSentNames.Contains(u.Username)))
                        notifications.ShowAction("Lời mời kết bạn", user.DisplayName + " đã đồng ý kết bạn.",
                            () => MoThongBaoBanBe(false));
            }

            receivedRequestNames = received;
            acceptedSentNames = accepted;
            friendNotificationBaselineLoaded = true;
        }
        catch (Exception)
        {
            // Giữ mốc trước đó và thử lại ở lượt tiếp theo khi kết nối trở lại.
        }
        finally
        {
            checkingFriendNotifications = false;
        }
    }

    private async void MoThongBaoBanBe(bool receivedRequest)
    {
        if (IsDisposed || logoutRequestPending) return;
        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
        Show();
        Activate();
        ChonNutMenu(btn_Friend);
        ChuyenPanelMenu(pnl_Friend);
        if (receivedRequest)
        {
            ChuyenPanelBanBe(pnl_LoiMoiKetBan);
            ChonNutBanBe(btn_LoiMoiKetBan);
            await TaiLoiMoiKetBanAsync();
        }
        else
        {
            ChuyenPanelBanBe(pnl_DanhSachBan);
            ChonNutBanBe(btn_DanhSachBan);
            await TaiDanhSachBanBeAsync();
        }
    }
}

using ChatappZalu;
using System.Drawing;
using System.Windows.Forms;

namespace ClientForm;

public partial class GiaoDien
{
    private readonly ConversationNotificationPreferences notificationPreferences = new();
    private readonly Button btn_MenuChatTong = new() { TabStop = false };

    private void KhoiTaoMenuChatTong()
    {
        Ui.NutIcon(btn_MenuChatTong, BieuTuong.BaCham, "Tùy chọn nhóm chat tổng");
        btn_MenuChatTong.Size = new Size(Ui.S(44), Ui.S(44));
        pnl_ChatHeaderNhom.Controls.Add(btn_MenuChatTong);
        Ui.KhiDoiCo(pnl_ChatHeaderNhom, () => btn_MenuChatTong.Location = new Point(
            pnl_ChatHeaderNhom.Width - btn_MenuChatTong.Width - Ui.S(16),
            (pnl_ChatHeaderNhom.Height - btn_MenuChatTong.Height) / 2));
        btn_MenuChatTong.BringToFront();
        btn_MenuChatTong.Click += (_, _) =>
        {
            groupMenu ??= new ContextMenuStrip();
            groupMenu.Items.Clear();
            groupMenu.Items.Add(TaoMucThongBao(GlobalRoomId));
            groupMenu.Show(btn_MenuChatTong, new Point(0, btn_MenuChatTong.Height));
        };
    }

    private bool DaTatThongBao(string roomId) =>
        notificationPreferences.IsMuted(ApiClientManager.Api.Username, roomId);

    private ToolStripMenuItem TaoMucThongBao(string roomId)
    {
        bool muted = DaTatThongBao(roomId);
        return new ToolStripMenuItem(muted ? "Bật thông báo" : "Tắt thông báo", null, (_, _) =>
        {
            string? username = ApiClientManager.Api.Username;
            if (username == null) return;
            try
            {
                notificationPreferences.SetMuted(username, roomId, !muted);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                MessageBox.Show(this, "Không lưu được tùy chọn thông báo. " + ex.Message,
                    "Zalu", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        });
    }
}

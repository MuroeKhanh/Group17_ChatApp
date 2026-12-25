using ChatappZalu;
using System.Windows.Forms;

namespace ClientForm;

public partial class GiaoDien
{
    private readonly WindowsNotificationService notifications = new();
    private readonly Dictionary<string, long> lastNotifiedMessageIds = new(StringComparer.OrdinalIgnoreCase);
    private bool notificationBaselineLoaded;

    private void KhoiTaoThongBao()
    {
        notifications.RoomClicked += MoPhongTuThongBao;
        KhoiTaoMenuChatTong();
    }

    private async Task KiemTraThongBaoAsync(IReadOnlyList<RoomDto> roomList)
    {
        if (IsDisposed || logoutRequestPending) return;

        var pending = new List<(RoomDto Room, long Id, string Preview)>();
        foreach (var room in roomList)
        {
            long id = room.LastMessageId ?? 0;
            bool hadPrevious = lastNotifiedMessageIds.TryGetValue(room.RoomId, out long previous);
            if (id <= 0 || (hadPrevious && id <= previous)) continue;

            if (!notificationBaselineLoaded)
            {
                lastNotifiedMessageIds[room.RoomId] = id;
                continue;
            }

            if (DaTatThongBao(room.RoomId))
            {
                lastNotifiedMessageIds[room.RoomId] = id;
                continue;
            }

            string? preview = room.LastMessage;
            string? senderName = room.LastSender ?? room.LastSenderUsername;
            long incomingId = id;
            if (string.Equals(room.LastSenderUsername, ApiClientManager.Api.Username, StringComparison.OrdinalIgnoreCase))
            {
                // Có thể người khác đã nhắn giữa hai lần kiểm tra rồi mình gửi tin sau đó.
                try
                {
                    var messages = await ApiClientManager.Api.GetNewMessagesAsync(room.RoomId, previous);
                    var incoming = messages.LastOrDefault(m => !m.IsDeleted &&
                        !string.Equals(m.Sender, ApiClientManager.Api.Username, StringComparison.OrdinalIgnoreCase));
                    if (incoming == null)
                    {
                        lastNotifiedMessageIds[room.RoomId] = id;
                        continue;
                    }
                    incomingId = incoming.MessageId;
                    senderName = incoming.SenderName;
                    preview = incoming.Content ?? (incoming.FileName != null ? "[Tệp] " + incoming.FileName : null);
                }
                catch (Exception)
                {
                    // Giữ mốc cũ để thử lại ở lần kiểm tra sau.
                    continue;
                }
            }
            lastNotifiedMessageIds[room.RoomId] = id;

            string openRoomId = currentPrivateRoomId ?? GlobalRoomId;
            bool viewingRoom = WindowState != FormWindowState.Minimized && ContainsFocus &&
                pnl_Chat.Visible && string.Equals(openRoomId, room.RoomId, StringComparison.OrdinalIgnoreCase);
            if (!viewingRoom)
            {
                string content = string.IsNullOrWhiteSpace(preview) ? "Bạn có tin nhắn mới." : preview;
                string sender = string.IsNullOrWhiteSpace(senderName) ? "Người gửi" : senderName;
                pending.Add((room, incomingId, sender + ": " + content));
            }
        }
        notificationBaselineLoaded = true;
        if (IsDisposed || logoutRequestPending || pending.Count == 0) return;

        var latest = pending.OrderByDescending(x => x.Id).First();
        notifications.Show(latest.Room.RoomId, latest.Room.RoomName, latest.Preview,
            () => !DaTatThongBao(latest.Room.RoomId));
    }

    private async void MoPhongTuThongBao(string roomId)
    {
        if (IsDisposed || logoutRequestPending) return;
        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
        Show();
        Activate();
        ChonNutMenu(btn_Chat);
        ChuyenPanelMenu(pnl_Chat);
        if (roomId == GlobalRoomId)
            await MoChatTongAsync();
        else
            await MoChatRiengAsync(roomId);
    }
}

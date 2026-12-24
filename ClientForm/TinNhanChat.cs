using ChatappZalu;
using System;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using System.Drawing.Drawing2D;
using System.Text;
//using static System.Windows.Forms.VisualStyles.VisualStyleElement;


namespace ClientForm
{
    /// <summary>
    /// Các phần của 1 dòng tin nhắn, để căn lại khi form đổi kích thước và gộp các tin liền nhau của cùng một người.
    /// </summary>
    internal sealed class MessageRowLayout
    {
        public required bool IsMine { get; init; }
        public required string Sender { get; init; }
        public required DateTime SentAt { get; init; }
        public required Label Header { get; init; }      // tên người gửi, chỉ hiện ở tin đầu cụm của người khác
        public required PanelBo Bubble { get; init; }
        public required Label Time { get; init; }        // giờ, chỉ hiện ở tin cuối cụm
        public PictureBox? Avatar { get; init; }         // chỉ tin của người khác mới có
        public Button? Delete { get; init; }             // chỉ tin của mình mới có
        public required MessageDto Message { get; set; }
        public int MaxBody { get; set; }                 // bề ngang chữ tối đa lúc vẽ, đổi thì xuống dòng lại
        public (bool, bool, int, int) Key { get; set; }  // lần căn trước, giống thì khỏi căn lại
    }


    /// Tự dựng khung chat (bong bóng + avatar + ảnh/tệp) vào 1 FlowLayoutPanel bất kỳ.
    /// Mỗi khung chat (chat tổng, chat cá nhân, chat nhóm...) tạo 1 đối tượng riêng,
    /// nên trạng thái (tin đã vẽ, id tin cuối) không bị lẫn vào nhau.
    internal sealed class TinNhanChat : IDisposable
    {
        private static readonly Font SystemNoticeFont = new("Segoe UI", 9.5F);
        private static readonly Color[] MauAvatarList =
        {
            Color.FromArgb(37, 99, 235), Color.FromArgb(15, 118, 110), Color.FromArgb(194, 65, 12),
            Color.FromArgb(147, 51, 234), Color.FromArgb(219, 39, 119), Color.FromArgb(71, 85, 105)
        };
        private static readonly int AvatarSize = Ui.S(36);
        private static readonly int DeleteSize = Ui.S(34);
        private static readonly int Gap = Ui.S(10);
        //Các tin liền nhau của cùng một người trong khoảng này được gộp thành một cụm
        private static readonly TimeSpan KhoangGop = TimeSpan.FromMinutes(10);

        //Khung sẽ chứa tin nhắn. Đây là chỗ khiến class dùng lại được: mỗi đối tượng được truyền một flow khác nhau.
        private readonly FlowLayoutPanel flow;
        //Danh sách id các tin đã vẽ. HashSet không chứa phần tử trùng, dùng để tránh vẽ một tin hai lần.
        private readonly HashSet<long> renderedMessageIds = new();
        //avatarPaths: tra từ username ra đường dẫn avatar.
        //avatarCache: lưu ảnh avatar đã tải, để người gửi 10 tin thì chỉ tải ảnh 1 lần.
        //StringComparer.OrdinalIgnoreCase: so sánh key không phân biệt hoa thường.
        private readonly Dictionary<string, string?> avatarPaths;
        private readonly Dictionary<string, Image> avatarCache = new(StringComparer.OrdinalIgnoreCase);
        //Id tin mới nhất đã vẽ. Bên ngoài chỉ đọc được, chỉ class này mới sửa được (private set). Dùng cho GetNewMessagesAsync(roomId, afterId) khi polling.
        public long LastMessageId { get; private set; }
        //Id tin cũ nhất đã vẽ. Dùng làm beforeId cho GetOlderMessagesAsync khi bấm "Xem tin nhắn cũ hơn".
        public long FirstMessageId { get; private set; }

        public bool HasMessages => renderedMessageIds.Count > 0;

        //Số tin mỗi lần tải (trùng với mặc định take = 50 của GetLatestMessagesAsync).
        //Nhận đủ PageSize tin thì có thể còn tin cũ hơn; ít hơn là đã hết lịch sử.
        public const int PageSize = 50;
        private const string LoadOlderText = "Xem tin nhắn cũ hơn";
        //Hàm tải tin cũ do form truyền vào (biết roomId), nhận beforeId và trả về danh sách tin cũ -> mới.
        // Func<...> là kiểu biến dùng để chứa một hàm (có giá trị trả về).
        //long (đầu vào): 1 số nguyên lớn — đây là beforeId (vì MessageId trong SQL Server là BIGINT, sang C# là long).
        //Task<List<MessageDto>> (đầu ra): tác vụ bất đồng bộ (dùng với await) trả về danh sách tin cũ từ GetOlderMessagesAsync; dấu ? cho phép null khi chưa mở phòng hoặc đã Clear().
        private Func<long, Task<List<MessageDto>>>? loadOlder; 
        private Button? loadOlderButton;
        private bool loadingOlder;
        //Tăng mỗi lần Clear(): nếu người dùng chuyển phòng trong lúc đang tải tin cũ thì bỏ kết quả cũ đi.
        private int generation;

        public TinNhanChat(FlowLayoutPanel flow, Dictionary<string, string?>? avatarPaths = null)
        {
            this.flow = flow;
            this.avatarPaths = avatarPaths ?? new Dictionary<string, string?> (StringComparer.OrdinalIgnoreCase);
            flow.SizeChanged += (s, e) => Relayout(); //Tự căn lại tin nhắn khi khung đổi kích thước
        }

        public void Clear()
        {
            flow.Controls.Clear();
            renderedMessageIds.Clear();
            LastMessageId = 0;
            FirstMessageId = 0;
            generation++;
            loadingOlder = false;
            loadOlder = null;
            RemoveLoadOlderButton();
        }

        public void ShowNotice(string text)
        {
            generation++;
            loadingOlder = false;
            loadOlder = null;
            RemoveLoadOlderButton();
            flow.Controls.Clear();
            flow.Controls.Add(new Label
            {
                AutoSize = true,
                Text = text,
                Font=new Font("Segoe UI", 10F),
                ForeColor=AppColors.TextSecondary,
                Margin=new Padding(12)
            });
        }

        // ================================================================ XEM TIN NHẮN CŨ HƠN

        /// <summary>
        /// Gọi sau khi đã thêm các tin của lần mở phòng. Nếu lần đó nhận đủ PageSize tin thì hiện nút
        /// "Xem tin nhắn cũ hơn" ở đầu khung chat. loader: beforeId => Api.GetOlderMessagesAsync(roomId, beforeId, PageSize).
        /// </summary>
        public void EnableLoadOlder(int firstPageCount, Func<long, Task<List<MessageDto>>> loader)
        {
            loadOlder = loader; //loadOlder sẽ trỏ vào hàm trung gian (lambda) bọc bên ngoài GetOlderMessagesAsync.
                                //Trong đó (roomId, take) luôn cố định còn beforeId thì luôn đổi khi load lại tin cũ
            //Nên khi gọi lại chỉ cần truyền 1 tham số thay vì 3 tham số (Lý do có loadOlder)
            if (firstPageCount >= PageSize && FirstMessageId > 0)
                ShowLoadOlderButton();
        }

        private void ShowLoadOlderButton()
        {
            if (loadOlderButton == null)
            {
                loadOlderButton = new Button
                {
                    Text = LoadOlderText,
                    Width = GetRowWidth(),
                    Height = Ui.S(38),
                    Margin = new Padding(0, Ui.S(4), 0, Ui.S(4)),
                    Font = Ui.ChuDam(9F),
                    TabStop = false
                };
                Ui.BoNut(loadOlderButton, AppColors.Background, AppColors.PrimaryHover, AppColors.Selected);
                loadOlderButton.Click += async (s, e) => await LoadOlderAsync();
                flow.Controls.Add(loadOlderButton);
            }
            flow.Controls.SetChildIndex(loadOlderButton, 0); //Luôn nằm trên cùng

            //Thêm nút làm nội dung dài ra, cuộn lại xuống tin mới nhất như lúc vừa mở phòng.
            if (flow.Controls.Count > 1)
                flow.ScrollControlIntoView(flow.Controls[flow.Controls.Count - 1]);
        }

        private void RemoveLoadOlderButton()
        {
            if (loadOlderButton == null) return;
            flow.Controls.Remove(loadOlderButton);
            loadOlderButton.Dispose();
            loadOlderButton = null;
        }

        private async Task LoadOlderAsync()
        {
            if (loadingOlder || loadOlder == null || loadOlderButton == null || FirstMessageId == 0) return;
            loadingOlder = true;
            int gen = generation;
            loadOlderButton.Enabled = false;
            loadOlderButton.Text = "Đang tải...";
            bool keepButtonEnabled = true;
            try
            {
                var older = await loadOlder(FirstMessageId); 
                if (gen != generation || flow.IsDisposed) return; //Đã chuyển phòng / đóng form trong lúc chờ

                PrependMessages(older);
                if (older.Count < PageSize)
                    RemoveLoadOlderButton(); //Hết lịch sử
                else if (loadOlderButton != null)
                    loadOlderButton.Text = LoadOlderText;
            }
            catch (ApiException ex) when (ex.StatusCode == 401)
            {
                if (gen != generation || loadOlderButton == null) return;
                loadOlderButton.Text = "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.";
                keepButtonEnabled = false;
            }
            catch (ApiException ex) when (ex.StatusCode == 403 || ex.StatusCode == 404)
            {
                if (gen != generation || loadOlderButton == null) return;
                loadOlderButton.Text = "Bạn không còn ở trong cuộc trò chuyện này.";
                keepButtonEnabled = false;
            }
            catch (Exception)
            {
                if (gen != generation || loadOlderButton == null) return;
                loadOlderButton.Text = "Không tải được tin cũ. Bấm để thử lại";
            }
            finally
            {
                if (gen == generation)
                {
                    loadingOlder = false;
                    if (loadOlderButton != null) loadOlderButton.Enabled = keepButtonEnabled;
                }
            }
        }

        /// <summary>Chèn các tin cũ (thứ tự cũ -> mới) lên đầu khung chat, giữ nguyên vị trí đang xem.</summary>
        private void PrependMessages(List<MessageDto> older)
        {
            if (older.Count == 0) return;

            //Điểm neo: dòng tin đang nằm đầu tiên (ngay dưới nút). Sau khi chèn sẽ cuộn sao cho nó đứng yên trên màn hình.
            int insertAt = loadOlderButton != null ? 1 : 0;
            Control? anchor = flow.Controls.Count > insertAt ? flow.Controls[insertAt] : null;
            int anchorTopBefore = anchor?.Top ?? 0;

            flow.SuspendLayout();
            foreach (var message in older)
            {
                var row = CreateMessageRow(message);
                if (row == null) continue; //Tin đã có (trùng)
                flow.Controls.Add(row);
                flow.Controls.SetChildIndex(row, insertAt++);
            }
            flow.ResumeLayout(true);
            Relayout();

            if (anchor != null)
            {
                int moved = anchor.Top - anchorTopBefore; //Khoảng dòng neo bị đẩy xuống
                flow.AutoScrollPosition = new Point(0, -flow.AutoScrollPosition.Y + moved);
            }
        }

        // ================================================================ VẼ TIN NHẮN

        /// <summary>Thêm tin mới vào cuối khung chat (mở phòng, polling, vừa gửi).</summary>
        public void AddMessage(MessageDto message)
        {
            //Kiểm tra trước khi thêm dòng mới: nếu người dùng đang cuộn lên xem tin cũ thì không kéo tụt xuống đáy.
            bool isMine = string.Equals(message.Sender, ApiClientManager.Api.Username, StringComparison.OrdinalIgnoreCase);
            bool shouldScroll = isMine || IsNearBottom();

            var row = CreateMessageRow(message);
            if (row == null) return;

            //Nếu khung đang chỉ có đúng một Label, tức dòng thông báo ("Chưa có tin nhắn..."), thì xóa nó trước.
            //Mỗi tin là một Panel nên chỉ có thông báo mới là Label. Làm cho cả tin hệ thống.
            if (flow.Controls.Count == 1 && flow.Controls[0] is Label notice)
            {
                flow.Controls.Clear();
                notice.Dispose();
                shouldScroll = true;
            }

            flow.Controls.Add(row);
            Relayout();
            if (shouldScroll)
                flow.ScrollControlIntoView(row);
        }

        private bool IsNearBottom()
        {
            if (flow.Controls.Count == 0 || flow.ClientSize.Height <= 0) return true;
            var last = flow.Controls[flow.Controls.Count - 1];
            return last.Bottom <= flow.ClientSize.Height + 120;
        }

        /// <summary>Tạo control cho 1 tin (chưa thêm vào flow). Trả về null nếu tin đã được vẽ.</summary>
        private Control? CreateMessageRow(MessageDto message)
        {
            //Chặn trùng và cập nhật id
            if (!renderedMessageIds.Add(message.MessageId))
                return null;

            //Cập nhật id lớn nhất để lần polling sau chỉ lấy tin mới hơn.
            if (message.MessageId > LastMessageId)
                LastMessageId = message.MessageId;
            //Cập nhật id nhỏ nhất để lần "Xem tin nhắn cũ hơn" sau lấy tiếp từ đây.
            if (FirstMessageId == 0 || message.MessageId < FirstMessageId)
                FirstMessageId = message.MessageId;

            const string systemPrefix = "SYSTEM_NOTICE|";
            const string previousSystemPrefix = "\u001FSYS:";
            if (!message.IsDeleted && message.Content != null &&
                (message.Content.StartsWith(systemPrefix, StringComparison.Ordinal) || message.Content.StartsWith(previousSystemPrefix, StringComparison.Ordinal)))
            {
                string prefix = message.Content.StartsWith(systemPrefix, StringComparison.Ordinal) ? systemPrefix : previousSystemPrefix;
                string text = message.Content[prefix.Length..];
                int width = GetRowWidth();
                var measured = TextRenderer.MeasureText(text, SystemNoticeFont, new Size(width - 20, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl);
                var notice = new Panel
                {
                    Width = width, Height = measured.Height + 16, Margin = new Padding(0, Ui.S(8), 0, 0),
                    BackColor = Color.Transparent
                };
                notice.Controls.Add(new Label
                {
                    Text = text, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter,
                    Font = SystemNoticeFont, ForeColor = AppColors.TextSecondary, BackColor = Color.Transparent,
                    Padding = new Padding(8, 4, 8, 4)
                });
                return notice;
            }

            //Kiểm tra tin nhắn người gửi là mình hay không
            bool isMine = string.Equals(message.Sender, ApiClientManager.Api.Username, StringComparison.OrdinalIgnoreCase);
            // giờ từ SQL Server đã là giờ máy chủ, không ToLocalTime() nữa (bị lệch +7)
            string timeText = message.SentAt.ToString(message.SentAt.Date == DateTime.Today ? "HH:mm" : "dd/MM HH:mm");

            var row = new Panel { Width = GetRowWidth(), Margin = Padding.Empty, BackColor = AppColors.Background };
            var header = new Label
            {
                AutoSize = true, Text = message.SenderName, Font = Ui.ChuDam(9F),
                ForeColor = AppColors.TextSecondary, UseMnemonic = false
            };
            var bubble = new PanelBo { BanKinh = 16 };
            var time = new Label { AutoSize = true, Text = timeText, Font = Ui.Chu(8.5F), ForeColor = AppColors.TextSecondary };
            DienNoiDung(bubble, message, isMine);
            row.Controls.Add(header);
            row.Controls.Add(bubble);
            row.Controls.Add(time);

            PictureBox? avatar = null;
            Button? delete = null;
            if (!isMine)
            {
                avatar = new PictureBox
                {
                    Size = new Size(AvatarSize, AvatarSize),
                    BackColor = MauAvatar(message.SenderName),
                    Cursor = Cursors.Hand
                };
                Ui.AvatarTron(avatar);
                //Hình hiển thị tạm là chữ cái nếu user không có ảnh
                var initials = new Label
                {
                    Dock = DockStyle.Fill,
                    Text = GetInitials(message.SenderName),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = Ui.ChuDam(9F),
                    ForeColor = Color.White,
                    BackColor = Color.Transparent
                };
                avatar.Controls.Add(initials);
                row.Controls.Add(avatar);

                //Nếu user có ảnh thì tải lên thay vì chữ cái
                if (avatarPaths.TryGetValue(message.Sender, out string? avatarPath) && !string.IsNullOrWhiteSpace(avatarPath))
                    _ = LoadAvatarAsync(avatar, initials, avatarPath); //Chạy ngầm, không chờ kết quả để giao diện không bị đứng.

                void moHoSo(object? s, EventArgs e)
                {
                    using var profileForm = new Profile(message.Sender, avatar.Image);
                    profileForm.ShowDialog(flow.FindForm());
                }
                avatar.Click += moHoSo;
                initials.Click += moHoSo;
            }
            else if (!message.IsDeleted)
            {
                delete = new Button { Size = new Size(DeleteSize, DeleteSize), TabStop = false, Visible = false };
                delete.AccessibleName = "Xóa tin nhắn";
                Ui.BoNut(delete, AppColors.Background, AppColors.TextSecondary, AppColors.Border, icon: BieuTuong.Thung);
                row.Controls.Add(delete);
                delete.Click += async (s, e) => await XoaTinNhanAsync(row, message, bubble, delete);
                //Nút xoá chỉ hiện khi rê chuột vào dòng tin, để khung chat đỡ rối
                Ui.GanHover(row, tren => delete.Visible = tren && !DaXoa(bubble));
            }

            row.Tag = new MessageRowLayout //Cất thông tin vào Tag để Relayout() lấy lại khi căn vị trí.
            {
                IsMine = isMine, Sender = message.Sender, SentAt = message.SentAt, Message = message, MaxBody = MaxBodyWidth(),
                Header = header, Bubble = bubble, Time = time, Avatar = avatar, Delete = delete
            };
            return row;
        }

        //Bề ngang tối đa của phần chữ trong bong bóng
        private int MaxBodyWidth() =>
            Math.Max(Ui.S(140), Math.Min(Ui.S(460), GetRowWidth() - AvatarSize - DeleteSize - 3 * Gap - 2 * Ui.S(14)));

        private const string DaXoaTag = "deleted";
        private static bool DaXoa(PanelBo bubble) => DaXoaTag.Equals(bubble.Tag);

        /// <summary>Đặt nội dung bên trong bong bóng (chữ / ảnh / tệp / đã xoá) và tính kích thước cho vừa.</summary>
        private void DienNoiDung(PanelBo bubble, MessageDto message, bool isMine)
        {
            while (bubble.Controls.Count > 0)
                bubble.Controls[0].Dispose();

            //hasFile: có tệp (gồm cả ảnh). isImage: là tệp và đuôi là ảnh. Cả hai sai thì là tin chữ
            bool hasFile = !message.IsDeleted && !string.IsNullOrWhiteSpace(message.FilePath);
            bool isImage = hasFile && IsImageFile(message.FileName);
            string bodyText = message.IsDeleted ? "Tin nhắn đã bị xóa" : message.Content ?? "";
            string fileName = Path.GetFileName(message.FileName ?? "Tệp đính kèm");

            bubble.Tag = message.IsDeleted ? DaXoaTag : null;
            bubble.BackColor = message.IsDeleted ? AppColors.Border
                : isMine && !hasFile ? AppColors.SentMessage : AppColors.Surface;
            Color chu = message.IsDeleted ? AppColors.TextSecondary
                : isMine && !hasFile ? Color.White : AppColors.TextPrimary;
            Font font = Ui.Chu(10.5F, message.IsDeleted ? FontStyle.Italic : FontStyle.Regular);

            int le = Ui.S(14), tren = Ui.S(9);
            int maxBody = MaxBodyWidth();
            const TextFormatFlags wrapFlags = TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix;
            Size doChu(int rong) => TextRenderer.MeasureText(bodyText, font, new Size(rong, int.MaxValue), wrapFlags);

            int bodyWidth, contentY = tren;
            if (isImage)
            {
                bodyWidth = Math.Min(maxBody, Ui.S(300));
                contentY = AddImageContent(bubble, message.FilePath!, bodyWidth, le, contentY);
            }
            else if (hasFile)
            {
                bodyWidth = Math.Min(maxBody, Math.Max(Ui.S(190), TextRenderer.MeasureText(fileName, Ui.ChuDam(10F)).Width + Ui.S(56)));
                contentY = AddFileContent(bubble, message.FilePath!, fileName, bodyWidth, le, contentY);
            }
            else
                bodyWidth = Math.Min(maxBody, doChu(maxBody).Width + Ui.S(4));

            //Chữ thường, hoặc chú thích bên dưới ảnh/tệp (nếu người gửi có nhập chữ)
            if (!hasFile || !string.IsNullOrWhiteSpace(bodyText))
            {
                if (hasFile) contentY += Ui.S(8);
                int cao = Math.Max(Ui.S(20), doChu(bodyWidth).Height + Ui.S(2));
                bubble.Controls.Add(new Label
                {
                    AutoSize = false, Text = bodyText, Font = font, ForeColor = chu, UseMnemonic = false,
                    Location = new Point(le, contentY), Size = new Size(bodyWidth, cao)
                });
                contentY += cao;
            }
            bubble.Size = new Size(bodyWidth + 2 * le, contentY + tren);
        }

        private async Task XoaTinNhanAsync(Control row, MessageDto message, PanelBo bubble, Button delete)
        {
            if (!HopThoai.XacNhan(flow.FindForm(), "Xóa tin nhắn này?",
                    "Mọi người trong cuộc trò chuyện sẽ không xem được nội dung nữa.", "Xóa tin nhắn", "Giữ lại"))
                return;

            delete.Enabled = false;
            try
            {
                await ApiClientManager.Api.DeleteMessageAsync(message.MessageId);
                if (bubble.IsDisposed) return; //Đã chuyển phòng trong lúc chờ
                var daXoa = message with { IsDeleted = true };
                if (row.Tag is MessageRowLayout tin) tin.Message = daXoa;
                DienNoiDung(bubble, daXoa, isMine: true);
                delete.Visible = false;
                Relayout();
            }
            catch (ApiException ex)
            {
                string apimessage = ex.Code switch
                {
                    "NOT_OWNER" => "Chỉ xoá được tin nhắn của mình.",
                    "MESSAGE_NOT_FOUND" => "Không tìm thấy tin nhắn.",
                    _ => ex.StatusCode == 401 ? "Không thể xóa tin do mất kết nối, vui lòng kết nối lại." : "Không thể xóa tin nhắn qua Webservice."
                };
                MessageBox.Show(apimessage, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Xóa tin nhắn thất bại.\n" + ex.Message, "Lỗi kết nối", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!delete.IsDisposed) delete.Enabled = true;
            }
        }

        ////Căn lại các dòng tin: khi có tin mới, tin cũ, xoá tin, hoặc khung chat đổi kích thước
        public void Relayout()
        {
            int rowWidth = GetRowWidth(), maxBody = MaxBodyWidth();
            flow.SuspendLayout();
            for (int i = 0; i < flow.Controls.Count; i++)
            {
                Control control = flow.Controls[i];
                if (control == loadOlderButton)
                {
                    control.Width = rowWidth;
                    continue;
                }
                if (control.Tag is not MessageRowLayout tin)
                {
                    if (control is Panel) control.Width = rowWidth; //Dòng thông báo hệ thống
                    continue;
                }

                //Tin chữ: khung chat rộng/hẹp đi thì xuống dòng lại cho vừa (ảnh và tệp có cỡ cố định)
                if (tin.MaxBody != maxBody)
                {
                    tin.MaxBody = maxBody;
                    if (tin.Message.IsDeleted || string.IsNullOrWhiteSpace(tin.Message.FilePath))
                        DienNoiDung(tin.Bubble, tin.Message, tin.IsMine);
                }

                bool dauCum = i == 0 || !CungCum(flow.Controls[i - 1].Tag as MessageRowLayout, tin);
                bool cuoiCum = i == flow.Controls.Count - 1 || !CungCum(tin, flow.Controls[i + 1].Tag as MessageRowLayout);
                CanDong(control, tin, dauCum, cuoiCum, rowWidth);
            }
            flow.ResumeLayout(true);
        }

        private static bool CungCum(MessageRowLayout? truoc, MessageRowLayout? sau) =>
            truoc != null && sau != null &&
            string.Equals(truoc.Sender, sau.Sender, StringComparison.OrdinalIgnoreCase) &&
            sau.SentAt - truoc.SentAt < KhoangGop;

        private static void CanDong(Control row, MessageRowLayout tin, bool dauCum, bool cuoiCum, int rowWidth)
        {
            var key = (dauCum, cuoiCum, rowWidth, tin.Bubble.Width * 10000 + tin.Bubble.Height);
            if (tin.Key == key) return;
            tin.Key = key;

            int x = tin.IsMine ? rowWidth - tin.Bubble.Width : AvatarSize + Gap;
            int y = Ui.S(dauCum ? 14 : 4);
            tin.Header.Visible = dauCum && !tin.IsMine;
            if (dauCum && !tin.IsMine)
            {
                tin.Header.Location = new Point(x + Ui.S(2), y);
                y += tin.Header.PreferredHeight + Ui.S(4);
            }
            tin.Bubble.Location = new Point(x, y);
            y += tin.Bubble.Height;

            if (tin.Avatar != null)
            {
                tin.Avatar.Visible = cuoiCum;
                tin.Avatar.Location = new Point(0, tin.Bubble.Bottom - AvatarSize);
            }
            if (tin.Delete != null)
                tin.Delete.Location = new Point(x - Gap - DeleteSize, tin.Bubble.Top + (tin.Bubble.Height - DeleteSize) / 2);

            tin.Time.Visible = cuoiCum;
            if (cuoiCum)
            {
                int xGio = tin.IsMine ? rowWidth - tin.Time.PreferredWidth - Ui.S(2) : x + Ui.S(2);
                tin.Time.Location = new Point(xGio, y + Ui.S(3));
                y += tin.Time.PreferredHeight + Ui.S(3);
            }
            // Dòng phải đủ cao để avatar / nút xoá không bị cắt khi bong bóng thấp hơn chúng
            row.Size = new Size(rowWidth, y + Ui.S(1));
        }

        //Giải phóng từng ảnh trong avatarCache rồi xóa cache. Ảnh Image giữ bộ nhớ không tự giải phóng, nên phải làm tay.
        public void Dispose()
        {
            foreach (var image in avatarCache.Values)
                image.Dispose();
            avatarCache.Clear();
        }

        //Tạo 1 khung hiển thị nếu tin nhắn là ảnh 
        private int AddImageContent(Panel bubble, string filePath, int bodyWidth, int le, int contentY)
        {
            var picture = new PictureBox
            {
                Location = new Point(le, contentY),
                Size = new Size(bodyWidth, Ui.S(190)),
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = AppColors.Background
            };

            var loadingLabel = new Label
            {
                Dock = DockStyle.Fill,
                Text = "Đang tải hình ảnh...",
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.Gray
            };
            picture.Controls.Add(loadingLabel);
            picture.Disposed += (s, e) => picture.Image?.Dispose(); //Giải phóng ảnh khi khung ảnh bị hủy.
            bubble.Controls.Add(picture);

            _ = LoadMessageImageAsync(picture, loadingLabel, filePath);
            return contentY + picture.Height;
        }
        //Ô tệp: khối đuôi tệp (DOCX, PDF...) + tên tệp, bấm vào để tải về
        private int AddFileContent(Panel bubble, string filePath, string fileName, int bodyWidth, int le, int contentY)
        {
            int co = Ui.S(42);
            string duoi = Path.GetExtension(fileName).TrimStart('.').ToUpperInvariant();
            if (duoi.Length is 0 or > 4) duoi = "TỆP";
            var khoi = new PanelBo { BackColor = AppColors.Selected, BanKinh = 10, Location = new Point(le, contentY), Size = new Size(co, co) };
            khoi.Controls.Add(new Label
            {
                Text = duoi, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter,
                Font = Ui.ChuDam(7.5F), ForeColor = AppColors.PrimaryHover, BackColor = Color.Transparent
            });
            var ten = new LinkLabel
            {
                AutoSize = false, Text = fileName, AutoEllipsis = true, UseMnemonic = false,
                Location = new Point(le + co + Ui.S(10), contentY), Size = new Size(bodyWidth - co - Ui.S(10), Ui.S(22)),
                Font = Ui.ChuDam(10F), LinkColor = AppColors.TextPrimary, ActiveLinkColor = AppColors.Primary,
                LinkBehavior = LinkBehavior.HoverUnderline
            };
            var goiY = new Label
            {
                Text = "Bấm để tải về", Font = Ui.Chu(9F), ForeColor = AppColors.TextSecondary, Cursor = Cursors.Hand,
                Location = new Point(ten.Left, ten.Bottom), Size = new Size(ten.Width, Ui.S(20))
            };
            async void tai(object? s, EventArgs e) => await DownloadFileAsync(filePath, fileName);
            ten.LinkClicked += (s, e) => tai(s, e);
            goiY.Click += tai;
            foreach (Control c in khoi.Controls) c.Click += tai;
            bubble.Controls.AddRange(new Control[] { khoi, ten, goiY });
            return contentY + co;
        }
        //Chiều rộng 1 dòng = chiều rộng khung trừ lề và thanh cuộn, tối thiểu 240
        private int GetRowWidth() =>
            Math.Max(Ui.S(240), flow.Width - flow.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth - 2);
        //Xác định file ảnh hay không   
        private static bool IsImageFile(string? fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName)) return false;
            string ext = Path.GetExtension(fileName).ToLowerInvariant();
            return ext is ".png" or ".jpg" or ".jpeg" or ".gif" or ".bmp" or ".webp";
        }
        //Lấy chữ cái viết tắt từ tên hiển thị
        private static string GetInitials(string displayName)
        {
            string[] parts = displayName.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length > 1)
                return (parts[0][0].ToString() + parts[^1][0]).ToUpperInvariant();
            return displayName.Length == 0 ? "?" : displayName.Substring(0, 1).ToUpperInvariant();
        }

        //Tải ảnh từ WebService 
        private async Task LoadMessageImageAsync(PictureBox picture, Label loadingLabel, string filePath)
        {
            try
            {
                Image image = await ApiClientManager.Api.DownloadImageAsync(filePath);
                if (flow.IsDisposed || picture.IsDisposed)
                {
                    image.Dispose();
                    return;
                }
                picture.Image = image;
                loadingLabel.Visible = false;
            }
            catch (Exception)
            {
                if (!picture.IsDisposed && !loadingLabel.IsDisposed)
                {
                    loadingLabel.Text = "Không thể tải hình ảnh.";
                    loadingLabel.ForeColor = AppColors.Danger;
                }
            }
        }

        //Tải ảnh avatar 
        private async Task LoadAvatarAsync(PictureBox picture, Label initials, string path)
        {
            try
            {
                if (!avatarCache.TryGetValue(path, out Image? image))
                {
                    image = await ApiClientManager.Api.DownloadImageAsync(path);
                    if (flow.IsDisposed || picture.IsDisposed)
                    {
                        image.Dispose();
                        return;
                    }
                    avatarCache[path] = image;
                }

                if (!flow.IsDisposed && !picture.IsDisposed)
                {
                    picture.Image = image;
                    initials.Visible = false;
                }
            }
            catch
            {
                // Giữ avatar chữ cái nếu không tải được ảnh.
            }
        }
        //Tải từ WebService về máy
        private static async Task DownloadFileAsync(string filePath, string fileName)
        {
            try
            {
                using var dialog = new SaveFileDialog
                {
                    Title = "Lưu tệp đính kèm",
                    FileName = Path.GetFileName(fileName),
                    Filter = "Tất cả tệp|*.*",
                    OverwritePrompt = true
                };
                if (dialog.ShowDialog() != DialogResult.OK) return;

                byte[] data = await ApiClientManager.Api.DownloadFileAsync(filePath);
                await File.WriteAllBytesAsync(dialog.FileName, data);

                MessageBox.Show("Tải tệp thành công!\n" + dialog.FileName, "Thông báo",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không thể tải tệp.\n" + ex.Message, "Lỗi tải tệp",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static Color MauAvatar(string id)
        {
            int sum = 0;
            foreach (char c in id) sum += c;
            return MauAvatarList[sum % MauAvatarList.Length];
        }
    }
}

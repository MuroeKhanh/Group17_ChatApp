using ChatappZalu;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace ClientForm
{
    // =====================================================================
    //  Form TẠO NHÓM: chỉ nhập tên nhóm + chọn bạn bè làm thành viên.
    //  (Avatar nhóm KHÔNG đặt ở đây.)
    //
    //  Dữ liệu nhận vào (từ GiaoDien):
    //    - username     : tài khoản đang đăng nhập (chỉ dùng để loại chính mình khỏi danh sách,
    //                     KHÔNG gửi lên API - server tự lấy người tạo nhóm từ token đăng nhập)
    //    - friends      : danh sách bạn bè để chọn thành viên
    //    - avatarCache  : cache avatar dùng chung với GiaoDien (key = AvatarPath)
    //
    //  Kết quả trả về:
    //    - DialogResult.OK + CreatedRoom (RoomDetailDto) khi tạo nhóm thành công.
    //
    //  Mỗi dòng bạn bè là một MoiUser:
    //    - Avatar của dòng   : LoadAvatarAsync(row.AvatarControl, user.AvatarPath)
    //    - Bấm nút Chọn      : MoiUser phát sự kiện DaChonThayDoi -> ChonThanhVien(...)
    //    - Nút xác nhận      : await TaoNhomAsync(txt_TenNhom.Text);
    // =====================================================================
    public partial class TaoNhom : Form
    {
        private readonly string username;
        private List<UserDto> friends;
        private readonly Dictionary<string, Image?> avatarCache;  // dùng chung với GiaoDien -> KHÔNG Dispose ảnh trong này
        private readonly HashSet<string> selectedMembers = new(StringComparer.OrdinalIgnoreCase);
        private readonly List<MoiUser> rows = new();              // các dòng đang hiển thị (dùng khi tìm kiếm / lọc)
        private bool creating;

        /// <summary>Nhóm vừa tạo (có giá trị khi DialogResult == OK).</summary>
        public RoomDetailDto? CreatedRoom { get; private set; }

        public TaoNhom(string username, List<UserDto> friends, Dictionary<string, Image?> avatarCache)
        {
            InitializeComponent();

            XepGiaoDien();
            this.username = username ?? "";
            this.avatarCache = avatarCache ?? new Dictionary<string, Image?>();
            this.friends = LocBanBe(friends);

            // Không gọi API trong constructor (constructor không await được).
            // Việc tải + vẽ danh sách làm trong sự kiện Load.
            // LƯU Ý: đừng gắn thêm TaoNhom_Load trong Designer nữa, nếu không hàm sẽ chạy 2 lần.
            Load += TaoNhom_Load;
        }

        private Label lb_Loi = null!;

        private void XepGiaoDien()
        {
            Text = "Tạo nhóm - ZaluChat";
            AutoScaleMode = AutoScaleMode.None;
            BackColor = AppColors.Surface;
            ClientSize = new Size(Ui.S(820), Ui.S(500));

            // Cột trái: tên nhóm + nút tạo
            Ui.KeVien(pnl_TuyChinhNhom, DockStyle.Right);
            pnl_TuyChinhNhom.Width = Ui.S(300);
            int le = Ui.S(24), rong = pnl_TuyChinhNhom.Width - 2 * le;
            lb_TaoNhom.Text = "Tạo nhóm mới";
            lb_TaoNhom.Font = Ui.ChuDam(17F);
            lb_TaoNhom.ForeColor = AppColors.TextPrimary;
            lb_TaoNhom.Location = new Point(le - Ui.S(4), Ui.S(24));
            lb_TenNhom.Text = "Tên nhóm";
            lb_TenNhom.Font = Ui.ChuDam(10F);
            lb_TenNhom.ForeColor = AppColors.TextPrimary;
            lb_TenNhom.Location = new Point(le - Ui.S(3), Ui.S(84));
            txt_TenNhom.Font = Ui.Chu(11F);
            txt_TenNhom.MaxLength = 100;
            Ui.BocO(txt_TenNhom, pnl_TuyChinhNhom).Bounds = new Rectangle(le, Ui.S(110), rong, Ui.S(46));
            lb_Songuoi.Font = Ui.Chu(10F);
            lb_Songuoi.ForeColor = AppColors.TextSecondary;
            lb_Songuoi.Location = new Point(le - Ui.S(3), Ui.S(170));
            btn_Tao.Text = "Tạo nhóm";
            btn_Tao.Font = Ui.ChuDam(11F);
            btn_Tao.Bounds = new Rectangle(le, Ui.S(204), rong, Ui.S(48));
            Ui.NutChinh(btn_Tao);
            lb_Loi = new Label { Font = Ui.Chu(9.5F), ForeColor = AppColors.DangerText, Location = new Point(le - Ui.S(3), Ui.S(262)), Size = new Size(rong + Ui.S(6), Ui.S(44)) };
            pnl_TuyChinhNhom.Controls.Add(lb_Loi);
            txt_TenNhom.TextChanged += (s, e) => lb_Loi.Text = "";

            // Cột phải: tìm và chọn bạn
            pnl_TimKiem.BorderStyle = BorderStyle.None;
            pnl_TimKiem.Height = Ui.S(120);
            lb_TieuDe.Text = "Chọn thành viên";
            lb_TieuDe.Font = Ui.ChuDam(13F);
            lb_TieuDe.ForeColor = AppColors.TextPrimary;
            lb_TieuDe.Location = new Point(Ui.S(13), Ui.S(27));
            txt_TimKiem.Font = Ui.Chu(11F);
            txt_TimKiem.PlaceholderText = "Tìm bạn theo tên";
            var khung = Ui.BocO(txt_TimKiem, pnl_TimKiem);
            Ui.KhiDoiCo(pnl_TimKiem, () => khung.Bounds = new Rectangle(Ui.S(16), Ui.S(64), pnl_TimKiem.Width - Ui.S(32), Ui.S(44)));
            flp_DanhSachBanBe.Padding = new Padding(Ui.S(4), 0, Ui.S(4), Ui.S(8));
        }

        private async void TaoNhom_Load(object? sender, EventArgs e)
        {
            txt_TenNhom.Focus();
            await DamBaoDaTaiBanBeAsync();
            VeDanhSachBanBe();
        }

        // ================================================================ BẠN BÈ

        /// <summary>Bản sao danh sách, bỏ chính mình (phòng hờ).</summary>
        private List<UserDto> LocBanBe(IEnumerable<UserDto>? source) =>
            (source ?? Enumerable.Empty<UserDto>())
                .Where(f => !string.Equals(f.Username, username, StringComparison.OrdinalIgnoreCase))
                .ToList();

        /// <summary>
        /// Nếu GiaoDien chưa tải danh sách bạn (người dùng chưa mở tab Bạn bè) thì tự gọi API.
        /// </summary>
        public async Task DamBaoDaTaiBanBeAsync()
        {
            if (friends.Count > 0) return;
            try
            {
                friends = LocBanBe(await ApiClientManager.Api.GetFriendsAsync());
            }
            catch (Exception ex)
            {
                MessageBox.Show("Không tải được danh sách bạn bè.\n" + ThongBaoLoi(ex),
                    "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        /// <summary>Tạo mỗi người bạn một dòng MoiUser trong flp_DanhSachBanBe.</summary>
        private void VeDanhSachBanBe()
        {
            flp_DanhSachBanBe.SuspendLayout();

            foreach (UserDto user in friends)
            {
                var row = new MoiUser(user);
                row.Width = flp_DanhSachBanBe.Width - flp_DanhSachBanBe.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth;
                // Bấm nút Chọn trong MoiUser -> cập nhật danh sách thành viên của form
                row.DaChonThayDoi += (s, daChon) => ChonThanhVien(user.Username, daChon);

                rows.Add(row);
                flp_DanhSachBanBe.Controls.Add(row);

                // Tải avatar chạy nền, không chờ -> giao diện không bị đứng
                _ = LoadAvatarAsync(row.AvatarControl, user.AvatarPath);
            }

            flp_DanhSachBanBe.ResumeLayout();
        }
        private void LocDanhSachBanBe()
        {
            string keyword = txt_TimKiem.Text.Trim();
            flp_DanhSachBanBe.SuspendLayout();
            foreach (var row in rows)
            {
                row.Visible = keyword.Length == 0 || row.User.Username.Contains(keyword, StringComparison.CurrentCultureIgnoreCase)
                            || row.User.DisplayName.Contains(keyword, StringComparison.CurrentCultureIgnoreCase);
            }
            flp_DanhSachBanBe.ResumeLayout();
        }

        /// <summary>Chọn / bỏ chọn một người bạn làm thành viên.</summary>
        public void ChonThanhVien(string memberUsername, bool chon)
        {
            if (string.IsNullOrWhiteSpace(memberUsername)) return;
            if (chon) selectedMembers.Add(memberUsername);
            else selectedMembers.Remove(memberUsername);
            lb_Loi.Text = "";
            lb_Songuoi.Text = "Số người đã chọn: " + selectedMembers.Count.ToString();
        }

        /// <summary>
        /// Hiển thị avatar lên PictureBox được truyền vào (ví dụ row.AvatarControl của MoiUser).
        ///  - Có trong cache: gán luôn.
        ///  - Chưa có: tải từ server, lưu vào cache rồi gán.
        ///  - Không có AvatarPath / tải lỗi: giữ nguyên avatar chữ cái đầu.
        /// </summary>
        public async Task LoadAvatarAsync(PictureBox avatar, string? avatarPath)
        {
            if (avatar == null || string.IsNullOrWhiteSpace(avatarPath)) return;

            try
            {
                if (!avatarCache.TryGetValue(avatarPath, out Image? image))
                {
                    image = await ApiClientManager.Api.DownloadImageAsync(avatarPath);
                    // Lưu vào cache dùng chung (GiaoDien quản lý vòng đời ảnh) -> lần sau không phải tải lại
                    avatarCache[avatarPath] = image;
                }

                // Trong lúc chờ tải, form/dòng có thể đã bị đóng
                if (image == null || avatar.IsDisposed) return;

                avatar.SizeMode = PictureBoxSizeMode.StretchImage;
                avatar.Image = image;

                // Ẩn label chữ cái đầu (MoiUser thêm Label Dock = Fill vào trong Avatar, nó sẽ che mất ảnh)
                foreach (Control child in avatar.Controls)
                    child.Visible = false;
            }
            catch
            {
                // Giữ avatar chữ cái đầu nếu không tải được ảnh.
            }
        }

        // ================================================================ TẠO NHÓM

        /// <summary>
        /// Kiểm tra dữ liệu, gọi API tạo nhóm. Thành công: gán CreatedRoom, DialogResult = OK và đóng form.
        /// </summary>
        public async Task<bool> TaoNhomAsync(string tenNhom)
        {
            if (creating) return false;

            string roomName = (tenNhom ?? "").Trim();
            if (roomName.Length == 0 || roomName.Length > 100)
            {
                lb_Loi.Text = "Nhập tên nhóm.";
                txt_TenNhom.Focus();
                return false;
            }
            if (selectedMembers.Count == 0)
            {
                lb_Loi.Text = "Chọn ít nhất 1 người bạn.";
                return false;
            }

            creating = true;
            UseWaitCursor = true;
            try
            {
                CreatedRoom = await ApiClientManager.Api.CreateGroupAsync(roomName, selectedMembers.ToList());
                DialogResult = DialogResult.OK;   // ShowDialog sẽ trả về OK và tự đóng form
                Close();
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(ThongBaoLoi(ex), "Tạo nhóm thất bại", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            finally
            {
                creating = false;
                UseWaitCursor = false;
            }
        }

        private static string ThongBaoLoi(Exception ex)
        {
            if (ex is not ApiException api) return ex.Message;
            return api.Code switch
            {
                "INVALID_ROOM_NAME" => "Tên nhóm phải từ 1 đến 100 ký tự.",
                "NEED_MEMBERS" => "Chọn ít nhất 1 người bạn để tạo nhóm.",
                "NOT_FRIENDS" => api.Message,
                "CANNOT_CONNECT" or "TIMEOUT" => "Không kết nối được WebService.",
                _ when api.StatusCode == 401 => "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.",
                _ => api.Message
            };
        }

        private void txt_TimKiem_TextChanged(object sender, EventArgs e)
        {
            LocDanhSachBanBe();
        }

        private async void  btn_Tao_Click(object sender, EventArgs e)
        {
            await TaoNhomAsync(txt_TenNhom.Text);
        }
    }
}

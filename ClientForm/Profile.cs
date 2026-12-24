using ChatappZalu;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Windows.Forms;

namespace ClientForm
{
    public partial class Profile : Form
    {
        private static readonly Color[] MauAvatarList =
        {
            Color.FromArgb(37, 99, 235), Color.FromArgb(15, 118, 110), Color.FromArgb(194, 65, 12),
            Color.FromArgb(147, 51, 234), Color.FromArgb(219, 39, 119), Color.FromArgb(71, 85, 105)
        };
        private readonly string _username;
        private readonly Image? _preloadedAvatar;
        private Image? _downloadedAvatar;
        public Profile(string username, Image? avatar=null)
        {
            InitializeComponent();
            _username = username;
            _preloadedAvatar = avatar;
            XepGiaoDien();
            Avatar.BackColor = AppColors.Border;
            Load += Profile_Load;
            FormClosed += Profile_FormClosed;
        }

        private void XepGiaoDien()
        {
            Text = "Hồ sơ - ZaluChat";
            AutoScaleMode = AutoScaleMode.None;
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(Ui.S(420), Ui.S(400));
            foreach (Control c in Controls) c.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            lb_TieuDeTaiKhoan.Visible = false; // tên người dùng đã là tiêu đề

            int co = Ui.S(96);
            Avatar.Bounds = new Rectangle((ClientSize.Width - co) / 2, Ui.S(32), co, co);
            Ui.AvatarTron(Avatar);
            ln_DisplayUsername.Text = "";
            ln_DisplayUsername.Font = Ui.ChuDam(17F);
            ln_DisplayUsername.ForeColor = AppColors.TextPrimary;
            ln_DisplayUsername.Top = Ui.S(140);
            lb_Username.Text = "";
            lb_Username.Font = Ui.Chu(11F);
            lb_Username.ForeColor = AppColors.TextSecondary;
            lb_Username.Top = Ui.S(176);

            lb_Info.Text = "Giới thiệu";
            lb_Info.Font = Ui.ChuDam(10F);
            lb_Info.ForeColor = AppColors.TextPrimary;
            lb_Info.Location = new Point(Ui.S(29), Ui.S(222));
            txt_Info.Font = Ui.Chu(10.5F);
            txt_Info.TabStop = false;
            Ui.BocO(txt_Info, this, AppColors.Background).Bounds = new Rectangle(Ui.S(32), Ui.S(250), ClientSize.Width - Ui.S(64), Ui.S(118));
        }

        private async void Profile_Load(object? sender, EventArgs e)
        {
            if (_preloadedAvatar != null)
            {
                Avatar.Image = _preloadedAvatar;
            }
            try
            {
                UserDto user = await ApiClientManager.Api.GetUserByUsernameAsync(_username);
                Avatar.BackColor = MauAvatar(user.DisplayName);
                ln_DisplayUsername.Text = user.DisplayName;
                lb_Username.Text = "@" + user.Username;
                txt_Info.Text = string.IsNullOrWhiteSpace(user.Bio) ? "Chưa có thông tin giới thiệu." : user.Bio;
                // Căn giữa lại 2 label vì AutoSize = true sẽ làm lệch khi độ dài tên thay đổi
                ln_DisplayUsername.Left = (ClientSize.Width - ln_DisplayUsername.Width) / 2;
                lb_Username.Left = (ClientSize.Width - lb_Username.Width) / 2;

                if (_preloadedAvatar == null) // Nếu không có avatar được tải trước thì tải avatar từ server
                {
                    await LoadAvatarAsync(user);
                }
            }
            catch
            {

            }
        }

        private async Task LoadAvatarAsync(UserDto user)
        {
            var initals = new Label
            {
                Dock = DockStyle.Fill,
                Text = GetInitials(user.DisplayName),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = Ui.ChuDam(22F),
                ForeColor = Color.White,
                BackColor = Color.Transparent
            };
            Avatar.Controls.Clear();
            Avatar.Image = null;
            Avatar.Controls.Add(initals);

            if (string.IsNullOrWhiteSpace(user.AvatarPath)) 
                return;
            try
            {
                _downloadedAvatar = await ApiClientManager.Api.DownloadImageAsync(user.AvatarPath);
                if(_downloadedAvatar != null)
                {
                    Avatar.Controls.Clear();
                    Avatar.Image = _downloadedAvatar;
                }
            }
            catch
            {
                // Nếu tải ảnh lỗi thì giữ nguyên avatar chữ cái
            }
        }

        private void Profile_FormClosed(object? sender, FormClosedEventArgs e)
        {
            _downloadedAvatar?.Dispose();
        }

        private static string GetInitials(string displayName)
        {
            string[] parts = displayName.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length > 1)
                return (parts[0][0].ToString() + parts[^1][0]).ToUpperInvariant();
            return displayName.Length == 0 ? "?" : displayName.Substring(0, 1).ToUpperInvariant();
        }
        private static Color MauAvatar(string id)
        {
            int sum = 0;
            foreach (char c in id) sum += c;
            return MauAvatarList[sum % MauAvatarList.Length];
        }
    }
}

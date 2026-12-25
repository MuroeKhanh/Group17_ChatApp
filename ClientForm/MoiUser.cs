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
    public partial class MoiUser : UserControl
    {
        UserDto user { get; }
        bool DaChon;

        /// <summary>Người bạn mà dòng này đại diện.</summary>
        public UserDto User => user;

        /// <summary>PictureBox avatar của dòng, để form cha (TaoNhom) gán ảnh vào: LoadAvatarAsync(row.AvatarControl, ...).</summary>
        public PictureBox AvatarControl => Avatar;

        /// <summary>Báo ra ngoài khi bấm nút Chọn: true = vừa chọn, false = vừa bỏ chọn.</summary>
        public event EventHandler<bool>? DaChonThayDoi;
        private static readonly Color[] MauAvatarList =
        {
            Color.FromArgb(37, 99, 235), Color.FromArgb(15, 118, 110), Color.FromArgb(194, 65, 12),
            Color.FromArgb(147, 51, 234), Color.FromArgb(219, 39, 119), Color.FromArgb(71, 85, 105)
        };
        
        public MoiUser(UserDto User)
        {
            InitializeComponent();
            this.user = User;
            LoadMuc();

        }

        private void LoadMuc()
        {
            AutoScaleMode = AutoScaleMode.None;
            BackColor = AppColors.Surface;
            Height = Ui.S(66);
            Margin = Padding.Empty;
            int co = Ui.S(44);
            Avatar.Bounds = new Rectangle(Ui.S(12), (Height - co) / 2, co, co);
            Ui.AvatarTron(Avatar);
            DisplayUsername.Font = Ui.ChuDam(10.5F);
            DisplayUsername.Location = new Point(Ui.S(66), Ui.S(11));
            Username.Font = Ui.Chu(9F);
            Username.ForeColor = AppColors.TextSecondary;
            Username.Location = new Point(Ui.S(66), Ui.S(35));
            btn_Chon.Font = Ui.ChuDam(9.5F);
            btn_Chon.Size = new Size(Ui.S(92), Ui.S(38));
            Ui.NutPhu(btn_Chon);
            Ui.KhiDoiCo(this, () => btn_Chon.Location = new Point(Width - btn_Chon.Width - Ui.S(12), (Height - btn_Chon.Height) / 2));
            Avatar.BackColor = MauAvatar(user.DisplayName);
            Avatar.Controls.Add(new Label
            {
                Text = VietTat(user.DisplayName),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill
            });
            DisplayUsername.Text = user.DisplayName;
            Username.Text = "@" + user.Username;
        }

        private void btn_Chon_Click(object sender, EventArgs e)
        {
            DatTrangThaiChon(!DaChon);
            DaChonThayDoi?.Invoke(this, DaChon);   // báo cho form cha (TaoNhom gọi ChonThanhVien)
        }

        /// <summary>Đổi trạng thái + giao diện nút Chọn (không phát sự kiện).</summary>
        public void DatTrangThaiChon(bool chon)
        {
            DaChon = chon;
            btn_Chon.Text = DaChon ? "Đã chọn" : "Chọn";
            btn_Chon.BackColor = DaChon ? AppColors.Selected : AppColors.Surface;
            btn_Chon.ForeColor = DaChon ? AppColors.PrimaryHover : AppColors.TextPrimary;
        }
        private Color MauAvatar(string id)
        {
            int sum = 0;
            foreach (char c in id) sum += c;
            return MauAvatarList[sum % MauAvatarList.Length];
        }
        private string VietTat(string name)
        {
            string[] parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) return "?";
            if (parts.Length == 1) return parts[0].Substring(0, 1).ToUpperInvariant();
            return (parts[0].Substring(0, 1) + parts[^1].Substring(0, 1)).ToUpperInvariant();
        }
    }
}

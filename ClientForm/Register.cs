using ChatappZalu;
using System;
using System.Linq;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace ClientForm
{
    public partial class Register : Form
    {
        public Register()
        {
            InitializeComponent();
            this.FormBorderColor = AppColors.Border;
            XepGiaoDien();
        }

        /// <summary>Tên tài khoản vừa tạo, để form Đăng nhập điền sẵn.</summary>
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string TaiKhoanVuaTao { get; private set; } = "";

        private Label lb_LoiTaiKhoan = null!, lb_LoiEmail = null!, lb_LoiMatKhau = null!;

        // 4 điều kiện mật khẩu, tự đánh dấu ✓ khi đang gõ
        private static readonly (string Ten, Func<string, bool> Dat)[] DieuKien =
        {
            ("8 ký tự trở lên", mk => mk.Length >= 8),
            ("1 chữ số", mk => mk.Any(char.IsDigit)),
            ("1 chữ in hoa", mk => mk.Any(char.IsUpper)),
            ("1 ký tự đặc biệt", mk => mk.Any(c => !char.IsLetterOrDigit(c)))
        };

        private void XepGiaoDien()
        {
            var the = new TheNhap(this, Registertext, "Đăng ký", "Tạo tài khoản để bắt đầu trò chuyện.");
            lb_LoiTaiKhoan = the.ThemO(lb_UserName, "Tên tài khoản", txtbox_Username);
            lb_LoiEmail = the.ThemO(lb_Email, "Email", txtbox_Email);
            lb_LoiMatKhau = the.ThemO(lb_Password, "Mật khẩu", txtbox_Password, btn_ShowPassword);

            Controls.Remove(lb_Nofication);
            Controls.Remove(lb_SaiDinhDang);
            var bang = new Panel { BackColor = AppColors.Surface };
            var dong = new Label[DieuKien.Length];
            for (int i = 0; i < DieuKien.Length; i++)
                bang.Controls.Add(dong[i] = new Label { AutoSize = true, Font = Ui.Chu(9.5F), Location = new Point(i % 2 * the.RongTrong / 2, i / 2 * Ui.S(24)) });
            void capNhat()
            {
                for (int i = 0; i < DieuKien.Length; i++)
                {
                    bool dat = DieuKien[i].Dat(txtbox_Password.Text);
                    dong[i].Text = (dat ? "✓  " : "–  ") + DieuKien[i].Ten;
                    dong[i].ForeColor = dat ? AppColors.OnlineText : AppColors.TextSecondary;
                }
            }
            capNhat();
            txtbox_Password.TextChanged += (s, e) => capNhat();
            the.Them(bang, Ui.S(48), 14);

            the.ThemNut(btn_Register, "Đăng ký", chinh: true);
            TheNhap.DinhDangLink(lkb_Register, "Đăng nhập");
            the.ThemDongCuoi(lb_text, "Đã có tài khoản?", lkb_Register);
            the.KetThuc();
        }

        // Màu khi rê chuột do Ui.BoNut vẽ, 2 hàm dưới chỉ giữ lại vì Designer còn gắn sự kiện.
        private void btn_Register_MouseEnter(object sender, EventArgs e) { }
        private void btn_Register_MouseLeave(object sender, EventArgs e) { }

        private void lkb_Register_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            this.Close();
        }

        private string KiemTraMatKhau(string matKhau) //dành cho 3 cái kiểm tra, hợp lệ thỉ trả về "", không thì báo lỗi
        {
            if (matKhau == "")
                return "Nhập mật khẩu.";
            return DieuKien.All(d => d.Dat(matKhau)) ? "" : "Mật khẩu chưa đủ các điều kiện bên dưới.";
        }
        private string KiemtraUser(string user)
        {
            if (string.IsNullOrWhiteSpace(user))
                return "Nhập tên tài khoản.";

            if (user.Contains("|") || user.Contains("\r") ||
                user.Contains("\n"))
                return "Tên tài khoản chứa ký tự không hợp lệ.";

            return "";
        }

        private string KiemtraEmail(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return "Nhập email.";

            if (email.Contains("|") || email.Contains("\r") ||
                email.Contains("\n"))
                return "Email chứa ký tự không hợp lệ.";

            return "";
        }
        private async void btn_Register_Click(object sender, EventArgs e)
        {
            string username = txtbox_Username.Text.Trim();
            string email = txtbox_Email.Text.Trim();
            string password = txtbox_Password.Text;

            // Mỗi lỗi hiện ngay dưới ô của nó
            lb_LoiTaiKhoan.Text = KiemtraUser(username);
            lb_LoiEmail.Text = KiemtraEmail(email);
            lb_LoiMatKhau.Text = KiemTraMatKhau(password);
            if (lb_LoiTaiKhoan.Text.Length > 0) { txtbox_Username.Focus(); return; }
            if (lb_LoiEmail.Text.Length > 0) { txtbox_Email.Focus(); return; }
            if (lb_LoiMatKhau.Text.Length > 0) { txtbox_Password.Focus(); return; }

            btn_Register.Enabled = false;

            try
            {
                await ApiClientManager.Api.RegisterAsync(username, email, password);
                TaiKhoanVuaTao = username;
                DialogResult = DialogResult.OK; // đóng form, quay về Đăng nhập
            }
            catch (ApiException ex)
            {
                string errorMessage = ex.Code switch
                {
                    "USERNAME_EXISTS" => "Tên tài khoản đã tồn tại.",
                    "EMAIL_EXISTS" => "Email đã được sử dụng.",
                    "INVALID_USERNAME" or "INVALID_EMAIL" or "INVALID_PASSWORD" => ex.Message,
                    "CANNOT_CONNECT" => "Không kết nối được WebService tại http://127.0.0.1:5000.",
                    "TIMEOUT" => "WebService không phản hồi.",
                    _ => ex.Message
                };

                var lbLoi = ex.Code switch
                {
                    "USERNAME_EXISTS" or "INVALID_USERNAME" => lb_LoiTaiKhoan,
                    "EMAIL_EXISTS" or "INVALID_EMAIL" => lb_LoiEmail,
                    _ => lb_LoiMatKhau
                };
                lbLoi.Text = errorMessage;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Không thể đăng ký qua WebService.\n" + ex.Message,
                    "Zalu",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                btn_Register.Enabled = true;
            }
        }

        private void btn_ShowPassword_Click(object sender, EventArgs e) { } // xem TheNhap.GanNutHien

        private void txtbox_Username_TextChanged(object sender, EventArgs e)
        {
            txtbox_Username.MaxLength = 20;
        }

        private void txtbox_Email_TextChanged(object sender, EventArgs e)
        {

        }

        private void txtbox_Password_TextChanged(object sender, EventArgs e)
        {

        }
    }
}

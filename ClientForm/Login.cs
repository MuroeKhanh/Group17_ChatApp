using ChatappZalu;

namespace ClientForm
{
    public partial class Login : Form
    {
        private bool loginRequestPending = false;

        public Login()
        {
            InitializeComponent();

            this.FormBorderColor = AppColors.Border;
            XepGiaoDien();
        }

        private Label lb_LoiTaiKhoan = null!, lb_LoiMatKhau = null!;

        /// <summary>Xếp lại các control của Designer thành thẻ đăng nhập (xem TheNhap trong Ui.cs).</summary>
        private void XepGiaoDien()
        {
            var the = new TheNhap(this, Logintext, "Đăng nhập", "Dùng tài khoản ZaluChat của bạn.");
            TheNhap.DinhDangLink(lkb_ForgotPassword, "Quên mật khẩu?");
            lb_LoiTaiKhoan = the.ThemO(lb_UserName, "Tên tài khoản", txtb_Username);
            lb_LoiMatKhau = the.ThemO(lb_Password, "Mật khẩu", txtbox_Password, btn_ShowPassword, lkb_ForgotPassword);
            the.ThemNut(btn_Login, "Đăng nhập", chinh: true);

            // "Đăng ký" là việc phụ nên hiện dạng link, không to bằng nút Đăng nhập
            Controls.Remove(btn_Register);
            var lk = new LinkLabel();
            TheNhap.DinhDangLink(lk, "Đăng ký");
            lk.LinkClicked += (s, e) => btn_Register_Click(btn_Register, EventArgs.Empty);
            the.ThemDongCuoi(new Label(), "Chưa có tài khoản?", lk);
            the.KetThuc();
        }

        // Màu khi rê chuột do Ui.BoNut vẽ, các hàm dưới chỉ giữ lại vì Designer còn gắn sự kiện.
        private void btn_Login_MouseEnter(object sender, EventArgs e) { }
        private void btn_Login_MouseLeave(object sender, EventArgs e) { }
        private void btn_Register_MouseEnter(object sender, EventArgs e) { }
        private void btn_Register_MouseLeave(object sender, EventArgs e) { }

        private void btn_Register_Click(object sender, EventArgs e)
        {
            using var DangKy = new Register();
            if (DangKy.ShowDialog(this) != DialogResult.OK) return;
            // Vừa đăng ký xong: điền sẵn tên tài khoản, chỉ còn nhập mật khẩu
            txtb_Username.Text = DangKy.TaiKhoanVuaTao;
            txtbox_Password.Clear();
            txtbox_Password.Focus();
            ThongBao.Hien(this, "Đã tạo tài khoản. Hãy đăng nhập.");
        }

        private void lkb_ForgotPassword_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            var Quenmk = new ForgotPassword();
            Quenmk.ShowDialog();
        }



        private async void btn_Login_Click(object sender, EventArgs e)
        {
            string username = txtb_Username.Text.Trim();
            string password = txtbox_Password.Text;

            lb_LoiTaiKhoan.Text = string.IsNullOrWhiteSpace(username) ? "Nhập tên tài khoản." : "";
            lb_LoiMatKhau.Text = string.IsNullOrWhiteSpace(password) ? "Nhập mật khẩu." : "";
            if (lb_LoiTaiKhoan.Text.Length > 0) { txtb_Username.Focus(); return; }
            if (lb_LoiMatKhau.Text.Length > 0) { txtbox_Password.Focus(); return; }

            // Ký tự phân cách và xuống dòng không được nằm trong dữ liệu.
            if (username.Contains("|") ||
                password.Contains("|") ||
                username.Contains("\r") ||
                username.Contains("\n") ||
                password.Contains("\r") ||
                password.Contains("\n"))
            {
                lb_LoiTaiKhoan.Text = "Tài khoản và mật khẩu không được chứa ký tự |.";
                return;
            }

            if (loginRequestPending)
                return;

            loginRequestPending = true;
            btn_Login.Enabled = false;
            btn_Login.Text = "Đang đăng nhập...";

            try
            {
                await ApiClientManager.Api.LoginAsync(username, password);

                this.Hide();

                GiaoDien giaoDien = new GiaoDien();
                giaoDien.ShowDialog();

                this.Close();
            }
            catch (ApiException ex)
            {
                loginRequestPending = false;
                btn_Login.Enabled = true;
                btn_Login.Text = "Đăng nhập";

                string message = ex.Code switch
                {
                    "INVALID_CREDENTIALS" => "Tên đăng nhập hoặc mật khẩu không đúng!",
                    "CANNOT_CONNECT" => "Không kết nối được WebService tại http://127.0.0.1:5000.",
                    "TIMEOUT" => "WebService không phản hồi.",
                    _ => ex.Message
                };

                lb_LoiMatKhau.Text = message; // hiện ngay dưới ô mật khẩu
            }
            catch (Exception ex)
            {
                loginRequestPending = false;
                btn_Login.Enabled = true;
                btn_Login.Text = "Đăng nhập";

                MessageBox.Show(
                    "Không thể đăng nhập qua WebService.\n\n" +
                    ex.Message,
                    "Lỗi kết nối",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }


        private void lb_UserName_Click(object sender, EventArgs e)
        {

        }

        private void txtb_Username_TextChanged(object sender, EventArgs e)
        {

        }

        private void btn_ShowPassword_Click(object sender, EventArgs e) { } // xem TheNhap.GanNutHien
    }
}

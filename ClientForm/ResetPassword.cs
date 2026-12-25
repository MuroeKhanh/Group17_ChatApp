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
    public partial class ResetPassword : Form
    {
        private readonly string _email;
        private readonly string _code;
        public ResetPassword(string email, string code)
        {
            InitializeComponent();
            this.FormBorderColor = AppColors.Border;
            _email = email;
            _code = code;

            var the = new TheNhap(this, ChangePasswordText, "Đặt mật khẩu mới", "Ít nhất 8 ký tự, có chữ in hoa, chữ số và ký tự đặc biệt.");
            lb_LoiMatKhau = the.ThemO(lb_NewPassword, "Mật khẩu mới", txt_NewPassword, new Button());
            lb_LoiXacNhan = the.ThemO(lb_ComfirmNewPassword, "Nhập lại mật khẩu mới", txt_ComfirmNewPassword, new Button());
            the.ThemNut(btn_ConfirmNewPassword, "Đổi mật khẩu", chinh: true);
            the.KetThuc();
        }

        private readonly Label lb_LoiMatKhau, lb_LoiXacNhan;
        private async void btn_ConfirmNewPassword_Click(object sender, EventArgs e)
        {
            string password = txt_NewPassword.Text;
            if(string.IsNullOrWhiteSpace(password))
            {
                lb_LoiMatKhau.Text = "Nhập mật khẩu mới.";
                return;
            }
            if(password.Contains("|") || password.Contains("\r") || password.Contains("\n"))
            {
                lb_LoiMatKhau.Text = "Mật khẩu không được chứa ký tự |.";
                return;
            }
            if(password.Length < 8 || !password.Any(char.IsDigit) || !password.Any(char.IsUpper) || !password.Any(c => !char.IsLetterOrDigit(c)))
            {
                lb_LoiMatKhau.Text = "Mật khẩu chưa đủ các điều kiện ở trên.";
                return;
            }
            if(txt_ComfirmNewPassword.Text != password)
            {
                lb_LoiXacNhan.Text = "Hai mật khẩu không giống nhau.";
                return;
            }
            btn_ConfirmNewPassword.Enabled = false;
            try
            {
                await ApiClientManager.Api.ResetPasswordAsync(_email, _code, password);
                MessageBox.Show("Đặt lại mật khẩu thành công. Vui lòng đăng nhập lại.", "ZaluChat");
                DialogResult = DialogResult.OK;
            }
            catch (ApiException ex)
            {
                string errormessage = ex.Code switch
                {
                    "CANNOT_CONNECT" => "Không kết nối được WebService tại http://127.0.0.1:5000.",
                    "TIMEOUT" => "WebService không phản hồi.",
                    _ => ex.Message
                };
                lb_LoiXacNhan.Text = errormessage;
                btn_ConfirmNewPassword.Enabled = true;
            }
        }
    }
}

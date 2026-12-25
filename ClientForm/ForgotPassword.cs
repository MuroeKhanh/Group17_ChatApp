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
    public partial class ForgotPassword : Form
    {
        public ForgotPassword()
        {
            InitializeComponent();
            this.FormBorderColor = AppColors.Border;

            var the = new TheNhap(this, Emailtext, "Quên mật khẩu", "Nhập email đã đăng ký để nhận mã OTP gồm 6 chữ số.");
            lb_LoiEmail = the.ThemO(lb_Email, "Email", txt_Email);
            the.ThemNut(btn_SendOTP, "Gửi mã OTP", chinh: true);
            the.KetThuc();
        }

        private readonly Label lb_LoiEmail;

        private async void btn_SendOTP_Click(object sender, EventArgs e)
        {
            string email = txt_Email.Text.Trim();
            if (email.Length == 0)
            {
                lb_LoiEmail.Text = "Nhập email.";
                return;
            }

            btn_SendOTP.Enabled = false;
            try
            {
                await ApiClientManager.Api.ForgotPasswordAsync(txt_Email.Text);
                Hide();
                using var OTPForm = new VerityOTP(email);
                OTPForm.ShowDialog(this);
                Close();
            }
            catch(ApiException ex)
            {
                string errormessage = ex.Code switch
                {
                    "CANNOT_CONNECT" => "Không kết nối được WebService tại http://127.0.0.1:5000.",
                    "TIMEOUT" => "WebService không phản hồi.",
                    _ => ex.Message
                };
                lb_LoiEmail.Text = errormessage;
                btn_SendOTP.Enabled = true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Không thể gửi mã OTP qua WebService.\n" + ex.Message,
                    "Zalu",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                btn_SendOTP.Enabled = true;
            }
            finally
            {
                btn_SendOTP.Enabled = true;
            }
        }
    }
}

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
    public partial class VerityOTP : Form
    {
        private readonly string _email;
        private int _cooldown;
        private readonly Label lb_LoiOTP;
        public VerityOTP(string email)
        {
            InitializeComponent();
            this.FormBorderColor = AppColors.Border;
            _email = email;

            Controls.Remove(lb_Info);
            var the = new TheNhap(this, OTPtext, "Nhập mã OTP", $"Mã 6 chữ số đã được gửi đến {_email}. Mã có hiệu lực 10 phút.");
            lb_LoiOTP = the.ThemO(lb_OTP, "Mã OTP", txt_OTP);
            txt_OTP.MaxLength = 6;
            the.ThemNut(btn_ConfirmOTP, "Xác nhận", chinh: true, cachDuoi: 10);
            the.ThemNut(btn_ReSendOTP, "Gửi lại mã", chinh: false);
            the.KetThuc();
            txt_OTP.KeyPress += (s, e) =>
            {
                if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                {
                    e.Handled = true;
                }
            };
            Startcooldown();
        }
        private void Startcooldown()
        {
            _cooldown = 60;
            btn_ReSendOTP.Enabled = false;
            btn_ReSendOTP.Text = $"Gửi lại mã OTP ({_cooldown}s)";
            TimerReSend.Start();
        }


        private void TimerReSend_Tick(object sender, EventArgs e)
        {
            _cooldown--;
            if (_cooldown <= 0)
            {
                TimerReSend.Stop();
                btn_ReSendOTP.Enabled = true;
                btn_ReSendOTP.Text = "Gửi lại mã";
            }
            else
            {
                btn_ReSendOTP.Text = $"Gửi lại mã OTP ({_cooldown}s)";
            }
        }
        private async void btn_ReSendOTP_Click(object sender, EventArgs e)
        {
            try
            {
                await ApiClientManager.Api.ForgotPasswordAsync(_email);
            }
            catch (ApiException ex)
            {
                string errormessage = ex.Code switch
                {
                    "CANNOT_CONNECT" => "Không kết nối được WebService tại http://127.0.0.1:5000.",
                    "TIMEOUT" => "WebService không phản hồi.",
                    _ => ex.Message
                };
                lb_LoiOTP.Text = errormessage;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Không thể gửi mã OTP qua WebService.\n" + ex.Message,
                    "Zalu",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                Startcooldown();
            }
        }
        private async void btn_ConfirmOTP_Click(object sender, EventArgs e)
        {
            if(txt_OTP.Text.Length !=6)
            {
                lb_LoiOTP.Text = "Mã OTP phải có 6 chữ số.";
                return;
            }
            btn_ConfirmOTP.Enabled = false;
            try
            {
                await ApiClientManager.Api.VerifyResetCodeAsync(_email, txt_OTP.Text);
                Hide();
                using var ResetPasswordForm = new ResetPassword(_email, txt_OTP.Text);
                DialogResult = ResetPasswordForm.ShowDialog(this);
            }
            catch (ApiException ex)
            {
                string errormessage = ex.Code switch
                {
                    "INVALID_CODE" => "Mã OTP không hợp lệ.",
                    "TOO_MANY_ATTEMPTS" => "Bạn đã nhập sai mã OTP 5 lần. Vui lòng thử lại sau 10 phút.",
                    "CANNOT_CONNECT" => "Không kết nối được WebService tại http://127.0.0.1:5000.",
                    "TIMEOUT" => "WebService không phản hồi.",
                    _ => ex.Message
                };
                lb_LoiOTP.Text = errormessage;
                btn_ConfirmOTP.Enabled = true;
            }
            finally
            {
                btn_ConfirmOTP.Enabled = true;
            }
        }
    }
}

using System;
using System.Drawing;
using System.Windows.Forms;

namespace ClientForm
{
    // =====================================================================
    //  BỐ CỤC + KIỂU DÁNG của cửa sổ chính.
    //  Designer vẫn giữ nguyên tên control và sự kiện; file này chỉ đặt lại vị trí,
    //  kích thước, font, màu sau InitializeComponent(). Muốn chỉnh giao diện thì sửa ở đây.
    //  Mọi số đo là px ở 96 DPI, bọc trong Ui.S(...) để tự phóng theo màn hình.
    // =====================================================================
    public partial class GiaoDien
    {
        private const int RongCot = 760; // bề ngang tối đa của nội dung tab Bạn bè

        private void XepGiaoDien()
        {
            SuspendLayout();
            AutoScaleMode = AutoScaleMode.None; // từ đây tự phóng bằng Ui.S
            Text = "ZaluChat";
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(Ui.S(960), Ui.S(620));
            ClientSize = new Size(Ui.S(1180), Ui.S(740));

            XepMenu();
            XepDanhSachChat();
            XepKhungChat(pnl_HoiThoaiCaNhan, pnl_ChatHeaderUser, pic_Avatar, lb_TenUser, lb_TrangThaiOnline,
                flp_TinNhanCaNhan, pnl_NhapTinNhan, txt_NoiDung, btn_DinhKem, btn_Gui);
            XepKhungChat(pnl_HoiThoaiNhom, pnl_ChatHeaderNhom, pic_Nhom, lb_TenNhom, lb_TrangThaiOnlineNhom,
                flp_TinNhanNhom, pnl_NhapTinNhanNhom, txt_NoiDungNhom, btn_DinhKemNhom, btn_GuiNhom);

            lb_TrangThaiOnlineNhom.ForeColor = AppColors.TextSecondary; // số thành viên, không phải trạng thái online
            Ui.AvatarTron(pic_Nhom);
            pic_Nhom.BackColor = MauAvatar("Nhóm chat tổng");
            pic_Nhom.Controls.Add(new Label
            {
                Text = VietTat("Nhóm chat tổng"), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter,
                Font = Ui.ChuDam(10F), ForeColor = Color.White, BackColor = Color.Transparent
            });

            XepBanBe();
            XepCaiDat();
            XepBaoMat();
            ResumeLayout(true);
        }

        // ================================================================ MENU TRÁI

        private void XepMenu()
        {
            Ui.KeVien(pnl_Menu, DockStyle.Right);
            pnl_Menu.Width = Ui.S(88);

            var logo = new PanelBo { BackColor = AppColors.Primary, Bounds = new Rectangle(Ui.S(22), Ui.S(16), Ui.S(44), Ui.S(44)) };
            logo.Controls.Add(new Label
            {
                Text = "Z", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter,
                Font = Ui.ChuDam(16F), ForeColor = Color.White, BackColor = Color.Transparent
            });
            pnl_Menu.Controls.Add(logo);

            var nut = new (Button Nut, string Chu, BieuTuong Icon)[]
            {
                (btn_Chat, "Tin nhắn", BieuTuong.TinNhan),
                (btn_Friend, "Bạn bè", BieuTuong.BanBe),
                (btn_Setting, "Cài đặt", BieuTuong.CaiDat),
                (btn_LogOut, "Đăng xuất", BieuTuong.DangXuat)
            };
            for (int i = 0; i < nut.Length; i++)
            {
                var (b, chu, icon) = nut[i];
                b.Text = chu;
                b.Font = Ui.ChuDam(8.5F);
                b.Dock = DockStyle.None;
                b.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                b.Bounds = new Rectangle(Ui.S(7), Ui.S(76 + 68 * i), Ui.S(73), Ui.S(62));
                b.TabIndex = i;
                Ui.BoNut(b, AppColors.Surface, AppColors.TextSecondary, AppColors.Background, icon: icon, iconTren: true,
                    soDem: b == btn_Friend ? () => loiMoiDaNhan.Count : null);
            }
            Ui.KhiDoiCo(pnl_Menu, () => btn_LogOut.Top = pnl_Menu.Height - btn_LogOut.Height - Ui.S(12));
        }

        // ================================================================ DANH SÁCH TRÒ CHUYỆN

        private void XepDanhSachChat()
        {
            int le = Ui.S(16);
            Ui.KeVien(pnl_List, DockStyle.Right);
            pnl_List.Padding = new Padding(0, 0, 1, 0); // chừa chỗ cho đường kẻ
            pnl_List.Width = Ui.S(324);

            pnl_TieuDe.BorderStyle = BorderStyle.None;
            pnl_TieuDe.Height = Ui.S(70);
            lb_TieuDe.Text = "Trò chuyện";
            lb_TieuDe.Font = Ui.ChuDam(16F);
            lb_TieuDe.ForeColor = AppColors.TextPrimary;
            lb_TieuDe.Location = new Point(le - Ui.S(4), (pnl_TieuDe.Height - lb_TieuDe.PreferredHeight) / 2);

            // "Tạo nhóm" lên cùng hàng với tiêu đề
            pnl_TimKiem.Controls.Remove(btn_TaoNhom);
            pnl_TieuDe.Controls.Add(btn_TaoNhom);
            btn_TaoNhom.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            btn_TaoNhom.Text = "Tạo nhóm";
            btn_TaoNhom.Font = Ui.ChuDam(9.5F);
            btn_TaoNhom.Size = new Size(Ui.S(100), Ui.S(40));
            Ui.NutChinh(btn_TaoNhom);
            Ui.KhiDoiCo(pnl_TieuDe, () => btn_TaoNhom.Location = new Point(pnl_TieuDe.Width - btn_TaoNhom.Width - le, (pnl_TieuDe.Height - btn_TaoNhom.Height) / 2));

            btn_Nhom.Visible = false; // Nhóm chat tổng đã có sẵn trong danh sách bên dưới

            pnl_TimKiem.BorderStyle = BorderStyle.None;
            pnl_TimKiem.Height = Ui.S(56);
            txt_TimKiem.Font = Ui.Chu(10.5F);
            txt_TimKiem.PlaceholderText = "Tìm cuộc trò chuyện";
            txt_TimKiem.AccessibleName = "Tìm cuộc trò chuyện";
            var khung = Ui.BocO(txt_TimKiem, pnl_TimKiem, AppColors.Surface);
            Ui.KhiDoiCo(pnl_TimKiem, () => khung.Bounds = new Rectangle(le, 0, pnl_TimKiem.Width - 2 * le, Ui.S(42)));

            flp_DanhSachChat.Padding = new Padding(Ui.S(8), 0, 0, Ui.S(8));
        }

        // ================================================================ KHUNG CHAT (riêng + tổng dùng chung)

        private void XepKhungChat(Panel khung, Panel dau, PictureBox avatar, Label ten, Label trangThai,
            FlowLayoutPanel tinNhan, Panel nhap, TextBox o, Button dinhKem, Button gui)
        {
            khung.BorderStyle = BorderStyle.None;

            Ui.KeVien(dau, DockStyle.Bottom);
            dau.Height = Ui.S(70);
            avatar.Bounds = new Rectangle(Ui.S(20), Ui.S(13), Ui.S(44), Ui.S(44));
            ten.Font = Ui.ChuDam(13F);
            ten.ForeColor = AppColors.TextPrimary;
            ten.UseMnemonic = false;
            ten.AutoSize = false;
            ten.AutoEllipsis = true;
            ten.Location = new Point(Ui.S(74), Ui.S(10));
            Ui.KhiDoiCo(dau, () => ten.Size = new Size(Math.Max(Ui.S(80), dau.Width - Ui.S(150)), Ui.S(28)));
            trangThai.Font = Ui.Chu(9F);
            trangThai.Location = new Point(Ui.S(75), Ui.S(39));

            tinNhan.BackColor = AppColors.Background;
            tinNhan.Padding = new Padding(Ui.S(22), Ui.S(8), Ui.S(4), Ui.S(14));

            Ui.KeVien(nhap, DockStyle.Top);
            Ui.NutIcon(dinhKem, BieuTuong.KepGiay, "Đính kèm ảnh hoặc tệp");
            gui.Text = "";
            gui.AccessibleName = "Gửi";
            Ui.BoNut(gui, AppColors.Primary, Color.White, AppColors.PrimaryHover, icon: BieuTuong.Gui);
            dinhKem.Anchor = gui.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            o.Font = Ui.Chu(10.5F);
            o.PlaceholderText = "Nhập tin nhắn";
            o.AccessibleName = "Nội dung tin nhắn";
            o.MaxLength = 2000;
            var khungO = Ui.BocO(o, nhap, AppColors.InputSurface);
            var goiY = new Label { Text = "Enter để gửi, Shift+Enter để xuống dòng", Font = Ui.Chu(8.5F), ForeColor = AppColors.TextSecondary, AutoSize = true };
            nhap.Controls.Add(goiY);
            o.TabIndex = khungO.TabIndex = 0;
            gui.TabIndex = 1;
            dinhKem.TabIndex = 2;

            void xep()
            {
                // Ô nhập cao dần theo số dòng, tối đa 5 dòng
                int soDong = o.TextLength == 0 ? 1 : Math.Min(5, o.GetLineFromCharIndex(o.TextLength) + 1);
                int caoO = Ui.S(46) + (soDong - 1) * o.Font.Height, co = Ui.S(46);
                int cao = Ui.S(12) + caoO + Ui.S(30);
                if (nhap.Height != cao) nhap.Height = cao;
                int yNut = Ui.S(12) + caoO - co;
                dinhKem.Bounds = new Rectangle(Ui.S(14), yNut, co, co);
                gui.Bounds = new Rectangle(nhap.Width - Ui.S(18) - Ui.S(52), yNut, Ui.S(52), co);
                khungO.Bounds = new Rectangle(Ui.S(68), Ui.S(12), gui.Left - Ui.S(10) - Ui.S(68), caoO);
                goiY.Location = new Point(Ui.S(66), Ui.S(12) + caoO + Ui.S(5));
            }
            Ui.KhiDoiCo(nhap, xep);
            o.TextChanged += (_, _) => xep();
        }

        // ================================================================ BẠN BÈ

        /// <summary>Lề trái để nội dung rộng tối đa RongCot nằm giữa.</summary>
        private static int LeGiua(int rong) => Math.Max(Ui.S(24), (rong - Ui.S(RongCot)) / 2);

        private void XepBanBe()
        {
            pnl_Friend.BackColor = AppColors.Background;
            foreach (var p in new[] { pnl_FriendHeader, pnl_DanhSachBan, pnl_LoiMoiKetBan, pnl_TimKiemBan })
            {
                p.BorderStyle = BorderStyle.None;
                p.BackColor = AppColors.Background;
            }

            pnl_FriendHeader.Height = Ui.S(140);
            lb_TieuDeBanBe.Text = "Bạn bè";
            lb_TieuDeBanBe.Font = Ui.ChuDam(20F);
            lb_TieuDeBanBe.ForeColor = AppColors.TextPrimary;
            btn_ThemBanBe.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            btn_ThemBanBe.Text = "Thêm bạn";
            btn_ThemBanBe.Font = Ui.ChuDam(10F);
            btn_ThemBanBe.Size = new Size(Ui.S(112), Ui.S(42));
            Ui.NutChinh(btn_ThemBanBe);
            btn_DanhSachBan.Text = "Danh sách";
            btn_LoiMoiKetBan.Text = "Lời mời";
            foreach (var b in new[] { btn_DanhSachBan, btn_LoiMoiKetBan })
            {
                b.Font = Ui.ChuDam(10F);
                b.Size = new Size(Ui.S(116), Ui.S(38));
                Ui.BoNut(b, AppColors.Surface, AppColors.TextSecondary, AppColors.Border);
            }
            Ui.KhiDoiCo(pnl_FriendHeader, () =>
            {
                int le = LeGiua(pnl_FriendHeader.Width), phai = pnl_FriendHeader.Width - le;
                lb_TieuDeBanBe.Location = new Point(le - Ui.S(5), Ui.S(24));
                btn_ThemBanBe.Location = new Point(phai - btn_ThemBanBe.Width, Ui.S(24));
                btn_DanhSachBan.Location = new Point(le, Ui.S(86));
                btn_LoiMoiKetBan.Location = new Point(btn_DanhSachBan.Right + Ui.S(8), Ui.S(86));
            });

            pnl_TimKiemBan.Height = Ui.S(56);
            txt_TimKiemBan.Font = Ui.Chu(11F);
            txt_TimKiemBan.AccessibleName = "Tìm bạn bè";
            var khung = Ui.BocO(txt_TimKiemBan, pnl_TimKiemBan);
            Ui.KhiDoiCo(pnl_TimKiemBan, () =>
            {
                int le = LeGiua(pnl_TimKiemBan.Width);
                khung.Bounds = new Rectangle(le, Ui.S(4), pnl_TimKiemBan.Width - 2 * le, Ui.S(46));
            });

            foreach (var flp in new[] { flp_DanhSachban, flp_LoiMoiKetBan })
                Ui.KhiDoiCo(flp, () =>
                {
                    int le = LeGiua(flp.Width);
                    flp.Padding = new Padding(le, 0, le - SystemInformation.VerticalScrollBarWidth, Ui.S(20));
                });
            // Đổi kích thước cửa sổ thì vẽ lại danh sách cho vừa bề ngang mới
            flp_DanhSachban.SizeChanged += (_, _) => { if (pnl_Friend.Visible && !showingSearchResults && friends.Count > 0) VeDanhSachBanBe(); };
        }

        // ================================================================ CÀI ĐẶT

        private Label NhanO(Label lb, string chu)
        {
            lb.Text = chu;
            lb.AutoSize = true;
            lb.Font = Ui.ChuDam(10F);
            lb.ForeColor = AppColors.TextPrimary;
            return lb;
        }

        /// <summary>Thẻ trắng nằm giữa trang cài đặt, tự co theo bề ngang.</summary>
        private static PanelBo TaoThe(Panel trang, int y, int cao)
        {
            var the = new PanelBo { BackColor = AppColors.Surface, MauVien = AppColors.Border, BanKinh = 16, Height = Ui.S(cao) };
            trang.Controls.Add(the);
            Ui.KhiDoiCo(trang, () =>
            {
                int rong = Math.Min(Ui.S(620), trang.Width - Ui.S(48) - SystemInformation.VerticalScrollBarWidth);
                the.Width = rong;
                the.Location = new Point((trang.Width - rong) / 2, Ui.S(y) + trang.AutoScrollPosition.Y);
            });
            return the;
        }

        private static void Chuyen(Control c, Control cha, int x, int y)
        {
            c.Parent?.Controls.Remove(c);
            c.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            c.Location = new Point(Ui.S(x), Ui.S(y));
            cha.Controls.Add(c);
        }

        /// <summary>Nhãn + ô nhập trải hết bề ngang thẻ.</summary>
        private void DongNhap(PanelBo the, Label nhan, string chu, TextBoxBase o, int y, int cao = 46, Color? nen = null)
        {
            Chuyen(NhanO(nhan, chu), the, 25, y);
            o.Font = Ui.Chu(10.5F);
            o.AccessibleName = chu;
            var khung = Ui.BocO(o, the, nen);
            Ui.KhiDoiCo(the, () => khung.Bounds = new Rectangle(Ui.S(28), Ui.S(y + 26), the.Width - Ui.S(56), Ui.S(cao)));
        }

        private void DongMatKhau(PanelBo the, Label nhan, string chu, TextBox o, int y)
        {
            DongNhap(the, nhan, chu, o, y);
            o.UseSystemPasswordChar = true; // trước đây mật khẩu hiện rõ khi gõ
        }

        private static void NutLuu(Button b, Control the, string chu, int y, int rong)
        {
            Chuyen(b, the, 28, y);
            b.Text = chu;
            b.Font = Ui.ChuDam(10F);
            b.Size = new Size(Ui.S(rong), Ui.S(44));
            Ui.NutChinh(b);
        }

        private void XepCaiDat()
        {
            // Cột danh mục bên trái
            Ui.KeVien(pnl_DanhMucCaiDat, DockStyle.Right);
            pnl_DanhMucCaiDat.Width = Ui.S(200);
            lb_MenuCaiDat.Text = "Cài đặt";
            lb_MenuCaiDat.Font = Ui.ChuDam(16F);
            lb_MenuCaiDat.ForeColor = AppColors.TextPrimary;
            lb_MenuCaiDat.Location = new Point(Ui.S(14), Ui.S(20));
            btn_TaiKhoan.Text = "Tài khoản";
            btn_BaoMat.Text = "Bảo mật";
            int y = 72;
            foreach (var b in new[] { btn_TaiKhoan, btn_BaoMat })
            {
                b.Font = Ui.ChuDam(10F);
                b.Bounds = new Rectangle(Ui.S(12), Ui.S(y), Ui.S(175), Ui.S(44));
                Ui.BoNut(b, AppColors.Surface, AppColors.TextSecondary, AppColors.Background);
                y += 50;
            }

            // Trang Tài khoản: 1 thẻ gồm avatar + 3 ô
            pnl_TaiKhoan.BorderStyle = BorderStyle.None;
            pnl_TaiKhoan.BackColor = AppColors.Background;
            pnl_TaiKhoan.AutoScroll = true;
            foreach (var c in new Control[] { lb_TieuDeTaiKhoan, lb_ThongTinCaNhan, lb_Info, txt_Info })
                c.Visible = false; // trùng với phần bên dưới

            var the = TaoThe(pnl_TaiKhoan, 28, 526);
            Chuyen(Avatar, the, 28, 28);
            Avatar.Size = new Size(Ui.S(76), Ui.S(76));
            Avatar.Cursor = Cursors.Hand;
            Ui.AvatarTron(Avatar);
            Chuyen(ln_DisplayUsername, the, 118, 26);
            ln_DisplayUsername.Font = Ui.ChuDam(15F);
            ln_DisplayUsername.ForeColor = AppColors.TextPrimary;
            Chuyen(lb_Username, the, 119, 56);
            Chuyen(ln_UserEmail, the, 119, 78);
            foreach (var lb in new[] { ln_DisplayUsername, lb_Username, ln_UserEmail })
            {
                lb.Text = "";
                lb.UseMnemonic = false;
            }
            lb_Username.Font = ln_UserEmail.Font = Ui.Chu(10F);
            lb_Username.ForeColor = ln_UserEmail.ForeColor = AppColors.TextSecondary;

            var doiAnh = new Button { Text = "Đổi ảnh", Font = Ui.ChuDam(10F), Size = new Size(Ui.S(96), Ui.S(40)) };
            Ui.NutPhu(doiAnh);
            doiAnh.Click += Avatar_Click;
            the.Controls.Add(doiAnh);
            Ui.KhiDoiCo(the, () => doiAnh.Location = new Point(the.Width - doiAnh.Width - Ui.S(28), Ui.S(46)));

            DongNhap(the, lb_EditDisplayUser, "Tên hiển thị", txt_EditDisplayUser, 126);
            DongNhap(the, lb_EditUser, "Tên đăng nhập (không đổi được)", txt_EditUser, 210, nen: AppColors.Background);
            DongNhap(the, lb_EditInfo, "Giới thiệu", txt_EditInfo, 294, 110);
            NutLuu(btn_LuuInfo, the, "Lưu thay đổi", 454, 132);
        }

        private void XepBaoMat()
        {
            pnl_BaoMat.BorderStyle = BorderStyle.None;
            pnl_BaoMat.BackColor = AppColors.Background;
            pnl_BaoMat.AutoScroll = true;
            lb_BaoMat.Visible = false;

            void tieuDe(Label lb, string chu, Control the)
            {
                lb.Text = chu;
                lb.Font = Ui.ChuDam(13F);
                lb.ForeColor = AppColors.TextPrimary;
                Chuyen(lb, the, 24, 20);
            }

            var theMatKhau = TaoThe(pnl_BaoMat, 28, 392);
            tieuDe(lb_EditMatKhau, "Đổi mật khẩu", theMatKhau);
            DongMatKhau(theMatKhau, lb_MatKhauCu, "Mật khẩu hiện tại", txt_MatKhauCu, 62);
            DongMatKhau(theMatKhau, lb_MatKhauMoi, "Mật khẩu mới", txt_MatKhauMoi, 146);
            DongMatKhau(theMatKhau, lb_XacNhanMatKhau, "Nhập lại mật khẩu mới", txt_XacNhanMatKhau, 230);
            NutLuu(btn_DoiMatKhau, theMatKhau, "Đổi mật khẩu", 322, 138);

            var theEmail = TaoThe(pnl_BaoMat, 440, 306);
            tieuDe(lb_EditEmail, "Đổi email", theEmail);
            DongNhap(theEmail, lb_EmailMoi, "Email mới", txt_EmailMoi, 62);
            DongMatKhau(theEmail, lb_XacNhanMatKhauDoiEmail, "Mật khẩu hiện tại", txt_XacNhanMatKhauDoiEmail, 146);
            NutLuu(btn_DoiEmail, theEmail, "Đổi email", 238, 112);

            var thePhien = TaoThe(pnl_BaoMat, 766, 96);
            tieuDe(lb_PhienDangNhap, "Phiên đăng nhập", thePhien);
            TheNhap.DinhDangLink(lk_MoPhienDangNhap, "Xem các thiết bị đang đăng nhập");
            Chuyen(lk_MoPhienDangNhap, thePhien, 25, 52);

            // Chừa khoảng trống dưới thẻ cuối khi cuộn
            var dem = new Panel { Size = new Size(1, Ui.S(28)), Top = Ui.S(862), BackColor = AppColors.Background };
            pnl_BaoMat.Controls.Add(dem);
        }
    }
}

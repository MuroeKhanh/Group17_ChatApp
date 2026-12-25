using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace ClientForm
{
    // =====================================================================
    //  BỘ VẼ GIAO DIỆN DÙNG CHUNG
    //    - Ui          : tỉ lệ màn hình, font, nút bo góc, ô nhập bo góc, avatar tròn, icon
    //    - PanelBo     : Panel bo góc (nền = BackColor, có thể có viền)
    //    - ThongBao    : thông báo ngắn tự ẩn (thay MessageBox khi thành công)
    //    - HopThoai    : hộp xác nhận trước khi xoá / rời nhóm
    //    - TheNhap     : khung thẻ giữa màn hình cho Đăng nhập, Đăng ký, Quên mật khẩu...
    //  Các hàm này gắn thêm vào control có sẵn trong Designer nên không phải đổi kiểu control.
    // =====================================================================

    internal enum BieuTuong { Khong, TinNhan, BanBe, CaiDat, DangXuat, KepGiay, Gui, Thung, BaCham }

    internal static class Ui
    {
        private static readonly float tiLe = LayTiLe();
        private static readonly Dictionary<(float, FontStyle), Font> fonts = new();

        private static float LayTiLe()
        {
            using var g = Graphics.FromHwnd(IntPtr.Zero);
            return g.DpiX / 96F;
        }

        /// <summary>Đổi px thiết kế (96 DPI) sang px thật, để giao diện không bị nhỏ/lệch khi Windows phóng 125%, 150%.</summary>
        public static int S(int px) => (int)Math.Round(px * tiLe);

        /// <summary>Font Segoe UI dùng chung (không Dispose).</summary>
        public static Font Chu(float co, FontStyle kieu = FontStyle.Regular)
        {
            if (!fonts.TryGetValue((co, kieu), out var font))
                fonts[(co, kieu)] = font = new Font("Segoe UI", co, kieu);
            return font;
        }

        public static Font ChuDam(float co) => Chu(co, FontStyle.Bold);

        public static GraphicsPath KhungBo(RectangleF r, float banKinh)
        {
            var path = new GraphicsPath();
            float d = Math.Min(banKinh * 2, Math.Min(r.Width, r.Height));
            if (d <= 0) { path.AddRectangle(r); return path; }
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        /// <summary>Màu nền thật phía sau control (bỏ qua các control cha trong suốt), dùng để tô 4 góc bo.</summary>
        public static Color NenCha(Control c)
        {
            for (Control? p = c.Parent; p != null; p = p.Parent)
                if (p.BackColor.A == 255) return p.BackColor;
            return AppColors.Background;
        }

        public static Color Tron(Color a, Color b, float phanB) => Color.FromArgb(
            (int)(a.R + (b.R - a.R) * phanB), (int)(a.G + (b.G - a.G) * phanB), (int)(a.B + (b.B - a.B) * phanB));

        /// <summary>Chạy ngay một lần rồi chạy lại mỗi khi control đổi kích thước.</summary>
        public static void KhiDoiCo(Control c, Action sapXep)
        {
            sapXep();
            c.SizeChanged += (_, _) => sapXep();
        }

        /// <summary>Báo khi chuột vào / rời cả vùng control (tính luôn các control con).</summary>
        public static void GanHover(Control goc, Action<bool> doi)
        {
            void gan(Control c)
            {
                c.MouseEnter += (_, _) => doi(true);
                c.MouseLeave += (_, _) =>
                {
                    if (goc.IsDisposed) return;
                    doi(goc.ClientRectangle.Contains(goc.PointToClient(Control.MousePosition)));
                };
                foreach (Control con in c.Controls) gan(con);
            }
            gan(goc);
        }

        // ================================================================ NÚT

        /// <summary>
        /// Vẽ nút bo góc. Màu nền lấy từ BackColor, màu chữ lấy từ ForeColor nên code cũ đổi 2 màu này vẫn chạy đúng.
        /// </summary>
        public static void BoNut(Button nut, Color nen, Color chu, Color? khiRe = null, Color? vien = null, int banKinh = 10,
            BieuTuong icon = BieuTuong.Khong, bool iconTren = false, Func<int>? soDem = null)
        {
            nut.FlatStyle = FlatStyle.Flat;
            nut.FlatAppearance.BorderSize = 0;
            nut.UseVisualStyleBackColor = false;
            nut.Image = null;
            nut.BackColor = nen;
            nut.ForeColor = chu;
            nut.Cursor = Cursors.Hand;
            if (nut.AccessibleName == null && nut.Text.Length > 0) nut.AccessibleName = nut.Text;

            bool re = false, focusBangChuot = false;
            nut.MouseEnter += (_, _) => { re = true; nut.Invalidate(); };
            nut.MouseLeave += (_, _) => { re = false; nut.Invalidate(); };
            nut.MouseDown += (_, _) => focusBangChuot = true;
            nut.LostFocus += (_, _) => { focusBangChuot = false; nut.Invalidate(); };
            nut.Paint += (_, e) =>
            {
                Color nenCha = NenCha(nut);
                Color mauNen = nut.BackColor.A < 255 ? nenCha : nut.BackColor;
                Color mauChu = nut.ForeColor;
                if (!nut.Enabled)
                {
                    mauNen = Tron(mauNen, nenCha, 0.5F);
                    mauChu = Tron(mauChu, mauNen, 0.35F);
                }
                else if (re && khiRe != null && nut.BackColor.ToArgb() == nen.ToArgb())
                    mauNen = khiRe.Value;

                var g = e.Graphics;
                g.Clear(nenCha);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var r = new RectangleF(0.5F, 0.5F, nut.Width - 1.5F, nut.Height - 1.5F);
                using (var path = KhungBo(r, S(banKinh)))
                {
                    using var brush = new SolidBrush(mauNen);
                    g.FillPath(brush, path);
                    if (vien != null) { using var pen = new Pen(vien.Value); g.DrawPath(pen, path); }
                    if (nut.Focused && !focusBangChuot)
                    {
                        // Viền báo focus khi dùng phím Tab
                        using var pen = new Pen(Tron(mauChu, mauNen, 0.25F), S(2));
                        var trong = RectangleF.Inflate(r, -S(3), -S(3));
                        using var pathTrong = KhungBo(trong, Math.Max(1, S(banKinh - 3)));
                        g.DrawPath(pen, pathTrong);
                    }
                }

                const TextFormatFlags giua = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                    TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
                if (icon == BieuTuong.Khong)
                    TextRenderer.DrawText(g, nut.Text, nut.Font, nut.ClientRectangle, mauChu, giua | TextFormatFlags.EndEllipsis);
                else
                {
                    int co = S(22);
                    int y = iconTren ? S(9) : (nut.Height - co) / 2;
                    var vung = new RectangleF((nut.Width - co) / 2F, y, co, co);
                    VeIcon(g, icon, vung, mauChu);
                    if (iconTren)
                        TextRenderer.DrawText(g, nut.Text, nut.Font, new Rectangle(0, S(34), nut.Width, S(20)), mauChu, giua);

                    int dem = soDem?.Invoke() ?? 0;
                    if (dem > 0)
                    {
                        string so = dem > 99 ? "99+" : dem.ToString();
                        var o = new RectangleF(nut.Width / 2F + S(4), S(4), S(so.Length > 1 ? 24 : 18), S(18));
                        using var path = KhungBo(o, S(9));
                        using var brush = new SolidBrush(AppColors.Danger);
                        g.FillPath(brush, path);
                        TextRenderer.DrawText(g, so, ChuDam(8F), Rectangle.Round(o), Color.White, giua);
                    }
                }
            };
        }

        public static void NutChinh(Button nut) => BoNut(nut, AppColors.Primary, Color.White, AppColors.PrimaryHover);
        public static void NutPhu(Button nut) => BoNut(nut, AppColors.Surface, AppColors.TextPrimary, AppColors.Background, AppColors.InputBorder);
        public static void NutXoa(Button nut) => BoNut(nut, AppColors.Danger, Color.White, AppColors.DangerText);
        public static void NutChu(Button nut, Color chu) => BoNut(nut, AppColors.Surface, chu, AppColors.Background);
        public static void NutIcon(Button nut, BieuTuong icon, string moTa)
        {
            nut.Text = "";
            nut.AccessibleName = moTa;
            BoNut(nut, AppColors.Surface, AppColors.TextSecondary, AppColors.Background, icon: icon);
        }

        // ================================================================ Ô NHẬP

        /// <summary>Đặt ô nhập vào một khung bo góc (giữ nguyên biến TextBox, chỉ đổi control cha). Trả về khung để đặt vị trí.</summary>
        public static PanelBo BocO(TextBoxBase o, Control cha, Color? nen = null, int chuaBenPhai = 0)
        {
            var khung = new PanelBo
            {
                BackColor = nen ?? AppColors.Surface,
                MauVien = AppColors.InputBorder,
                BanKinh = 10,
                Cursor = Cursors.IBeam
            };
            o.Parent?.Controls.Remove(o);
            o.BorderStyle = BorderStyle.None;
            o.BackColor = khung.BackColor;
            o.ForeColor = AppColors.TextPrimary;
            o.Dock = DockStyle.None;
            o.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            khung.Controls.Add(o);
            cha.Controls.Add(khung);

            KhiDoiCo(khung, () =>
            {
                int le = S(14);
                o.Width = Math.Max(10, khung.Width - 2 * le - chuaBenPhai);
                if (o.Multiline)
                {
                    o.Location = new Point(le, S(11));
                    o.Height = Math.Max(10, khung.Height - S(20));
                }
                else
                    o.Location = new Point(le, (khung.Height - o.Height) / 2);
            });
            khung.Click += (_, _) => o.Focus();
            o.GotFocus += (_, _) => { khung.MauVien = AppColors.Primary; khung.DoDayVien = 2; khung.Invalidate(); };
            o.LostFocus += (_, _) => { khung.MauVien = AppColors.InputBorder; khung.DoDayVien = 1; khung.Invalidate(); };
            return khung;
        }

        // ================================================================ AVATAR

        /// <summary>Vẽ PictureBox thành hình tròn mịn: có ảnh thì vẽ ảnh, chưa có thì tô BackColor. Có thể kèm chấm Online.</summary>
        public static void AvatarTron(PictureBox pic, Func<bool>? online = null)
        {
            pic.Region = null;
            pic.BorderStyle = BorderStyle.None;
            pic.Paint += (_, e) =>
            {
                var g = e.Graphics;
                Color nenCha = NenCha(pic);
                g.Clear(nenCha);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                var r = new RectangleF(0.5F, 0.5F, pic.Width - 1.5F, pic.Height - 1.5F);
                Image? anh = pic.Image;
                bool daVe = false;
                if (anh != null)
                {
                    try
                    {
                        using var brush = new TextureBrush(anh, WrapMode.Clamp);
                        float k = Math.Max(pic.Width / (float)anh.Width, pic.Height / (float)anh.Height);
                        brush.TranslateTransform((pic.Width - anh.Width * k) / 2, (pic.Height - anh.Height * k) / 2);
                        brush.ScaleTransform(k, k);
                        g.FillEllipse(brush, r);
                        daVe = true;
                    }
                    catch (Exception ex) when (ex is ArgumentException or OutOfMemoryException) { } // ảnh đã bị giải phóng / không đọc được
                }
                if (!daVe) { using var brush = new SolidBrush(pic.BackColor); g.FillEllipse(brush, r); }

                if (online?.Invoke() == true)
                {
                    int d = S(14);
                    var o = new RectangleF(pic.Width - d - 0.5F, pic.Height - d - 0.5F, d - 1, d - 1);
                    using var vien = new SolidBrush(nenCha);
                    using var cham = new SolidBrush(AppColors.Online);
                    g.FillEllipse(vien, o);
                    g.FillEllipse(cham, RectangleF.Inflate(o, -S(2), -S(2)));
                }
            };
        }

        // ================================================================ ĐƯỜNG KẺ + ICON

        /// <summary>Kẻ 1 đường mảnh ở một cạnh của panel (thay cho BorderStyle.FixedSingle màu đen).</summary>
        public static void KeVien(Panel p, DockStyle canh)
        {
            p.BorderStyle = BorderStyle.None;
            p.Paint += (_, e) =>
            {
                using var pen = new Pen(AppColors.Border);
                int w = p.ClientSize.Width - 1, h = p.ClientSize.Height - 1;
                if (canh == DockStyle.Bottom) e.Graphics.DrawLine(pen, 0, h, w, h);
                else if (canh == DockStyle.Top) e.Graphics.DrawLine(pen, 0, 0, w, 0);
                else if (canh == DockStyle.Right) e.Graphics.DrawLine(pen, w, 0, w, h);
            };
            p.SizeChanged += (_, _) => p.Invalidate();
        }

        /// <summary>Icon nét mảnh, vẽ trên lưới 24x24.</summary>
        public static void VeIcon(Graphics g, BieuTuong icon, RectangleF o, Color mau)
        {
            var cu = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(o.X, o.Y);
            g.ScaleTransform(o.Width / 24F, o.Height / 24F);
            using var pen = new Pen(mau, 1.8F) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
            using var brush = new SolidBrush(mau);
            void net(params float[] p)
            {
                var d = new PointF[p.Length / 2];
                for (int i = 0; i < d.Length; i++) d[i] = new PointF(p[2 * i], p[2 * i + 1]);
                g.DrawLines(pen, d);
            }
            switch (icon)
            {
                case BieuTuong.TinNhan:
                    net(4, 5, 20, 5, 20, 16, 10, 16, 5, 20, 5, 16, 4, 16, 4, 5);
                    break;
                case BieuTuong.BanBe:
                    g.DrawEllipse(pen, 5.5F, 4, 7, 7);
                    g.DrawArc(pen, 2.5F, 13.5F, 13, 13, 180, 180);
                    g.DrawArc(pen, 12.5F, 4.2F, 6.6F, 6.6F, -80, 160);
                    g.DrawArc(pen, 11, 14, 10.5F, 12, -65, 65);
                    break;
                case BieuTuong.CaiDat:
                    net(4, 7, 12, 7); net(18, 7, 20, 7); g.DrawEllipse(pen, 12.6F, 4.6F, 4.8F, 4.8F);
                    net(4, 17, 6, 17); net(12, 17, 20, 17); g.DrawEllipse(pen, 6.6F, 14.6F, 4.8F, 4.8F);
                    break;
                case BieuTuong.DangXuat:
                    net(9, 4, 5, 4, 5, 20, 9, 20); net(15, 8, 19, 12, 15, 16); net(19, 12, 9, 12);
                    break;
                case BieuTuong.KepGiay:
                    g.TranslateTransform(12, 12); g.RotateTransform(40); g.TranslateTransform(-12, -12);
                    net(16, 8, 16, 16); g.DrawArc(pen, 7, 12, 9, 9, 0, 180); net(7, 16.5F, 7, 6.5F);
                    g.DrawArc(pen, 7, 3, 6, 6, 180, 180); net(13, 6, 13, 15.5F); g.DrawArc(pen, 10, 14, 3, 3, 0, 180); net(10, 15.5F, 10, 8);
                    break;
                case BieuTuong.Gui:
                    net(4, 12, 20, 4, 14, 20, 11, 14, 4, 12); net(11, 14, 20, 4);
                    break;
                case BieuTuong.Thung:
                    net(4, 7, 20, 7); net(9, 7, 9, 4, 15, 4, 15, 7); net(6, 7, 7, 20, 17, 20, 18, 7); net(10, 11, 10, 16); net(14, 11, 14, 16);
                    break;
                case BieuTuong.BaCham:
                    foreach (float x in new[] { 5F, 12F, 19F }) g.FillEllipse(brush, x - 1.9F, 10.1F, 3.8F, 3.8F);
                    break;
            }
            g.Restore(cu);
        }
    }

    /// <summary>Panel bo góc. Nền là BackColor nên các Label bên trong tự theo màu khi đổi.</summary>
    internal class PanelBo : Panel
    {
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public Color? MauVien { get; set; }
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public int DoDayVien { get; set; } = 1;
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public int BanKinh { get; set; } = 12;

        public PanelBo()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Ui.NenCha(this));
            var cu = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float lui = MauVien != null ? DoDayVien / 2F : 0;
            var r = new RectangleF(lui, lui, Width - 1 - 2 * lui, Height - 1 - 2 * lui);
            using var path = Ui.KhungBo(r, Ui.S(BanKinh));
            using var brush = new SolidBrush(BackColor);
            g.FillPath(brush, path);
            if (MauVien != null) { using var pen = new Pen(MauVien.Value, DoDayVien); g.DrawPath(pen, path); }
            g.SmoothingMode = cu;
        }
    }

    /// <summary>Thông báo ngắn ở cuối cửa sổ, tự ẩn sau 2,6 giây.</summary>
    internal static class ThongBao
    {
        public static void Hien(Form form, string noiDung)
        {
            if (form.IsDisposed) return;
            foreach (Control c in form.Controls.Find("pnl_ThongBao", false)) c.Dispose(); // chỉ giữ 1 thông báo

            Size chu = TextRenderer.MeasureText(noiDung, Ui.Chu(10F));
            var khung = new PanelBo
            {
                Name = "pnl_ThongBao",
                Anchor = AnchorStyles.Bottom,
                BackColor = AppColors.TextPrimary,
                BanKinh = 10,
                Size = new Size(chu.Width + Ui.S(36), Ui.S(44)),
                AccessibleRole = AccessibleRole.Alert,
                AccessibleName = noiDung
            };
            khung.Location = new Point((form.ClientSize.Width - khung.Width) / 2, form.ClientSize.Height - khung.Height - Ui.S(100));
            khung.Controls.Add(new Label
            {
                Text = noiDung, Font = Ui.Chu(10F), ForeColor = Color.White, Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter, UseMnemonic = false, BackColor = Color.Transparent
            });
            form.Controls.Add(khung);
            khung.BringToFront();

            var hen = new System.Windows.Forms.Timer { Interval = 2600 };
            hen.Tick += (_, _) => khung.Dispose();
            khung.Disposed += (_, _) => hen.Dispose();
            hen.Start();
        }
    }

    internal static class HopThoai
    {
        /// <summary>Hỏi lại trước một việc không hoàn tác được. Trả về true nếu người dùng đồng ý.</summary>
        public static bool XacNhan(IWin32Window? cha, string tieuDe, string noiDung, string nutDongY, string nutHuy = "Hủy", bool nguyHiem = true)
        {
            int rong = Ui.S(400), le = Ui.S(24);
            using var form = TaoForm(tieuDe, rong);
            var dam = new Label { Text = tieuDe, Font = Ui.ChuDam(13F), ForeColor = AppColors.TextPrimary, Location = new Point(le, le), UseMnemonic = false };
            var nhat = new Label { Text = noiDung, Font = Ui.Chu(10F), ForeColor = AppColors.TextSecondary, UseMnemonic = false };
            foreach (var lb in new[] { dam, nhat })
                lb.Size = new Size(rong - 2 * le + Ui.S(6), Ui.S(4) + TextRenderer.MeasureText(lb.Text, lb.Font,
                    new Size(rong - 2 * le, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height);
            form.Controls.Add(dam);
            form.Controls.Add(nhat);
            nhat.Location = new Point(le, dam.Bottom + Ui.S(4));
            HangNut(form, nhat.Bottom + Ui.S(18), nutDongY, nutHuy, nguyHiem);
            return form.ShowDialog(cha) == DialogResult.OK;
        }

        public static Form TaoForm(string tieuDe, int rong) => new()
        {
            Text = tieuDe, FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent,
            MinimizeBox = false, MaximizeBox = false, ShowInTaskbar = false, BackColor = AppColors.Surface,
            AutoScaleMode = AutoScaleMode.None, ClientSize = new Size(rong, Ui.S(160))
        };

        /// <summary>Đặt 2 nút ở góc phải dưới và chỉnh chiều cao form. Nút Hủy nhận Esc.</summary>
        public static Button HangNut(Form form, int y, string dongY, string huy, bool nguyHiem)
        {
            Button tao(string chu, DialogResult kq)
            {
                var b = new Button { Text = chu, Font = Ui.ChuDam(10F), DialogResult = kq };
                b.Size = new Size(Math.Max(Ui.S(84), TextRenderer.MeasureText(chu, b.Font).Width + Ui.S(28)), Ui.S(42));
                form.Controls.Add(b);
                return b;
            }
            var nutHuy = tao(huy, DialogResult.Cancel);
            var nutOk = tao(dongY, DialogResult.OK);
            Ui.NutPhu(nutHuy);
            if (nguyHiem) Ui.NutXoa(nutOk); else Ui.NutChinh(nutOk);
            nutOk.Location = new Point(form.ClientSize.Width - Ui.S(24) - nutOk.Width, y);
            nutHuy.Location = new Point(nutOk.Left - Ui.S(10) - nutHuy.Width, y);
            form.CancelButton = nutHuy;
            if (!nguyHiem) form.AcceptButton = nutOk; // việc xoá thì không nhận Enter, tránh bấm nhầm
            form.ClientSize = new Size(form.ClientSize.Width, y + nutOk.Height + Ui.S(20));
            return nutOk;
        }
    }

    /// <summary>Xếp các control có sẵn thành một thẻ trắng ở giữa: tiêu đề, các ô nhập, nút chính, dòng cuối.</summary>
    internal sealed class TheNhap
    {
        private const int RongForm = 520, RongThe = 440, Le = 36;
        private readonly Form form;
        private readonly PanelBo the;
        private int y;

        public int RongTrong => Ui.S(RongThe - 2 * Le);

        public TheNhap(Form form, Label tieuDe, string chuTieuDe, string moTa)
        {
            this.form = form;
            form.AutoScaleMode = AutoScaleMode.None;
            form.FormBorderStyle = FormBorderStyle.FixedSingle;
            form.MaximizeBox = false;
            form.StartPosition = form.Owner == null ? FormStartPosition.CenterScreen : FormStartPosition.CenterParent;
            form.BackColor = AppColors.Background;
            form.Text = chuTieuDe + " - ZaluChat";

            // Logo: chữ Z trên nền xanh + tên ứng dụng
            var ten = new Label { Text = "ZaluChat", Font = Ui.ChuDam(16F), ForeColor = AppColors.TextPrimary, AutoSize = true };
            int rongTen = TextRenderer.MeasureText(ten.Text, ten.Font).Width, coLogo = Ui.S(44);
            int x = (Ui.S(RongForm) - coLogo - Ui.S(10) - rongTen) / 2;
            var logo = new PanelBo { BackColor = AppColors.Primary, Bounds = new Rectangle(x, Ui.S(28), coLogo, coLogo) };
            logo.Controls.Add(new Label { Text = "Z", Font = Ui.ChuDam(16F), ForeColor = Color.White, BackColor = Color.Transparent, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter });
            ten.Location = new Point(x + coLogo + Ui.S(10), Ui.S(28) + (coLogo - ten.PreferredHeight) / 2);
            form.Controls.Add(logo);
            form.Controls.Add(ten);

            the = new PanelBo { BackColor = AppColors.Surface, MauVien = AppColors.Border, BanKinh = 20, Location = new Point(Ui.S((RongForm - RongThe) / 2), Ui.S(92)), Width = Ui.S(RongThe) };
            form.Controls.Add(the);

            y = Ui.S(30);
            tieuDe.Text = chuTieuDe;
            tieuDe.Font = Ui.ChuDam(20F);
            tieuDe.ForeColor = AppColors.TextPrimary;
            Them(tieuDe, tieuDe.PreferredHeight, 2);
            var phu = new Label { Text = moTa, Font = Ui.Chu(10F), ForeColor = AppColors.TextSecondary, UseMnemonic = false };
            Them(phu, phu.GetPreferredSize(new Size(RongTrong, 0)).Height, 16);
        }

        /// <summary>Đặt 1 control chiếm cả chiều ngang thẻ.</summary>
        public void Them(Control c, int cao, int cachDuoi)
        {
            c.Parent?.Controls.Remove(c);
            c.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            if (c is Label lb) lb.AutoSize = false;
            c.Bounds = new Rectangle(Ui.S(Le) - (c is Label ? Ui.S(3) : 0), y, RongTrong + (c is Label ? Ui.S(6) : 0), cao);
            the.Controls.Add(c);
            y += cao + Ui.S(cachDuoi);
        }

        /// <summary>Nhãn + ô nhập + chỗ hiện lỗi. Trả về Label lỗi. nutHien: nút Hiện/Ẩn mật khẩu nằm trong ô.</summary>
        public Label ThemO(Label nhan, string chuNhan, TextBox o, Button? nutHien = null, Control? gocPhai = null)
        {
            nhan.Text = chuNhan;
            nhan.Font = Ui.ChuDam(10F);
            nhan.ForeColor = AppColors.TextPrimary;
            int yNhan = y;
            Them(nhan, Ui.S(24), 2);
            if (gocPhai != null) // ví dụ "Quên mật khẩu?" nằm cùng hàng với nhãn
            {
                gocPhai.Parent?.Controls.Remove(gocPhai);
                gocPhai.Anchor = AnchorStyles.Top | AnchorStyles.Left;
                the.Controls.Add(gocPhai);
                gocPhai.Location = new Point(Ui.S(Le) + RongTrong - gocPhai.PreferredSize.Width, yNhan + Ui.S(2));
                gocPhai.BringToFront();
            }

            o.Font = Ui.Chu(11.5F);
            o.AccessibleName = chuNhan;
            var khung = Ui.BocO(o, the, chuaBenPhai: nutHien != null ? Ui.S(52) : 0);
            khung.Bounds = new Rectangle(Ui.S(Le), y, RongTrong, Ui.S(48));
            y += khung.Height;
            if (nutHien != null) GanNutHien(khung, o, nutHien);

            var loi = new Label { Font = Ui.Chu(9F), ForeColor = AppColors.DangerText, UseMnemonic = false, AutoEllipsis = true };
            Them(loi, Ui.S(20), 4);
            o.TextChanged += (_, _) => loi.Text = ""; // đang sửa thì xoá lỗi cũ
            return loi;
        }

        public static void GanNutHien(PanelBo khung, TextBox o, Button nut)
        {
            o.PasswordChar = '\0';
            o.UseSystemPasswordChar = true;
            nut.Parent?.Controls.Remove(nut);
            nut.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            nut.Font = Ui.ChuDam(9F);
            nut.Text = "Hiện";
            nut.AccessibleName = "Hiện hoặc ẩn mật khẩu";
            nut.Size = new Size(Ui.S(56), Ui.S(36));
            khung.Controls.Add(nut);
            Ui.NutChu(nut, AppColors.TextSecondary);
            Ui.KhiDoiCo(khung, () => nut.Location = new Point(khung.Width - nut.Width - Ui.S(6), (khung.Height - nut.Height) / 2));
            nut.BringToFront();
            nut.Click += (_, _) =>
            {
                o.UseSystemPasswordChar = !o.UseSystemPasswordChar;
                nut.Text = o.UseSystemPasswordChar ? "Hiện" : "Ẩn";
            };
        }

        public void ThemNut(Button nut, string chu, bool chinh, int cachDuoi = 12)
        {
            nut.Text = chu;
            nut.Font = Ui.ChuDam(11F);
            if (chinh) { Ui.NutChinh(nut); form.AcceptButton = nut; }
            else Ui.NutPhu(nut);
            Them(nut, Ui.S(48), cachDuoi);
        }

        /// <summary>Dòng cuối: "Chưa có tài khoản?  Đăng ký" căn giữa.</summary>
        public void ThemDongCuoi(Label hoi, string chuHoi, Control link)
        {
            hoi.Parent?.Controls.Remove(hoi);
            link.Parent?.Controls.Remove(link);
            hoi.Text = chuHoi;
            hoi.Font = Ui.Chu(10F);
            hoi.ForeColor = AppColors.TextSecondary;
            hoi.AutoSize = true;
            hoi.Anchor = link.Anchor = AnchorStyles.Top | AnchorStyles.Left;
            the.Controls.Add(hoi);
            the.Controls.Add(link);
            int tong = hoi.PreferredWidth + link.PreferredSize.Width;
            hoi.Location = new Point((the.Width - tong) / 2, y);
            link.Location = new Point(hoi.Left + hoi.PreferredWidth, y);
            y += hoi.PreferredHeight + Ui.S(6);
        }

        public static void DinhDangLink(LinkLabel link, string chu)
        {
            link.Text = chu;
            link.AutoSize = true;
            link.Font = Ui.ChuDam(10F);
            link.LinkColor = AppColors.PrimaryHover;
            link.ActiveLinkColor = AppColors.Primary;
            link.LinkBehavior = LinkBehavior.HoverUnderline;
        }

        public void KetThuc()
        {
            the.Height = y + Ui.S(20);
            form.ClientSize = new Size(Ui.S(RongForm), the.Bottom + Ui.S(36));
            // Tab đi từ trên xuống dưới
            int i = 0;
            var ds = new List<Control>();
            foreach (Control c in the.Controls) ds.Add(c);
            ds.Sort((a, b) => a.Top != b.Top ? a.Top.CompareTo(b.Top) : a.Left.CompareTo(b.Left));
            foreach (var c in ds) c.TabIndex = i++;
            foreach (var c in ds) // link "Quên mật khẩu?" nằm phía trên ô nhập nhưng nên Tab tới sau cùng
                if (c is LinkLabel) c.TabIndex = i++;
        }
    }
}

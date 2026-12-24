using ChatappZalu;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace ClientForm
{
    // =====================================================================
    //  Form PHIÊN ĐĂNG NHẬP:
    //    - Bảng 5 cột: Thiết bị | Đăng nhập lúc | Hết hạn | Trạng thái | Thao tác
    //    - Dòng thiết bị hiện tại: nền #EFF6FF, chữ xanh, cột Thao tác hiện "—".
    //    - Dòng thiết bị khác: nút "Xóa phiên" viền đỏ #DC2626.
    //    - Nút Làm mới, Đăng xuất thiết bị khác (N), Đóng.
    // =====================================================================
    public partial class Session : Form
    {
        private static readonly Color CurrentRowColor = Color.FromArgb(239, 246, 255);    // #EFF6FF
        private static readonly Color HeaderBackColor = Color.FromArgb(248, 250, 252);    // #F8FAFC
        private static readonly Color DeleteHoverColor = Color.FromArgb(254, 242, 242);   // #FEF2F2
        private static readonly Color DeleteDisabledColor = Color.FromArgb(252, 165, 165);// #FCA5A5

        private readonly ApiClient api;
        private readonly string username;
        private List<SessionDto> sessions = new();
        private bool loading;
        private bool loggingOut;
        private bool daTaiLanDau;
        private int hoverRowIndex = -1;

        private readonly Font boldCellFont = new("Segoe UI", 9.5F, FontStyle.Bold);
        private readonly Font cellFont = new("Segoe UI", 9.5F, FontStyle.Regular);
        private readonly Font headerFont = new("Segoe UI", 9.5F, FontStyle.Bold);
        private readonly Font buttonFont = new("Segoe UI", 9F, FontStyle.Regular);

        /// <summary>True nếu server trả 401 (phiên hiện tại đã hết hạn hoặc bị đăng xuất).</summary>
        public bool PhienHetHan { get; private set; }

        private int SoThietBiKhac => sessions.Count(s => !s.IsCurrent);
        private bool DangXuLy => loading || loggingOut;

        public Session() : this(null, null)
        {
        }

        public Session(ApiClient? api, string? username = null)
        {
            InitializeComponent();

            this.api = api ?? ApiClientManager.Api;
            this.username = string.IsNullOrWhiteSpace(username) ? (this.api.Username ?? "") : username.Trim();

            CauHinhBangPhien();
            lb_TieuDe.Text = "Phiên đăng nhập";
            Text = "Phiên đăng nhập - ZaluChat";
            Ui.NutPhu(btn_LamMoi);
            Ui.NutPhu(btn_Dong);
            Ui.NutXoa(btn_DangXuatKhac);

            btn_LamMoi.Click += async (_, _) => await TaiDanhSachPhienAsync();
            btn_DangXuatKhac.Click += async (_, _) => await DangXuatThietBiKhacAsync();
            btn_Dong.Click += (_, _) => Close();
            Load += Session_Load;

            CapNhatTrangThaiControl();
        }

        private async void Session_Load(object? sender, EventArgs e)
        {
            if (DesignMode) return;
            await TaiDanhSachPhienAsync();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            boldCellFont.Dispose();
            cellFont.Dispose();
            headerFont.Dispose();
            buttonFont.Dispose();
            base.OnFormClosed(e);
        }

        // ================================================================ CẤU HÌNH BẢNG

        private void CauHinhBangPhien()
        {
            // Bật DoubleBuffered để cuộn và hover nút "Xóa phiên" mượt, không bị nháy
            typeof(Control)
                .GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic)?
                .SetValue(dgv_Sessions, true);

            dgv_Sessions.AllowUserToAddRows = false;
            dgv_Sessions.AllowUserToDeleteRows = false;
            dgv_Sessions.AllowUserToResizeRows = false;
            dgv_Sessions.MultiSelect = false;
            dgv_Sessions.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv_Sessions.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            dgv_Sessions.GridColor = AppColors.Border;
            dgv_Sessions.EnableHeadersVisualStyles = false;
            dgv_Sessions.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
            dgv_Sessions.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgv_Sessions.ColumnHeadersHeight = 40;
            dgv_Sessions.RowTemplate.Height = 46;

            dgv_Sessions.ColumnHeadersDefaultCellStyle.BackColor = HeaderBackColor;
            dgv_Sessions.ColumnHeadersDefaultCellStyle.ForeColor = AppColors.TextSecondary;
            dgv_Sessions.ColumnHeadersDefaultCellStyle.SelectionBackColor = HeaderBackColor;
            dgv_Sessions.ColumnHeadersDefaultCellStyle.SelectionForeColor = AppColors.TextSecondary;
            dgv_Sessions.ColumnHeadersDefaultCellStyle.Font = headerFont;
            dgv_Sessions.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            dgv_Sessions.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 8, 0);

            dgv_Sessions.DefaultCellStyle.BackColor = AppColors.Surface;
            dgv_Sessions.DefaultCellStyle.ForeColor = AppColors.TextPrimary;
            dgv_Sessions.DefaultCellStyle.SelectionBackColor = HeaderBackColor;
            dgv_Sessions.DefaultCellStyle.SelectionForeColor = AppColors.TextPrimary;
            dgv_Sessions.DefaultCellStyle.Font = cellFont;
            dgv_Sessions.DefaultCellStyle.Padding = new Padding(8, 0, 8, 0);

            col_ThaoTac.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;

            dgv_Sessions.CellPainting += DgvSessions_CellPainting;
            dgv_Sessions.CellMouseMove += DgvSessions_CellMouseMove;
            dgv_Sessions.CellMouseLeave += DgvSessions_CellMouseLeave;
            dgv_Sessions.CellMouseClick += DgvSessions_CellMouseClick;
        }

        // ================================================================ LẤY DANH SÁCH PHIÊN

        private async Task TaiDanhSachPhienAsync(bool showError = true)
        {
            if (loading || IsDisposed) return;

            List<SessionDto>? list = null;
            Exception? error = null;

            loading = true;
            CapNhatTrangThaiControl();
            try
            {
                list = await api.GetSessionsAsync();
            }
            catch (ApiException ex)
            {
                if (ex.StatusCode == 401) PhienHetHan = true;
                error = ex;
            }
            catch (Exception ex)
            {
                error = ex;
            }
            finally
            {
                loading = false;
                CapNhatTrangThaiControl();
            }

            if (IsDisposed) return;

            if (error != null)
            {
                if (showError)
                {
                    MessageBox.Show(
                        "Không tải được danh sách phiên đăng nhập.\n" + ThongBaoLoi(error),
                        error is ApiException ? "Phiên đăng nhập" : "Lỗi",
                        MessageBoxButtons.OK,
                        error is ApiException ? MessageBoxIcon.Warning : MessageBoxIcon.Error);
                }
                return;
            }

            sessions = list!
                .OrderByDescending(s => s.IsCurrent)
                .ThenByDescending(s => s.LoginAt)
                .ToList();
            PhienHetHan = false;
            daTaiLanDau = true;
            VeDanhSachPhien();
            CapNhatTrangThaiControl();
        }

        // ================================================================ XÓA 1 PHIÊN

        private async Task DangXuatThietBiAsync(SessionDto session)
        {
            if (loggingOut || IsDisposed || session.IsCurrent) return;

            string id = (session.SessionId ?? "").Trim();
            if (id.Length == 0)
            {
                MessageBox.Show(
                    "Không tìm thấy mã phiên đăng nhập. Hãy làm mới danh sách hoặc khởi động lại WebService.",
                    "Phiên đăng nhập",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            string displayDevice = TenThietBi(session);
            if (MessageBox.Show(
                    $"Bạn có chắc muốn xóa phiên của thiết bị \"{displayDevice}\"?",
                    "Xóa phiên đăng nhập",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            await ThucHienDangXuatAsync(
                () => api.LogoutSessionAsync(id),
                "Xóa phiên thất bại",
                "Không thể xóa phiên đăng nhập.",
                reloadOnNotFound: true);
        }

        // ================================================================ ĐĂNG XUẤT THIẾT BỊ KHÁC

        private async Task DangXuatThietBiKhacAsync()
        {
            if (loggingOut || IsDisposed || SoThietBiKhac == 0) return;

            string message = $"Bạn có chắc muốn đăng xuất {SoThietBiKhac} thiết bị khác?\nThiết bị hiện tại vẫn giữ đăng nhập.";
            if (MessageBox.Show(message, "Đăng xuất thiết bị khác",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            await ThucHienDangXuatAsync(
                () => api.LogoutOtherDevicesAsync(),
                "Đăng xuất thiết bị khác thất bại",
                "Không thể đăng xuất thiết bị khác.",
                reloadOnNotFound: false);
        }

        private async Task ThucHienDangXuatAsync(
            Func<Task<ResultDto>> action,
            string apiErrorTitle,
            string genericErrorPrefix,
            bool reloadOnNotFound)
        {
            ResultDto? result = null;
            Exception? error = null;

            loggingOut = true;
            CapNhatTrangThaiControl();
            try
            {
                result = await action();
            }
            catch (ApiException ex)
            {
                if (ex.StatusCode == 401) PhienHetHan = true;
                error = ex;
            }
            catch (Exception ex)
            {
                error = ex;
            }
            finally
            {
                loggingOut = false;
                CapNhatTrangThaiControl();
            }

            if (IsDisposed) return;

            if (error != null)
            {
                if (error is ApiException apiEx)
                {
                    MessageBox.Show(ThongBaoLoi(apiEx), apiErrorTitle,
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    if (reloadOnNotFound && apiEx.Code == "SESSION_NOT_FOUND" && !IsDisposed)
                        await TaiDanhSachPhienAsync(showError: false);
                }
                else
                {
                    MessageBox.Show(genericErrorPrefix + "\n" + ThongBaoLoi(error),
                        "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                return;
            }

            MessageBox.Show(result!.Message, "Phiên đăng nhập",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            if (!IsDisposed)
                await TaiDanhSachPhienAsync(showError: false);
        }

        // ================================================================ HIỂN THỊ BẢNG

        private void VeDanhSachPhien()
        {
            dgv_Sessions.Rows.Clear();
            foreach (var s in sessions)
            {
                int rowIndex = dgv_Sessions.Rows.Add(
                    TenThietBi(s),
                    DinhDangThoiGian(s.LoginAt),
                    DinhDangThoiGian(s.ExpiresAt),
                    TrangThaiPhien(s),
                    s.IsCurrent ? "—" : "Xóa phiên");

                DataGridViewRow row = dgv_Sessions.Rows[rowIndex];
                row.Tag = s;

                if (s.IsCurrent)
                {
                    row.DefaultCellStyle.BackColor = CurrentRowColor;
                    row.DefaultCellStyle.SelectionBackColor = CurrentRowColor;
                    row.Cells[col_ThietBi.Index].Style.Font = boldCellFont;
                    row.Cells[col_TrangThai.Index].Style.ForeColor = AppColors.Online;
                    row.Cells[col_TrangThai.Index].Style.SelectionForeColor = AppColors.Online;

                    var actionCell = row.Cells[col_ThaoTac.Index];
                    actionCell.Style.ForeColor = AppColors.TextSecondary;
                    actionCell.Style.SelectionForeColor = AppColors.TextSecondary;
                    actionCell.Style.Alignment = DataGridViewContentAlignment.MiddleCenter;
                }
                else
                {
                    row.Cells[col_TrangThai.Index].Style.ForeColor = AppColors.TextSecondary;
                    row.Cells[col_TrangThai.Index].Style.SelectionForeColor = AppColors.TextSecondary;
                }
            }

            hoverRowIndex = -1;
            dgv_Sessions.ClearSelection();
        }

        // ================================================================ VẼ NÚT "XÓA PHIÊN" VIỀN ĐỎ

        private static Rectangle HinhChuNhatNutXoa(Rectangle cellBounds)
        {
            int width = Math.Min(84, Math.Max(48, cellBounds.Width - 12));
            int height = Math.Min(28, Math.Max(22, cellBounds.Height - 14));
            int x = cellBounds.X + (cellBounds.Width - width) / 2;
            int y = cellBounds.Y + (cellBounds.Height - height) / 2;
            return new Rectangle(x, y, width, height);
        }

        private static GraphicsPath TaoDuongBoGoc(Rectangle rect, int radius)
        {
            int d = radius * 2;
            var path = new GraphicsPath();
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        private bool NamTrongNutXoa(int columnIndex, int rowIndex, int localX, int localY)
        {
            if (rowIndex < 0 || columnIndex != col_ThaoTac.Index) return false;
            if (dgv_Sessions.Rows[rowIndex].Tag is not SessionDto s || s.IsCurrent) return false;

            Rectangle cellRect = dgv_Sessions.GetCellDisplayRectangle(columnIndex, rowIndex, false);
            Rectangle btnRect = HinhChuNhatNutXoa(cellRect);
            return btnRect.Contains(cellRect.X + localX, cellRect.Y + localY);
        }

        private void DgvSessions_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex != col_ThaoTac.Index) return;
            if (dgv_Sessions.Rows[e.RowIndex].Tag is not SessionDto s || s.IsCurrent) return;

            e.PaintBackground(e.CellBounds, false);

            using (var linePen = new Pen(AppColors.Border))
                e.Graphics!.DrawLine(linePen, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Right, e.CellBounds.Bottom - 1);

            Rectangle btnRect = HinhChuNhatNutXoa(e.CellBounds);
            Color fillColor = DangXuLy
                ? HeaderBackColor
                : (e.RowIndex == hoverRowIndex ? DeleteHoverColor : AppColors.Surface);
            Color accentColor = DangXuLy ? DeleteDisabledColor : AppColors.Danger;

            SmoothingMode oldMode = e.Graphics!.SmoothingMode;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (GraphicsPath path = TaoDuongBoGoc(btnRect, 6))
            using (var fillBrush = new SolidBrush(fillColor))
            using (var borderPen = new Pen(accentColor, 1F))
            {
                e.Graphics.FillPath(fillBrush, path);
                e.Graphics.DrawPath(borderPen, path);
            }
            e.Graphics.SmoothingMode = oldMode;

            TextRenderer.DrawText(
                e.Graphics,
                "Xóa phiên",
                buttonFont,
                btnRect,
                accentColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);

            e.Handled = true;
        }

        private void DgvSessions_CellMouseMove(object? sender, DataGridViewCellMouseEventArgs e)
        {
            int newHover = !DangXuLy && NamTrongNutXoa(e.ColumnIndex, e.RowIndex, e.X, e.Y)
                ? e.RowIndex
                : -1;

            if (newHover != hoverRowIndex)
            {
                int oldHover = hoverRowIndex;
                hoverRowIndex = newHover;
                if (oldHover >= 0 && oldHover < dgv_Sessions.Rows.Count)
                    dgv_Sessions.InvalidateCell(col_ThaoTac.Index, oldHover);
                if (hoverRowIndex >= 0 && hoverRowIndex < dgv_Sessions.Rows.Count)
                    dgv_Sessions.InvalidateCell(col_ThaoTac.Index, hoverRowIndex);
            }

            dgv_Sessions.Cursor = hoverRowIndex >= 0 ? Cursors.Hand : Cursors.Default;
        }

        private void DgvSessions_CellMouseLeave(object? sender, DataGridViewCellEventArgs e)
        {
            if (hoverRowIndex >= 0 && hoverRowIndex < dgv_Sessions.Rows.Count)
                dgv_Sessions.InvalidateCell(col_ThaoTac.Index, hoverRowIndex);
            hoverRowIndex = -1;
            dgv_Sessions.Cursor = Cursors.Default;
        }

        private async void DgvSessions_CellMouseClick(object? sender, DataGridViewCellMouseEventArgs e)
        {
            if (DangXuLy || e.Button != MouseButtons.Left) return;
            if (!NamTrongNutXoa(e.ColumnIndex, e.RowIndex, e.X, e.Y)) return;
            if (dgv_Sessions.Rows[e.RowIndex].Tag is not SessionDto s || s.IsCurrent) return;
            await DangXuatThietBiAsync(s);
        }

        // ================================================================ HỖ TRỢ

        private void CapNhatTrangThaiControl()
        {
            if (IsDisposed) return;

            UseWaitCursor = DangXuLy;
            lb_PhuDe.Text = ThongTinTaiKhoan(dangTai: loading && !daTaiLanDau);
            btn_LamMoi.Enabled = !DangXuLy;
            btn_DangXuatKhac.Text = ChuoiNutDangXuatKhac();
            btn_DangXuatKhac.Enabled = !DangXuLy && SoThietBiKhac > 0;
            dgv_Sessions.InvalidateColumn(col_ThaoTac.Index);
        }

        private string ThongTinTaiKhoan(bool dangTai)
        {
            if (dangTai)
                return string.IsNullOrEmpty(username)
                    ? "Đang tải danh sách thiết bị..."
                    : $"Tài khoản: @{username} • Đang tải...";

            return string.IsNullOrEmpty(username)
                ? $"{sessions.Count} thiết bị đang hoạt động"
                : $"Tài khoản: @{username} • {sessions.Count} thiết bị đang hoạt động";
        }

        private string ChuoiNutDangXuatKhac() =>
            SoThietBiKhac > 0 ? $"Đăng xuất thiết bị khác ({SoThietBiKhac})" : "Đăng xuất thiết bị khác";

        private static string TenThietBi(SessionDto session) =>
            string.IsNullOrWhiteSpace(session.Device) ? "Thiết bị không xác định" : session.Device;

        private static string TrangThaiPhien(SessionDto session) =>
            session.IsCurrent ? "● Thiết bị hiện tại" : "Thiết bị khác";

        // Thời gian SQL Server trả về đã là giờ máy chủ (không kèm múi giờ), nên KHÔNG gọi ToLocalTime().
        private static string DinhDangThoiGian(DateTime time) =>
            time.ToString("dd/MM/yyyy HH:mm");

        private static string ThongBaoLoi(Exception ex)
        {
            if (ex is not ApiException api) return ex.Message;
            return api.Code switch
            {
                "CANNOT_CONNECT" or "TIMEOUT" => "Không kết nối được WebService.",
                _ when api.StatusCode == 401 => "Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.",
                _ => api.Message
            };
        }
    }
}

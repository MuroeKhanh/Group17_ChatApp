namespace ClientForm
{
    partial class Session
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            pnl_Header = new Panel();
            lb_TieuDe = new Label();
            lb_PhuDe = new Label();
            btn_LamMoi = new Button();
            pnl_Footer = new Panel();
            pnl_Body = new Panel();
            pnl_TableWrap = new Panel();
            dgv_Sessions = new DataGridView();
            col_ThietBi = new DataGridViewTextBoxColumn();
            col_DangNhap = new DataGridViewTextBoxColumn();
            col_HetHan = new DataGridViewTextBoxColumn();
            col_TrangThai = new DataGridViewTextBoxColumn();
            col_ThaoTac = new DataGridViewTextBoxColumn();
            lb_GhiChu = new Label();
            btn_DangXuatKhac = new Button();
            btn_Dong = new Button();
            pnl_Header.SuspendLayout();
            pnl_Footer.SuspendLayout();
            pnl_Body.SuspendLayout();
            pnl_TableWrap.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dgv_Sessions).BeginInit();
            SuspendLayout();
            // 
            // pnl_Header
            // 
            pnl_Header.BackColor = Color.White;
            pnl_Header.Controls.Add(btn_LamMoi);
            pnl_Header.Controls.Add(lb_PhuDe);
            pnl_Header.Controls.Add(lb_TieuDe);
            pnl_Header.Dock = DockStyle.Top;
            pnl_Header.Location = new Point(0, 0);
            pnl_Header.Name = "pnl_Header";
            pnl_Header.Size = new Size(740, 82);
            pnl_Header.TabIndex = 1;
            // 
            // lb_TieuDe
            // 
            lb_TieuDe.AutoSize = true;
            lb_TieuDe.Font = new Font("Segoe UI", 16F, FontStyle.Bold);
            lb_TieuDe.ForeColor = Color.FromArgb(15, 23, 42);
            lb_TieuDe.Location = new Point(22, 20);
            lb_TieuDe.Name = "lb_TieuDe";
            lb_TieuDe.Size = new Size(219, 30);
            lb_TieuDe.TabIndex = 2;
            lb_TieuDe.Text = "PHIÊN ĐĂNG NHẬP";
            // 
            // lb_PhuDe
            // 
            lb_PhuDe.AutoSize = true;
            lb_PhuDe.Font = new Font("Segoe UI", 9.5F);
            lb_PhuDe.ForeColor = Color.FromArgb(100, 116, 139);
            lb_PhuDe.Location = new Point(22, 56);
            lb_PhuDe.Name = "lb_PhuDe";
            lb_PhuDe.Size = new Size(84, 17);
            lb_PhuDe.TabIndex = 3;
            lb_PhuDe.Text = "Tài Khoản: @";
            // 
            // btn_LamMoi
            // 
            btn_LamMoi.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btn_LamMoi.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
            btn_LamMoi.FlatStyle = FlatStyle.Flat;
            btn_LamMoi.ForeColor = Color.FromArgb(15, 23, 42);
            btn_LamMoi.Location = new Point(606, 22);
            btn_LamMoi.Name = "btn_LamMoi";
            btn_LamMoi.Size = new Size(104, 34);
            btn_LamMoi.TabIndex = 4;
            btn_LamMoi.Text = "Làm mới";
            btn_LamMoi.UseVisualStyleBackColor = true;
            // 
            // pnl_Footer
            // 
            pnl_Footer.Controls.Add(btn_Dong);
            pnl_Footer.Controls.Add(btn_DangXuatKhac);
            pnl_Footer.Controls.Add(lb_GhiChu);
            pnl_Footer.Dock = DockStyle.Bottom;
            pnl_Footer.Location = new Point(0, 412);
            pnl_Footer.Name = "pnl_Footer";
            pnl_Footer.Size = new Size(740, 68);
            pnl_Footer.TabIndex = 3;
            // 
            // pnl_Body
            // 
            pnl_Body.BackColor = Color.FromArgb(241, 245, 249);
            pnl_Body.Controls.Add(pnl_TableWrap);
            pnl_Body.Dock = DockStyle.Fill;
            pnl_Body.Location = new Point(0, 82);
            pnl_Body.Name = "pnl_Body";
            pnl_Body.Padding = new Padding(20, 18, 20, 18);
            pnl_Body.Size = new Size(740, 330);
            pnl_Body.TabIndex = 4;
            // 
            // pnl_TableWrap
            // 
            pnl_TableWrap.BackColor = Color.White;
            pnl_TableWrap.BorderStyle = BorderStyle.FixedSingle;
            pnl_TableWrap.Controls.Add(dgv_Sessions);
            pnl_TableWrap.Dock = DockStyle.Fill;
            pnl_TableWrap.Location = new Point(20, 18);
            pnl_TableWrap.Name = "pnl_TableWrap";
            pnl_TableWrap.Padding = new Padding(1);
            pnl_TableWrap.Size = new Size(700, 294);
            pnl_TableWrap.TabIndex = 0;
            // 
            // dgv_Sessions
            // 
            dgv_Sessions.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgv_Sessions.BackgroundColor = Color.White;
            dgv_Sessions.BorderStyle = BorderStyle.None;
            dgv_Sessions.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            dgv_Sessions.Columns.AddRange(new DataGridViewColumn[] { col_ThietBi, col_DangNhap, col_HetHan, col_TrangThai, col_ThaoTac });
            dgv_Sessions.Dock = DockStyle.Fill;
            dgv_Sessions.Location = new Point(1, 1);
            dgv_Sessions.Name = "dgv_Sessions";
            dgv_Sessions.ReadOnly = true;
            dgv_Sessions.RowHeadersVisible = false;
            dgv_Sessions.Size = new Size(696, 290);
            dgv_Sessions.TabIndex = 1;
            // 
            // col_ThietBi
            // 
            col_ThietBi.FillWeight = 24F;
            col_ThietBi.HeaderText = "Thiết bị";
            col_ThietBi.Name = "col_ThietBi";
            col_ThietBi.ReadOnly = true;
            col_ThietBi.SortMode = DataGridViewColumnSortMode.NotSortable;
            // 
            // col_DangNhap
            // 
            col_DangNhap.FillWeight = 22F;
            col_DangNhap.HeaderText = "Đăng nhập lúc ";
            col_DangNhap.Name = "col_DangNhap";
            col_DangNhap.ReadOnly = true;
            col_DangNhap.SortMode = DataGridViewColumnSortMode.NotSortable;
            // 
            // col_HetHan
            // 
            col_HetHan.FillWeight = 22F;
            col_HetHan.HeaderText = "Hết hạn";
            col_HetHan.Name = "col_HetHan";
            col_HetHan.ReadOnly = true;
            col_HetHan.SortMode = DataGridViewColumnSortMode.NotSortable;
            // 
            // col_TrangThai
            // 
            col_TrangThai.FillWeight = 18F;
            col_TrangThai.HeaderText = "Trạng thái";
            col_TrangThai.Name = "col_TrangThai";
            col_TrangThai.ReadOnly = true;
            col_TrangThai.SortMode = DataGridViewColumnSortMode.NotSortable;
            // 
            // col_ThaoTac
            // 
            col_ThaoTac.FillWeight = 14F;
            col_ThaoTac.HeaderText = "Thao tác";
            col_ThaoTac.Name = "col_ThaoTac";
            col_ThaoTac.ReadOnly = true;
            col_ThaoTac.SortMode = DataGridViewColumnSortMode.NotSortable;
            // 
            // lb_GhiChu
            // 
            lb_GhiChu.AutoSize = true;
            lb_GhiChu.ForeColor = Color.FromArgb(100, 116, 139);
            lb_GhiChu.Location = new Point(22, 29);
            lb_GhiChu.Name = "lb_GhiChu";
            lb_GhiChu.Size = new Size(229, 15);
            lb_GhiChu.TabIndex = 0;
            lb_GhiChu.Text = "Thiết bị hiện tại luôn được giữ đăng nhập.";
            // 
            // btn_DangXuatKhac
            // 
            btn_DangXuatKhac.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btn_DangXuatKhac.BackColor = Color.FromArgb(220, 38, 38);
            btn_DangXuatKhac.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
            btn_DangXuatKhac.FlatStyle = FlatStyle.Flat;
            btn_DangXuatKhac.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            btn_DangXuatKhac.ForeColor = Color.White;
            btn_DangXuatKhac.Location = new Point(420, 20);
            btn_DangXuatKhac.Name = "btn_DangXuatKhac";
            btn_DangXuatKhac.Size = new Size(190, 36);
            btn_DangXuatKhac.TabIndex = 1;
            btn_DangXuatKhac.Text = "Đăng xuất thiết bị khác";
            btn_DangXuatKhac.UseVisualStyleBackColor = false;
            // 
            // btn_Dong
            // 
            btn_Dong.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btn_Dong.FlatAppearance.BorderColor = Color.FromArgb(226, 232, 240);
            btn_Dong.FlatStyle = FlatStyle.Flat;
            btn_Dong.ForeColor = Color.FromArgb(15, 23, 42);
            btn_Dong.Location = new Point(642, 20);
            btn_Dong.Name = "btn_Dong";
            btn_Dong.Size = new Size(78, 36);
            btn_Dong.TabIndex = 2;
            btn_Dong.Text = "Đóng";
            btn_Dong.UseVisualStyleBackColor = true;
            // 
            // Session
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.White;
            ClientSize = new Size(740, 480);
            Controls.Add(pnl_Body);
            Controls.Add(pnl_Footer);
            Controls.Add(pnl_Header);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Name = "Session";
            StartPosition = FormStartPosition.CenterParent;
            Text = "Phiên đăng nhập";
            pnl_Header.ResumeLayout(false);
            pnl_Header.PerformLayout();
            pnl_Footer.ResumeLayout(false);
            pnl_Footer.PerformLayout();
            pnl_Body.ResumeLayout(false);
            pnl_TableWrap.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)dgv_Sessions).EndInit();
            ResumeLayout(false);
        }

        #endregion

        private Panel pnl_Header;
        private Label lb_PhuDe;
        private Label lb_TieuDe;
        private Button btn_LamMoi;
        private Panel pnl_Footer;
        private Panel pnl_Body;
        private Panel pnl_TableWrap;
        private DataGridView dgv_Sessions;
        private DataGridViewTextBoxColumn col_ThietBi;
        private DataGridViewTextBoxColumn col_DangNhap;
        private DataGridViewTextBoxColumn col_HetHan;
        private DataGridViewTextBoxColumn col_TrangThai;
        private DataGridViewTextBoxColumn col_ThaoTac;
        private Button btn_Dong;
        private Button btn_DangXuatKhac;
        private Label lb_GhiChu;
    }
}

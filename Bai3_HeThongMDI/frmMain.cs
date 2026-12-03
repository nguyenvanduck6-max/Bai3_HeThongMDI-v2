using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Bai3_HeThongMDI
{
    public partial class frmMain : Form
    {
        private ToolStripStatusLabel lblCurrentUser;
        private ToolStripStatusLabel lblSyncInfo;
        private ToolStripProgressBar progressBar;

        public frmMain()
        {
            InitializeComponent();
            InitializeCustomUI();
        }

        private void InitializeCustomUI()
        {
            this.Text = "Bài 3: Hệ Thống MDI Quản Lý Siêu Thị & Đồng Bộ Bất Đồng Bộ";
            this.Size = new Size(1200, 760);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.IsMdiContainer = true;
            this.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);

            // MenuStrip hệ thống điều hướng
            MenuStrip menuStrip = new MenuStrip();

            ToolStripMenuItem mnuSystem = new ToolStripMenuItem("Hệ thống");
            mnuSystem.DropDownItems.Add("Đăng xuất", null, (s, e) =>
            {
                lblCurrentUser.Text = "Người dùng: Khách (Chưa đăng nhập)";
                MessageBox.Show("Bạn đã đăng xuất khỏi hệ thống!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            });
            mnuSystem.DropDownItems.Add(new ToolStripSeparator());
            mnuSystem.DropDownItems.Add("Thoát", null, (s, e) => this.Close());

            ToolStripMenuItem mnuCategory = new ToolStripMenuItem("Danh mục");
            mnuCategory.DropDownItems.Add("Quản lý Sản phẩm", null, (s, e) => OpenChildForm<frmProductCatalog>());
            mnuCategory.DropDownItems.Add("Quản lý Nhập xuất", null, (s, e) => OpenChildForm<frmProductCatalog>());

            ToolStripMenuItem mnuReport = new ToolStripMenuItem("Báo cáo");
            mnuReport.DropDownItems.Add("Thống kê Doanh thu", null, (s, e) => OpenChildForm<frmAsyncReport>());

            ToolStripMenuItem mnuWindow = new ToolStripMenuItem("Cửa sổ");
            mnuWindow.DropDownItems.Add("Cascade", null, (s, e) => this.LayoutMdi(MdiLayout.Cascade));
            mnuWindow.DropDownItems.Add("Tile Horizontal", null, (s, e) => this.LayoutMdi(MdiLayout.TileHorizontal));
            mnuWindow.DropDownItems.Add("Tile Vertical", null, (s, e) => this.LayoutMdi(MdiLayout.TileVertical));

            menuStrip.Items.AddRange(new ToolStripItem[] { mnuSystem, mnuCategory, mnuReport, mnuWindow });
            this.MainMenuStrip = menuStrip;
            this.Controls.Add(menuStrip);

            // StatusStrip dùng chung
            StatusStrip statusStrip = new StatusStrip();
            lblCurrentUser = new ToolStripStatusLabel("Người dùng: Quản trị viên (Admin)")
            {
                BorderSides = ToolStripStatusLabelBorderSides.Right,
                Padding = new Padding(5, 0, 12, 0)
            };
            lblSyncInfo = new ToolStripStatusLabel("Trạng thái: Sẵn sàng")
            {
                Spring = true,
                TextAlign = ContentAlignment.MiddleLeft
            };
            progressBar = new ToolStripProgressBar
            {
                Width = 220,
                Style = ProgressBarStyle.Marquee,
                MarqueeAnimationSpeed = 30,
                Visible = false
            };

            statusStrip.Items.AddRange(new ToolStripItem[] { lblCurrentUser, lblSyncInfo, progressBar });
            this.Controls.Add(statusStrip);

            this.FormClosing += FrmMain_FormClosing;
        }

        // Scenario A: Kiểm tra Form con đã mở chưa -> Activate() hoặc tạo mới Instance
        private void OpenChildForm<T>() where T : Form, new()
        {
            Form existingForm = this.MdiChildren.FirstOrDefault(f => f is T);
            if (existingForm != null)
            {
                existingForm.Activate();
            }
            else
            {
                T child = new T
                {
                    MdiParent = this
                };
                child.Show();
            }
        }

        public void SetGlobalProgress(bool isRunning, string statusText)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(() => SetGlobalProgress(isRunning, statusText)));
                return;
            }
            progressBar.Visible = isRunning;
            lblSyncInfo.Text = statusText;
        }

        public void UpdateSyncStatus(string text)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action(() => UpdateSyncStatus(text)));
                return;
            }
            lblSyncInfo.Text = text;
        }

        private void FrmMain_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (MessageBox.Show("Bạn có chắc chắn muốn thoát Hệ thống Quản lý Siêu thị không?", "Xác nhận",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.No)
            {
                e.Cancel = true;
            }
        }
    }
}

using System;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Bai3_HeThongMDI
{
    public partial class frmAsyncReport : Form
    {
        private Button btnLoadReport;
        private Button btnToggleSync;
        private Label lblReportStatus;
        private Label lblRealtimeInfo;
        private DataGridView dgvRealtimeOrders;

        private CancellationTokenSource _cts;
        private bool _isSyncRunning = false;
        private int _orderSequence = 1000;

        public frmAsyncReport()
        {
            InitializeComponent();
            InitializeCustomUI();
        }

        private void InitializeCustomUI()
        {
            this.Text = "Báo Cáo Thống Kê Doanh Thu & Đồng Bộ Thời Gian Thực";
            this.Size = new Size(800, 500);
            this.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);

            btnLoadReport = new Button
            {
                Text = "Tải Báo Cáo Doanh Thu",
                Location = new Point(20, 18),
                Size = new Size(210, 38)
            };
            btnLoadReport.Click += BtnLoadReport_Click;

            btnToggleSync = new Button
            {
                Text = "Bắt đầu Đồng bộ Ngầm (2s)",
                Location = new Point(245, 18),
                Size = new Size(220, 38)
            };
            btnToggleSync.Click += BtnToggleSync_Click;

            lblReportStatus = new Label
            {
                Text = "Trạng thái báo cáo: Sẵn sàng",
                Location = new Point(20, 68),
                AutoSize = true,
                Font = new Font(this.Font, FontStyle.Bold)
            };

            lblRealtimeInfo = new Label
            {
                Text = "Đồng bộ thời gian thực: Chưa kích hoạt",
                Location = new Point(20, 96),
                AutoSize = true,
                ForeColor = Color.DarkBlue
            };

            dgvRealtimeOrders = new DataGridView
            {
                Location = new Point(20, 128),
                Size = new Size(740, 315),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
            dgvRealtimeOrders.Columns.Add("OrderCode", "Mã Đơn Hàng Mới");
            dgvRealtimeOrders.Columns.Add("SyncTime", "Thời Gian Quét");
            dgvRealtimeOrders.Columns.Add("ExchangeRate", "Tỷ Giá USD/VNĐ");
            dgvRealtimeOrders.Columns.Add("OrderValue", "Giá Trị Đơn (VNĐ)");

            this.Controls.AddRange(new Control[]
            {
                btnLoadReport,
                btnToggleSync,
                lblReportStatus,
                lblRealtimeInfo,
                dgvRealtimeOrders
            });

            this.FormClosing += (s, e) =>
            {
                if (_cts != null)
                {
                    _cts.Cancel();
                }
            };
        }

        // Scenario B: Tải dữ liệu bất đồng bộ (async / await + Task.Run) không làm đơ UI
        private async void BtnLoadReport_Click(object sender, EventArgs e)
        {
            btnLoadReport.Enabled = false;
            lblReportStatus.Text = "Trạng thái báo cáo: Đang truy xuất & tổng hợp dữ liệu (4 giây)...";

            frmMain mainForm = this.MdiParent as frmMain;
            if (mainForm != null)
            {
                mainForm.SetGlobalProgress(true, "Đang tải báo cáo doanh thu...");
            }

            try
            {
                string summaryResult = await Task.Run(async () =>
                {
                    // Giả lập tác vụ truy xuất CSDL và tính toán nặng mất 4 giây
                    await Task.Delay(4000);
                    double dummyCalc = 0;
                    for (int i = 1; i <= 5000000; i++)
                    {
                        dummyCalc += Math.Sqrt(i);
                    }

                    Random rnd = new Random();
                    decimal revenue = rnd.Next(250, 950) * 1000000m;
                    int totalOrders = rnd.Next(450, 1200);
                    return string.Format("Hoàn tất! Doanh thu kỳ này: {0:N0} VNĐ ({1} đơn hàng)", revenue, totalOrders);
                });

                lblReportStatus.Text = "Trạng thái báo cáo: " + summaryResult;
            }
            finally
            {
                if (mainForm != null)
                {
                    mainForm.SetGlobalProgress(false, "Sẵn sàng");
                }
                btnLoadReport.Enabled = true;
            }
        }

        // Scenario C: Tiến trình chạy ngầm định kỳ mỗi 2 giây + Safe Cross-Thread (InvokeRequired / this.Invoke)
        private void BtnToggleSync_Click(object sender, EventArgs e)
        {
            if (!_isSyncRunning)
            {
                _isSyncRunning = true;
                btnToggleSync.Text = "Dừng Đồng bộ Ngầm";
                _cts = new CancellationTokenSource();
                CancellationToken token = _cts.Token;

                Task.Run(async () =>
                {
                    Random rnd = new Random();
                    try
                    {
                        while (!token.IsCancellationRequested)
                        {
                            await Task.Delay(2000, token);

                            string orderCode = "ORD-" + (++_orderSequence);
                            string syncTime = DateTime.Now.ToString("HH:mm:ss");
                            string rate = (25400 + rnd.Next(-30, 50)).ToString("N0");
                            string orderValue = (rnd.Next(2, 35) * 100000).ToString("N0");

                            // Bắt buộc chuyển về UI Thread thông qua InvokeRequired / this.Invoke
                            UpdateRealtimeDataSafe(orderCode, syncTime, rate, orderValue);
                        }
                    }
                    catch (OperationCanceledException)
                    {
                        // Hủy tác vụ ngầm an toàn khi người dùng bấm Dừng hoặc đóng Form
                    }
                }, token);
            }
            else
            {
                _isSyncRunning = false;
                if (_cts != null)
                {
                    _cts.Cancel();
                }
                btnToggleSync.Text = "Bắt đầu Đồng bộ Ngầm (2s)";
                lblRealtimeInfo.Text = "Đồng bộ thời gian thực: Đã tạm dừng";
            }
        }

        private void UpdateRealtimeDataSafe(string orderCode, string syncTime, string rate, string orderValue)
        {
            if (this.IsDisposed) return;

            if (this.InvokeRequired)
            {
                this.Invoke(new Action(() => UpdateRealtimeDataSafe(orderCode, syncTime, rate, orderValue)));
                return;
            }

            lblRealtimeInfo.Text = string.Format("Đồng bộ lúc {0}: Đơn mới {1} ({2} VNĐ) | Tỷ giá: {3}",
                syncTime, orderCode, orderValue, rate);

            dgvRealtimeOrders.Rows.Insert(0, orderCode, syncTime, rate, orderValue);

            frmMain mainForm = this.MdiParent as frmMain;
            if (mainForm != null)
            {
                mainForm.UpdateSyncStatus(string.Format("Đồng bộ gần nhất: {0} ({1})", orderCode, syncTime));
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace Bai3_HeThongMDI
{
    public partial class frmInventoryManager : Form
    {
        protected TextBox txtProductId;
        protected TextBox txtProductName;
        protected ComboBox cboCategory;
        protected TextBox txtPrice;
        protected NumericUpDown numQuantity;
        protected PictureBox picProductImage;
        protected DataGridView dgvInventory;
        protected ErrorProvider errorProvider;

        protected ToolStripStatusLabel lblTotalQuantity;
        protected ToolStripStatusLabel lblTotalValue;
        protected ToolStripStatusLabel lblClock;
        protected Timer timerClock;

        protected BindingList<Product> _products;
        protected BindingSource _bindingSource;
        protected string _currentImagePath = string.Empty;
        protected int _autoId = 1;

        public frmInventoryManager()
        {
            InitializeComponent();
            InitializeCustomUI();
            SetupDataBinding();
        }

        private Bitmap CreateIcon(Color color, string symbol)
        {
            Bitmap bmp = new Bitmap(16, 16);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                using (SolidBrush brush = new SolidBrush(color))
                {
                    g.FillRectangle(brush, 1, 1, 14, 14);
                }
                using (Font f = new Font("Segoe UI", 8F, FontStyle.Bold))
                {
                    g.DrawString(symbol, f, Brushes.White, new PointF(2, 0));
                }
            }
            return bmp;
        }

        private void InitializeCustomUI()
        {
            this.Text = "Quản Lý Kho Hàng";
            this.Size = new Size(980, 640);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);

            errorProvider = new ErrorProvider { BlinkStyle = ErrorBlinkStyle.NeverBlink };

            // 1. MenuStrip
            MenuStrip menuStrip = new MenuStrip();
            ToolStripMenuItem mnuSystem = new ToolStripMenuItem("System");
            mnuSystem.DropDownItems.Add("Open File", CreateIcon(Color.SteelBlue, "O"), (s, e) => ImportCsv());
            mnuSystem.DropDownItems.Add("Save Report", CreateIcon(Color.SeaGreen, "S"), (s, e) => ExportCsv());
            mnuSystem.DropDownItems.Add(new ToolStripSeparator());
            mnuSystem.DropDownItems.Add("Exit", CreateIcon(Color.Crimson, "X"), (s, e) => this.Close());

            ToolStripMenuItem mnuTools = new ToolStripMenuItem("Tools");
            mnuTools.DropDownItems.Add("Import CSV", CreateIcon(Color.SteelBlue, "I"), (s, e) => ImportCsv());
            mnuTools.DropDownItems.Add("Export CSV", CreateIcon(Color.SeaGreen, "E"), (s, e) => ExportCsv());

            menuStrip.Items.AddRange(new ToolStripItem[] { mnuSystem, mnuTools });
            this.MainMenuStrip = menuStrip;
            this.Controls.Add(menuStrip);

            // 2. ToolStrip
            ToolStrip toolStrip = new ToolStrip();
            toolStrip.Items.Add(new ToolStripButton("Open / Import CSV", CreateIcon(Color.SteelBlue, "I"), (s, e) => ImportCsv()));
            toolStrip.Items.Add(new ToolStripButton("Save / Export CSV", CreateIcon(Color.SeaGreen, "E"), (s, e) => ExportCsv()));
            toolStrip.Items.Add(new ToolStripSeparator());
            toolStrip.Items.Add(new ToolStripButton("Thêm mới", CreateIcon(Color.DarkGreen, "+"), BtnAdd_Click));
            toolStrip.Items.Add(new ToolStripButton("Cập nhật", CreateIcon(Color.DarkOrange, "U"), BtnUpdate_Click));
            toolStrip.Items.Add(new ToolStripButton("Xóa", CreateIcon(Color.Crimson, "-"), BtnDelete_Click));
            this.Controls.Add(toolStrip);

            // 3. StatusStrip
            StatusStrip statusStrip = new StatusStrip();
            lblTotalQuantity = new ToolStripStatusLabel("Tổng số lượng: 0")
            {
                BorderSides = ToolStripStatusLabelBorderSides.Right,
                Padding = new Padding(5, 0, 10, 0)
            };
            lblTotalValue = new ToolStripStatusLabel("Tổng giá trị kho: 0 VNĐ")
            {
                BorderSides = ToolStripStatusLabelBorderSides.Right,
                Padding = new Padding(5, 0, 10, 0)
            };
            lblClock = new ToolStripStatusLabel(DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"))
            {
                Spring = true,
                TextAlign = ContentAlignment.MiddleRight
            };
            statusStrip.Items.AddRange(new ToolStripItem[] { lblTotalQuantity, lblTotalValue, lblClock });
            this.Controls.Add(statusStrip);

            timerClock = new Timer { Interval = 1000 };
            timerClock.Tick += (s, e) => lblClock.Text = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss");
            timerClock.Start();

            // 4. Khu vực nhập liệu & Hình ảnh
            GroupBox grpInput = new GroupBox
            {
                Text = "Thông tin sản phẩm trong kho",
                Location = new Point(15, 62),
                Size = new Size(930, 195)
            };

            grpInput.Controls.Add(new Label { Text = "Mã sản phẩm:", Location = new Point(18, 30), AutoSize = true });
            txtProductId = new TextBox { Location = new Point(120, 27), Width = 160, ReadOnly = true, BackColor = Color.WhiteSmoke };
            grpInput.Controls.Add(txtProductId);

            grpInput.Controls.Add(new Label { Text = "Tên sản phẩm:", Location = new Point(18, 68), AutoSize = true });
            txtProductName = new TextBox { Location = new Point(120, 65), Width = 230 };
            grpInput.Controls.Add(txtProductName);

            grpInput.Controls.Add(new Label { Text = "Danh mục:", Location = new Point(18, 106), AutoSize = true });
            cboCategory = new ComboBox
            {
                Location = new Point(120, 103),
                Width = 230,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            cboCategory.Items.AddRange(new object[] { "Điện tử", "Thực phẩm", "Gia dụng", "Thời trang", "Văn phòng phẩm" });
            grpInput.Controls.Add(cboCategory);

            grpInput.Controls.Add(new Label { Text = "Đơn giá (VNĐ):", Location = new Point(380, 30), AutoSize = true });
            txtPrice = new TextBox { Location = new Point(485, 27), Width = 165 };
            grpInput.Controls.Add(txtPrice);

            grpInput.Controls.Add(new Label { Text = "Số lượng tồn:", Location = new Point(380, 68), AutoSize = true });
            numQuantity = new NumericUpDown
            {
                Location = new Point(485, 65),
                Width = 165,
                Minimum = 0,
                Maximum = 1000000
            };
            grpInput.Controls.Add(numQuantity);

            Button btnAdd = new Button { Text = "Thêm", Location = new Point(380, 115), Size = new Size(70, 32) };
            Button btnUpdate = new Button { Text = "Sửa", Location = new Point(458, 115), Size = new Size(70, 32) };
            Button btnDelete = new Button { Text = "Xóa", Location = new Point(536, 115), Size = new Size(70, 32) };
            Button btnClear = new Button { Text = "Mới", Location = new Point(614, 115), Size = new Size(60, 32) };

            btnAdd.Click += BtnAdd_Click;
            btnUpdate.Click += BtnUpdate_Click;
            btnDelete.Click += BtnDelete_Click;
            btnClear.Click += (s, e) => ClearInputs();
            grpInput.Controls.AddRange(new Control[] { btnAdd, btnUpdate, btnDelete, btnClear });

            picProductImage = new PictureBox
            {
                Location = new Point(710, 22),
                Size = new Size(180, 125),
                BorderStyle = BorderStyle.FixedSingle,
                SizeMode = PictureBoxSizeMode.Zoom,
                BackColor = Color.White
            };
            Button btnChooseImage = new Button
            {
                Text = "Chọn ảnh",
                Location = new Point(710, 152),
                Size = new Size(180, 30)
            };
            btnChooseImage.Click += BtnChooseImage_Click;
            grpInput.Controls.AddRange(new Control[] { picProductImage, btnChooseImage });

            this.Controls.Add(grpInput);

            // 5. DataGridView hiển thị danh sách (chỉ hiển thị đường dẫn ảnh)
            dgvInventory = new DataGridView
            {
                Location = new Point(15, 268),
                Size = new Size(930, 300),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                AutoGenerateColumns = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                ReadOnly = true,
                AllowUserToAddRows = false,
                MultiSelect = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };

            dgvInventory.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Mã SP", DataPropertyName = "Id", FillWeight = 12 });
            dgvInventory.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Tên sản phẩm", DataPropertyName = "Name", FillWeight = 26 });
            dgvInventory.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Danh mục", DataPropertyName = "Category", FillWeight = 15 });
            dgvInventory.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Đơn giá",
                DataPropertyName = "Price",
                FillWeight = 15,
                DefaultCellStyle = new DataGridViewCellStyle { Format = "N0", Alignment = DataGridViewContentAlignment.MiddleRight }
            });
            dgvInventory.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "Số lượng",
                DataPropertyName = "Quantity",
                FillWeight = 10,
                DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter }
            });
            dgvInventory.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Đường dẫn ảnh", DataPropertyName = "ImagePath", FillWeight = 22 });

            dgvInventory.SelectionChanged += DgvInventory_SelectionChanged;
            this.Controls.Add(dgvInventory);

            this.FormClosing += OnFormClosingHandler;
        }

        private void SetupDataBinding()
        {
            _products = new BindingList<Product>
            {
                new Product { Id = "SP001", Name = "Tai nghe Sony WH-1000XM5", Category = "Điện tử", Price = 6490000, Quantity = 15, ImagePath = "" },
                new Product { Id = "SP002", Name = "Nồi chiên không dầu Philips", Category = "Gia dụng", Price = 3200000, Quantity = 10, ImagePath = "" }
            };
            _autoId = 3;

            _products.ListChanged += (s, e) => UpdateStatusStrip();

            _bindingSource = new BindingSource { DataSource = _products };
            dgvInventory.DataSource = _bindingSource;
            ClearInputs();
            UpdateStatusStrip();
        }

        protected void UpdateStatusStrip()
        {
            int totalQty = _products.Sum(p => p.Quantity);
            decimal totalValue = _products.Sum(p => p.Price * p.Quantity);

            lblTotalQuantity.Text = string.Format("Tổng số lượng: {0:N0}", totalQty);
            lblTotalValue.Text = string.Format("Tổng giá trị kho: {0:N0} VNĐ", totalValue);
        }

        private void BtnChooseImage_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "Chọn hình ảnh sản phẩm";
                ofd.Filter = "Image Files (*.jpg; *.png; *.bmp)|*.jpg;*.png;*.bmp";

                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    _currentImagePath = ofd.FileName;
                    LoadImageSafe(_currentImagePath);
                }
            }
        }

        private void LoadImageSafe(string path)
        {
            if (picProductImage.Image != null)
            {
                picProductImage.Image.Dispose();
                picProductImage.Image = null;
            }

            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
            {
                using (Image temp = Image.FromFile(path))
                {
                    picProductImage.Image = new Bitmap(temp);
                }
            }
        }

        private bool ValidateInputs(out decimal price)
        {
            errorProvider.Clear();
            bool isValid = true;
            price = 0;

            if (string.IsNullOrWhiteSpace(txtProductName.Text))
            {
                errorProvider.SetError(txtProductName, "Tên sản phẩm không được để trống.");
                isValid = false;
            }
            if (cboCategory.SelectedIndex < 0)
            {
                errorProvider.SetError(cboCategory, "Chưa chọn danh mục.");
                isValid = false;
            }
            if (!decimal.TryParse(txtPrice.Text.Trim(), out price) || price < 0)
            {
                errorProvider.SetError(txtPrice, "Đơn giá không hợp lệ.");
                isValid = false;
            }
            return isValid;
        }

        private void DgvInventory_SelectionChanged(object sender, EventArgs e)
        {
            if (_bindingSource != null && _bindingSource.Current is Product p)
            {
                txtProductId.Text = p.Id;
                txtProductName.Text = p.Name;
                cboCategory.SelectedItem = p.Category;
                txtPrice.Text = p.Price.ToString("0");
                numQuantity.Value = p.Quantity;
                _currentImagePath = p.ImagePath;
                LoadImageSafe(p.ImagePath);
                errorProvider.Clear();
            }
        }

        private void BtnAdd_Click(object sender, EventArgs e)
        {
            if (!ValidateInputs(out decimal price)) return;

            _products.Add(new Product
            {
                Id = string.Format("SP{0:D3}", _autoId++),
                Name = txtProductName.Text.Trim(),
                Category = cboCategory.SelectedItem.ToString(),
                Price = price,
                Quantity = (int)numQuantity.Value,
                ImagePath = _currentImagePath
            });
            ClearInputs();
        }

        private void BtnUpdate_Click(object sender, EventArgs e)
        {
            if (_bindingSource.Current is Product p)
            {
                if (!ValidateInputs(out decimal price)) return;

                p.Name = txtProductName.Text.Trim();
                p.Category = cboCategory.SelectedItem.ToString();
                p.Price = price;
                p.Quantity = (int)numQuantity.Value;
                p.ImagePath = _currentImagePath;
                _bindingSource.ResetCurrentItem();
                UpdateStatusStrip();
            }
        }

        private void BtnDelete_Click(object sender, EventArgs e)
        {
            if (_bindingSource.Current is Product p)
            {
                if (MessageBox.Show(string.Format("Bạn có chắc muốn xóa '{0}'?", p.Name), "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    _products.Remove(p);
                    ClearInputs();
                }
            }
        }

        private void ClearInputs()
        {
            txtProductId.Text = string.Format("SP{0:D3}", _autoId);
            txtProductName.Clear();
            cboCategory.SelectedIndex = -1;
            txtPrice.Clear();
            numQuantity.Value = 0;
            _currentImagePath = string.Empty;
            LoadImageSafe(null);
            errorProvider.Clear();
        }

        private static string EscapeCsv(string field)
        {
            if (string.IsNullOrEmpty(field)) return "";
            if (field.Contains(",") || field.Contains("\"") || field.Contains("\n"))
            {
                return "\"" + field.Replace("\"", "\"\"") + "\"";
            }
            return field;
        }

        private static List<string> ParseCsvLine(string line)
        {
            List<string> result = new List<string>();
            bool inQuotes = false;
            StringBuilder current = new StringBuilder();

            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (inQuotes)
                {
                    if (c == '\"' && i + 1 < line.Length && line[i + 1] == '\"')
                    {
                        current.Append('\"');
                        i++;
                    }
                    else if (c == '\"')
                    {
                        inQuotes = false;
                    }
                    else
                    {
                        current.Append(c);
                    }
                }
                else
                {
                    if (c == '\"')
                    {
                        inQuotes = true;
                    }
                    else if (c == ',')
                    {
                        result.Add(current.ToString());
                        current.Clear();
                    }
                    else
                    {
                        current.Append(c);
                    }
                }
            }
            result.Add(current.ToString());
            return result;
        }

        private void ExportCsv()
        {
            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Title = "Xuất báo cáo kho hàng ra file CSV";
                sfd.Filter = "CSV File (*.csv)|*.csv";
                sfd.FileName = "BaoCaoKho.csv";

                if (sfd.ShowDialog() == DialogResult.OK)
                {
                    StringBuilder sb = new StringBuilder();
                    sb.AppendLine("Id,Name,Category,Price,Quantity,ImagePath");
                    foreach (Product p in _products)
                    {
                        sb.AppendLine(string.Join(",",
                            EscapeCsv(p.Id),
                            EscapeCsv(p.Name),
                            EscapeCsv(p.Category),
                            p.Price.ToString("0.##"),
                            p.Quantity.ToString(),
                            EscapeCsv(p.ImagePath)));
                    }

                    File.WriteAllText(sfd.FileName, sb.ToString(), new UTF8Encoding(true));
                    MessageBox.Show("Xuất báo cáo CSV thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        private void ImportCsv()
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Title = "Chọn file CSV dữ liệu kho hàng";
                ofd.Filter = "CSV File (*.csv)|*.csv";

                if (ofd.ShowDialog() == DialogResult.OK)
                {
                    string[] lines = File.ReadAllLines(ofd.FileName, Encoding.UTF8);
                    _products.Clear();

                    foreach (string line in lines.Skip(1))
                    {
                        if (string.IsNullOrWhiteSpace(line)) continue;
                        List<string> cols = ParseCsvLine(line);
                        if (cols.Count >= 5)
                        {
                            decimal.TryParse(cols[3], out decimal price);
                            int.TryParse(cols[4], out int qty);

                            _products.Add(new Product
                            {
                                Id = cols[0],
                                Name = cols[1],
                                Category = cols[2],
                                Price = price,
                                Quantity = qty,
                                ImagePath = cols.Count > 5 ? cols[5] : string.Empty
                            });
                        }
                    }
                    _autoId = _products.Count + 1;
                    UpdateStatusStrip();
                    MessageBox.Show("Import dữ liệu CSV thành công!", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        private void OnFormClosingHandler(object sender, FormClosingEventArgs e)
        {
            if (this.MdiParent == null)
            {
                if (MessageBox.Show("Bạn có chắc chắn muốn thoát chương trình không?", "Xác nhận thoát",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.No)
                {
                    e.Cancel = true;
                }
            }
        }
    }
}

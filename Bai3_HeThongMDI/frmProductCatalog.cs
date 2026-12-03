namespace Bai3_HeThongMDI
{
    // Kế thừa trực tiếp từ frmInventoryManager (Bài 1 & Bài 2) theo đúng yêu cầu đề bài
    public partial class frmProductCatalog : frmInventoryManager
    {
        public frmProductCatalog()
        {
            InitializeComponent();
            this.Text = "Quản Lý Danh Mục Sản Phẩm & Kho Hàng (Form Con MDI)";
        }
    }
}

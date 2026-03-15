using QuanLyBanHang.Data;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using ClosedXML.Excel;
using System.Data;

namespace QuanLyBanHang
{
    public partial class frmHoaDon : Form
    {
        QLBHDbContext context = new QLBHDbContext();    // Khởi tạo biến ngữ cảnh CSDL 
        int id;                                         // Lấy mã hóa đơn (dùng cho Sửa và Xóa)
        public frmHoaDon()
        {
            InitializeComponent();
        }

        private void frmHoaDon_Load(object sender, EventArgs e)
        {
            dataGridView.AutoGenerateColumns = false;

            var hd = context.HoaDon
                .Select(r => new DanhSachHoaDon
                {
                    ID = r.ID,
                    NhanVienID = r.NhanVienID,
                    HoVaTenNhanVien = r.NhanVien.HoVaTen,
                    KhachHangID = r.KhachHangID,
                    HoVaTenKhachHang = r.KhachHang.HoVaTen,
                    NgayLap = r.NgayLap,
                    GhiChuHoaDon = r.GhiChuHoaDon,
                    TongTienHoaDon = r.HoaDon_ChiTiet
                        .Select(ct => (decimal?)ct.SoLuongBan * ct.DonGiaBan)
                        .Sum() ?? 0,
                    XemChiTiet = "Xem chi tiết"
                })
                .ToList();

            dataGridView.DataSource = hd;
        }

        private void btnLapHoaDon_Click(object sender, EventArgs e)
        {
            using (frmHoaDon_ChiTiet chiTiet = new frmHoaDon_ChiTiet())
            {
                chiTiet.ShowDialog();
            }
        }

        private void btnInHoaDon_Click(object sender, EventArgs e)
        {

        }

        private void btnSua_Click(object sender, EventArgs e)
        {
            id = Convert.ToInt32(dataGridView.CurrentRow.Cells["ID"].Value.ToString());
            using (frmHoaDon_ChiTiet chiTiet = new frmHoaDon_ChiTiet(id))
            {
                chiTiet.ShowDialog();
            }
        }

        private void btnXoa_Click(object sender, EventArgs e)
        {
            if (dataGridView.CurrentRow != null)
            {
                int id = Convert.ToInt32(dataGridView.CurrentRow.Cells["ID"].Value);

                DialogResult kq = MessageBox.Show(
                    "Bạn có chắc muốn xóa hóa đơn này không?",
                    "Xác nhận xóa",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (kq == DialogResult.Yes)
                {
                    // Lấy hóa đơn cần xóa
                    HoaDon hd = context.HoaDon.Find(id);

                    if (hd != null)
                    {
                        // Xóa chi tiết hóa đơn
                        var ct = context.HoaDon_ChiTiet.Where(r => r.HoaDonID == id).ToList();
                        context.HoaDon_ChiTiet.RemoveRange(ct);

                        // Xóa hóa đơn
                        context.HoaDon.Remove(hd);

                        // Lưu thay đổi
                        context.SaveChanges();
                    }

                    // Tải lại form
                    frmHoaDon_Load(sender, e);
                }
            }
        }

        private void btnThoat_Click(object sender, EventArgs e)
        {
            DialogResult thongbao;
            thongbao = MessageBox.Show("Bạn có chắc chắn muốn thoát không?", "Thông báo", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (thongbao == DialogResult.Yes)
            {
                Application.Exit();
            }
        }

        private void btnNhap_Click(object sender, EventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Title = "Nhập dữ liệu hóa đơn từ tập tin Excel";
            openFileDialog.Filter = "Tập tin Excel|*.xls;*.xlsx";
            openFileDialog.Multiselect = false;

            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    using (XLWorkbook workbook = new XLWorkbook(openFileDialog.FileName))
                    {
                        // Kiểm tra đủ 2 sheet
                        if (!workbook.Worksheets.Any(ws => ws.Name == "HoaDon") ||
                            !workbook.Worksheets.Any(ws => ws.Name == "HoaDon_ChiTiet"))
                        {
                            MessageBox.Show("Tập tin Excel phải có 2 sheet: HoaDon và HoaDon_ChiTiet.",
                                "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            return;
                        }

                        IXLWorksheet wsHoaDon = workbook.Worksheet("HoaDon");
                        IXLWorksheet wsChiTiet = workbook.Worksheet("HoaDon_ChiTiet");

                        DataTable tableHoaDon = new DataTable();
                        DataTable tableChiTiet = new DataTable();

                        // Đọc sheet HoaDon
                        bool firstRowHD = true;
                        string readRangeHD = "1:1";
                        foreach (IXLRow row in wsHoaDon.RowsUsed())
                        {
                            if (firstRowHD)
                            {
                                readRangeHD = string.Format("{0}:{1}", 1, row.LastCellUsed().Address.ColumnNumber);
                                foreach (IXLCell cell in row.Cells(readRangeHD))
                                    tableHoaDon.Columns.Add(cell.Value.ToString());
                                firstRowHD = false;
                            }
                            else
                            {
                                tableHoaDon.Rows.Add();
                                int cellIndex = 0;
                                foreach (IXLCell cell in row.Cells(readRangeHD))
                                {
                                    tableHoaDon.Rows[tableHoaDon.Rows.Count - 1][cellIndex] = cell.Value.ToString();
                                    cellIndex++;
                                }
                            }
                        }

                        // Đọc sheet HoaDon_ChiTiet
                        bool firstRowCT = true;
                        string readRangeCT = "1:1";
                        foreach (IXLRow row in wsChiTiet.RowsUsed())
                        {
                            if (firstRowCT)
                            {
                                readRangeCT = string.Format("{0}:{1}", 1, row.LastCellUsed().Address.ColumnNumber);
                                foreach (IXLCell cell in row.Cells(readRangeCT))
                                    tableChiTiet.Columns.Add(cell.Value.ToString());
                                firstRowCT = false;
                            }
                            else
                            {
                                tableChiTiet.Rows.Add();
                                int cellIndex = 0;
                                foreach (IXLCell cell in row.Cells(readRangeCT))
                                {
                                    tableChiTiet.Rows[tableChiTiet.Rows.Count - 1][cellIndex] = cell.Value.ToString();
                                    cellIndex++;
                                }
                            }
                        }

                        if (tableHoaDon.Rows.Count == 0)
                        {
                            MessageBox.Show("Sheet HoaDon không có dữ liệu.",
                                "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            return;
                        }

                        // Map ID cũ trong Excel -> ID mới trong database
                        Dictionary<int, int> hoaDonMap = new Dictionary<int, int>();

                        foreach (DataRow r in tableHoaDon.Rows)
                        {
                            HoaDon hd = new HoaDon();
                            int oldHoaDonID = Convert.ToInt32(r["ID"]);
                            hd.NhanVienID = Convert.ToInt32(r["NhanVienID"]);
                            hd.KhachHangID = Convert.ToInt32(r["KhachHangID"]);
                            hd.NgayLap = Convert.ToDateTime(r["NgayLap"]);
                            hd.GhiChuHoaDon = string.IsNullOrWhiteSpace(r["GhiChuHoaDon"].ToString())
                                ? null
                                : r["GhiChuHoaDon"].ToString();

                            context.HoaDon.Add(hd);
                            context.SaveChanges();

                            hoaDonMap.Add(oldHoaDonID, hd.ID);
                        }

                        foreach (DataRow r in tableChiTiet.Rows)
                        {
                            int oldHoaDonID = Convert.ToInt32(r["HoaDonID"]);

                            if (!hoaDonMap.ContainsKey(oldHoaDonID))
                                continue;

                            HoaDon_ChiTiet ct = new HoaDon_ChiTiet();
                            ct.HoaDonID = hoaDonMap[oldHoaDonID];
                            ct.SanPhamID = Convert.ToInt32(r["SanPhamID"]);
                            ct.SoLuongBan = Convert.ToInt16(r["SoLuongBan"]);
                            ct.DonGiaBan = Convert.ToInt32(r["DonGiaBan"]);

                            context.HoaDon_ChiTiet.Add(ct);
                        }

                        context.SaveChanges();

                        MessageBox.Show("Đã nhập dữ liệu hóa đơn và chi tiết hóa đơn thành công.",
                            "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);

                        frmHoaDon_Load(sender, e);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Lỗi",
                        MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                }
            }
        }

        private void btnXuat_Click(object sender, EventArgs e)
        {
            SaveFileDialog saveFileDialog = new SaveFileDialog();
            saveFileDialog.Title = "Xuất dữ liệu hóa đơn ra tập tin Excel";
            saveFileDialog.Filter = "Tập tin Excel|*.xls;*.xlsx";
            saveFileDialog.FileName = "HoaDon_" + DateTime.Now.ToShortDateString().Replace("/", "_") + ".xlsx";

            if (saveFileDialog.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    // Sheet HoaDon
                    DataTable tableHoaDon = new DataTable();
                    tableHoaDon.Columns.AddRange(new DataColumn[5]
                    {
                        new DataColumn("ID", typeof(int)),
                        new DataColumn("NhanVienID", typeof(int)),
                        new DataColumn("KhachHangID", typeof(int)),
                        new DataColumn("NgayLap", typeof(DateTime)),
                        new DataColumn("GhiChuHoaDon", typeof(string))
                    });

                    var hoaDon = context.HoaDon.ToList();
                    foreach (var hd in hoaDon)
                    {
                        tableHoaDon.Rows.Add(
                            hd.ID,
                            hd.NhanVienID,
                            hd.KhachHangID,
                            hd.NgayLap,
                            hd.GhiChuHoaDon
                        );
                    }

                    // Sheet HoaDon_ChiTiet
                    DataTable tableChiTiet = new DataTable();
                    tableChiTiet.Columns.AddRange(new DataColumn[5]
                    {
                        new DataColumn("ID", typeof(int)),
                        new DataColumn("HoaDonID", typeof(int)),
                        new DataColumn("SanPhamID", typeof(int)),
                        new DataColumn("SoLuongBan", typeof(short)),
                        new DataColumn("DonGiaBan", typeof(int))
                    });

                    var chiTiet = context.HoaDon_ChiTiet.ToList();
                    foreach (var ct in chiTiet)
                    {
                        tableChiTiet.Rows.Add(
                            ct.ID,
                            ct.HoaDonID,
                            ct.SanPhamID,
                            ct.SoLuongBan,
                            ct.DonGiaBan
                        );
                    }

                    using (XLWorkbook wb = new XLWorkbook())
                    {
                        var sheetHoaDon = wb.Worksheets.Add(tableHoaDon, "HoaDon");
                        sheetHoaDon.Columns().AdjustToContents();

                        var sheetChiTiet = wb.Worksheets.Add(tableChiTiet, "HoaDon_ChiTiet");
                        sheetChiTiet.Columns().AdjustToContents();

                        wb.SaveAs(saveFileDialog.FileName);
                    }

                    MessageBox.Show("Đã xuất dữ liệu hóa đơn ra tập tin Excel thành công.",
                        "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message, "Lỗi",
                        MessageBoxButtons.OK, MessageBoxIcon.Exclamation);
                }
            }
        }
    }
}

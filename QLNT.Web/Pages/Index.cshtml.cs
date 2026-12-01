using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace QLNT.Web.Pages;

// Nạp danh mục và phục vụ các yêu cầu báo giá, kiểm tra voucher từ trang giỏ hàng.
public sealed class IndexModel : PageModel
{
    private readonly DatThuocBUS bus = new();
    public List<Thuoc> Thuoc { get; private set; } = [];
    public Dictionary<string, decimal> GiamTheoThuoc { get; private set; } =
        new(StringComparer.OrdinalIgnoreCase);
    public string? Loi { get; private set; }
    public List<LoaiThuoc> LoaiThuoc { get; private set; } = [];

    public void OnGet() => NapThuoc();

    // Trả kết quả kiểm tra voucher để trang giỏ hiển thị phản hồi ngay.
    public IActionResult OnGetVoucher(string? ma)
    {
        var ketQua = bus.XemVoucher(ma);
        return new JsonResult(new { hopLe = ketQua.HopLe, phanTram = ketQua.PhanTram, thongBao = ketQua.ThongBao });
    }

    // Đọc các cặp mã thuốc:số lượng rồi chuyển cho BUS tính giá trên máy chủ.
    public IActionResult OnGetGia(string? gio, string? maVoucher)
    {
        var dong = new List<DongDatThuoc>();
        foreach (string muc in (gio ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            string[] phan = muc.Split(':');
            if (phan.Length != 2 || !int.TryParse(phan[1], out int soLuong) || soLuong is < 1 or > 999)
                return new JsonResult(new { hopLe = false, thongBao = "Giỏ hàng không hợp lệ." });
            dong.Add(new DongDatThuoc { MaThuoc = phan[0], SoLuong = soLuong });
        }
        (GiaDonDatThuoc? gia, string thongBao) = bus.TinhGia(dong, maVoucher);
        if (gia == null) return new JsonResult(new { hopLe = false, thongBao });
        return new JsonResult(new
        {
            // Gửi cả tổng tiền và mức giảm theo từng thuốc để giao diện trình bày chi tiết.
            hopLe = true, gia.TongGoc, gia.GiamSanPham, gia.GiamHoaDon,
            gia.TongThanhToan, gia.PhanTramGiamHoaDon, gia.MaVoucher, gia.MaCTKMHD, gia.MucTienHD,
            cacDong = gia.ThanhTienTheoThuoc.Select(x => new { ma = x.Key, thanhTien = x.Value,
                phanTramGiam = gia.PhanTramGiamTheoThuoc[x.Key] })
        });
    }

    private void NapThuoc()
    {
        try
        {
            // Làm mới danh sách trước khi lọc thuốc còn hàng và còn hạn để giá và tồn hiển thị theo dữ liệu mới.
            ThuocBUS.TaiLai();
            Thuoc = bus.TimThuoc(string.Empty).Cast<Thuoc>()
                .OrderBy(t => t.TenThuoc).ToList();
            LoaiThuoc = new LoaiThuocBUS().LayTatCa().Cast<LoaiThuoc>().OrderBy(l => l.TenLoai).ToList();
            // Nạp lại chương trình giảm theo sản phẩm để hiển thị nhãn giảm giá trên thẻ thuốc.
            KMSanPhamBUS.TaiLai();
            CTKhuyenMaiBUS.TaiLai();
            var khuyenMai = new KMSanPhamBUS();
            GiamTheoThuoc = Thuoc.ToDictionary(t => t.MaThuoc,
                t => khuyenMai.LayPhanTramGiam(t.MaThuoc, DateTime.Today),
                StringComparer.OrdinalIgnoreCase);
        }
        catch
        {
            Loi = "Không tải được danh sách thuốc. Kiểm tra SQL Server và thử lại.";
        }
    }
}

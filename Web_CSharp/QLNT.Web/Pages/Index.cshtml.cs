using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QLNT.Web.DatThuoc;

namespace QLNT.Web.Pages;

// Xử lý phần máy chủ của trang danh mục thuốc.
public sealed class IndexModel : PageModel
{
    private readonly WebDatThuocBUS bus = new WebDatThuocBUS();
    public List<Thuoc> Thuoc { get; private set; } = new List<Thuoc>();
    // Tra phần trăm giảm theo mã thuốc để hiện nhãn trên từng thẻ.
    public Dictionary<string, decimal> GiamTheoThuoc { get; private set; } =
        new(StringComparer.OrdinalIgnoreCase);
    public string? Loi { get; private set; }
    public List<LoaiThuoc> LoaiThuoc { get; private set; } = new List<LoaiThuoc>();

    // Khi khách mở trang, nạp dữ liệu trước khi Razor dựng giao diện.
    public void OnGet()
    {
        NapThuoc();
    }

    // Nhận mã voucher và trả JSON gồm trạng thái hợp lệ, phần trăm giảm và thông báo.
    public IActionResult OnGetVoucher(string? ma)
    {
        var ketQua = bus.XemVoucher(ma);
        return new JsonResult(new
        {
            hopLe = ketQua.HopLe,
            phanTram = ketQua.PhanTram,
            thongBao = ketQua.ThongBao
        });
    }

    // Nhận giỏ hàng dạng mã:số lượng, ví dụ TH0001:2,TH0002:1.
    public IActionResult OnGetGia(string? gio, string? maVoucher)
    {
        var danhSachDat = new List<DongDatThuoc>();
        string chuoiGioHang = gio ?? string.Empty;
        string[] cacMuc = chuoiGioHang.Split(',', StringSplitOptions.RemoveEmptyEntries);
        foreach (string muc in cacMuc)
        {
            // Tách mã thuốc và số lượng của một dòng, rồi kiểm tra số lượng từ 1 đến 999.
            string[] phan = muc.Split(':');
            if (phan.Length != 2 || !int.TryParse(phan[1], out int soLuong) || soLuong < 1 || soLuong > 999)
            {
                return new JsonResult(new { hopLe = false, thongBao = "Giỏ hàng không hợp lệ." });
            }

            var dong = new DongDatThuoc();
            dong.MaThuoc = phan[0];
            dong.SoLuong = soLuong;
            danhSachDat.Add(dong);
        }

        // Đưa danh sách thuốc và voucher cho BUS tính báo giá.
        var ketQua = bus.TinhGia(danhSachDat, maVoucher);
        GiaDonDatThuoc? gia = ketQua.Gia;
        // Nếu BUS chưa tính được giá, gửi lý do để giỏ hàng hiện cho khách.
        if (gia == null)
        {
            return new JsonResult(new { hopLe = false, thongBao = ketQua.ThongBao });
        }

        // Đổi dữ liệu theo mã thuốc thành danh sách gồm mã, thành tiền và phần trăm giảm để gửi về trình duyệt.
        var cacDong = gia.ThanhTienTheoThuoc.Select(dong => new
        {
            ma = dong.Key,
            thanhTien = dong.Value,
            phanTramGiam = gia.PhanTramGiamTheoThuoc[dong.Key]
        });
        return new JsonResult(new
        {
            hopLe = true,
            gia.TongGoc,
            gia.GiamSanPham,
            gia.GiamHoaDon,
            gia.TongThanhToan,
            gia.PhanTramGiamHoaDon,
            gia.MaVoucher,
            gia.MaCTKMHD,
            gia.MucTienHD,
            cacDong
        });
    }

    // Nạp thuốc còn bán được và các loại thuốc để dựng danh mục, sau đó lấy mức giảm đang áp dụng.
    private void NapThuoc()
    {
        try
        {
            ThuocBUS.TaiLai();
            Thuoc = bus.TimThuoc(string.Empty).Cast<Thuoc>()
                .OrderBy(t => t.TenThuoc).ToList();
            var loaiThuocBUS = new LoaiThuocBUS();
            LoaiThuoc = loaiThuocBUS.LayTatCa().Cast<LoaiThuoc>().OrderBy(loai => loai.TenLoai).ToList();

            KMSanPhamBUS.TaiLai();
            CTKhuyenMaiBUS.TaiLai();
            var khuyenMai = new KMSanPhamBUS();
            var giamTheoThuoc = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            foreach (Thuoc thuoc in Thuoc)
            {
                decimal phanTramGiam = khuyenMai.LayPhanTramGiam(thuoc.MaThuoc, DateTime.Today);
                giamTheoThuoc.Add(thuoc.MaThuoc, phanTramGiam);
            }

            GiamTheoThuoc = giamTheoThuoc;
        }
        catch
        {
            Loi = "Không tải được danh sách thuốc. Kiểm tra SQL Server và thử lại.";
        }
    }
}

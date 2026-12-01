using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QLNT.Web.Services;

namespace QLNT.Web.Pages;

// Hiển thị trang thanh toán và nhận yêu cầu đặt thuốc từ biểu mẫu.
public sealed class GioHangModel : PageModel
{
    private readonly DatThuocBUS bus = new();
    public List<Thuoc> Thuoc { get; private set; } = [];
    public string? Loi { get; private set; }
    public bool DaTaiThuoc { get; private set; }

    // Các thuộc tính BindProperty nhận thông tin người đặt từ biểu mẫu POST.
    [BindProperty] public string HoTen { get; set; } = string.Empty;
    [BindProperty] public string SDT { get; set; } = string.Empty;
    [BindProperty] public string DiaChi { get; set; } = string.Empty;
    [BindProperty] public string? GhiChu { get; set; }
    [BindProperty] public string? MaVoucher { get; set; }
    [BindProperty] public string PhuongThucThanhToan { get; set; } = PhuongThucThanhToanCode.TaiCuaHang;
    public bool LaPost => HttpContext.Request.Method == "POST";

    // Khi POST bị từ chối, trả lại số lượng vừa gửi để khách chỉnh sửa.
    public string SoLuongDaNhap(string maThuoc) =>
        HttpContext.Request.Method == "POST"
            ? HttpContext.Request.Form[$"soluong-{maThuoc}"].ToString()
            : "0";

    public void OnGet() => NapThuoc();

    public IActionResult OnPost()
    {
        NapThuoc();
        if (Loi != null)
            return Page();
        // Đọc các ô số lượng theo tiền tố tên trường và đối chiếu với danh mục có thể đặt.
        const string prefix = "soluong-";
        var thuocTheoMa = Thuoc.ToDictionary(thuoc => thuoc.MaThuoc, StringComparer.OrdinalIgnoreCase);
        var cacDong = new List<DongDatThuoc>();
        foreach (var muc in Request.Form)
        {
            if (!muc.Key.StartsWith(prefix, StringComparison.Ordinal) || muc.Value.ToString() == "0")
                continue;
            string maThuoc = muc.Key[prefix.Length..];
            if (!thuocTheoMa.TryGetValue(maThuoc, out Thuoc? thuoc))
            {
                Loi = "Có thuốc trong giỏ đã hết hàng hoặc không còn đặt được. Hãy kiểm tra lại giỏ hàng.";
                return Page();
            }
            if (muc.Value.Count != 1 || !int.TryParse(muc.Value[0], out int soLuong) || soLuong < 1)
            {
                Loi = $"Số lượng của {thuoc.TenThuoc} không hợp lệ.";
                return Page();
            }
            cacDong.Add(new DongDatThuoc { MaThuoc = thuoc.MaThuoc, TenThuoc = thuoc.TenThuoc, SoLuong = soLuong });
        }

        // Giao cho BUS kiểm tra lại dữ liệu, tính giá và lưu đơn cùng cập nhật tồn kho.
        KetQuaDatThuoc ketQua = bus.Dat(new DonDatThuoc
        {
            HoTen = HoTen, SDT = SDT, DiaChi = DiaChi, GhiChu = GhiChu,
            MaVoucher = MaVoucher, PhuongThucThanhToan = PhuongThucThanhToan
        }, cacDong);
        if (!ketQua.ThanhCong || ketQua.MaDon is not int maDon)
        {
            Loi = ketQua.ThongBao;
            return Page();
        }
        // Ghi bản tóm tắt đơn đã lưu vào phiên để trang Đơn đã đặt hiển thị lại.
        var donDaDat = HttpContext.Session.GetDonDaDat();
        donDaDat.Insert(0, new DonDaDat(maDon, DateTime.Now, PhuongThucThanhToan,
            cacDong.Select(dong => new ThuocDaDat(dong.TenThuoc, dong.SoLuong)).ToList()));
        HttpContext.Session.SetDonDaDat(donDaDat.Take(20));
        // Đánh dấu đơn vừa tạo cho lần tải trang xác nhận sau khi chuyển hướng.
        TempData["DonVuaDat"] = maDon;
        return RedirectToPage("/DonHang", new { id = maDon });
    }

    // Nạp tên, giá và tồn hiện tại để trang giỏ dựng lại các thuốc đã chọn.
    private void NapThuoc()
    {
        try
        {
            ThuocBUS.TaiLai();
            Thuoc = bus.TimThuoc(string.Empty).Cast<Thuoc>().OrderBy(t => t.TenThuoc).ToList();
            DaTaiThuoc = true;
        }
        catch
        {
            Loi = "Không tải được giỏ hàng. Hãy thử lại khi kết nối SQL Server hoạt động.";
        }
    }
}

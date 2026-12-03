using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using QLNT.Web.DatThuoc;
using QLNT.Web.Services;

namespace QLNT.Web.Pages;

// Nạp giỏ hàng và xử lý khi khách xác nhận đặt thuốc.
public sealed class GioHangModel : PageModel
{
    private readonly WebDatThuocBUS bus = new WebDatThuocBUS();
    public List<Thuoc> Thuoc { get; private set; } = new List<Thuoc>();
    public string? Loi { get; private set; }
    public bool DaTaiThuoc { get; private set; }

    // BindProperty nhận các trường gửi từ biểu mẫu và gán vào thuộc tính cùng tên.
    [BindProperty] public string HoTen { get; set; } = string.Empty;
    [BindProperty] public string SDT { get; set; } = string.Empty;
    [BindProperty] public string DiaChi { get; set; } = string.Empty;
    [BindProperty] public string? GhiChu { get; set; }
    [BindProperty] public string? MaVoucher { get; set; }
    [BindProperty] public string PhuongThucThanhToan { get; set; } = PhuongThucThanhToanCode.TaiCuaHang;
    public bool LaPost => HttpContext.Request.Method == "POST";

    // Đọc lại số lượng khách vừa gửi để giữ giỏ khi phải hiện lại biểu mẫu.
    public string SoLuongDaNhap(string maThuoc)
    {
        if (LaPost)
        {
            return Request.Form[$"soluong-{maThuoc}"].ToString();
        }

        return "0";
    }

    // Nạp danh sách thuốc cho trang giỏ khi khách mở trang.
    public void OnGet()
    {
        NapThuoc();
    }

    // Xử lý biểu mẫu sau khi khách bấm xác nhận gửi đơn.
    public IActionResult OnPost()
    {
        NapThuoc();
        if (Loi != null)
        {
            return Page();
        }

        // Ô số lượng có tên dạng soluong-MÃTHUỐC. Dùng tiền tố để nhận ra các ô này trong biểu mẫu.
        const string tienTo = "soluong-";
        // Tra nhanh thuốc còn đặt được theo mã, không phân biệt chữ hoa thường.
        var thuocTheoMa = Thuoc.ToDictionary(thuoc => thuoc.MaThuoc, StringComparer.OrdinalIgnoreCase);
        var cacDong = new List<DongDatThuoc>();
        foreach (var muc in Request.Form)
        {
            // Bỏ qua trường khác và ô có giá trị 0 vì chúng không phải thuốc khách muốn đặt.
            if (!muc.Key.StartsWith(tienTo, StringComparison.Ordinal) || muc.Value.ToString() == "0")
            {
                continue;
            }

            string maThuoc = muc.Key.Substring(tienTo.Length);
            // Từ chối nếu thuốc đã biến mất khỏi danh sách còn bán được.
            if (!thuocTheoMa.TryGetValue(maThuoc, out Thuoc? thuoc))
            {
                Loi = "Có thuốc trong giỏ đã hết hàng hoặc không còn đặt được. Hãy kiểm tra lại giỏ hàng.";
                return Page();
            }
            // Mỗi mã phải gửi đúng một giá trị số lượng nguyên dương.
            if (muc.Value.Count != 1 || !int.TryParse(muc.Value[0], out int soLuong) || soLuong < 1)
            {
                Loi = $"Số lượng của {thuoc.TenThuoc} không hợp lệ.";
                return Page();
            }
            var dong = new DongDatThuoc
            {
                MaThuoc = thuoc.MaThuoc,
                TenThuoc = thuoc.TenThuoc,
                SoLuong = soLuong
            };
            cacDong.Add(dong);
        }

        // Gom thông tin nhận hàng, voucher và phương thức thanh toán thành đơn mới.
        var donMoi = new DonDatThuoc
        {
            HoTen = HoTen,
            SDT = SDT,
            DiaChi = DiaChi,
            GhiChu = GhiChu,
            MaVoucher = MaVoucher,
            PhuongThucThanhToan = PhuongThucThanhToan
        };
        // BUS kiểm tra và tính lại giá trước khi DAO lưu đơn, lưu chi tiết và trừ tồn.
        var ketQua = bus.Dat(donMoi, cacDong);
        if (!ketQua.ThanhCong || !ketQua.MaDon.HasValue)
        {
            Loi = ketQua.ThongBao;
            return Page();
        }
        // Lấy mã đơn đã lưu để tạo bản tóm tắt cho lịch sử trong phiên hiện tại.
        int maDon = ketQua.MaDon.Value;
        List<DonDaDat> lichSu = HttpContext.Session.GetDonDaDat();
        DateTime ngayDat = DateTime.Now;
        var thuocDaDat = new List<ThuocDaDat>();
        foreach (DongDatThuoc dong in cacDong)
        {
            thuocDaDat.Add(new ThuocDaDat(dong.TenThuoc, dong.SoLuong));
        }

        var donDaDat = new DonDaDat(maDon, ngayDat, PhuongThucThanhToan, thuocDaDat);
        lichSu.Insert(0, donDaDat);
        // Chỉ giữ 20 đơn gần nhất trong phiên. Đơn đầy đủ đã được lưu ở cơ sở dữ liệu.
        HttpContext.Session.SetDonDaDat(lichSu.Take(20));
        // Đánh dấu mã vừa đặt để trang đơn hàng hiện thông báo thành công sau khi chuyển trang.
        TempData["DonVuaDat"] = maDon;
        return RedirectToPage("/DonHang", new { id = maDon });
    }

    // Lấy dữ liệu thuốc mới nhất để giỏ dùng tên, giá và tồn kho hiện tại.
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

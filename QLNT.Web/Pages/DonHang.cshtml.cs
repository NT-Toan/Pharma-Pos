using Microsoft.AspNetCore.Mvc.RazorPages;
using QLNT.Web.Services;

namespace QLNT.Web.Pages;

// Hiển thị các đơn được ghi nhận trong phiên của người đang truy cập.
public sealed class DonHangModel : PageModel
{
    public List<DonDaDat> DonHang { get; private set; } = [];
    public DonDaDat? DonDangXem { get; private set; }
    public bool VuaDat { get; private set; }

    public void OnGet(int? id)
    {
        DonHang = HttpContext.Session.GetDonDaDat();
        // Chọn đơn theo mã trên URL hoặc lấy đơn mới nhất khi chưa chọn.
        DonDangXem = id.HasValue ? DonHang.Find(don => don.MaDon == id) : DonHang.FirstOrDefault();
        // Chỉ hiện thông báo thành công khi mã đơn khớp với lần đặt vừa hoàn tất.
        VuaDat = DonDangXem != null && TempData["DonVuaDat"] is int maDon && maDon == DonDangXem.MaDon;
    }

    // Chuyển mã thanh toán nghiệp vụ thành tên hiển thị cho khách.
    public static string TenThanhToan(string code) => code switch
    {
        PhuongThucThanhToanCode.Online => "Chuyển khoản online",
        PhuongThucThanhToanCode.COD => "Thanh toán khi giao hàng",
        _ => "Thanh toán tại cửa hàng"
    };
}

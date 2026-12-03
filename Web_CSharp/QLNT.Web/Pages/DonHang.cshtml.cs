using Microsoft.AspNetCore.Mvc.RazorPages;
using QLNT.Web.Services;

namespace QLNT.Web.Pages;

// Đọc lịch sử đặt thuốc của phiên hiện tại để hiển thị trang Đơn đã đặt.
public sealed class DonHangModel : PageModel
{
    public List<DonDaDat> DonHang { get; private set; } = new List<DonDaDat>();
    public DonDaDat? DonDangXem { get; private set; }
    public bool VuaDat { get; private set; }

    // id là mã đơn trên URL. Nếu không có id, mặc định chọn đơn gần nhất.
    public void OnGet(int? id)
    {
        // Lấy các bản tóm tắt đơn đã ghi vào phiên của người đang truy cập.
        DonHang = HttpContext.Session.GetDonDaDat();
        if (id.HasValue)
        {
            DonDangXem = DonHang.Find(don => don.MaDon == id.Value);
        }
        else
        {
            DonDangXem = DonHang.FirstOrDefault();
        }

        VuaDat = false;
        if (DonDangXem != null)
        {
            // Chỉ bật thông báo thành công nếu đơn đang xem trùng mã vừa đặt trong TempData.
            int? maDonVuaDat = TempData["DonVuaDat"] as int?;
            VuaDat = maDonVuaDat == DonDangXem.MaDon;
        }
    }

    // Đổi mã phương thức thanh toán thành chữ dễ đọc trên giao diện.
    public static string TenThanhToan(string code)
    {
        if (code == PhuongThucThanhToanCode.Online)
        {
            return "Chuyển khoản online";
        }

        if (code == PhuongThucThanhToanCode.COD)
        {
            return "Thanh toán khi giao hàng";
        }

        return "Thanh toán tại cửa hàng";
    }
}

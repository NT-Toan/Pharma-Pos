// Dùng ArrayList để nhận danh sách trả về từ ThuocBUS.
using System.Collections;

namespace QLNT.Web.DatThuoc;

// Xử lý nghiệp vụ đặt thuốc trên web trước khi giao việc lưu đơn cho DAO.
public sealed class WebDatThuocBUS
{
    // Dùng ThuocBUS để tìm thuốc và đọc dữ liệu theo mã.
    private readonly ThuocBUS thuocBUS = new ThuocBUS();
    // Dùng DAO để lưu đơn đặt thuốc và trừ tồn kho trong SQL Server.
    private readonly WebDatThuocDAO dao = new WebDatThuocDAO();

    // Tìm thuốc theo từ khóa rồi lọc ra những thuốc khách còn đặt được.
    public ArrayList TimThuoc(string? tuKhoa)
    {
        // Khi từ khóa là null, truyền chuỗi rỗng cho hàm tìm kiếm.
        ArrayList danhSach = thuocBUS.TimKiem(tuKhoa ?? string.Empty);
        ArrayList ketQua = new ArrayList();
        foreach (Thuoc thuoc in danhSach)
        {
            // Bỏ qua thuốc hết hàng.
            if (thuoc.SoLuong <= 0)
            {
                continue;
            }

            // Bỏ qua thuốc có hạn sử dụng trước hôm nay. Thuốc còn hạn đến hôm nay vẫn được giữ lại.
            if (thuoc.HSD.HasValue && thuoc.HSD.Value.Date < DateTime.Today)
            {
                continue;
            }

            // Thêm thuốc đã qua hai bước kiểm tra vào kết quả trả về Web.
            ketQua.Add(thuoc);
        }

        return ketQua;
    }

    // Tính báo giá từ các thuốc trong giỏ. Khi gặp lỗi, trả về giá null và thông báo để Web hiển thị.
    public (GiaDonDatThuoc? Gia, string ThongBao) TinhGia(IEnumerable<DongDatThuoc> cacDong, string? maVoucher)
    {
        try
        {
            ThuocBUS.TaiLai();
            // Nạp lại khuyến mãi theo thuốc, theo hóa đơn, voucher và chương trình để tính theo dữ liệu mới.
            KMSanPhamBUS.TaiLai();
            KMHoaDonBUS.TaiLai();
            KMVoucherBUS.TaiLai();
            CTKhuyenMaiBUS.TaiLai();
            // Chuẩn bị dữ liệu cho hàm tính tiền đang dùng chung với hóa đơn.
            var chiTiet = new List<DongHoaDonDuThao>();
            var maDaCo = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (DongDatThuoc dong in cacDong)
            {
                // Mỗi thuốc phải có từ 1 đến 999 đơn vị. HashSet giúp phát hiện hai dòng có cùng mã, kể cả khi khác chữ hoa thường.
                if (dong.SoLuong < 1 || dong.SoLuong > 999 || !maDaCo.Add(dong.MaThuoc))
                {
                    return (null, "Số lượng hoặc mã thuốc trong giỏ không hợp lệ.");
                }

                // Đọc thông tin thuốc theo mã từ dữ liệu của hệ thống.
                Thuoc? thuoc = thuocBUS.LayTheoMa(dong.MaThuoc);
                if (thuoc == null)
                {
                    return (null, $"Không tìm thấy thuốc {dong.MaThuoc}.");
                }

                // Tạo dòng tạm để tính tiền và giảm giá. Đây chưa phải dòng chi tiết hóa đơn đã lưu.
                var dongHoaDon = new DongHoaDonDuThao(thuoc);
                dongHoaDon.SoLuong = dong.SoLuong;
                chiTiet.Add(dongHoaDon);
            }

            if (chiTiet.Count == 0 || chiTiet.Count > 30)
            {
                return (null, "Chọn từ 1 đến 30 loại thuốc.");
            }

            var hoaDonBUS = new HoaDonBUS();
            // Tính giá theo ngày hiện tại. Tham số khách hàng là null vì web đặt thuốc với vai trò khách vãng lai.
            KetQuaTinhHoaDon ketQuaTinh = hoaDonBUS.TinhTienDuThao(chiTiet, DateTime.Today, null, maVoucher);
            if (!ketQuaTinh.ThanhCong)
            {
                return (null, ketQuaTinh.ThongBao);
            }

            // Lưu thành tiền và phần trăm giảm theo mã thuốc để Web và DAO tra cứu từng dòng.
            var thanhTienTheoThuoc = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            var phanTramGiamTheoThuoc = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);
            foreach (DongHoaDonDuThao dong in chiTiet)
            {
                string maThuoc = dong.Thuoc.MaThuoc;
                thanhTienTheoThuoc.Add(maThuoc, dong.ThanhTien);
                phanTramGiamTheoThuoc.Add(maThuoc, dong.PhanTramGiam);
            }

            // Gom tổng trước giảm, các khoản giảm, tổng phải trả và thông tin khuyến mãi thành báo giá.
            var gia = new GiaDonDatThuoc
            {
                TongGoc = ketQuaTinh.TongGoc,
                GiamSanPham = ketQuaTinh.TienGiamSanPham,
                GiamHoaDon = ketQuaTinh.TienGiamHoaDon,
                PhanTramGiamHoaDon = ketQuaTinh.PhanTramGiamHoaDon,
                TongThanhToan = ketQuaTinh.TongTien,
                MaVoucher = ketQuaTinh.MaVoucher,
                MaCTKMHD = ketQuaTinh.MaCTKMHD,
                MucTienHD = ketQuaTinh.MucTienHD,
                ThanhTienTheoThuoc = thanhTienTheoThuoc,
                PhanTramGiamTheoThuoc = phanTramGiamTheoThuoc
            };
            return (gia, string.Empty);
        }
        catch (Exception ex)
        {
            return (null, $"Chưa tính được giá đơn: {ex.Message}");
        }
    }

    // Kiểm tra thông tin nhận hàng và giỏ thuốc, tính lại giá rồi gửi đơn cho DAO.
    public KetQuaDatThuoc Dat(DonDatThuoc don, IEnumerable<DongDatThuoc> cacDong)
    {
        // Yêu cầu có đối tượng đơn và danh sách thuốc trước khi xử lý.
        ArgumentNullException.ThrowIfNull(don);
        ArgumentNullException.ThrowIfNull(cacDong);
        // Bỏ khoảng trắng đầu cuối. Họ tên, số điện thoại và địa chỉ bị thiếu được đổi thành chuỗi rỗng để kiểm tra bên dưới.
        don.HoTen = don.HoTen?.Trim() ?? string.Empty;
        don.SDT = don.SDT?.Trim() ?? string.Empty;
        don.DiaChi = don.DiaChi?.Trim() ?? string.Empty;
        don.GhiChu = don.GhiChu?.Trim();
        don.MaVoucher = don.MaVoucher?.Trim();
        if (don.HoTen.Length < 2 || don.HoTen.Length > 100)
        {
            return KetQuaDatThuoc.Loi("Họ tên cần từ 2 đến 100 ký tự.");
        }

        // Số điện thoại phải có từ 9 đến 15 ký tự và tất cả phải là chữ số.
        if (don.SDT.Length < 9 || don.SDT.Length > 15 || !don.SDT.All(char.IsDigit))
        {
            return KetQuaDatThuoc.Loi("Số điện thoại cần 9 đến 15 chữ số.");
        }

        if (don.DiaChi.Length < 5 || don.DiaChi.Length > 200)
        {
            return KetQuaDatThuoc.Loi("Địa chỉ cần từ 5 đến 200 ký tự.");
        }

        if (don.GhiChu?.Length > 500)
        {
            return KetQuaDatThuoc.Loi("Ghi chú tối đa 500 ký tự.");
        }

        if (don.MaVoucher?.Length > 20)
        {
            return KetQuaDatThuoc.Loi("Mã voucher tối đa 20 ký tự.");
        }

        // Chỉ chấp nhận chuyển khoản online, trả tại cửa hàng hoặc trả khi nhận hàng (COD).
        string phuongThuc = don.PhuongThucThanhToan;
        if (phuongThuc != PhuongThucThanhToanCode.Online &&
            phuongThuc != PhuongThucThanhToanCode.TaiCuaHang &&
            phuongThuc != PhuongThucThanhToanCode.COD)
        {
            return KetQuaDatThuoc.Loi("Hãy chọn phương thức thanh toán hợp lệ.");
        }

        // Tạo danh sách để kiểm tra số loại thuốc và dùng cùng dữ liệu đó khi báo giá, lưu đơn.
        List<DongDatThuoc> chiTiet = cacDong.ToList();
        if (chiTiet.Count == 0 || chiTiet.Count > 30)
            return KetQuaDatThuoc.Loi("Chọn từ 1 đến 30 loại thuốc.");
        var maDaCo = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        // Ghi nhận mã trùng nhưng vẫn kiểm tra các dòng còn lại để ưu tiên báo lỗi số lượng nếu có.
        bool trungMaThuoc = false;
        foreach (DongDatThuoc dong in chiTiet)
        {
            if (string.IsNullOrWhiteSpace(dong.MaThuoc) || dong.SoLuong < 1 || dong.SoLuong > 999)
            {
                return KetQuaDatThuoc.Loi("Số lượng mỗi thuốc cần từ 1 đến 999.");
            }

            if (!maDaCo.Add(dong.MaThuoc))
            {
                trungMaThuoc = true;
            }
        }

        if (trungMaThuoc)
        {
            return KetQuaDatThuoc.Loi("Một loại thuốc chỉ được chọn một lần.");
        }

        try
        {
            // Tính giá một lần nữa khi khách bấm đặt, vì giá hoặc khuyến mãi có thể đã đổi sau lúc xem giỏ.
            (GiaDonDatThuoc? gia, string thongBao) = TinhGia(chiTiet, don.MaVoucher);
            if (gia == null)
            {
                return KetQuaDatThuoc.Loi(thongBao);
            }

            // DAO ghi đơn, ghi chi tiết đơn đặt thuốc và trừ tồn kho trong một giao dịch, sau đó trả mã đơn mới.
            int maDon = dao.Them(don, chiTiet, gia);
            ThuocBUS.TaiLai();
            // Báo thành công sau khi DAO lưu đơn và BUS nạp lại dữ liệu thuốc.
            return KetQuaDatThuoc.Ok(maDon);
        }
        // Trả lý do cụ thể cho lỗi nghiệp vụ, ví dụ thuốc đã hết hạn hoặc số lượng còn lại không đủ.
        catch (InvalidOperationException ex)
        {
            return KetQuaDatThuoc.Loi($"Không gửi được đơn: {ex.Message}");
        }
        catch
        {
            return KetQuaDatThuoc.Loi("Không gửi được đơn lúc này. Vui lòng thử lại hoặc liên hệ nhà thuốc.");
        }
    }

    // Kiểm tra mã voucher để Web báo khách mã có dùng được không và mức giảm là bao nhiêu.
    public (bool HopLe, decimal PhanTram, string ThongBao) XemVoucher(string? maVoucher)
    {
        if (string.IsNullOrWhiteSpace(maVoucher))
            return (false, 0, "Nhập mã voucher để kiểm tra.");
        string ma = maVoucher.Trim();
        if (ma.Length > 20)
            return (false, 0, "Mã voucher tối đa 20 ký tự.");
        try
        {
            KMVoucherBUS.TaiLai();
            CTKhuyenMaiBUS.TaiLai();
            var voucherBUS = new KMVoucherBUS();
            // Kiểm tra mã theo ngày hiện tại và với khách vãng lai, nên voucher dành riêng cho thành viên không áp dụng.
            KetQua hopLe = voucherBUS.KiemTraHopLe(ma, null, DateTime.Today);
            if (!hopLe.ThanhCong)
                return (false, 0, hopLe.ThongBao);
            // Khi mã hợp lệ, lấy phần trăm giảm để hiển thị. Số tiền giảm của đơn được tính ở TinhGia.
            KMVoucher voucher = voucherBUS.LayTheoMa(ma)!;
            return (true, voucher.PhanTramGiam, $"Voucher hợp lệ: giảm {voucher.PhanTramGiam:N0}%.");
        }
        catch
        {
            return (false, 0, "Chưa kiểm tra được voucher lúc này.");
        }
    }
}

// Gói kết quả đặt thuốc để Web đọc trạng thái, mã đơn và thông báo.
public sealed class KetQuaDatThuoc
{
    public bool ThanhCong { get; private init; }
    public int? MaDon { get; private init; }
    public string ThongBao { get; private init; } = string.Empty;

    // Tạo kết quả thất bại chỉ có thông báo, không có mã đơn.
    public static KetQuaDatThuoc Loi(string thongBao)
    {
        return new KetQuaDatThuoc { ThongBao = thongBao };
    }

    // Tạo kết quả thành công kèm mã đơn để Web chuyển sang trang đơn đã đặt.
    public static KetQuaDatThuoc Ok(int maDon)
    {
        return new KetQuaDatThuoc
        {
            ThanhCong = true,
            MaDon = maDon,
            ThongBao = $"Đã đặt đơn #{maDon} và giữ thuốc trong kho. Nhà thuốc sẽ liên hệ với bạn."
        };
    }
}

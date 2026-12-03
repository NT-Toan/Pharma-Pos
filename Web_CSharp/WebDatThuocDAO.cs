// Dùng SqlDbType để khai báo kiểu dữ liệu cho các tham số SQL.
using System.Data;
// Dùng các lớp kết nối và thực thi lệnh trên SQL Server.
using Microsoft.Data.SqlClient;

namespace QLNT.Web.DatThuoc;

// DAO thực hiện phần đọc, lưu đơn và trừ tồn kho trong cơ sở dữ liệu.
public sealed class WebDatThuocDAO
{
    // don chứa thông tin người đặt, chiTiet là các thuốc đã chọn và giaDon là báo giá từ BUS.
    // Khi lưu thành công, hàm trả về mã đơn mà SQL Server vừa cấp.
    public int Them(DonDatThuoc don, IReadOnlyList<DongDatThuoc> chiTiet, GiaDonDatThuoc giaDon)
    {
        var coSoDuLieu = new MyConnection();
        // Mọi lệnh bên dưới chạy trong cùng một giao dịch SQL.
        // Nếu có lỗi, ChayGiaoDich hoàn tác cả việc lưu đơn lẫn trừ tồn kho.
        return coSoDuLieu.ChayGiaoDich((ketNoi, giaoDich) =>
        {
            // Bắt đầu tính lại tổng tiền trước giảm từ đơn giá hiện tại trong cơ sở dữ liệu.
            decimal tong = 0;
            // Lưu tạm các dòng thuốc đã kiểm tra để dùng khi ghi chi tiết đơn.
            var cacDong = new List<DongDatThuoc>();
            // Đọc thuốc theo thứ tự mã cố định, không phân biệt chữ hoa thường, để giảm nguy cơ hai giao dịch chờ khóa lẫn nhau.
            var danhSachTheoMa = chiTiet.OrderBy(dong => dong.MaThuoc, StringComparer.OrdinalIgnoreCase);
            foreach (DongDatThuoc dong in danhSachTheoMa)
            {
                // Đọc tên, giá, tồn kho và hạn sử dụng theo mã thuốc.
                // UPDLOCK và HOLDLOCK giữ khóa đến khi giao dịch kết thúc vì bên dưới còn cập nhật tồn kho.
                using var layThuoc = new SqlCommand(
                    "SELECT TENTHUOC, DONGIA, SOLUONG, HSD FROM dbo.THUOC WITH (UPDLOCK, HOLDLOCK) WHERE MATHUOC = @ma",
                    ketNoi, giaoDich);
                // Truyền mã thuốc qua tham số @ma, tách dữ liệu khỏi câu lệnh SQL.
                layThuoc.Parameters.Add(new SqlParameter("@ma", SqlDbType.VarChar, 10) { Value = dong.MaThuoc });
                // Chạy câu SELECT và mở bộ đọc kết quả.
                using SqlDataReader doc = layThuoc.ExecuteReader();
                // Read trả về false khi không có thuốc mang mã đã chọn.
                if (!doc.Read())
                {
                    throw new InvalidOperationException($"Không tìm thấy thuốc {dong.MaThuoc}.");
                }

                // Đọc ba cột đầu theo thứ tự SELECT: tên ở vị trí 0, đơn giá ở vị trí 1 và tồn kho ở vị trí 2.
                string ten = doc.GetString(0);
                decimal gia = doc.GetDecimal(1);
                int ton = doc.GetInt32(2);
                // Cột cuối là hạn sử dụng và có thể để trống trong cơ sở dữ liệu.
                DateTime? han = null;
                if (!doc.IsDBNull(3))
                {
                    han = doc.GetDateTime(3);
                }

                // Đóng bộ đọc trước khi chạy lệnh SQL tiếp theo trên cùng kết nối.
                doc.Close();
                // Thuốc chỉ bị xem là hết hạn khi ngày hết hạn nằm trước hôm nay.
                if (han.HasValue && han.Value.Date < DateTime.Today)
                {
                    throw new InvalidOperationException($"{ten} đã hết hạn.");
                }

                // Dừng đặt đơn khi số lượng khách chọn vượt số lượng hiện có.
                if (dong.SoLuong > ton)
                {
                    throw new InvalidOperationException($"{ten} chỉ còn {ton} sản phẩm.");
                }

                // Cộng đơn giá nhân số lượng vào tổng tiền trước giảm.
                tong = checked(tong + gia * dong.SoLuong);
                // Giữ mã và số lượng khách đặt, cùng tên và giá vừa đọc từ cơ sở dữ liệu.
                cacDong.Add(new DongDatThuoc
                {
                    MaThuoc = dong.MaThuoc,
                    TenThuoc = ten,
                    SoLuong = dong.SoLuong,
                    DonGiaDuKien = gia
                });
            }

            // Đối chiếu với báo giá từ BUS theo bốn điều kiện.
            // Kiểm tra tổng trước giảm, số dòng, tổng chi tiết sau giảm sản phẩm và tổng phải trả sau cả hai khoản giảm.
            if (tong != giaDon.TongGoc ||
                giaDon.ThanhTienTheoThuoc.Count != cacDong.Count ||
                giaDon.ThanhTienTheoThuoc.Values.Sum() != tong - giaDon.GiamSanPham ||
                giaDon.TongThanhToan != tong - giaDon.GiamSanPham - giaDon.GiamHoaDon)
            {
                throw new InvalidOperationException("Giá thuốc hoặc khuyến mãi đã thay đổi. Hãy tải lại giỏ hàng.");
            }

            // Lưu thông tin chung của đơn. OUTPUT INSERTED.MADON trả ngay mã đơn vừa tạo.
            // Cột DATRUTON được ghi là 1 vì đơn và việc trừ tồn sẽ cùng được lưu trong giao dịch này.
            using var themDon = new SqlCommand(
                "INSERT INTO dbo.DONDATTHUOC (HOTEN, SDT, DIACHI, GHICHU, TONGTAMTINH, MAVOUCHER, TIENGIAM, " +
                "GIAMSANPHAM, MACTKM_HD, MUCTIENHD, DATRUTON, PHUONGTHUCTT) " +
                "OUTPUT INSERTED.MADON VALUES (@ten, @sdt, @diaChi, @ghiChu, @tong, @voucher, @giam, " +
                "@giamSP, @maCTKM, @mucTien, 1, @phuongThuc)", ketNoi, giaoDich);
            // Truyền tên, số điện thoại và địa chỉ người nhận cho câu INSERT.
            themDon.Parameters.Add(new SqlParameter("@ten", SqlDbType.NVarChar, 100) { Value = don.HoTen });
            themDon.Parameters.Add(new SqlParameter("@sdt", SqlDbType.VarChar, 15) { Value = don.SDT });
            themDon.Parameters.Add(new SqlParameter("@diaChi", SqlDbType.NVarChar, 200) { Value = don.DiaChi });
            // Ghi NULL trong SQL nếu khách không nhập ghi chú.
            themDon.Parameters.Add(new SqlParameter("@ghiChu", SqlDbType.NVarChar, 500)
            { Value = string.IsNullOrWhiteSpace(don.GhiChu) ? DBNull.Value : don.GhiChu });
            // Lưu số tiền phải trả. Precision 18 và Scale 2 nghĩa là tối đa 18 chữ số, gồm 2 chữ số thập phân.
            themDon.Parameters.Add(new SqlParameter("@tong", SqlDbType.Decimal)
            { Precision = 18, Scale = 2, Value = giaDon.TongThanhToan });
            // Chỉ lưu mã voucher thực sự có trong báo giá.
            themDon.Parameters.Add(new SqlParameter("@voucher", SqlDbType.VarChar, 20)
            { Value = (object?)giaDon.MaVoucher ?? DBNull.Value });
            // Lưu riêng mức giảm của hóa đơn và mức giảm theo thuốc.
            themDon.Parameters.Add(new SqlParameter("@giam", SqlDbType.Decimal)
            { Precision = 18, Scale = 2, Value = giaDon.GiamHoaDon });
            themDon.Parameters.Add(new SqlParameter("@giamSP", SqlDbType.Decimal)
            { Precision = 18, Scale = 2, Value = giaDon.GiamSanPham });
            // Lưu mã chương trình và mốc tiền nếu đơn được giảm theo khuyến mãi hóa đơn.
            themDon.Parameters.Add(new SqlParameter("@maCTKM", SqlDbType.VarChar, 10)
            { Value = (object?)giaDon.MaCTKMHD ?? DBNull.Value });
            themDon.Parameters.Add(new SqlParameter("@mucTien", SqlDbType.Decimal)
            { Precision = 18, Scale = 2, Value = (object?)giaDon.MucTienHD ?? DBNull.Value });
            // Lưu phương thức thanh toán khách đã chọn.
            themDon.Parameters.Add(new SqlParameter("@phuongThuc", SqlDbType.VarChar, 12) { Value = don.PhuongThucThanhToan });
            // ExecuteScalar lấy giá trị đầu tiên của kết quả, ở đây là mã đơn từ OUTPUT.
            int maDon = Convert.ToInt32(themDon.ExecuteScalar());

            // Duyệt từng thuốc để trừ tồn và lưu dòng chi tiết tương ứng.
            foreach (DongDatThuoc dong in cacDong)
            {
                // Chỉ trừ tồn khi mã thuốc khớp, số lượng còn đủ và thuốc chưa qua hạn sử dụng.
                using var truTon = new SqlCommand(
                    "UPDATE dbo.THUOC SET SOLUONG = SOLUONG - @soLuong " +
                    "WHERE MATHUOC = @thuoc AND SOLUONG >= @soLuong " +
                    "AND (HSD IS NULL OR HSD >= @homNay)", ketNoi, giaoDich);
                truTon.Parameters.Add(new SqlParameter("@thuoc", SqlDbType.VarChar, 10) { Value = dong.MaThuoc });
                truTon.Parameters.Add(new SqlParameter("@soLuong", SqlDbType.Int) { Value = dong.SoLuong });
                truTon.Parameters.Add(new SqlParameter("@homNay", SqlDbType.Date) { Value = DateTime.Today });
                // ExecuteNonQuery trả số dòng đã cập nhật. Mỗi mã thuốc phải cập nhật đúng một dòng.
                int soDongCapNhat = truTon.ExecuteNonQuery();
                if (soDongCapNhat != 1)
                {
                    throw new InvalidOperationException($"{dong.TenThuoc} không còn đủ tồn hoặc đã hết hạn.");
                }

                // Ghi một dòng chi tiết gồm mã đơn, mã thuốc, số lượng, đơn giá và thành tiền.
                using var themDong = new SqlCommand(
                    "INSERT INTO dbo.CTDONDATTHUOC (MADON, MATHUOC, SOLUONG, DONGIADUKIEN, THANHTIEN) " +
                    "VALUES (@don, @thuoc, @soLuong, @gia, @thanhTien)", ketNoi, giaoDich);
                // Dùng mã đơn mới để liên kết dòng chi tiết với đơn ở bảng DONDATTHUOC.
                themDong.Parameters.Add(new SqlParameter("@don", SqlDbType.Int) { Value = maDon });
                themDong.Parameters.Add(new SqlParameter("@thuoc", SqlDbType.VarChar, 10) { Value = dong.MaThuoc });
                themDong.Parameters.Add(new SqlParameter("@soLuong", SqlDbType.Int) { Value = dong.SoLuong });
                // Đơn giá lấy từ cơ sở dữ liệu, còn thành tiền theo thuốc lấy từ báo giá đã đối chiếu.
                themDong.Parameters.Add(new SqlParameter("@gia", SqlDbType.Decimal)
                { Precision = 18, Scale = 2, Value = dong.DonGiaDuKien });
                themDong.Parameters.Add(new SqlParameter("@thanhTien", SqlDbType.Decimal)
                { Precision = 18, Scale = 2, Value = giaDon.ThanhTienTheoThuoc[dong.MaThuoc] });
                // Kiểm tra câu INSERT đã ghi đúng một dòng chi tiết.
                int soDongDaLuu = themDong.ExecuteNonQuery();
                if (soDongDaLuu != 1)
                {
                    throw new InvalidOperationException($"Không lưu được chi tiết {dong.TenThuoc}.");
                }
            }
            // Trả mã đơn về cho BUS sau khi lưu xong mọi dòng thuốc.
            return maDon;
        });
    }
}

using System.Text.Json;

namespace QLNT.Web.Services;

// Dữ liệu tóm tắt phục vụ giao diện lịch sử. Đơn đầy đủ được lưu ở cơ sở dữ liệu.
public sealed record ThuocDaDat(string TenThuoc, int SoLuong);
public sealed record DonDaDat(int MaDon, DateTime NgayDat, string PhuongThucThanhToan, List<ThuocDaDat> Thuoc);

public static class DonHangSession
{
    private const string Key = "QLNT.Web.DonDaDat";

    // Đọc JSON trong phiên hiện tại hoặc trả danh sách rỗng cho phiên chưa có đơn.
    public static List<DonDaDat> GetDonDaDat(this ISession session)
    {
        string? json = session.GetString(Key);
        return json == null ? [] : JsonSerializer.Deserialize<List<DonDaDat>>(json) ?? [];
    }

    // Chuyển danh sách đơn thành JSON để lưu trong phiên.
    public static void SetDonDaDat(this ISession session, IEnumerable<DonDaDat> don) =>
        session.SetString(Key, JsonSerializer.Serialize(don));
}

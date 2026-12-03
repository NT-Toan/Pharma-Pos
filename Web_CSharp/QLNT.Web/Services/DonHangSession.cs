using System.Text.Json;

namespace QLNT.Web.Services;

public sealed record ThuocDaDat(string TenThuoc, int SoLuong);
public sealed record DonDaDat(int MaDon, DateTime NgayDat, string PhuongThucThanhToan, List<ThuocDaDat> Thuoc);

public static class DonHangSession
{
    private const string Key = "QLNT.Web.DonDaDat";

    public static List<DonDaDat> GetDonDaDat(this ISession session)
    {
        string? json = session.GetString(Key);
        if (json == null)
        {
            return new List<DonDaDat>();
        }

        List<DonDaDat>? danhSach = JsonSerializer.Deserialize<List<DonDaDat>>(json);
        return danhSach ?? new List<DonDaDat>();
    }

    public static void SetDonDaDat(this ISession session, IEnumerable<DonDaDat> don)
    {
        string json = JsonSerializer.Serialize(don);
        session.SetString(Key, json);
    }
}

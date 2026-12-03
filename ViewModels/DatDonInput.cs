using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;

namespace QLThueDoCuoi.ViewModels;

public sealed class DatDonInput
{
    [Required(ErrorMessage = "Vui lòng nhập họ tên người nhận."), StringLength(100, MinimumLength = 2, ErrorMessage = "Họ tên từ 2 đến 100 ký tự.")]
    public string TenNguoiNhan { get; set; } = "";
    [Required(ErrorMessage = "Vui lòng nhập số điện thoại."), RegularExpression(@"^(?:\+?84|0)(?:[ .\-]?\d){9}$", ErrorMessage = "Số điện thoại chưa đúng (ví dụ 0912345678).")]
    public string SoDienThoaiNhan { get; set; } = "";
    [StringLength(50, ErrorMessage = "Mã ưu đãi tối đa 50 ký tự.")] public string? MaUuDai { get; set; }
    public string HinhThucNhan { get; set; } = "CUAHANG";
    public int? MaChiNhanhNhan { get; set; }
    [StringLength(500)] public string? DiaChiNhan { get; set; }
    [StringLength(1000)] public string? GhiChu { get; set; }
    public string PhuongThucThanhToan { get; set; } = "TIENMAT";
    public string? Kenh { get; set; }
    public List<DongGioInput> Ngay { get; set; } = new();
    public string PhienBan { get; set; } = "";
    // Các dòng giỏ khách đã tích chọn để đặt (đặt đến đâu dọn giỏ đến đó).
    public List<int> Chon { get; set; } = new();

    // Lưu số điện thoại dạng 0xxxxxxxxx (bỏ khoảng trắng, đổi +84/84 thành 0).
    public static string? ChuanHoaSdt(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        var so = new string(s.Where(char.IsDigit).ToArray());
        if (so.StartsWith("84") && so.Length == 11) so = "0" + so[2..];
        return so.Length == 10 && so[0] == '0' ? so : null;
    }

    public static string DauGio(IEnumerable<DongGioViewModel> dong)
    {
        var text = string.Join("|", dong.OrderBy(d => d.MaChiTiet).Select(d =>
            FormattableString.Invariant($"{d.MaChiTiet}/{d.MaSanPham}/{d.SoLuong}/{d.NgayNhan:yyyyMMdd}/{d.NgayTra:yyyyMMdd}/{d.GiaGoi:F2}/{d.SoNgayGoi}/{d.GiaNgayThem:F2}/{d.TienCoc:F2}")));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
    }
}

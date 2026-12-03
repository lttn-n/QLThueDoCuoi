using System.Globalization;
namespace QLThueDoCuoi.ViewModels;

// Một đơn thuê của khách kèm sản phẩm và số cọc đã nhận, dùng chung cho danh sách, chi tiết và cửa sổ hủy đơn.
public sealed record DonView(Dictionary<string, object?> Don, List<Dictionary<string, object?>> Items, decimal DaCoc)
{
    public string S(string key) => Convert.ToString(Don.GetValueOrDefault(key)) ?? "";
    public int Id => Convert.ToInt32(Don["MaDonThue"]);
    public string TrangThai => S("TrangThai");
    public bool GiaoTanNoi => S("HinhThucNhan") == "GIAOHANG";
    public decimal TienThue => Items.Sum(i => Convert.ToDecimal(i.GetValueOrDefault("TienThue") ?? 0));
    public decimal TienCoc => Items.Sum(i => Convert.ToDecimal(i.GetValueOrDefault("TienCoc") ?? 0));
    public int TongSoLuong => Items.Sum(i => Convert.ToInt32(i.GetValueOrDefault("SoLuong") ?? 0));
    public decimal Giam => Convert.ToDecimal(Don.GetValueOrDefault("SoTienGiam") ?? 0);
    public decimal Phi => Convert.ToDecimal(Don.GetValueOrDefault("PhiGiaoNhan") ?? 0);
    public decimal TongThue => Math.Max(0m, TienThue + Phi - Giam);
    public bool DaDatCoc => TienCoc > 0 && DaCoc >= TienCoc;
    public bool CoTheHuy => TrangThai is "CHO_XAC_NHAN" or "DA_XAC_NHAN";
    public bool CoTheDoiNoiNhan => TrangThai == "CHO_XAC_NHAN";
}

public static class DonFmt
{
    public static readonly string[] LyDoHuy =
    {
        "Tôi muốn đổi ngày thuê",
        "Tôi muốn đổi sản phẩm hoặc size",
        "Tôi đặt nhầm sản phẩm",
        "Tôi tìm được nơi thuê giá tốt hơn",
        "Tôi không còn nhu cầu thuê",
        "Thủ tục thanh toán quá rườm rà"
    };

    public static string Money(object? v) =>
        Convert.ToDecimal(v ?? 0).ToString("N0", CultureInfo.GetCultureInfo("vi-VN")) + "₫";

    public static string Trang(string s) => s switch
    {
        "CHO_XAC_NHAN" => "Chờ xác nhận",
        "DA_XAC_NHAN" => "Đã xác nhận",
        "DANG_THUE" => "Đang thuê",
        "HOAN_TAT" => "Hoàn tất",
        "DA_HUY" => "Đã hủy",
        _ => s
    };

    public static string Tone(string s) => s switch
    {
        "CHO_XAC_NHAN" => "amber",
        "DA_XAC_NHAN" => "blue",
        "DANG_THUE" => "blue",
        "HOAN_TAT" => "green",
        "DA_HUY" => "red",
        _ => ""
    };

    public static string Nhom(string s) => s switch
    {
        "CHO_XAC_NHAN" or "DA_XAC_NHAN" => "XULY",
        _ => s
    };
}

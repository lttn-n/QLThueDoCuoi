namespace QLThueDoCuoi.ViewModels;

// Một khoản cần thanh toán (tiền thuê / tiền cọc) của đơn, dùng cho form báo chuyển khoản.
public sealed record MucThanhToan(int MaDon, string Loai, string Nhan, decimal Con, bool ChoDoiSoat, bool ChoPhepGui, bool ChoXacNhanDon = false);

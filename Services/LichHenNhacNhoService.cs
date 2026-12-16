using QLThueDoCuoi.Repositories;

namespace QLThueDoCuoi.Services;

// Kiểm tra định kỳ các lịch hẹn thử đồ sắp tới (trong vòng 24 giờ) để gửi email nhắc khách.
public sealed class LichHenNhacNhoService(
    IServiceScopeFactory scopeFactory,
    ILogger<LichHenNhacNhoService> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await KiemTraVaGuiNhacHenAsync();
                await KiemTraVaGuiNhacTraHangAsync();
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogWarning(ex, "Lỗi khi kiểm tra nhắc lịch hẹn thử đồ.");
            }

            await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
        }
    }

    async Task KiemTraVaGuiNhacHenAsync()
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<NhanVienDb>();
        var emailSvc = scope.ServiceProvider.GetRequiredService<EmailThongBaoService>();

        var ds = await db.Query("""
            SELECT l.MaLichHen, l.MaTaiKhoan, l.ThoiDiemHen, l.HoTenLienHe,
                   sp.TenSanPham, cn.TenChiNhanh, cn.DiaChi
            FROM dbo.LichHenThuDo l
            JOIN dbo.SanPham sp ON sp.MaSanPham = l.MaSanPham
            JOIN dbo.ChiNhanh cn ON cn.MaChiNhanh = l.MaChiNhanh
            WHERE l.TrangThai IN ('CHO_XAC_NHAN', 'DA_XAC_NHAN')
              AND l.ThoiDiemHen >= DATEADD(MINUTE, -30, SYSUTCDATETIME())
              AND l.ThoiDiemHen <= DATEADD(HOUR, 24, SYSUTCDATETIME())
              AND NOT EXISTS (
                  SELECT 1 FROM dbo.ThongBaoEmail e
                  WHERE e.MaLichHen = l.MaLichHen AND e.LoaiThongBao = 'LICH_HEN'
              )
            """);

        foreach (var row in ds)
        {
            var maHen = Convert.ToInt32(row["MaLichHen"]);
            var maTk = Convert.ToInt32(row["MaTaiKhoan"]);
            var thoiDiemVn = row["ThoiDiemHen"] is DateTime dt ? dt.AddHours(7).ToString("dd/MM/yyyy HH:mm") : "";
            var tenSp = Convert.ToString(row["TenSanPham"]);
            var tenCn = Convert.ToString(row["TenChiNhanh"]);
            var diaChiCn = Convert.ToString(row["DiaChi"]);

            var tieuDe = $"[Dragneel] Nhắc lịch hẹn thử đồ #{maHen} lúc {thoiDiemVn}";
            var noiDung = $"Xin chào {row["HoTenLienHe"]},\n"
                        + $"Bạn có lịch hẹn thử trang phục \"{tenSp}\" vào lúc {thoiDiemVn} tại {tenCn} ({diaChiCn}).\n"
                        + "Vui lòng đến đúng giờ để nhân viên Dragneel phục vụ bạn chu đáo nhất!";

            await emailSvc.GuiChoTaiKhoanAsync(maTk, "LICH_HEN", tieuDe, noiDung, maLichHen: maHen);
        }
    }

    async Task KiemTraVaGuiNhacTraHangAsync()
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<NhanVienDb>();
        var emailSvc = scope.ServiceProvider.GetRequiredService<EmailThongBaoService>();

        var ds = await db.Query("""
            SELECT d.MaDonThue, d.MaTaiKhoan, d.TenNguoiNhan, d.HinhThucNhan,
                   MIN(ct.NgayTraDuKien) AS NgayTra,
                   STRING_AGG(CONCAT(ct.TenSanPhamKhiThue, N' × ', ct.SoLuong), N', ') AS DanhSachDo
            FROM dbo.DonThue d
            JOIN dbo.ChiTietDonThue ct ON ct.MaDonThue = d.MaDonThue
            WHERE d.TrangThai = 'DANG_THUE'
              AND ct.TrangThai = 'DA_GIAO'
              AND ct.NgayTraDuKien <= DATEADD(DAY, 1, CAST(DATEADD(HOUR, 7, SYSUTCDATETIME()) AS DATE))
              AND NOT EXISTS (
                  SELECT 1 FROM dbo.ThongBaoEmail e
                  WHERE e.MaDonThue = d.MaDonThue AND e.LoaiThongBao = 'NHAC_TRA_HANG'
              )
            GROUP BY d.MaDonThue, d.MaTaiKhoan, d.TenNguoiNhan, d.HinhThucNhan
            """);

        foreach (var row in ds)
        {
            var maDon = Convert.ToInt32(row["MaDonThue"]);
            var maTk = Convert.ToInt32(row["MaTaiKhoan"]);
            var ngayTra = row["NgayTra"] is DateTime dt ? dt.ToString("dd/MM/yyyy") : "";
            var tenKh = Convert.ToString(row["TenNguoiNhan"]) ?? "Quý khách";
            var dsDo = Convert.ToString(row["DanhSachDo"]) ?? "";
            var giaoTanNoi = Equals(row["HinhThucNhan"], "GIAOHANG");

            var tieuDe = $"Dragneel Wedding · Nhắc lịch trả trang phục đơn #{maDon} ({ngayTra})";
            var noiDung = $"""
                Xin chào {tenKh},
                Đơn thuê #{maDon} ({dsDo}) của bạn có hạn trả dự kiến vào ngày {ngayTra}.
                {(giaoTanNoi ? "Bộ phận vận chuyển Dragneel sẽ liên hệ hẹn giờ tới thu hồi tận nơi. Vui lòng chuẩn bị sẵn trang phục nguyên vẹn giúp shop nhé!" : "Vui lòng mang trang phục đến chi nhánh Dragneel đúng hẹn để tránh phát sinh phí trả trễ nhé!")}
                """;

            await emailSvc.GuiChoTaiKhoanAsync(maTk, "NHAC_TRA_HANG", tieuDe, noiDung, maDonThue: maDon);
            await emailSvc.GuiChoAdminAsync(
                $"Dragneel Admin · Đơn #{maDon} đến hạn trả đồ ({ngayTra})",
                $"Khách hàng: {tenKh}\nTrang phục: {dsDo}\nHạn trả dự kiến: {ngayTra}\nVào mục Vận chuyển / Thu hồi để lên lịch thu hồi đồ.");
        }
    }
}

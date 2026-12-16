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
}

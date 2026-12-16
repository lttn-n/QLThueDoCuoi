namespace QLThueDoCuoi.Repositories;

public sealed class VanChuyenRepository(NhanVienDb db)
{
    public async Task<Dictionary<string, int>> TongQuanAsync()
    {
        var rows = await db.Query("""
            SELECT
                (SELECT COUNT(*) FROM dbo.DonThue o
                 WHERE o.TrangThai = 'DA_XAC_NHAN' AND o.HinhThucNhan = 'GIAOHANG'
                   AND NOT EXISTS (SELECT 1 FROM dbo.VanChuyenDon v WHERE v.MaDonThue = o.MaDonThue AND v.LoaiNhiemVu = 'GIAO_HANG' AND v.TrangThai = 'DANG_THUC_HIEN')) AS ChoGiao,
                (SELECT COUNT(*) FROM dbo.VanChuyenDon WHERE TrangThai = 'DANG_THUC_HIEN') AS DangThucHien,
                (SELECT COUNT(*) FROM dbo.DonThue o
                 WHERE o.TrangThai = 'DANG_THUE' AND o.HinhThucNhan = 'GIAOHANG'
                   AND NOT EXISTS (SELECT 1 FROM dbo.VanChuyenDon v WHERE v.MaDonThue = o.MaDonThue AND v.LoaiNhiemVu = 'THU_HOI' AND v.TrangThai = 'DANG_THUC_HIEN')) AS ChoThuHoi,
                (SELECT COUNT(*) FROM dbo.VanChuyenDon WHERE LoaiNhiemVu = 'DOI_HANG' AND TrangThai IN ('CHO_XU_LY','DANG_THUC_HIEN')) AS DoiHangChoXuLy,
                (SELECT COUNT(*) FROM dbo.VanChuyenDon WHERE TrangThai = 'HOAN_THANH') AS DaHoanThanh
            """);
        var r = rows.FirstOrDefault() ?? new Dictionary<string, object?>();
        return new Dictionary<string, int>
        {
            ["ChoGiao"] = Convert.ToInt32(r.GetValueOrDefault("ChoGiao") ?? 0),
            ["DangThucHien"] = Convert.ToInt32(r.GetValueOrDefault("DangThucHien") ?? 0),
            ["ChoThuHoi"] = Convert.ToInt32(r.GetValueOrDefault("ChoThuHoi") ?? 0),
            ["DoiHangChoXuLy"] = Convert.ToInt32(r.GetValueOrDefault("DoiHangChoXuLy") ?? 0),
            ["DaHoanThanh"] = Convert.ToInt32(r.GetValueOrDefault("DaHoanThanh") ?? 0)
        };
    }

    public Task<List<Dictionary<string, object?>>> NhiemVuDangChayAsync() => db.Query("""
        SELECT TOP 20 v.MaVanChuyen, v.MaDonThue, v.LoaiNhiemVu, v.TrangThai, v.DiaChi, v.TenNguoiLienHe,
               v.SoDienThoaiLienHe, v.ThoiDiemBatDau, v.ThoiDiemHoanThanh, v.GhiChu, v.NgayTao,
               tk.HoTen AS TenShipper
        FROM dbo.VanChuyenDon v
        LEFT JOIN dbo.TaiKhoan tk ON tk.MaTaiKhoan = v.MaTaiKhoanVanChuyen
        ORDER BY CASE v.TrangThai WHEN 'DANG_THUC_HIEN' THEN 0 WHEN 'CHO_XU_LY' THEN 1 ELSE 2 END, v.MaVanChuyen DESC
        """);

    public Task<List<Dictionary<string, object?>>> DanhSachGiaoHangAsync() => db.Query("""
        SELECT o.MaDonThue, o.TenNguoiNhan, o.SoDienThoaiNhan, o.DiaChiNhan, o.HinhThucNhan,
               o.PhuongThucThanhToan, o.PhiGiaoNhan, o.TrangThai AS TrangThaiDon, o.NgayDat,
               (SELECT MIN(d.NgayNhan) FROM dbo.ChiTietDonThue d WHERE d.MaDonThue = o.MaDonThue) AS NgayNhanSomNhat,
               (SELECT COALESCE(SUM(d.SoLuong), 0) FROM dbo.ChiTietDonThue d WHERE d.MaDonThue = o.MaDonThue) AS SoSanPham,
               (SELECT COALESCE(SUM(d.TienThue + d.TienCoc), 0) FROM dbo.ChiTietDonThue d WHERE d.MaDonThue = o.MaDonThue) AS TongTien,
               vc.MaVanChuyen, vc.TrangThai AS TrangThaiVanChuyen, vc.ThoiDiemBatDau, vc.ThoiDiemHoanThanh,
               vc.LyDoThatBai, vc.GhiChu AS GhiChuVanChuyen, vc.AnhXacNhan, tk.HoTen AS TenShipper,
               (SELECT TOP 1 CONCAT(lt.CotMoc, N' · ', lt.ViTri) FROM dbo.LoTrinhVanChuyen lt WHERE lt.MaVanChuyen = vc.MaVanChuyen ORDER BY lt.MaLoTrinh DESC) AS ViTriHienTai
        FROM dbo.DonThue o
        OUTER APPLY (
            SELECT TOP 1 v.*
            FROM dbo.VanChuyenDon v
            WHERE v.MaDonThue = o.MaDonThue AND v.LoaiNhiemVu = 'GIAO_HANG'
            ORDER BY v.MaVanChuyen DESC
        ) vc
        LEFT JOIN dbo.TaiKhoan tk ON tk.MaTaiKhoan = vc.MaTaiKhoanVanChuyen
        WHERE o.HinhThucNhan = 'GIAOHANG'
          AND (o.TrangThai = 'DA_XAC_NHAN' OR vc.MaVanChuyen IS NOT NULL)
        ORDER BY CASE o.TrangThai WHEN 'DA_XAC_NHAN' THEN 0 WHEN 'DANG_THUE' THEN 1 ELSE 2 END, o.MaDonThue DESC
        """);

    public Task<List<Dictionary<string, object?>>> DanhSachThuHoiAsync() => db.Query("""
        SELECT o.MaDonThue, o.TenNguoiNhan, o.SoDienThoaiNhan,
               COALESCE(o.DiaChiNhan, cn.DiaChi) AS DiaChiThuHoi,
               o.HinhThucNhan, o.TrangThai AS TrangThaiDon,
               (SELECT MAX(d.NgayTraDuKien) FROM dbo.ChiTietDonThue d WHERE d.MaDonThue = o.MaDonThue) AS NgayTraDuKien,
               (SELECT COALESCE(SUM(d.SoLuong), 0) FROM dbo.ChiTietDonThue d WHERE d.MaDonThue = o.MaDonThue) AS SoSanPham,
               vc.MaVanChuyen, vc.TrangThai AS TrangThaiVanChuyen, vc.ThoiDiemBatDau, vc.ThoiDiemHoanThanh,
               vc.TinhTrangHang, vc.GhiChu AS GhiChuVanChuyen, tk.HoTen AS TenShipper
        FROM dbo.DonThue o
        LEFT JOIN dbo.ChiNhanh cn ON cn.MaChiNhanh = o.MaChiNhanhNhan
        OUTER APPLY (
            SELECT TOP 1 v.*
            FROM dbo.VanChuyenDon v
            WHERE v.MaDonThue = o.MaDonThue AND v.LoaiNhiemVu = 'THU_HOI'
            ORDER BY v.MaVanChuyen DESC
        ) vc
        LEFT JOIN dbo.TaiKhoan tk ON tk.MaTaiKhoan = vc.MaTaiKhoanVanChuyen
        WHERE o.HinhThucNhan = 'GIAOHANG'
          AND (o.TrangThai = 'DANG_THUE' OR vc.MaVanChuyen IS NOT NULL)
        ORDER BY CASE o.TrangThai WHEN 'DANG_THUE' THEN 0 ELSE 1 END, o.MaDonThue DESC
        """);

    public Task<List<Dictionary<string, object?>>> DanhSachDoiHangAsync() => db.Query("""
        SELECT v.MaVanChuyen, v.MaDonThue, v.TrangThai, v.DiaChi, v.TenNguoiLienHe, v.SoDienThoaiLienHe,
               v.ThoiDiemBatDau, v.ThoiDiemHoanThanh, v.TinhTrangHang, v.GhiChu, v.LyDoThatBai, v.NgayTao,
               o.TrangThai AS TrangThaiDon, tk.HoTen AS TenShipper
        FROM dbo.VanChuyenDon v
        JOIN dbo.DonThue o ON o.MaDonThue = v.MaDonThue
        LEFT JOIN dbo.TaiKhoan tk ON tk.MaTaiKhoan = v.MaTaiKhoanVanChuyen
        WHERE v.LoaiNhiemVu = 'DOI_HANG'
        ORDER BY CASE v.TrangThai WHEN 'DANG_THUC_HIEN' THEN 0 WHEN 'CHO_XU_LY' THEN 1 ELSE 2 END, v.MaVanChuyen DESC
        """);

    public Task<List<Dictionary<string, object?>>> DonDangThueDeDoiAsync() => db.Query("""
        SELECT o.MaDonThue, o.TenNguoiNhan, o.SoDienThoaiNhan,
               COALESCE(o.DiaChiNhan, cn.DiaChi) AS DiaChi
        FROM dbo.DonThue o
        LEFT JOIN dbo.ChiNhanh cn ON cn.MaChiNhanh = o.MaChiNhanhNhan
        WHERE o.TrangThai = 'DANG_THUE' AND o.HinhThucNhan = 'GIAOHANG'
        ORDER BY o.MaDonThue DESC
        """);

    public Task<List<Dictionary<string, object?>>> LichSuVanChuyenDonAsync(int maDonThue) => db.Query("""
        SELECT v.*, tk.HoTen AS TenShipper
        FROM dbo.VanChuyenDon v
        LEFT JOIN dbo.TaiKhoan tk ON tk.MaTaiKhoan = v.MaTaiKhoanVanChuyen
        WHERE v.MaDonThue = @id
        ORDER BY v.MaVanChuyen DESC
        """, ("@id", maDonThue));

    public Task<List<Dictionary<string, object?>>> LoTrinhTheoDonAsync(int maDonThue) => db.Query("""
        SELECT lt.*, v.LoaiNhiemVu, v.AnhXacNhan, v.TrangThai AS TrangThaiVanChuyen
        FROM dbo.LoTrinhVanChuyen lt
        JOIN dbo.VanChuyenDon v ON v.MaVanChuyen = lt.MaVanChuyen
        WHERE v.MaDonThue = @id
        ORDER BY lt.MaLoTrinh DESC
        """, ("@id", maDonThue));

    public Task<List<Dictionary<string, object?>>> EmailTheoDonAsync(int maDonThue, int maTaiKhoan) => db.Query("""
        SELECT TOP 20 *
        FROM dbo.ThongBaoEmail
        WHERE MaTaiKhoan = @tk AND (MaDonThue = @don OR MaDonThue IS NULL)
        ORDER BY MaThongBao DESC
        """, ("@tk", maTaiKhoan), ("@don", maDonThue));

    public Task<List<Dictionary<string, object?>>> HeaderDonAsync(int maDonThue) => db.Query("""
        SELECT o.*, cn.TenChiNhanh, cn.DiaChi AS DiaChiChiNhanh
        FROM dbo.DonThue o
        LEFT JOIN dbo.ChiNhanh cn ON cn.MaChiNhanh = o.MaChiNhanhNhan
        WHERE o.MaDonThue = @id
        """, ("@id", maDonThue));
}

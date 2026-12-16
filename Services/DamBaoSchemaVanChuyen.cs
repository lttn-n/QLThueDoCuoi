using System.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using QLThueDoCuoi.Data;
using QLThueDoCuoi.Models;

namespace QLThueDoCuoi.Services;

// Chạy lúc khởi động: mở rộng VaiTro, tạo bảng VanChuyenDon, LoTrinhVanChuyen, ThongBaoEmail và seed tài khoản test.
public static class DamBaoSchemaVanChuyen
{
    const string Sql = """
        IF OBJECT_ID(N'dbo.TaiKhoan', N'U') IS NOT NULL
        BEGIN
            IF NOT EXISTS (
                SELECT 1 FROM sys.check_constraints
                WHERE parent_object_id = OBJECT_ID(N'dbo.TaiKhoan')
                  AND name = N'CK_TK_VaiTro'
                  AND definition LIKE N'%VANCHUYEN%')
            BEGIN
                DECLARE @dropVaiTro nvarchar(max) = N'';
                SELECT @dropVaiTro += N'ALTER TABLE dbo.TaiKhoan DROP CONSTRAINT ' + QUOTENAME(name) + N';'
                FROM sys.check_constraints
                WHERE parent_object_id = OBJECT_ID(N'dbo.TaiKhoan')
                  AND (parent_column_id = COLUMNPROPERTY(OBJECT_ID(N'dbo.TaiKhoan'), N'VaiTro', N'ColumnId') OR name = N'CK_TK_VaiTro');
                IF LEN(@dropVaiTro) > 0 EXEC(@dropVaiTro);
                EXEC(N'ALTER TABLE dbo.TaiKhoan ADD CONSTRAINT CK_TK_VaiTro CHECK (VaiTro IN (''ADMIN'',''NHANVIEN'',''VANCHUYEN'',''KHACHHANG''))');
            END
        END

        IF OBJECT_ID(N'dbo.VanChuyenDon', N'U') IS NULL AND OBJECT_ID(N'dbo.DonThue', N'U') IS NOT NULL
        BEGIN
            CREATE TABLE dbo.VanChuyenDon (
                MaVanChuyen INT IDENTITY PRIMARY KEY,
                MaDonThue INT NOT NULL REFERENCES dbo.DonThue(MaDonThue),
                MaTaiKhoanVanChuyen INT NULL REFERENCES dbo.TaiKhoan(MaTaiKhoan),
                LoaiNhiemVu VARCHAR(20) NOT NULL,
                TrangThai VARCHAR(20) NOT NULL DEFAULT 'CHO_XU_LY',
                DiaChi NVARCHAR(500) NULL,
                TenNguoiLienHe NVARCHAR(100) NULL,
                SoDienThoaiLienHe VARCHAR(20) NULL,
                NgayHen DATETIME2(0) NULL,
                ThoiDiemBatDau DATETIME2(0) NULL,
                ThoiDiemHoanThanh DATETIME2(0) NULL,
                GhiChu NVARCHAR(1000) NULL,
                LyDoThatBai NVARCHAR(500) NULL,
                TinhTrangHang NVARCHAR(500) NULL,
                AnhXacNhan NVARCHAR(500) NULL,
                TienThuHo DECIMAL(18,2) NOT NULL DEFAULT 0,
                NgayTao DATETIME2(0) NOT NULL DEFAULT SYSUTCDATETIME(),
                CONSTRAINT CK_VC_Loai CHECK (LoaiNhiemVu IN ('GIAO_HANG','THU_HOI','DOI_HANG')),
                CONSTRAINT CK_VC_TrangThai CHECK (TrangThai IN ('CHO_DUYET','CHO_XU_LY','DANG_THUC_HIEN','DA_LAY_VE_SHOP','DA_GIAO_LAI','HOAN_THANH','THAT_BAI','DA_HUY')),
                CONSTRAINT CK_VC_Tien CHECK (TienThuHo >= 0)
            );
            CREATE INDEX IX_VanChuyen_Don_Loai ON dbo.VanChuyenDon(MaDonThue, LoaiNhiemVu, TrangThai);
            CREATE INDEX IX_VanChuyen_Shipper ON dbo.VanChuyenDon(MaTaiKhoanVanChuyen, TrangThai);
        END
        ELSE IF OBJECT_ID(N'dbo.VanChuyenDon', N'U') IS NOT NULL
        BEGIN
            IF COL_LENGTH(N'dbo.VanChuyenDon', N'AnhXacNhan') IS NULL
                EXEC(N'ALTER TABLE dbo.VanChuyenDon ADD AnhXacNhan NVARCHAR(500) NULL');
            IF NOT EXISTS (
                SELECT 1 FROM sys.check_constraints
                WHERE parent_object_id = OBJECT_ID(N'dbo.VanChuyenDon')
                  AND name = N'CK_VC_TrangThai'
                  AND definition LIKE N'%CHO_DUYET%')
            BEGIN
                DECLARE @dropVcTt nvarchar(max) = N'';
                SELECT @dropVcTt += N'ALTER TABLE dbo.VanChuyenDon DROP CONSTRAINT ' + QUOTENAME(name) + N';'
                FROM sys.check_constraints
                WHERE parent_object_id = OBJECT_ID(N'dbo.VanChuyenDon')
                  AND (parent_column_id = COLUMNPROPERTY(OBJECT_ID(N'dbo.VanChuyenDon'), N'TrangThai', N'ColumnId') OR name = N'CK_VC_TrangThai');
                IF LEN(@dropVcTt) > 0 EXEC(@dropVcTt);
                EXEC(N'ALTER TABLE dbo.VanChuyenDon ADD CONSTRAINT CK_VC_TrangThai CHECK (TrangThai IN (''CHO_DUYET'',''CHO_XU_LY'',''DANG_THUC_HIEN'',''DA_LAY_VE_SHOP'',''DA_GIAO_LAI'',''HOAN_THANH'',''THAT_BAI'',''DA_HUY''))');
            END
        END

        IF OBJECT_ID(N'dbo.LoTrinhVanChuyen', N'U') IS NULL AND OBJECT_ID(N'dbo.VanChuyenDon', N'U') IS NOT NULL
        BEGIN
            CREATE TABLE dbo.LoTrinhVanChuyen (
                MaLoTrinh INT IDENTITY PRIMARY KEY,
                MaVanChuyen INT NOT NULL REFERENCES dbo.VanChuyenDon(MaVanChuyen),
                CotMoc NVARCHAR(100) NOT NULL,
                ViTri NVARCHAR(300) NOT NULL,
                GhiChu NVARCHAR(500) NULL,
                ThoiGian DATETIME2(0) NOT NULL DEFAULT SYSUTCDATETIME()
            );
            CREATE INDEX IX_LoTrinh_VanChuyen ON dbo.LoTrinhVanChuyen(MaVanChuyen, ThoiGian);
        END

        IF OBJECT_ID(N'dbo.ThongBaoEmail', N'U') IS NULL AND OBJECT_ID(N'dbo.TaiKhoan', N'U') IS NOT NULL
        BEGIN
            CREATE TABLE dbo.ThongBaoEmail (
                MaThongBao INT IDENTITY PRIMARY KEY,
                MaTaiKhoan INT NOT NULL REFERENCES dbo.TaiKhoan(MaTaiKhoan),
                MaDonThue INT NULL REFERENCES dbo.DonThue(MaDonThue),
                MaLichHen INT NULL REFERENCES dbo.LichHenThuDo(MaLichHen),
                EmailNhan VARCHAR(254) NULL,
                LoaiThongBao VARCHAR(30) NOT NULL,
                TieuDe NVARCHAR(250) NOT NULL,
                NoiDung NVARCHAR(MAX) NOT NULL,
                DaGuiSmtp BIT NOT NULL DEFAULT 0,
                NgayGui DATETIME2(0) NOT NULL DEFAULT SYSUTCDATETIME()
            );
            CREATE INDEX IX_ThongBaoEmail_TK ON dbo.ThongBaoEmail(MaTaiKhoan, NgayGui DESC);
        END

        IF OBJECT_ID(N'dbo.DanhGiaSanPham', N'U') IS NULL AND OBJECT_ID(N'dbo.SanPham', N'U') IS NOT NULL
        BEGIN
            CREATE TABLE dbo.DanhGiaSanPham (
                MaDanhGia INT IDENTITY PRIMARY KEY,
                MaSanPham INT NOT NULL REFERENCES dbo.SanPham(MaSanPham),
                MaTaiKhoan INT NOT NULL REFERENCES dbo.TaiKhoan(MaTaiKhoan),
                SoSao INT NOT NULL CHECK (SoSao BETWEEN 1 AND 5),
                NoiDung NVARCHAR(1000) NOT NULL,
                NgayTao DATETIME2(0) NOT NULL DEFAULT SYSUTCDATETIME()
            );
            CREATE INDEX IX_DanhGia_SP ON dbo.DanhGiaSanPham(MaSanPham, NgayTao DESC);
        END
        """;

    public static async Task ChayAsync(IServiceProvider sp)
    {
        var log = sp.GetRequiredService<ILoggerFactory>().CreateLogger("DamBaoSchemaVanChuyen");
        try
        {
            await using var c = sp.GetRequiredService<KetNoiDatabase>().TaoKetNoi(SqlClientFactory.Instance);
            await c.OpenAsync();

            await using (var cmd = c.CreateCommand())
            {
                cmd.CommandText = Sql;
                cmd.CommandTimeout = 30;
                await cmd.ExecuteNonQueryAsync();
            }

            var hasher = sp.GetRequiredService<IPasswordHasher<TaiKhoan>>();

            // 1. Seed tài khoản VANCHUYEN nếu chưa có
            await using (var checkCmd = c.CreateCommand())
            {
                checkCmd.CommandText = "SELECT COUNT(*) FROM dbo.TaiKhoan WHERE VaiTro = 'VANCHUYEN'";
                if (Convert.ToInt32(await checkCmd.ExecuteScalarAsync()) == 0)
                {
                    var tk = new TaiKhoan { HoTen = "Nhân viên Vận chuyển", Email = "vanchuyen@dragneel.vn", SoDienThoai = "0909998888", VaiTro = "VANCHUYEN", TrangThai = true };
                    var hash = hasher.HashPassword(tk, "VanChuyen123");
                    await using var ins = c.CreateCommand();
                    ins.CommandText = "INSERT dbo.TaiKhoan(HoTen, Email, SoDienThoai, MatKhauHash, VaiTro, TrangThai) VALUES (@ten, @email, @sdt, @hash, 'VANCHUYEN', 1)";
                    ins.Parameters.Add(new SqlParameter("@ten", SqlDbType.NVarChar, 100) { Value = tk.HoTen });
                    ins.Parameters.Add(new SqlParameter("@email", SqlDbType.VarChar, 254) { Value = tk.Email });
                    ins.Parameters.Add(new SqlParameter("@sdt", SqlDbType.VarChar, 20) { Value = tk.SoDienThoai });
                    ins.Parameters.Add(new SqlParameter("@hash", SqlDbType.NVarChar, 500) { Value = hash });
                    await ins.ExecuteNonQueryAsync();
                }
            }

            // 1b. Đảm bảo tài khoản Admin (Admin123) và Nhân viên (NhanVien123) có mật khẩu chuẩn để đăng nhập test
            foreach (var (emailRole, passRole, roleCode, hoTenRole, sdtRole) in new[]
            {
                ("admin@dragneel.vn", "Admin123", "ADMIN", "Quản trị Dragneel", "0900000001"),
                ("nhanvien@dragneel.vn", "NhanVien123", "NHANVIEN", "Nhân viên Dragneel", "0900000002")
            })
            {
                var tkRole = new TaiKhoan { HoTen = hoTenRole, Email = emailRole, SoDienThoai = sdtRole, VaiTro = roleCode, TrangThai = true };
                var hashRole = hasher.HashPassword(tkRole, passRole);
                await using var upRole = c.CreateCommand();
                upRole.CommandText = """
                    IF EXISTS (SELECT 1 FROM dbo.TaiKhoan WHERE Email = @email)
                        UPDATE dbo.TaiKhoan SET MatKhauHash = @hash, TrangThai = 1 WHERE Email = @email;
                    ELSE
                        INSERT dbo.TaiKhoan(HoTen, Email, SoDienThoai, MatKhauHash, VaiTro, TrangThai)
                        VALUES (@ten, @email, @sdt, @hash, @role, 1);
                    """;
                upRole.Parameters.Add(new SqlParameter("@ten", SqlDbType.NVarChar, 100) { Value = hoTenRole });
                upRole.Parameters.Add(new SqlParameter("@email", SqlDbType.VarChar, 254) { Value = emailRole });
                upRole.Parameters.Add(new SqlParameter("@sdt", SqlDbType.VarChar, 20) { Value = sdtRole });
                upRole.Parameters.Add(new SqlParameter("@hash", SqlDbType.NVarChar, 500) { Value = hashRole });
                upRole.Parameters.Add(new SqlParameter("@role", SqlDbType.VarChar, 20) { Value = roleCode });
                await upRole.ExecuteNonQueryAsync();
            }

            // 2. Seed tài khoản khách hàng test (khach4don@dragneel.vn / KhachTest123) kèm 4 đơn CHO_XAC_NHAN giao tận nơi
            int maKhachTest = 0;
            await using (var findCmd = c.CreateCommand())
            {
                findCmd.CommandText = "SELECT MaTaiKhoan FROM dbo.TaiKhoan WHERE Email = 'khach4don@dragneel.vn'";
                var res = await findCmd.ExecuteScalarAsync();
                if (res is not null and not DBNull)
                {
                    maKhachTest = Convert.ToInt32(res);
                }
                else
                {
                    var tk = new TaiKhoan { HoTen = "Trần Ngọc Test (4 Đơn)", Email = "khach4don@dragneel.vn", SoDienThoai = "0988776655", VaiTro = "KHACHHANG", TrangThai = true };
                    var hash = hasher.HashPassword(tk, "KhachTest123");
                    await using var ins = c.CreateCommand();
                    ins.CommandText = """
                        INSERT dbo.TaiKhoan(HoTen, Email, SoDienThoai, MatKhauHash, VaiTro, DiaChi, TrangThai)
                        OUTPUT INSERTED.MaTaiKhoan
                        VALUES (@ten, @email, @sdt, @hash, 'KHACHHANG', N'123 Lê Văn Sỹ, Quận 3, TP. Hồ Chí Minh', 1)
                        """;
                    ins.Parameters.Add(new SqlParameter("@ten", SqlDbType.NVarChar, 100) { Value = tk.HoTen });
                    ins.Parameters.Add(new SqlParameter("@email", SqlDbType.VarChar, 254) { Value = tk.Email });
                    ins.Parameters.Add(new SqlParameter("@sdt", SqlDbType.VarChar, 20) { Value = tk.SoDienThoai });
                    ins.Parameters.Add(new SqlParameter("@hash", SqlDbType.NVarChar, 500) { Value = hash });
                    maKhachTest = Convert.ToInt32(await ins.ExecuteScalarAsync());
                }
            }

            if (maKhachTest > 0)
            {
                await using var countDon = c.CreateCommand();
                countDon.CommandText = "SELECT COUNT(*) FROM dbo.DonThue WHERE MaTaiKhoan = @tk";
                countDon.Parameters.Add(new SqlParameter("@tk", SqlDbType.Int) { Value = maKhachTest });
                if (Convert.ToInt32(await countDon.ExecuteScalarAsync()) == 0)
                {
                    await using var seedOrders = c.CreateCommand();
                    seedOrders.CommandText = """
                        DECLARE @homNay DATE = CAST(DATEADD(HOUR, 7, SYSUTCDATETIME()) AS DATE);
                        DECLARE @ngayTra DATE = DATEADD(DAY, 3, @homNay);
                        DECLARE @i INT = 1;
                        WHILE @i <= 4
                        BEGIN
                            DECLARE @sp INT, @tenSp NVARCHAR(200), @sz NVARCHAR(30), @mau NVARCHAR(50), @gia DECIMAL(18,2), @goi INT, @them DECIMAL(18,2), @coc DECIMAL(18,2), @vs INT;
                            SELECT TOP 1 @sp = s.MaSanPham, @tenSp = s.TenSanPham, @sz = s.KichThuoc, @mau = s.MauSac,
                                         @gia = s.GiaThueGoi, @goi = s.SoNgayThueTrongGoi, @them = s.GiaThueMoiNgayThem,
                                         @coc = s.TienCoc, @vs = s.SoNgayVeSinh
                            FROM dbo.SanPham s
                            WHERE EXISTS (SELECT 1 FROM dbo.BoTrangPhuc b WHERE b.MaSanPham = s.MaSanPham AND b.TinhTrang = 'SAN_SANG')
                            ORDER BY s.MaSanPham + @i;

                            IF @sp IS NOT NULL
                            BEGIN
                                DECLARE @don INT;
                                INSERT dbo.DonThue(MaTaiKhoan, TrangThai, TenNguoiNhan, SoDienThoaiNhan, HinhThucNhan, MaChiNhanhNhan, PhuongThucThanhToan, DiaChiNhan, PhiGiaoNhan, GhiChu)
                                VALUES (@tk, 'CHO_XAC_NHAN', N'Trần Ngọc Test', '0988776655', 'GIAOHANG', NULL, 'TIENMAT',
                                        CONCAT(N'12', @i, N' Lê Văn Sỹ, Quận 3, TP. Hồ Chí Minh'), 35000,
                                        CONCAT(N'Đơn test chờ duyệt #', @i));
                                SET @don = SCOPE_IDENTITY();

                                INSERT dbo.ChiTietDonThue(MaDonThue, MaSanPham, SoLuong, TenSanPhamKhiThue, KichThuocKhiThue, MauSacKhiThue,
                                    NgayNhan, NgayTraDuKien, SoNgayVeSinhKhiThue, GiaGoiKhiThue, SoNgayTrongGoiKhiThue, GiaNgayThemKhiThue,
                                    TienThue, TienCoc, TrangThai)
                                VALUES (@don, @sp, 1, @tenSp, @sz, @mau, @homNay, @ngayTra, @vs, @gia, @goi, @them, @gia, @coc, 'GIU_CHO');
                            END
                            SET @i += 1;
                        END
                        """;
                    seedOrders.Parameters.Add(new SqlParameter("@tk", SqlDbType.Int) { Value = maKhachTest });
                    await seedOrders.ExecuteNonQueryAsync();
                    log.LogInformation("Đã tạo tài khoản khách test (khach4don@dragneel.vn / KhachTest123) với 4 đơn chờ duyệt.");
                }
            }

            // 3. Seed đánh giá mẫu đa dạng (1-5 sao) cho toàn bộ sản phẩm, điểm trung bình từ 4.1 đến 4.9 sao
            await using (var dgCheck = c.CreateCommand())
            {
                dgCheck.CommandText = """
                    SELECT COUNT(*) FROM (
                        SELECT s.TenSanPham
                        FROM dbo.SanPham s
                        WHERE s.TrangThai = 1
                        GROUP BY s.TenSanPham
                        HAVING (
                            SELECT COUNT(*) FROM dbo.DanhGiaSanPham dg
                            JOIN dbo.SanPham s2 ON s2.MaSanPham = dg.MaSanPham
                            WHERE s2.TenSanPham = s.TenSanPham
                        ) < 5
                        OR COALESCE((
                            SELECT AVG(CAST(dg.SoSao AS FLOAT)) FROM dbo.DanhGiaSanPham dg
                            JOIN dbo.SanPham s2 ON s2.MaSanPham = dg.MaSanPham
                            WHERE s2.TenSanPham = s.TenSanPham
                        ), 0) < 4.0
                    ) t
                    """;
                if (Convert.ToInt32(await dgCheck.ExecuteScalarAsync()) > 0)
                {
                    await using var seedDg = c.CreateCommand();
                    seedDg.CommandText = """
                        DECLARE @tk INT = (SELECT TOP 1 MaTaiKhoan FROM dbo.TaiKhoan WHERE VaiTro = 'KHACHHANG' ORDER BY MaTaiKhoan);
                        IF @tk IS NOT NULL
                        BEGIN
                            ;WITH SpDistinct AS (
                                SELECT MIN(MaSanPham) AS MaSanPham, TenSanPham,
                                       ROW_NUMBER() OVER (ORDER BY MIN(MaSanPham)) AS Rn
                                FROM dbo.SanPham
                                WHERE TrangThai = 1
                                GROUP BY TenSanPham
                            ),
                            NeedBase AS (
                                SELECT sp.MaSanPham, sp.TenSanPham, sp.Rn
                                FROM SpDistinct sp
                                WHERE (
                                    SELECT COUNT(*) FROM dbo.DanhGiaSanPham dg
                                    JOIN dbo.SanPham s2 ON s2.MaSanPham = dg.MaSanPham
                                    WHERE s2.TenSanPham = sp.TenSanPham
                                ) < 5
                            ),
                            MauDanhGia AS (
                                SELECT * FROM (VALUES
                                    (1, 5, N'Váy lên phom cực kỳ tôn dáng, ren mềm mịn và rất nhẹ khi di chuyển suốt buổi tiệc.'),
                                    (2, 5, N'Đội ngũ Dragneel chỉnh eo vừa khít, giao hàng đúng hẹn và đóng gói rất chỉn chu.'),
                                    (3, 5, N'Trang phục mới tinh, thơm tho, lên hình cưới ngoài trời cực kỳ lung linh!'),
                                    (4, 5, N'Chất liệu cao cấp hơn mong đợi, nhân viên tư vấn nhiệt tình và hỗ trợ thử đồ chu đáo.'),
                                    (5, 5, N'Mặc cả ngày lễ vẫn rất thoải mái, đường may tỉ mỉ chuẩn atelier.'),
                                    (6, 4, N'Thiết kế đẹp, sang trọng đúng chất cổ tích. Nên đặt lịch trước 1 tuần để giữ đúng size.'),
                                    (7, 4, N'Phom dáng chuẩn, màu sắc lên ảnh rất dịu mắt, giao nhận tận nơi tiện lợi.'),
                                    (8, 3, N'Mẫu đẹp nhưng phần tùng hơi dài so với chiều cao của mình, may mà shop hỗ trợ lên gấu kịp.'),
                                    (9, 2, N'Hôm nhận hàng hơi sát giờ hẹn một chút do kẹt xe, nhưng chất lượng trang phục thì ổn.'),
                                    (10, 1, N'Mình đặt nhầm size nên phải gửi yêu cầu đổi hàng, hơi mất công chờ vận chuyển đổi lại.')
                                ) v(Idx, Sao, Nd)
                            )
                            INSERT dbo.DanhGiaSanPham(MaSanPham, MaTaiKhoan, SoSao, NoiDung)
                            SELECT c.MaSanPham, @tk, m.Sao, m.Nd
                            FROM NeedBase c
                            CROSS JOIN MauDanhGia m
                            WHERE m.Idx IN (1, 2, 3, 4, 5, 6, 8, 9, 10);

                            -- Bổ sung thêm các lượt 5 sao khác nhau theo Rn % 6 để mọi sản phẩm đạt 4.1 - 4.9 sao không đồng đều
                            ;WITH SpDistinct2 AS (
                                SELECT MIN(MaSanPham) AS MaSanPham, TenSanPham,
                                       ROW_NUMBER() OVER (ORDER BY MIN(MaSanPham)) AS Rn
                                FROM dbo.SanPham
                                WHERE TrangThai = 1
                                GROUP BY TenSanPham
                            ),
                            NeedBoost AS (
                                SELECT sp.MaSanPham, sp.Rn
                                FROM SpDistinct2 sp
                                WHERE COALESCE((
                                    SELECT AVG(CAST(dg.SoSao AS FLOAT)) FROM dbo.DanhGiaSanPham dg
                                    JOIN dbo.SanPham s2 ON s2.MaSanPham = dg.MaSanPham
                                    WHERE s2.TenSanPham = sp.TenSanPham
                                ), 0) < 4.1
                                OR (
                                    SELECT COUNT(*) FROM dbo.DanhGiaSanPham dg
                                    JOIN dbo.SanPham s2 ON s2.MaSanPham = dg.MaSanPham
                                    WHERE s2.TenSanPham = sp.TenSanPham
                                ) < 11
                            ),
                            Boost5 AS (
                                SELECT * FROM (VALUES
                                    (1, N'Váy đẹp xuất sắc, ai trong tiệc cưới cũng khen sang trọng!'),
                                    (2, N'Dáng váy bồng bềnh nhẹ tênh, chụp ảnh cưới cực kỳ ăn hình.'),
                                    (3, N'Dịch vụ 10 điểm, giao nhận tận nơi rất đúng giờ.'),
                                    (4, N'Chất vải mềm mát, đường ren tinh xảo từng chi tiết.'),
                                    (5, N'Lần đầu thuê đồ cưới mà ưng ý từ khâu thử đồ tới trả đồ.'),
                                    (6, N'Tôn dáng cực kỳ, màu sắc bên ngoài còn đẹp hơn trong ảnh.'),
                                    (7, N'Rất đáng tiền, bạn bè mình đều hỏi địa chỉ Dragneel.'),
                                    (8, N'Chuẩn phong cách công chúa hoàng gia, mặc vào tự tin hẳn.'),
                                    (9, N'Nhân viên hỗ trợ chỉnh sửa số đo nhanh và rất có tâm.'),
                                    (10, N'Trang phục sạch sẽ thơm tho, đóng gói cẩn thận như mới.')
                                ) v(Idx, Nd)
                            )
                            INSERT dbo.DanhGiaSanPham(MaSanPham, MaTaiKhoan, SoSao, NoiDung)
                            SELECT b.MaSanPham, @tk, 5, x.Nd
                            FROM NeedBoost b
                            CROSS JOIN Boost5 x
                            WHERE x.Idx <= (3 + (b.Rn % 6) + CASE WHEN b.Rn % 3 = 0 THEN 2 ELSE 0 END);
                        END
                        """;
                    await seedDg.ExecuteNonQueryAsync();
                }
            }
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "Không cập nhật được schema/seed VANCHUYEN lúc khởi động.");
        }
    }
}

using Microsoft.Data.SqlClient;
using QLThueDoCuoi.Data;

namespace QLThueDoCuoi.Services;

// Chạy lúc khởi động: bù các cột mà bước đặt đơn cần nếu database cũ chưa có (an toàn khi chạy lại nhiều lần).
public static class DamBaoSchemaDatDon
{
    const string Sql = """
        IF OBJECT_ID(N'dbo.DonThue', N'U') IS NOT NULL
        BEGIN
            IF COL_LENGTH(N'dbo.DonThue', N'KenhThanhToan') IS NULL
                EXEC(N'ALTER TABLE dbo.DonThue ADD KenhThanhToan VARCHAR(8) NULL');
            IF COL_LENGTH(N'dbo.DonThue', N'KenhThanhToan') IS NOT NULL
            AND NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE parent_object_id=OBJECT_ID(N'dbo.DonThue')
                            AND name=N'CK_Don_Kenh' AND definition LIKE N'%SEPAY%')
            BEGIN
                DECLARE @go nvarchar(max)=N'';
                SELECT @go+=N'ALTER TABLE dbo.DonThue DROP CONSTRAINT '+QUOTENAME(name)+N';' FROM sys.check_constraints
                 WHERE parent_object_id=OBJECT_ID(N'dbo.DonThue')
                   AND (parent_column_id=COLUMNPROPERTY(OBJECT_ID(N'dbo.DonThue'),N'KenhThanhToan',N'ColumnId') OR name=N'CK_Don_Kenh');
                EXEC(@go);
                EXEC(N'ALTER TABLE dbo.DonThue ADD CONSTRAINT CK_Don_Kenh CHECK (KenhThanhToan IN (''MB'',''MOMO'',''VNPAY'',''SEPAY''))');
            END
            IF COL_LENGTH(N'dbo.DonThue', N'PhiGiaoNhan') IS NULL
                EXEC(N'ALTER TABLE dbo.DonThue ADD PhiGiaoNhan DECIMAL(18,2) NOT NULL CONSTRAINT DF_Don_PhiGiaoNhan DEFAULT 0');
            IF COL_LENGTH(N'dbo.DonThue', N'SoTienGiam') IS NULL
                EXEC(N'ALTER TABLE dbo.DonThue ADD SoTienGiam DECIMAL(18,2) NOT NULL CONSTRAINT DF_Don_SoTienGiam DEFAULT 0');
            IF COL_LENGTH(N'dbo.DonThue', N'MaKhuyenMai') IS NULL
                EXEC(N'ALTER TABLE dbo.DonThue ADD MaKhuyenMai INT NULL');
        END
        """;

    public static async Task ChayAsync(IServiceProvider sp)
    {
        var log = sp.GetRequiredService<ILoggerFactory>().CreateLogger("DamBaoSchemaDatDon");
        try
        {
            await using var c = sp.GetRequiredService<KetNoiDatabase>().TaoKetNoi(SqlClientFactory.Instance);
            await c.OpenAsync();
            await using var cmd = c.CreateCommand();
            cmd.CommandText = Sql;
            cmd.CommandTimeout = 30;
            await cmd.ExecuteNonQueryAsync();
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "Không kiểm tra/cập nhật được cột bảng DonThue lúc khởi động.");
        }
    }
}

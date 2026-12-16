using System.Net;
using System.Net.Mail;
using QLThueDoCuoi.Repositories;

namespace QLThueDoCuoi.Services;

public sealed class EmailThongBaoService(
    NhanVienDb db,
    IConfiguration config,
    ILogger<EmailThongBaoService> log)
{
    public async Task GuiChoTaiKhoanAsync(
        int maTaiKhoan,
        string loaiThongBao,
        string tieuDe,
        string noiDung,
        int? maDonThue = null,
        int? maLichHen = null)
    {
        try
        {
            await using var c = db.OpenConnection();
            await c.OpenAsync();

            var tkRows = await NhanVienDb.Rows(c, null,
                "SELECT Email, HoTen FROM dbo.TaiKhoan WHERE MaTaiKhoan = @id",
                ("@id", maTaiKhoan));
            if (tkRows.Count == 0) return;

            var email = Convert.ToString(tkRows[0]["Email"]);
            var daGuiSmtp = false;

            if (!string.IsNullOrWhiteSpace(email))
            {
                daGuiSmtp = await ThuGuiSmtpAsync(email, tieuDe, noiDung);
            }

            await NhanVienDb.Execute(c, null, """
                INSERT dbo.ThongBaoEmail(MaTaiKhoan, MaDonThue, MaLichHen, EmailNhan, LoaiThongBao, TieuDe, NoiDung, DaGuiSmtp)
                VALUES (@tk, @don, @hen, @email, @loai, @td, @nd, @smtp)
                """,
                ("@tk", maTaiKhoan),
                ("@don", maDonThue),
                ("@hen", maLichHen),
                ("@email", email),
                ("@loai", loaiThongBao),
                ("@td", tieuDe.Length > 250 ? tieuDe[..250] : tieuDe),
                ("@nd", noiDung),
                ("@smtp", daGuiSmtp ? 1 : 0));

            log.LogInformation("[EMAIL-{Loai}] To={Email} | {TieuDe} | SMTP={Smtp}",
                loaiThongBao, email ?? "(không có email)", tieuDe, daGuiSmtp);
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "Không ghi/gửi được email thông báo {Loai} cho tài khoản {Ma}", loaiThongBao, maTaiKhoan);
        }
    }

    async Task<bool> ThuGuiSmtpAsync(string toEmail, string tieuDe, string noiDung)
    {
        var host = config["Smtp:Host"] ?? config["BienNhanMail:Host"];
        var user = config["Smtp:Username"] ?? config["BienNhanMail:User"];
        var pass = config["Smtp:Password"] ?? config["BienNhanMail:Password"];
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(user) || string.IsNullOrWhiteSpace(pass))
            return false;

        var portStr = config["Smtp:Port"] ?? config["BienNhanMail:Port"];
        var port = int.TryParse(portStr, out var p) ? p : 587;
        var from = config["Smtp:From"] ?? config["BienNhanMail:From"] ?? user;

        using var client = new SmtpClient(host, port)
        {
            EnableSsl = true,
            Timeout = 10000,
            Credentials = new NetworkCredential(user, pass)
        };
        using var msg = new MailMessage(from, toEmail, tieuDe, noiDung);
        await client.SendMailAsync(msg);
        return true;
    }
}

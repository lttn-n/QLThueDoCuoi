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

    public async Task GuiChoAdminAsync(string tieuDe, string noiDung)
    {
        try
        {
            var emails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var cfgAdmins = config["BienNhanMail:AdminEmails"];
            if (!string.IsNullOrWhiteSpace(cfgAdmins))
            {
                foreach (var e in cfgAdmins.Split(new[] { ',', ';' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    emails.Add(e);
            }
            if (emails.Count == 0)
            {
                var rows = await db.Query("SELECT Email FROM dbo.TaiKhoan WHERE VaiTro IN ('ADMIN','NHANVIEN') AND TrangThai = 1 AND Email IS NOT NULL");
                foreach (var r in rows)
                {
                    var em = Convert.ToString(r["Email"]);
                    if (!string.IsNullOrWhiteSpace(em)) emails.Add(em.Trim());
                }
            }
            foreach (var em in emails)
                await ThuGuiSmtpAsync(em, tieuDe, noiDung);
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "Không gửi được email thông báo cho Admin: {TieuDe}", tieuDe);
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
        using var msg = new MailMessage(from, toEmail, tieuDe, TaoHtmlEmail(tieuDe, noiDung))
        {
            IsBodyHtml = true
        };
        await client.SendMailAsync(msg);
        return true;
    }

    static string TaoHtmlEmail(string tieuDe, string noiDung)
    {
        var encTitle = WebUtility.HtmlEncode(tieuDe);
        var lines = (noiDung ?? "").Replace("\r\n", "\n").Split('\n');
        var body = new System.Text.StringBuilder();
        foreach (var raw in lines)
        {
            var line = raw.TrimEnd();
            if (string.IsNullOrWhiteSpace(line))
            {
                body.Append("<div style='height:8px'></div>");
                continue;
            }
            var enc = WebUtility.HtmlEncode(line);
            if (line.StartsWith("•") || line.StartsWith("- "))
                body.Append($"<div style='margin:4px 0 4px 12px;color:#2c221c;'>{enc}</div>");
            else if (line.EndsWith(":"))
                body.Append($"<h3 style='margin:14px 0 6px;font-size:15px;color:#1e1611;'>{enc}</h3>");
            else
                body.Append($"<p style='margin:4px 0;line-height:1.55;color:#2c221c;'>{enc}</p>");
        }
        return $"""
            <div style="font-family:'Segoe UI',Arial,sans-serif;max-width:580px;margin:0 auto;padding:24px;background:#fcfaf7;border:1px solid #e6dacb;border-radius:14px;">
                <div style="font-size:11px;letter-spacing:.18em;color:#9b733b;font-weight:700;text-transform:uppercase;margin-bottom:6px;">✦ DRAGNEEL WEDDING RENTAL</div>
                <h2 style="margin:0 0 14px;font-size:20px;color:#1a130e;border-bottom:1px solid #eadfd2;padding-bottom:10px;">{encTitle}</h2>
                {body}
                <div style="margin-top:18px;padding-top:12px;border-top:1px solid #eadfd2;font-size:12px;color:#7a6a5c;">Dragneel Wedding Rental · 140 Lê Trọng Tấn, Tân Phú, TP.HCM</div>
            </div>
            """;
    }
}

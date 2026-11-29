/* Gắn hình sản phẩm cho CSDL QuanLyThueDoCuoi đã tạo sẵn (chạy 1 lần trong SSMS, KHÔNG xóa dữ liệu).
   Ghép theo TÊN sản phẩm: mọi dòng size/màu của cùng một mẫu dùng chung 1 hình.
   Hình nằm ở wwwroot/images/san-pham/<loại>/... */
USE QuanLyThueDoCuoi;
GO
UPDATE s SET s.DuongDanAnh = v.Duong
FROM dbo.SanPham s
JOIN (VALUES
    (N'Váy cưới Élodie', N'/images/san-pham/vay-cuoi/1.jpg'),
    (N'Váy cưới Seraphine', N'/images/san-pham/vay-cuoi/2.jpg'),
    (N'Váy cưới Aurelia', N'/images/san-pham/vay-cuoi/3.jpg'),
    (N'Váy cưới Celeste', N'/images/san-pham/vay-cuoi/4.jpg'),
    (N'Váy cưới Margaux', N'/images/san-pham/vay-cuoi/5.jpg'),
    (N'Váy cưới Isabeau', N'/images/san-pham/vay-cuoi/6.jpg'),
    (N'Váy cưới Odette', N'/images/san-pham/vay-cuoi/7.jpg'),
    (N'Váy cưới Liora', N'/images/san-pham/vay-cuoi/8.jpg'),
    (N'Váy cưới Valentina', N'/images/san-pham/vay-cuoi/9.jpg'),
    (N'Váy cưới Giselle', N'/images/san-pham/vay-cuoi/10.jpg'),
    (N'Váy cưới Amelie', N'/images/san-pham/vay-cuoi/11.jpg'),
    (N'Váy cưới Rosalind', N'/images/san-pham/vay-cuoi/12.jpg'),
    (N'Váy cưới Beatrix', N'/images/san-pham/vay-cuoi/13.jpg'),
    (N'Váy cưới Clementine', N'/images/san-pham/vay-cuoi/14.jpg'),
    (N'Váy cưới Delphine', N'/images/san-pham/vay-cuoi/15.jpg'),
    (N'Váy cưới Eleonora', N'/images/san-pham/vay-cuoi/16.jpg'),
    (N'Váy cưới Florence', N'/images/san-pham/vay-cuoi/17.jpg'),
    (N'Váy cưới Genevieve', N'/images/san-pham/vay-cuoi/18.jpg'),
    (N'Váy cưới Henriette', N'/images/san-pham/vay-cuoi/19.jpg'),
    (N'Váy cưới Ivanna', N'/images/san-pham/vay-cuoi/20.jpg'),
    (N'Áo dài Minh Châu', N'/images/san-pham/ao-dai/1.jpg'),
    (N'Áo dài Thanh Tâm', N'/images/san-pham/ao-dai/2.jpg'),
    (N'Áo dài Bích Ngọc', N'/images/san-pham/ao-dai/3.jpg'),
    (N'Áo dài Diễm Quỳnh', N'/images/san-pham/ao-dai/4.jpg'),
    (N'Áo dài Hồng Nhung', N'/images/san-pham/ao-dai/5.jpg'),
    (N'Áo dài Kim Ngân', N'/images/san-pham/ao-dai/6.jpg'),
    (N'Áo dài Lệ Quyên', N'/images/san-pham/ao-dai/7.jpg'),
    (N'Áo dài Mỹ Duyên', N'/images/san-pham/ao-dai/8.jpg'),
    (N'Áo dài Ngọc Lan', N'/images/san-pham/ao-dai/9.jpg'),
    (N'Áo dài Phương Anh', N'/images/san-pham/ao-dai/10.jpg'),
    (N'Áo dài Quỳnh Hoa', N'/images/san-pham/ao-dai/11.jpg'),
    (N'Áo dài Thúy Vi', N'/images/san-pham/ao-dai/12.jpg'),
    (N'Áo dài Uyên Nhi', N'/images/san-pham/ao-dai/13.jpg'),
    (N'Áo dài Vân Khánh', N'/images/san-pham/ao-dai/14.jpg'),
    (N'Áo dài Xuân Hương', N'/images/san-pham/ao-dai/15.jpg'),
    (N'Áo dài Yến Nhi', N'/images/san-pham/ao-dai/16.jpg'),
    (N'Áo dài Bảo Trâm', N'/images/san-pham/ao-dai/17.jpg'),
    (N'Áo dài Cẩm Tú', N'/images/san-pham/ao-dai/18.jpg'),
    (N'Áo dài Đan Thanh', N'/images/san-pham/ao-dai/19.jpg'),
    (N'Áo dài Gia Hân', N'/images/san-pham/ao-dai/20.jpg'),
    (N'Vest nam Modern Fit', N'/images/san-pham/vest/1.jpg'),
    (N'Vest nam Classic Tuxedo', N'/images/san-pham/vest/2.jpg'),
    (N'Vest nam Slim Navy', N'/images/san-pham/vest/3.jpg'),
    (N'Vest nam Charcoal 3 Piece', N'/images/san-pham/vest/4.jpg'),
    (N'Vest nam Midnight Tuxedo', N'/images/san-pham/vest/5.jpg'),
    (N'Vest nam Burgundy Velvet', N'/images/san-pham/vest/6.jpg'),
    (N'Vest nam Ivory Dinner', N'/images/san-pham/vest/7.jpg'),
    (N'Vest nam Champagne Gold', N'/images/san-pham/vest/8.jpg'),
    (N'Vest nam Forest Green', N'/images/san-pham/vest/9.jpg'),
    (N'Vest nam Light Gray Summer', N'/images/san-pham/vest/10.jpg'),
    (N'Vest nam Brown Tweed', N'/images/san-pham/vest/11.jpg'),
    (N'Vest nam Double Breasted', N'/images/san-pham/vest/12.jpg'),
    (N'Vest nam Mandarin', N'/images/san-pham/vest/13.jpg'),
    (N'Vest nam White Tuxedo', N'/images/san-pham/vest/14.jpg'),
    (N'Vest nam Sky Blue Linen', N'/images/san-pham/vest/15.jpg'),
    (N'Vest nam Beige Linen', N'/images/san-pham/vest/16.jpg'),
    (N'Vest nam Pinstripe Navy', N'/images/san-pham/vest/17.jpg'),
    (N'Vest nam Royal Blue', N'/images/san-pham/vest/18.jpg'),
    (N'Vest nam Dusty Blue', N'/images/san-pham/vest/19.jpg'),
    (N'Vest nam Emerald Velvet', N'/images/san-pham/vest/20.jpg'),
    (N'Set phụ kiện Pearl', N'/images/san-pham/phu-kien/setphukien.jpg'),
    (N'Khăn voan ren dài', N'/images/san-pham/phu-kien/khanvoan.jpg'),
    (N'Voan cài tóc ngắn', N'/images/san-pham/phu-kien/voancaitoc.jpg'),
    (N'Vương miện pha lê', N'/images/san-pham/phu-kien/vuongmieng.jpg'),
    (N'Băng đô ngọc trai', N'/images/san-pham/phu-kien/bangdongoctrai.jpg'),
    (N'Hoa cài tóc lụa', N'/images/san-pham/phu-kien/hoacaitoc.jpg'),
    (N'Bông tai ngọc trai', N'/images/san-pham/phu-kien/bongtaingoctrai.jpg'),
    (N'Vòng cổ pha lê', N'/images/san-pham/phu-kien/vongco.jpg'),
    (N'Găng tay ren', N'/images/san-pham/phu-kien/gangtay.jpg'),
    (N'Giày cao gót satin', N'/images/san-pham/phu-kien/giay.jpg'),
    (N'Bó hoa cầm tay lụa', N'/images/san-pham/phu-kien/bohoalua.jpg'),
    (N'Cà vạt lụa chú rể', N'/images/san-pham/phu-kien/cavat.jpg'),
    (N'Nơ cổ chú rể', N'/images/san-pham/phu-kien/nocochure.jpg'),
    (N'Khuy măng sét', N'/images/san-pham/phu-kien/khuy.jpg'),
    (N'Hoa cài ve áo', N'/images/san-pham/phu-kien/hoacaiao.jpg'),
    (N'Thắt lưng ngọc cô dâu', N'/images/san-pham/phu-kien/thatlungngoc.jpg'),
    (N'Túi cầm tay cô dâu', N'/images/san-pham/phu-kien/tui.jpg'),
    (N'Áo choàng bolero', N'/images/san-pham/phu-kien/aochoangbolero.jpg'),
    (N'Khăn choàng ren', N'/images/san-pham/phu-kien/khanchoangren.jpg'),
    (N'Đuôi váy rời', N'/images/san-pham/phu-kien/duoivay.jpg')
) v(Ten, Duong) ON v.Ten = s.TenSanPham;
PRINT CONCAT(N'Đã cập nhật hình cho ', @@ROWCOUNT, N' dòng sản phẩm.');
GO
-- Nạp hình vào bảng HinhAnhSanPham: mỗi mẫu 1 dòng (gắn vào dòng size nhỏ nhất), ThuTu 0 = ảnh chính.
-- Chạy lại nhiều lần vẫn an toàn: chỉ xóa/nạp lại các hình thuộc /images/san-pham/ (ảnh phụ khác giữ nguyên).
DELETE FROM dbo.HinhAnhSanPham WHERE DuongDan LIKE N'/images/san-pham/%';
INSERT dbo.HinhAnhSanPham(MaSanPham, DuongDan, ThuTu)
SELECT MIN(MaSanPham), DuongDanAnh, 0
FROM dbo.SanPham
WHERE DuongDanAnh LIKE N'/images/san-pham/%'
GROUP BY MaLoaiSanPham, TenSanPham, DuongDanAnh;
PRINT CONCAT(N'Đã nạp ', @@ROWCOUNT, N' hình vào HinhAnhSanPham.');
GO
-- Kiểm tra: sản phẩm còn dùng hình cũ (.svg) hoặc chưa có hình
SELECT MaSanPham, TenSanPham, DuongDanAnh FROM dbo.SanPham
WHERE DuongDanAnh IS NULL OR DuongDanAnh NOT LIKE N'/images/san-pham/%';

using QLThueDoCuoi.ViewModels;
namespace QLThueDoCuoi.Data;
public static class DuLieuGiaoDien
{
    public static IReadOnlyList<TheSanPhamViewModel> SanPham { get; } = new[]
    {
        new TheSanPhamViewModel(1,"Váy cưới Élodie","Váy cưới",2800000,3,"/images/san-pham/vay-cuoi/1.jpg","Bán chạy","S M L"),
        new TheSanPhamViewModel(5,"Vest nam Modern Fit","Vest chú rể",1600000,3,"/images/san-pham/vest/1.jpg","Mới","M L XL"),
        new TheSanPhamViewModel(9,"Áo dài Minh Châu","Áo dài",1800000,3,"/images/san-pham/ao-dai/1.jpg","Tuyển chọn","S M L"),
        new TheSanPhamViewModel(13,"Set phụ kiện Pearl","Phụ kiện",650000,3,"/images/san-pham/phu-kien/setphukien.jpg","Nổi bật","Freesize")
    };
}

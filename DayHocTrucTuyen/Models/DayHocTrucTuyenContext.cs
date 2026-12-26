using DayHocTrucTuyen.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace DayHocTrucTuyen.Models;

public partial class DayHocTrucTuyenContext : DbContext
{
    public DayHocTrucTuyenContext()
    {
    }

    public DayHocTrucTuyenContext(DbContextOptions<DayHocTrucTuyenContext> options)
        : base(options)
    {
    }

    // ==================== 28 BẢNG DỮ LIỆU (THEO SƠ ĐỒ ERD crowfoot.png) ====================
    public virtual DbSet<LoaiNd> LoaiNds { get; set; } = null!;
    public virtual DbSet<NguoiDung> NguoiDungs { get; set; } = null!;
    public virtual DbSet<PheDuyet> PheDuyets { get; set; } = null!;
    public virtual DbSet<GoiNangCap> GoiNangCaps { get; set; } = null!;
    public virtual DbSet<TrangThaiNangCap> TrangThaiNangCaps { get; set; } = null!;
    public virtual DbSet<ThichTrang> ThichTrangs { get; set; } = null!;
    public virtual DbSet<XemTrang> XemTrangs { get; set; } = null!;

    public virtual DbSet<Tag> Tags { get; set; } = null!;
    public virtual DbSet<LopHoc> LopHocs { get; set; } = null!;
    public virtual DbSet<LopThuocTag> LopThuocTags { get; set; } = null!;
    public virtual DbSet<HocSinhThuocLop> HocSinhThuocLops { get; set; } = null!;
    public virtual DbSet<DanhGiaLop> DanhGiaLops { get; set; } = null!;
    public virtual DbSet<LichSuTruyCap> LichSuTruyCaps { get; set; } = null!;

    public virtual DbSet<BaiDang> BaiDangs { get; set; } = null!;
    public virtual DbSet<Ghim> Ghims { get; set; } = null!;
    public virtual DbSet<BinhLuan> BinhLuans { get; set; } = null!;
    public virtual DbSet<CamXuc> CamXucs { get; set; } = null!;

    public virtual DbSet<PhongThi> PhongThis { get; set; } = null!;
    public virtual DbSet<CauHoiThi> CauHoiThis { get; set; } = null!;
    public virtual DbSet<ThoiGianLamBai> ThoiGianLamBais { get; set; } = null!;
    public virtual DbSet<CauTraLoi> CauTraLois { get; set; } = null!;
    public virtual DbSet<BiCamThi> BiCamThis { get; set; } = null!;

    public virtual DbSet<ViNguoiDung> ViNguoiDungs { get; set; } = null!;
    public virtual DbSet<LichSuGiaoDich> LichSuGiaoDichs { get; set; } = null!;
    public virtual DbSet<YeuCauThanhToan> YeuCauThanhToans { get; set; } = null!;

    public virtual DbSet<TinNhan> TinNhans { get; set; } = null!;
    public virtual DbSet<ThongBao> ThongBaos { get; set; } = null!;
    public virtual DbSet<BaoCao> BaoCaos { get; set; } = null!;

    // ==================== RBAC ĐỘNG (2 BẢNG MỞ RỘNG THEO HƯỚNG DẪN RBAC) ====================
    public virtual DbSet<Permission> Permissions { get; set; } = null!;
    public virtual DbSet<VaiTroQuyen> VaiTroQuyens { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // 1. LoaiND
        modelBuilder.Entity<LoaiNd>(entity =>
        {
            entity.ToTable("LoaiND");
            entity.HasKey(e => e.MaLoai);

            entity.Property(e => e.MaLoai).HasColumnName("Ma_Loai").HasMaxLength(5).IsUnicode(false);
            entity.Property(e => e.TenLoai).HasColumnName("Ten_Loai").HasMaxLength(50);
        });

        // 2. NguoiDung
        modelBuilder.Entity<NguoiDung>(entity =>
        {
            entity.ToTable("NguoiDung");
            entity.HasKey(e => e.MaNd);
            entity.HasIndex(e => e.Email).IsUnique();

            entity.Property(e => e.MaNd).HasColumnName("Ma_ND").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.MaLoai).HasColumnName("Ma_Loai").HasMaxLength(5).IsUnicode(false);
            entity.Property(e => e.HoLot).HasColumnName("Ho_Lot").HasMaxLength(50);
            entity.Property(e => e.Ten).HasColumnName("Ten").HasMaxLength(30);
            entity.Property(e => e.NgaySinh).HasColumnName("Ngay_Sinh").HasColumnType("date");
            entity.Property(e => e.GioiTinh).HasColumnName("Gioi_Tinh").HasMaxLength(15);
            entity.Property(e => e.Sdt).HasColumnName("SDT").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.Email).HasColumnName("Email").HasMaxLength(100).IsUnicode(false);
            entity.Property(e => e.MatKhau).HasColumnName("Mat_Khau").HasMaxLength(255).IsUnicode(false);
            entity.Property(e => e.ImgAvt).HasColumnName("Img_Avt").HasMaxLength(255);
            entity.Property(e => e.ImgBg).HasColumnName("Img_BG").HasMaxLength(255);
            entity.Property(e => e.TrangThai).HasColumnName("Trang_Thai").HasDefaultValue(true);
            entity.Property(e => e.MoTa).HasColumnName("Mo_Ta").HasMaxLength(500);
            entity.Property(e => e.NgayTao).HasColumnName("Ngay_Tao").HasColumnType("datetime");
            entity.Property(e => e.BiDanh).HasColumnName("Bi_Danh").HasMaxLength(50).IsUnicode(false);

            entity.HasOne(d => d.MaLoaiNavigation)
                .WithMany(p => p.NguoiDungs)
                .HasForeignKey(d => d.MaLoai)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_NguoiDung_LoaiND");
        });

        // 3. PheDuyet (1-0..1 Shared PK với NguoiDung)
        modelBuilder.Entity<PheDuyet>(entity =>
        {
            entity.ToTable("PheDuyet");
            entity.HasKey(e => e.MaNd);

            entity.Property(e => e.MaNd).HasColumnName("Ma_ND").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.NgayDangKy).HasColumnName("Ngay_Dang_Ky").HasColumnType("datetime");
            entity.Property(e => e.TrangThai).HasColumnName("Trang_Thai");
            entity.Property(e => e.GhiChu).HasColumnName("Ghi_Chu").HasMaxLength(500);

            entity.HasOne(d => d.MaNdNavigation)
                .WithOne(p => p.PheDuyet)
                .HasForeignKey<PheDuyet>(d => d.MaNd)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_PheDuyet_NguoiDung");
        });

        // 4. GoiNangCap
        modelBuilder.Entity<GoiNangCap>(entity =>
        {
            entity.ToTable("GoiNangCap");
            entity.HasKey(e => e.MaGoi);

            entity.Property(e => e.MaGoi).HasColumnName("Ma_Goi").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.TenGoi).HasColumnName("Ten_Goi").HasMaxLength(100);
            entity.Property(e => e.GiaTien).HasColumnName("Gia_Tien").HasColumnType("decimal(18, 0)");
            entity.Property(e => e.HieuLuc).HasColumnName("Hieu_Luc");
            entity.Property(e => e.MoTa).HasColumnName("Mo_Ta").HasMaxLength(1000);
        });

        // 5. TrangThaiNangCap (1-0..1 Shared PK với NguoiDung + FK GoiNangCap)
        modelBuilder.Entity<TrangThaiNangCap>(entity =>
        {
            entity.ToTable("TrangThaiNangCap");
            entity.HasKey(e => e.MaNd);

            entity.Property(e => e.MaNd).HasColumnName("Ma_ND").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.MaGoi).HasColumnName("Ma_Goi").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.NgayDangKy).HasColumnName("Ngay_Dang_Ky").HasColumnType("datetime");

            entity.HasOne(d => d.MaNdNavigation)
                .WithOne(p => p.TrangThaiNangCap)
                .HasForeignKey<TrangThaiNangCap>(d => d.MaNd)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_TrangThaiNangCap_NguoiDung");

            entity.HasOne(d => d.MaGoiNavigation)
                .WithMany(p => p.TrangThaiNangCaps)
                .HasForeignKey(d => d.MaGoi)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TrangThaiNangCap_GoiNangCap");
        });

        // 6. ThichTrang (2 FK trỏ về NguoiDung)
        modelBuilder.Entity<ThichTrang>(entity =>
        {
            entity.ToTable("ThichTrang");
            entity.HasKey(e => e.MaYt);

            entity.Property(e => e.MaYt).HasColumnName("Ma_YT").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.NguoiDung).HasColumnName("Nguoi_Dung").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.NguoiThich).HasColumnName("Nguoi_Thich").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.ThoiGian).HasColumnName("Thoi_Gian").HasColumnType("datetime");

            entity.HasOne(d => d.NguoiDungNavigation)
                .WithMany(p => p.ThichTrangNguoiDungs)
                .HasForeignKey(d => d.NguoiDung)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ThichTrang_NguoiDung");

            entity.HasOne(d => d.NguoiThichNavigation)
                .WithMany(p => p.ThichTrangNguoiThichs)
                .HasForeignKey(d => d.NguoiThich)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ThichTrang_NguoiThich");
        });

        // 7. XemTrang
        modelBuilder.Entity<XemTrang>(entity =>
        {
            entity.ToTable("XemTrang");
            entity.HasKey(e => e.MaXt);

            entity.Property(e => e.MaXt).HasColumnName("Ma_XT").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.NguoiXem).HasColumnName("Nguoi_Xem").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.ThoiGian).HasColumnName("Thoi_Gian").HasColumnType("datetime");
            entity.Property(e => e.NguoiDung).HasColumnName("Nguoi_Dung").HasMaxLength(15).IsUnicode(false);

            entity.HasOne(d => d.NguoiXemNavigation)
                .WithMany(p => p.XemTrangs)
                .HasForeignKey(d => d.NguoiXem)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_XemTrang_NguoiXem");
        });

        // 8. Tag
        modelBuilder.Entity<Tag>(entity =>
        {
            entity.ToTable("Tag");
            entity.HasKey(e => e.MaTag);

            entity.Property(e => e.MaTag).HasColumnName("Ma_Tag").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.TenTag).HasColumnName("Ten_Tag").HasMaxLength(100);
        });

        // 9. LopHoc
        modelBuilder.Entity<LopHoc>(entity =>
        {
            entity.ToTable("LopHoc");
            entity.HasKey(e => e.MaLop);
            entity.HasIndex(e => e.BiDanh).IsUnique();

            entity.Property(e => e.MaLop).HasColumnName("Ma_Lop").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.MaNd).HasColumnName("Ma_ND").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.NgayTao).HasColumnName("Ngay_Tao").HasColumnType("datetime");
            entity.Property(e => e.TenLop).HasColumnName("Ten_Lop").HasMaxLength(150);
            entity.Property(e => e.BiDanh).HasColumnName("Bi_Danh").HasMaxLength(50).IsUnicode(false);
            entity.Property(e => e.GiaTien).HasColumnName("Gia_Tien").HasColumnType("decimal(18, 0)");
            entity.Property(e => e.MoTa).HasColumnName("Mo_Ta").HasMaxLength(1000);
            entity.Property(e => e.TrangThai).HasColumnName("Trang_Thai").HasDefaultValue(true);
            entity.Property(e => e.ImgBia).HasColumnName("Img_Bia").HasMaxLength(255);

            entity.HasOne(d => d.MaNdNavigation)
                .WithMany(p => p.LopHocs)
                .HasForeignKey(d => d.MaNd)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_LopHoc_NguoiDung");
        });

        // 10. LopThuocTag
        modelBuilder.Entity<LopThuocTag>(entity =>
        {
            entity.ToTable("LopThuocTag");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id).HasColumnName("Id").UseIdentityColumn();
            entity.Property(e => e.MaTag).HasColumnName("Ma_Tag").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.MaLop).HasColumnName("Ma_Lop").HasMaxLength(15).IsUnicode(false);

            entity.HasOne(d => d.MaTagNavigation)
                .WithMany(p => p.LopThuocTags)
                .HasForeignKey(d => d.MaTag)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_LopThuocTag_Tag");

            entity.HasOne(d => d.MaLopNavigation)
                .WithMany(p => p.LopThuocTags)
                .HasForeignKey(d => d.MaLop)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_LopThuocTag_LopHoc");
        });

        // 11. HocSinhThuocLop — KHÓA CHÍNH KÉP (Ma_ND, Ma_Lop)
        modelBuilder.Entity<HocSinhThuocLop>(entity =>
        {
            entity.ToTable("HocSinhThuocLop");
            entity.HasKey(e => new { e.MaNd, e.MaLop });

            entity.Property(e => e.MaNd).HasColumnName("Ma_ND").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.MaLop).HasColumnName("Ma_Lop").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.NgayThamGia).HasColumnName("Ngay_Tham_Gia").HasColumnType("datetime");

            entity.HasOne(d => d.MaNdNavigation)
                .WithMany(p => p.HocSinhThuocLops)
                .HasForeignKey(d => d.MaNd)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_HocSinhThuocLop_NguoiDung");

            entity.HasOne(d => d.MaLopNavigation)
                .WithMany(p => p.HocSinhThuocLops)
                .HasForeignKey(d => d.MaLop)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_HocSinhThuocLop_LopHoc");
        });

        // 12. DanhGiaLop
        modelBuilder.Entity<DanhGiaLop>(entity =>
        {
            entity.ToTable("DanhGiaLop");
            entity.HasKey(e => e.MaDg);

            entity.Property(e => e.MaDg).HasColumnName("Ma_DG").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.MaNd).HasColumnName("Ma_ND").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.MaLop).HasColumnName("Ma_Lop").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.ThoiGian).HasColumnName("Thoi_Gian").HasColumnType("datetime");
            entity.Property(e => e.MucDo).HasColumnName("Muc_Do");
            entity.Property(e => e.GhiChu).HasColumnName("Ghi_Chu").HasMaxLength(500);

            entity.HasOne(d => d.MaNdNavigation)
                .WithMany(p => p.DanhGiaLops)
                .HasForeignKey(d => d.MaNd)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DanhGiaLop_NguoiDung");

            entity.HasOne(d => d.MaLopNavigation)
                .WithMany(p => p.DanhGiaLops)
                .HasForeignKey(d => d.MaLop)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_DanhGiaLop_LopHoc");
        });

        // 13. LichSuTruyCap — KHÓA CHÍNH PHỨC HỢP (Thoi_Gian, Ma_ND, Ma_Lop)
        modelBuilder.Entity<LichSuTruyCap>(entity =>
        {
            entity.ToTable("LichSuTruyCap");
            entity.HasKey(e => new { e.ThoiGian, e.MaNd, e.MaLop });

            entity.Property(e => e.ThoiGian).HasColumnName("Thoi_Gian").HasColumnType("datetime2");
            entity.Property(e => e.MaNd).HasColumnName("Ma_ND").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.MaLop).HasColumnName("Ma_Lop").HasMaxLength(15).IsUnicode(false);

            entity.HasOne(d => d.MaNdNavigation)
                .WithMany(p => p.LichSuTruyCaps)
                .HasForeignKey(d => d.MaNd)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_LichSuTruyCap_NguoiDung");

            entity.HasOne(d => d.MaLopNavigation)
                .WithMany(p => p.LichSuTruyCaps)
                .HasForeignKey(d => d.MaLop)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_LichSuTruyCap_LopHoc");
        });

        // 14. BaiDang
        modelBuilder.Entity<BaiDang>(entity =>
        {
            entity.ToTable("BaiDang");
            entity.HasKey(e => e.MaBai);

            entity.Property(e => e.MaBai).HasColumnName("Ma_Bai").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.MaLop).HasColumnName("Ma_Lop").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.MaNd).HasColumnName("Ma_ND").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.ThoiGian).HasColumnName("Thoi_Gian").HasColumnType("datetime");
            entity.Property(e => e.NoiDung).HasColumnName("Noi_Dung");
            entity.Property(e => e.DinhKem).HasColumnName("Dinh_Kem").HasMaxLength(500);
            entity.Property(e => e.TrangThai).HasColumnName("Trang_Thai").HasDefaultValue(true);

            entity.HasOne(d => d.MaLopNavigation)
                .WithMany(p => p.BaiDangs)
                .HasForeignKey(d => d.MaLop)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_BaiDang_LopHoc");

            entity.HasOne(d => d.MaNdNavigation)
                .WithMany(p => p.BaiDangs)
                .HasForeignKey(d => d.MaNd)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_BaiDang_NguoiDung");
        });

        // 15. Ghim (1-0..1 Shared PK với BaiDang)
        modelBuilder.Entity<Ghim>(entity =>
        {
            entity.ToTable("Ghim");
            entity.HasKey(e => e.MaBai);

            entity.Property(e => e.MaBai).HasColumnName("Ma_Bai").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.ThoiGian).HasColumnName("Thoi_Gian").HasColumnType("datetime");

            entity.HasOne(d => d.MaBaiNavigation)
                .WithOne(p => p.Ghim)
                .HasForeignKey<Ghim>(d => d.MaBai)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_Ghim_BaiDang");
        });

        // 16. BinhLuan — KHÓA CHÍNH PHỨC HỢP (Ma_Bai, Ma_ND, Thoi_Gian)
        modelBuilder.Entity<BinhLuan>(entity =>
        {
            entity.ToTable("BinhLuan");
            entity.HasKey(e => new { e.MaBai, e.MaNd, e.ThoiGian });

            entity.Property(e => e.MaBai).HasColumnName("Ma_Bai").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.MaNd).HasColumnName("Ma_ND").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.ThoiGian).HasColumnName("Thoi_Gian").HasColumnType("datetime2");
            entity.Property(e => e.NoiDung).HasColumnName("Noi_Dung").HasMaxLength(1000);
            entity.Property(e => e.DinhKem).HasColumnName("Dinh_Kem").HasMaxLength(500);

            entity.HasOne(d => d.MaBaiNavigation)
                .WithMany(p => p.BinhLuans)
                .HasForeignKey(d => d.MaBai)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_BinhLuan_BaiDang");

            entity.HasOne(d => d.MaNdNavigation)
                .WithMany(p => p.BinhLuans)
                .HasForeignKey(d => d.MaNd)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_BinhLuan_NguoiDung");
        });

        // 17. CamXuc — KHÓA CHÍNH KÉP (Ma_ND, Ma_Bai)
        modelBuilder.Entity<CamXuc>(entity =>
        {
            entity.ToTable("CamXuc");
            entity.HasKey(e => new { e.MaNd, e.MaBai });

            entity.Property(e => e.MaNd).HasColumnName("Ma_ND").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.MaBai).HasColumnName("Ma_Bai").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.ThoiGian).HasColumnName("Thoi_Gian").HasColumnType("datetime");

            entity.HasOne(d => d.MaNdNavigation)
                .WithMany(p => p.CamXucs)
                .HasForeignKey(d => d.MaNd)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CamXuc_NguoiDung");

            entity.HasOne(d => d.MaBaiNavigation)
                .WithMany(p => p.CamXucs)
                .HasForeignKey(d => d.MaBai)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_CamXuc_BaiDang");
        });

        // 18. PhongThi
        modelBuilder.Entity<PhongThi>(entity =>
        {
            entity.ToTable("PhongThi");
            entity.HasKey(e => e.MaPhong);

            entity.Property(e => e.MaPhong).HasColumnName("Ma_Phong").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.MaLop).HasColumnName("Ma_Lop").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.TenPhong).HasColumnName("Ten_Phong").HasMaxLength(150);
            entity.Property(e => e.NgayTao).HasColumnName("Ngay_Tao").HasColumnType("datetime");
            entity.Property(e => e.MatKhau).HasColumnName("Mat_Khau").HasMaxLength(50).IsUnicode(false);
            entity.Property(e => e.NgayMo).HasColumnName("Ngay_Mo").HasColumnType("datetime");
            entity.Property(e => e.NgayDong).HasColumnName("Ngay_Dong").HasColumnType("datetime");
            entity.Property(e => e.LuotThi).HasColumnName("Luot_Thi").HasDefaultValue(1);
            entity.Property(e => e.XemLai).HasColumnName("Xem_Lai").HasDefaultValue(true);
            entity.Property(e => e.ThoiLuong).HasColumnName("Thoi_Luong");

            entity.HasOne(d => d.MaLopNavigation)
                .WithMany(p => p.PhongThis)
                .HasForeignKey(d => d.MaLop)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_PhongThi_LopHoc");
        });

        // 19. CauHoiThi — KHÓA CHÍNH KÉP (STT, Ma_Phong)
        modelBuilder.Entity<CauHoiThi>(entity =>
        {
            entity.ToTable("CauHoiThi");
            entity.HasKey(e => new { e.Stt, e.MaPhong });

            entity.Property(e => e.Stt).HasColumnName("STT");
            entity.Property(e => e.MaPhong).HasColumnName("Ma_Phong").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.CauHoi).HasColumnName("Cau_Hoi");
            entity.Property(e => e.LoiGiai).HasColumnName("Loi_Giai");
            entity.Property(e => e.DapAn).HasColumnName("Dap_An").HasMaxLength(50);

            entity.HasOne(d => d.MaPhongNavigation)
                .WithMany(p => p.CauHoiThis)
                .HasForeignKey(d => d.MaPhong)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_CauHoiThi_PhongThi");
        });

        // 20. ThoiGianLamBai — KHÓA CHÍNH PHỨC HỢP (Ma_ND, Ma_Phong, Lan_Thu)
        modelBuilder.Entity<ThoiGianLamBai>(entity =>
        {
            entity.ToTable("ThoiGianLamBai");
            entity.HasKey(e => new { e.MaNd, e.MaPhong, e.LanThu });

            entity.Property(e => e.MaNd).HasColumnName("Ma_ND").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.MaPhong).HasColumnName("Ma_Phong").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.LanThu).HasColumnName("Lan_Thu");
            entity.Property(e => e.BatDau).HasColumnName("Bat_Dau").HasColumnType("datetime");
            entity.Property(e => e.KetThuc).HasColumnName("Ket_Thuc").HasColumnType("datetime");

            entity.HasOne(d => d.MaNdNavigation)
                .WithMany(p => p.ThoiGianLamBais)
                .HasForeignKey(d => d.MaNd)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ThoiGianLamBai_NguoiDung");

            entity.HasOne(d => d.MaPhongNavigation)
                .WithMany(p => p.ThoiGianLamBais)
                .HasForeignKey(d => d.MaPhong)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ThoiGianLamBai_PhongThi");
        });

        // 21. CauTraLoi — KHÓA CHÍNH 4 CỘT (STT, Ma_Phong, Ma_ND, Lan_Thu) + KHÓA NGOẠI KÉP (STT, Ma_Phong)
        modelBuilder.Entity<CauTraLoi>(entity =>
        {
            entity.ToTable("CauTraLoi");
            entity.HasKey(e => new { e.Stt, e.MaPhong, e.MaNd, e.LanThu });

            entity.Property(e => e.Stt).HasColumnName("STT");
            entity.Property(e => e.MaPhong).HasColumnName("Ma_Phong").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.MaNd).HasColumnName("Ma_ND").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.LanThu).HasColumnName("Lan_Thu");
            entity.Property(e => e.DapAn).HasColumnName("Dap_An").HasMaxLength(50);

            entity.HasOne(d => d.CauHoiThi)
                .WithMany(p => p.CauTraLois)
                .HasForeignKey(d => new { d.Stt, d.MaPhong })
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_CauTraLoi_CauHoiThi");

            entity.HasOne(d => d.MaNdNavigation)
                .WithMany(p => p.CauTraLois)
                .HasForeignKey(d => d.MaNd)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_CauTraLoi_NguoiDung");
        });

        // 22. BiCamThi — KHÓA CHÍNH KÉP (Ma_ND, Ma_Phong)
        modelBuilder.Entity<BiCamThi>(entity =>
        {
            entity.ToTable("BiCamThi");
            entity.HasKey(e => new { e.MaNd, e.MaPhong });

            entity.Property(e => e.MaNd).HasColumnName("Ma_ND").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.MaPhong).HasColumnName("Ma_Phong").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.LyDo).HasColumnName("Ly_Do").HasMaxLength(500);

            entity.HasOne(d => d.MaNdNavigation)
                .WithMany(p => p.BiCamThis)
                .HasForeignKey(d => d.MaNd)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_BiCamThi_NguoiDung");

            entity.HasOne(d => d.MaPhongNavigation)
                .WithMany(p => p.BiCamThis)
                .HasForeignKey(d => d.MaPhong)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_BiCamThi_PhongThi");
        });

        // 23. ViNguoiDung (1-1 Shared PK với NguoiDung)
        modelBuilder.Entity<ViNguoiDung>(entity =>
        {
            entity.ToTable("ViNguoiDung");
            entity.HasKey(e => e.MaNd);

            entity.Property(e => e.MaNd).HasColumnName("Ma_ND").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.SoDu).HasColumnName("So_Du").HasColumnType("decimal(18, 0)");
            entity.Property(e => e.NgayMo).HasColumnName("Ngay_Mo").HasColumnType("datetime");
            entity.Property(e => e.TrangThai).HasColumnName("Trang_Thai").HasDefaultValue(true);

            entity.HasOne(d => d.MaNdNavigation)
                .WithOne(p => p.ViNguoiDung)
                .HasForeignKey<ViNguoiDung>(d => d.MaNd)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_ViNguoiDung_NguoiDung");
        });

        // 24. LichSuGiaoDich — KHÓA CHÍNH KÉP (Ma_ND, Thoi_Gian)
        modelBuilder.Entity<LichSuGiaoDich>(entity =>
        {
            entity.ToTable("LichSuGiaoDich");
            entity.HasKey(e => new { e.MaNd, e.ThoiGian });

            entity.Property(e => e.MaNd).HasColumnName("Ma_ND").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.ThoiGian).HasColumnName("Thoi_Gian").HasColumnType("datetime2");
            entity.Property(e => e.ThuVao).HasColumnName("Thu_Vao");
            entity.Property(e => e.SoTien).HasColumnName("So_Tien").HasColumnType("decimal(18, 0)");
            entity.Property(e => e.SoDu).HasColumnName("So_Du").HasColumnType("decimal(18, 0)");
            entity.Property(e => e.GhiChu).HasColumnName("Ghi_Chu").HasMaxLength(500);

            entity.HasOne(d => d.MaNdNavigation)
                .WithMany(p => p.LichSuGiaoDichs)
                .HasForeignKey(d => d.MaNd)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_LichSuGiaoDich_NguoiDung");
        });

        // 25. YeuCauThanhToan — KHÓA CHÍNH KÉP (Ma_ND, Thoi_Gian)
        modelBuilder.Entity<YeuCauThanhToan>(entity =>
        {
            entity.ToTable("YeuCauThanhToan");
            entity.HasKey(e => new { e.MaNd, e.ThoiGian });

            entity.Property(e => e.MaNd).HasColumnName("Ma_ND").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.ThoiGian).HasColumnName("Thoi_Gian").HasColumnType("datetime2");
            entity.Property(e => e.LoaiThanhToan).HasColumnName("Loai_Thanh_Toan").HasMaxLength(50);
            entity.Property(e => e.SoTaiKhoan).HasColumnName("So_Tai_Khoan").HasMaxLength(50).IsUnicode(false);
            entity.Property(e => e.SoTien).HasColumnName("So_Tien").HasColumnType("decimal(18, 0)");
            entity.Property(e => e.TrangThai).HasColumnName("Trang_Thai");
            entity.Property(e => e.GhiChu).HasColumnName("Ghi_Chu").HasMaxLength(500);

            entity.HasOne(d => d.MaNdNavigation)
                .WithMany(p => p.YeuCauThanhToans)
                .HasForeignKey(d => d.MaNd)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_YeuCauThanhToan_NguoiDung");
        });

        // 26. TinNhan (2 FK trỏ về NguoiDung: Nguoi_Gui & Nguoi_Nhan)
        modelBuilder.Entity<TinNhan>(entity =>
        {
            entity.ToTable("TinNhan");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Id).HasColumnName("ID").UseIdentityColumn();
            entity.Property(e => e.NguoiGui).HasColumnName("Nguoi_Gui").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.NguoiNhan).HasColumnName("Nguoi_Nhan").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.ThoiGian).HasColumnName("Thoi_Gian").HasColumnType("datetime2");
            entity.Property(e => e.NoiDung).HasColumnName("Noi_Dung");
            entity.Property(e => e.TrangThai).HasColumnName("Trang_Thai").HasDefaultValue(false);

            entity.HasOne(d => d.NguoiGuiNavigation)
                .WithMany(p => p.TinNhanNguoiGuis)
                .HasForeignKey(d => d.NguoiGui)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TinNhan_NguoiGui");

            entity.HasOne(d => d.NguoiNhanNavigation)
                .WithMany(p => p.TinNhanNguoiNhans)
                .HasForeignKey(d => d.NguoiNhan)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_TinNhan_NguoiNhan");
        });

        // 27. ThongBao — KHÓA CHÍNH PHỨC HỢP (Ma_TB, Ma_ND, Thoi_Gian)
        modelBuilder.Entity<ThongBao>(entity =>
        {
            entity.ToTable("ThongBao");
            entity.HasKey(e => new { e.MaTb, e.MaNd, e.ThoiGian });

            entity.Property(e => e.MaTb).HasColumnName("Ma_TB").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.MaNd).HasColumnName("Ma_ND").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.ThoiGian).HasColumnName("Thoi_Gian").HasColumnType("datetime2");
            entity.Property(e => e.LoaiTb).HasColumnName("Loai_TB").HasMaxLength(30).IsUnicode(false);
            entity.Property(e => e.TieuDe).HasColumnName("Tieu_De").HasMaxLength(200);
            entity.Property(e => e.NoiDung).HasColumnName("Noi_Dung").HasMaxLength(1000);
            entity.Property(e => e.TrangThai).HasColumnName("Trang_Thai").HasDefaultValue(false);
            entity.Property(e => e.LienKet).HasColumnName("Lien_Ket").HasMaxLength(300);

            entity.HasOne(d => d.MaNdNavigation)
                .WithMany(p => p.ThongBaos)
                .HasForeignKey(d => d.MaNd)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ThongBao_NguoiDung");
        });

        // 28. BaoCao
        modelBuilder.Entity<BaoCao>(entity =>
        {
            entity.ToTable("BaoCao");
            entity.HasKey(e => e.MaBaoCao);

            entity.Property(e => e.MaBaoCao).HasColumnName("Ma_Bao_Cao").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.MaNd).HasColumnName("Ma_ND").HasMaxLength(15).IsUnicode(false);
            entity.Property(e => e.ThoiGian).HasColumnName("Thoi_Gian").HasColumnType("datetime2");
            entity.Property(e => e.ChiMuc).HasColumnName("Chi_Muc").HasMaxLength(300);
            entity.Property(e => e.NoiDung).HasColumnName("Noi_Dung").HasMaxLength(1000);
            entity.Property(e => e.GhiChu).HasColumnName("Ghi_Chu").HasMaxLength(500);

            entity.HasOne(d => d.MaNdNavigation)
                .WithMany(p => p.BaoCaos)
                .HasForeignKey(d => d.MaNd)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_BaoCao_NguoiDung");
        });

        // 29. Permission (RBAC động - mã quyền chuẩn tainguyen.hanhdong)
        modelBuilder.Entity<Permission>(entity =>
        {
            entity.ToTable("Permission");
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Code).IsUnique().HasDatabaseName("UQ_Permission_Code");

            entity.Property(e => e.Id).HasColumnName("Id").ValueGeneratedOnAdd();
            entity.Property(e => e.Code).HasColumnName("Code").HasMaxLength(100).IsUnicode(false).IsRequired();
            entity.Property(e => e.Description).HasColumnName("Description").HasMaxLength(255);
            entity.Property(e => e.GroupName).HasColumnName("Group_Name").HasMaxLength(50).IsRequired();
        });

        // 30. VaiTroQuyen (Bảng trung gian n-n LoaiND <-> Permission) — KHÓA CHÍNH KÉP (Ma_Loai, Permission_Id)
        modelBuilder.Entity<VaiTroQuyen>(entity =>
        {
            entity.ToTable("VaiTroQuyen");
            entity.HasKey(e => new { e.MaLoai, e.PermissionId });

            entity.Property(e => e.MaLoai).HasColumnName("Ma_Loai").HasMaxLength(5).IsUnicode(false);
            entity.Property(e => e.PermissionId).HasColumnName("Permission_Id");

            entity.HasOne(d => d.MaLoaiNavigation)
                .WithMany(p => p.VaiTroQuyens)
                .HasForeignKey(d => d.MaLoai)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_VaiTroQuyen_LoaiND");

            entity.HasOne(d => d.Permission)
                .WithMany(p => p.VaiTroQuyens)
                .HasForeignKey(d => d.PermissionId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("FK_VaiTroQuyen_Permission");
        });

        // Chuyển đổi kiểu cột datetime/datetime2 của SQL Server sang timestamp without time zone khi chạy PostgreSQL (Neon/Vercel)
        if (Database.IsNpgsql())
        {
            foreach (var entityType in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var property in entityType.GetProperties())
                {
                    var colType = property.GetColumnType();
                    if (string.Equals(colType, "datetime", StringComparison.OrdinalIgnoreCase)
                        || string.Equals(colType, "datetime2", StringComparison.OrdinalIgnoreCase))
                    {
                        property.SetColumnType("timestamp without time zone");
                    }
                }
            }
        }

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DayHocTrucTuyen.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "GoiNangCap",
                columns: table => new
                {
                    Ma_Goi = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Ten_Goi = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Gia_Tien = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    Hieu_Luc = table.Column<int>(type: "int", nullable: false),
                    Mo_Ta = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GoiNangCap", x => x.Ma_Goi);
                });

            migrationBuilder.CreateTable(
                name: "LoaiND",
                columns: table => new
                {
                    Ma_Loai = table.Column<string>(type: "varchar(5)", unicode: false, maxLength: 5, nullable: false),
                    Ten_Loai = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoaiND", x => x.Ma_Loai);
                });

            migrationBuilder.CreateTable(
                name: "Tag",
                columns: table => new
                {
                    Ma_Tag = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Ten_Tag = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tag", x => x.Ma_Tag);
                });

            migrationBuilder.CreateTable(
                name: "NguoiDung",
                columns: table => new
                {
                    Ma_ND = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Ma_Loai = table.Column<string>(type: "varchar(5)", unicode: false, maxLength: 5, nullable: false),
                    Ho_Lot = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    Ten = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Ngay_Sinh = table.Column<DateTime>(type: "date", nullable: true),
                    Gioi_Tinh = table.Column<string>(type: "nvarchar(15)", maxLength: 15, nullable: true),
                    SDT = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: true),
                    Email = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    Mat_Khau = table.Column<string>(type: "varchar(64)", unicode: false, maxLength: 64, nullable: false),
                    Img_Avt = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    Img_BG = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    Trang_Thai = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    Mo_Ta = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Ngay_Tao = table.Column<DateTime>(type: "datetime", nullable: false),
                    Bi_Danh = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NguoiDung", x => x.Ma_ND);
                    table.ForeignKey(
                        name: "FK_NguoiDung_LoaiND",
                        column: x => x.Ma_Loai,
                        principalTable: "LoaiND",
                        principalColumn: "Ma_Loai");
                });

            migrationBuilder.CreateTable(
                name: "BaoCao",
                columns: table => new
                {
                    Ma_Bao_Cao = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Ma_ND = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Thoi_Gian = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Chi_Muc = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Noi_Dung = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Ghi_Chu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BaoCao", x => x.Ma_Bao_Cao);
                    table.ForeignKey(
                        name: "FK_BaoCao_NguoiDung",
                        column: x => x.Ma_ND,
                        principalTable: "NguoiDung",
                        principalColumn: "Ma_ND");
                });

            migrationBuilder.CreateTable(
                name: "LichSuGiaoDich",
                columns: table => new
                {
                    Ma_ND = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Thoi_Gian = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Thu_Vao = table.Column<bool>(type: "bit", nullable: false),
                    So_Tien = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    So_Du = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    Ghi_Chu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LichSuGiaoDich", x => new { x.Ma_ND, x.Thoi_Gian });
                    table.ForeignKey(
                        name: "FK_LichSuGiaoDich_NguoiDung",
                        column: x => x.Ma_ND,
                        principalTable: "NguoiDung",
                        principalColumn: "Ma_ND");
                });

            migrationBuilder.CreateTable(
                name: "LopHoc",
                columns: table => new
                {
                    Ma_Lop = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Ma_ND = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Ngay_Tao = table.Column<DateTime>(type: "datetime", nullable: false),
                    Ten_Lop = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Bi_Danh = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    Gia_Tien = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    Mo_Ta = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Trang_Thai = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    Img_Bia = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LopHoc", x => x.Ma_Lop);
                    table.ForeignKey(
                        name: "FK_LopHoc_NguoiDung",
                        column: x => x.Ma_ND,
                        principalTable: "NguoiDung",
                        principalColumn: "Ma_ND");
                });

            migrationBuilder.CreateTable(
                name: "PheDuyet",
                columns: table => new
                {
                    Ma_ND = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Ngay_Dang_Ky = table.Column<DateTime>(type: "datetime", nullable: false),
                    Trang_Thai = table.Column<int>(type: "int", nullable: false),
                    Ghi_Chu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PheDuyet", x => x.Ma_ND);
                    table.ForeignKey(
                        name: "FK_PheDuyet_NguoiDung",
                        column: x => x.Ma_ND,
                        principalTable: "NguoiDung",
                        principalColumn: "Ma_ND",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ThichTrang",
                columns: table => new
                {
                    Ma_YT = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Nguoi_Dung = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Nguoi_Thich = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Thoi_Gian = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThichTrang", x => x.Ma_YT);
                    table.ForeignKey(
                        name: "FK_ThichTrang_NguoiDung",
                        column: x => x.Nguoi_Dung,
                        principalTable: "NguoiDung",
                        principalColumn: "Ma_ND");
                    table.ForeignKey(
                        name: "FK_ThichTrang_NguoiThich",
                        column: x => x.Nguoi_Thich,
                        principalTable: "NguoiDung",
                        principalColumn: "Ma_ND");
                });

            migrationBuilder.CreateTable(
                name: "ThongBao",
                columns: table => new
                {
                    Ma_TB = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Ma_ND = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Thoi_Gian = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Loai_TB = table.Column<string>(type: "varchar(30)", unicode: false, maxLength: 30, nullable: false),
                    Tieu_De = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Noi_Dung = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Trang_Thai = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    Lien_Ket = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThongBao", x => new { x.Ma_TB, x.Ma_ND, x.Thoi_Gian });
                    table.ForeignKey(
                        name: "FK_ThongBao_NguoiDung",
                        column: x => x.Ma_ND,
                        principalTable: "NguoiDung",
                        principalColumn: "Ma_ND");
                });

            migrationBuilder.CreateTable(
                name: "TinNhan",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Nguoi_Gui = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Nguoi_Nhan = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Thoi_Gian = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Noi_Dung = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Trang_Thai = table.Column<bool>(type: "bit", nullable: false, defaultValue: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TinNhan", x => x.ID);
                    table.ForeignKey(
                        name: "FK_TinNhan_NguoiGui",
                        column: x => x.Nguoi_Gui,
                        principalTable: "NguoiDung",
                        principalColumn: "Ma_ND");
                    table.ForeignKey(
                        name: "FK_TinNhan_NguoiNhan",
                        column: x => x.Nguoi_Nhan,
                        principalTable: "NguoiDung",
                        principalColumn: "Ma_ND");
                });

            migrationBuilder.CreateTable(
                name: "TrangThaiNangCap",
                columns: table => new
                {
                    Ma_ND = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Ma_Goi = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Ngay_Dang_Ky = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TrangThaiNangCap", x => x.Ma_ND);
                    table.ForeignKey(
                        name: "FK_TrangThaiNangCap_GoiNangCap",
                        column: x => x.Ma_Goi,
                        principalTable: "GoiNangCap",
                        principalColumn: "Ma_Goi");
                    table.ForeignKey(
                        name: "FK_TrangThaiNangCap_NguoiDung",
                        column: x => x.Ma_ND,
                        principalTable: "NguoiDung",
                        principalColumn: "Ma_ND",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ViNguoiDung",
                columns: table => new
                {
                    Ma_ND = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    So_Du = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    Ngay_Mo = table.Column<DateTime>(type: "datetime", nullable: false),
                    Trang_Thai = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ViNguoiDung", x => x.Ma_ND);
                    table.ForeignKey(
                        name: "FK_ViNguoiDung_NguoiDung",
                        column: x => x.Ma_ND,
                        principalTable: "NguoiDung",
                        principalColumn: "Ma_ND",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "XemTrang",
                columns: table => new
                {
                    Ma_XT = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Nguoi_Xem = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Thoi_Gian = table.Column<DateTime>(type: "datetime", nullable: false),
                    Nguoi_Dung = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_XemTrang", x => x.Ma_XT);
                    table.ForeignKey(
                        name: "FK_XemTrang_NguoiXem",
                        column: x => x.Nguoi_Xem,
                        principalTable: "NguoiDung",
                        principalColumn: "Ma_ND");
                });

            migrationBuilder.CreateTable(
                name: "YeuCauThanhToan",
                columns: table => new
                {
                    Ma_ND = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Thoi_Gian = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Loai_Thanh_Toan = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    So_Tai_Khoan = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    So_Tien = table.Column<decimal>(type: "decimal(18,0)", nullable: false),
                    Trang_Thai = table.Column<int>(type: "int", nullable: false),
                    Ghi_Chu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_YeuCauThanhToan", x => new { x.Ma_ND, x.Thoi_Gian });
                    table.ForeignKey(
                        name: "FK_YeuCauThanhToan_NguoiDung",
                        column: x => x.Ma_ND,
                        principalTable: "NguoiDung",
                        principalColumn: "Ma_ND");
                });

            migrationBuilder.CreateTable(
                name: "BaiDang",
                columns: table => new
                {
                    Ma_Bai = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Ma_Lop = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Ma_ND = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Thoi_Gian = table.Column<DateTime>(type: "datetime", nullable: false),
                    Noi_Dung = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Dinh_Kem = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Trang_Thai = table.Column<bool>(type: "bit", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BaiDang", x => x.Ma_Bai);
                    table.ForeignKey(
                        name: "FK_BaiDang_LopHoc",
                        column: x => x.Ma_Lop,
                        principalTable: "LopHoc",
                        principalColumn: "Ma_Lop");
                    table.ForeignKey(
                        name: "FK_BaiDang_NguoiDung",
                        column: x => x.Ma_ND,
                        principalTable: "NguoiDung",
                        principalColumn: "Ma_ND");
                });

            migrationBuilder.CreateTable(
                name: "DanhGiaLop",
                columns: table => new
                {
                    Ma_DG = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Ma_ND = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Ma_Lop = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Thoi_Gian = table.Column<DateTime>(type: "datetime", nullable: false),
                    Muc_Do = table.Column<int>(type: "int", nullable: false),
                    Ghi_Chu = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DanhGiaLop", x => x.Ma_DG);
                    table.ForeignKey(
                        name: "FK_DanhGiaLop_LopHoc",
                        column: x => x.Ma_Lop,
                        principalTable: "LopHoc",
                        principalColumn: "Ma_Lop");
                    table.ForeignKey(
                        name: "FK_DanhGiaLop_NguoiDung",
                        column: x => x.Ma_ND,
                        principalTable: "NguoiDung",
                        principalColumn: "Ma_ND");
                });

            migrationBuilder.CreateTable(
                name: "HocSinhThuocLop",
                columns: table => new
                {
                    Ma_ND = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Ma_Lop = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Ngay_Tham_Gia = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HocSinhThuocLop", x => new { x.Ma_ND, x.Ma_Lop });
                    table.ForeignKey(
                        name: "FK_HocSinhThuocLop_LopHoc",
                        column: x => x.Ma_Lop,
                        principalTable: "LopHoc",
                        principalColumn: "Ma_Lop");
                    table.ForeignKey(
                        name: "FK_HocSinhThuocLop_NguoiDung",
                        column: x => x.Ma_ND,
                        principalTable: "NguoiDung",
                        principalColumn: "Ma_ND");
                });

            migrationBuilder.CreateTable(
                name: "LichSuTruyCap",
                columns: table => new
                {
                    Thoi_Gian = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Ma_ND = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Ma_Lop = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LichSuTruyCap", x => x.Thoi_Gian);
                    table.ForeignKey(
                        name: "FK_LichSuTruyCap_LopHoc",
                        column: x => x.Ma_Lop,
                        principalTable: "LopHoc",
                        principalColumn: "Ma_Lop");
                    table.ForeignKey(
                        name: "FK_LichSuTruyCap_NguoiDung",
                        column: x => x.Ma_ND,
                        principalTable: "NguoiDung",
                        principalColumn: "Ma_ND");
                });

            migrationBuilder.CreateTable(
                name: "LopThuocTag",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ma_Tag = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Ma_Lop = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LopThuocTag", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LopThuocTag_LopHoc",
                        column: x => x.Ma_Lop,
                        principalTable: "LopHoc",
                        principalColumn: "Ma_Lop",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_LopThuocTag_Tag",
                        column: x => x.Ma_Tag,
                        principalTable: "Tag",
                        principalColumn: "Ma_Tag",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PhongThi",
                columns: table => new
                {
                    Ma_Phong = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Ma_Lop = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Ten_Phong = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    Ngay_Tao = table.Column<DateTime>(type: "datetime", nullable: false),
                    Mat_Khau = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: true),
                    Ngay_Mo = table.Column<DateTime>(type: "datetime", nullable: false),
                    Ngay_Dong = table.Column<DateTime>(type: "datetime", nullable: false),
                    Luot_Thi = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                    Xem_Lai = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    Thoi_Luong = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PhongThi", x => x.Ma_Phong);
                    table.ForeignKey(
                        name: "FK_PhongThi_LopHoc",
                        column: x => x.Ma_Lop,
                        principalTable: "LopHoc",
                        principalColumn: "Ma_Lop");
                });

            migrationBuilder.CreateTable(
                name: "BinhLuan",
                columns: table => new
                {
                    Ma_Bai = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Ma_ND = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Thoi_Gian = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Noi_Dung = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Dinh_Kem = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BinhLuan", x => new { x.Ma_Bai, x.Ma_ND, x.Thoi_Gian });
                    table.ForeignKey(
                        name: "FK_BinhLuan_BaiDang",
                        column: x => x.Ma_Bai,
                        principalTable: "BaiDang",
                        principalColumn: "Ma_Bai",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BinhLuan_NguoiDung",
                        column: x => x.Ma_ND,
                        principalTable: "NguoiDung",
                        principalColumn: "Ma_ND");
                });

            migrationBuilder.CreateTable(
                name: "CamXuc",
                columns: table => new
                {
                    Ma_ND = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Ma_Bai = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Thoi_Gian = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CamXuc", x => new { x.Ma_ND, x.Ma_Bai });
                    table.ForeignKey(
                        name: "FK_CamXuc_BaiDang",
                        column: x => x.Ma_Bai,
                        principalTable: "BaiDang",
                        principalColumn: "Ma_Bai",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CamXuc_NguoiDung",
                        column: x => x.Ma_ND,
                        principalTable: "NguoiDung",
                        principalColumn: "Ma_ND");
                });

            migrationBuilder.CreateTable(
                name: "Ghim",
                columns: table => new
                {
                    Ma_Bai = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Thoi_Gian = table.Column<DateTime>(type: "datetime", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ghim", x => x.Ma_Bai);
                    table.ForeignKey(
                        name: "FK_Ghim_BaiDang",
                        column: x => x.Ma_Bai,
                        principalTable: "BaiDang",
                        principalColumn: "Ma_Bai",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BiCamThi",
                columns: table => new
                {
                    Ma_ND = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Ma_Phong = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Ly_Do = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BiCamThi", x => new { x.Ma_ND, x.Ma_Phong });
                    table.ForeignKey(
                        name: "FK_BiCamThi_NguoiDung",
                        column: x => x.Ma_ND,
                        principalTable: "NguoiDung",
                        principalColumn: "Ma_ND");
                    table.ForeignKey(
                        name: "FK_BiCamThi_PhongThi",
                        column: x => x.Ma_Phong,
                        principalTable: "PhongThi",
                        principalColumn: "Ma_Phong",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CauHoiThi",
                columns: table => new
                {
                    STT = table.Column<int>(type: "int", nullable: false),
                    Ma_Phong = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Cau_Hoi = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Loi_Giai = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Dap_An = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CauHoiThi", x => new { x.STT, x.Ma_Phong });
                    table.ForeignKey(
                        name: "FK_CauHoiThi_PhongThi",
                        column: x => x.Ma_Phong,
                        principalTable: "PhongThi",
                        principalColumn: "Ma_Phong",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ThoiGianLamBai",
                columns: table => new
                {
                    Ma_ND = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Ma_Phong = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Lan_Thu = table.Column<int>(type: "int", nullable: false),
                    Bat_Dau = table.Column<DateTime>(type: "datetime", nullable: false),
                    Ket_Thuc = table.Column<DateTime>(type: "datetime", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ThoiGianLamBai", x => new { x.Ma_ND, x.Ma_Phong, x.Lan_Thu });
                    table.ForeignKey(
                        name: "FK_ThoiGianLamBai_NguoiDung",
                        column: x => x.Ma_ND,
                        principalTable: "NguoiDung",
                        principalColumn: "Ma_ND");
                    table.ForeignKey(
                        name: "FK_ThoiGianLamBai_PhongThi",
                        column: x => x.Ma_Phong,
                        principalTable: "PhongThi",
                        principalColumn: "Ma_Phong");
                });

            migrationBuilder.CreateTable(
                name: "CauTraLoi",
                columns: table => new
                {
                    STT = table.Column<int>(type: "int", nullable: false),
                    Ma_Phong = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Ma_ND = table.Column<string>(type: "varchar(15)", unicode: false, maxLength: 15, nullable: false),
                    Lan_Thu = table.Column<int>(type: "int", nullable: false),
                    Dap_An = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CauTraLoi", x => new { x.STT, x.Ma_Phong, x.Ma_ND, x.Lan_Thu });
                    table.ForeignKey(
                        name: "FK_CauTraLoi_CauHoiThi",
                        columns: x => new { x.STT, x.Ma_Phong },
                        principalTable: "CauHoiThi",
                        principalColumns: new[] { "STT", "Ma_Phong" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CauTraLoi_NguoiDung",
                        column: x => x.Ma_ND,
                        principalTable: "NguoiDung",
                        principalColumn: "Ma_ND");
                });

            migrationBuilder.CreateIndex(
                name: "IX_BaiDang_Ma_Lop",
                table: "BaiDang",
                column: "Ma_Lop");

            migrationBuilder.CreateIndex(
                name: "IX_BaiDang_Ma_ND",
                table: "BaiDang",
                column: "Ma_ND");

            migrationBuilder.CreateIndex(
                name: "IX_BaoCao_Ma_ND",
                table: "BaoCao",
                column: "Ma_ND");

            migrationBuilder.CreateIndex(
                name: "IX_BiCamThi_Ma_Phong",
                table: "BiCamThi",
                column: "Ma_Phong");

            migrationBuilder.CreateIndex(
                name: "IX_BinhLuan_Ma_ND",
                table: "BinhLuan",
                column: "Ma_ND");

            migrationBuilder.CreateIndex(
                name: "IX_CamXuc_Ma_Bai",
                table: "CamXuc",
                column: "Ma_Bai");

            migrationBuilder.CreateIndex(
                name: "IX_CauHoiThi_Ma_Phong",
                table: "CauHoiThi",
                column: "Ma_Phong");

            migrationBuilder.CreateIndex(
                name: "IX_CauTraLoi_Ma_ND",
                table: "CauTraLoi",
                column: "Ma_ND");

            migrationBuilder.CreateIndex(
                name: "IX_DanhGiaLop_Ma_Lop",
                table: "DanhGiaLop",
                column: "Ma_Lop");

            migrationBuilder.CreateIndex(
                name: "IX_DanhGiaLop_Ma_ND",
                table: "DanhGiaLop",
                column: "Ma_ND");

            migrationBuilder.CreateIndex(
                name: "IX_HocSinhThuocLop_Ma_Lop",
                table: "HocSinhThuocLop",
                column: "Ma_Lop");

            migrationBuilder.CreateIndex(
                name: "IX_LichSuTruyCap_Ma_Lop",
                table: "LichSuTruyCap",
                column: "Ma_Lop");

            migrationBuilder.CreateIndex(
                name: "IX_LichSuTruyCap_Ma_ND",
                table: "LichSuTruyCap",
                column: "Ma_ND");

            migrationBuilder.CreateIndex(
                name: "IX_LopHoc_Bi_Danh",
                table: "LopHoc",
                column: "Bi_Danh",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LopHoc_Ma_ND",
                table: "LopHoc",
                column: "Ma_ND");

            migrationBuilder.CreateIndex(
                name: "IX_LopThuocTag_Ma_Lop",
                table: "LopThuocTag",
                column: "Ma_Lop");

            migrationBuilder.CreateIndex(
                name: "IX_LopThuocTag_Ma_Tag",
                table: "LopThuocTag",
                column: "Ma_Tag");

            migrationBuilder.CreateIndex(
                name: "IX_NguoiDung_Email",
                table: "NguoiDung",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_NguoiDung_Ma_Loai",
                table: "NguoiDung",
                column: "Ma_Loai");

            migrationBuilder.CreateIndex(
                name: "IX_PhongThi_Ma_Lop",
                table: "PhongThi",
                column: "Ma_Lop");

            migrationBuilder.CreateIndex(
                name: "IX_ThichTrang_Nguoi_Dung",
                table: "ThichTrang",
                column: "Nguoi_Dung");

            migrationBuilder.CreateIndex(
                name: "IX_ThichTrang_Nguoi_Thich",
                table: "ThichTrang",
                column: "Nguoi_Thich");

            migrationBuilder.CreateIndex(
                name: "IX_ThoiGianLamBai_Ma_Phong",
                table: "ThoiGianLamBai",
                column: "Ma_Phong");

            migrationBuilder.CreateIndex(
                name: "IX_ThongBao_Ma_ND",
                table: "ThongBao",
                column: "Ma_ND");

            migrationBuilder.CreateIndex(
                name: "IX_TinNhan_Nguoi_Gui",
                table: "TinNhan",
                column: "Nguoi_Gui");

            migrationBuilder.CreateIndex(
                name: "IX_TinNhan_Nguoi_Nhan",
                table: "TinNhan",
                column: "Nguoi_Nhan");

            migrationBuilder.CreateIndex(
                name: "IX_TrangThaiNangCap_Ma_Goi",
                table: "TrangThaiNangCap",
                column: "Ma_Goi");

            migrationBuilder.CreateIndex(
                name: "IX_XemTrang_Nguoi_Xem",
                table: "XemTrang",
                column: "Nguoi_Xem");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BaoCao");

            migrationBuilder.DropTable(
                name: "BiCamThi");

            migrationBuilder.DropTable(
                name: "BinhLuan");

            migrationBuilder.DropTable(
                name: "CamXuc");

            migrationBuilder.DropTable(
                name: "CauTraLoi");

            migrationBuilder.DropTable(
                name: "DanhGiaLop");

            migrationBuilder.DropTable(
                name: "Ghim");

            migrationBuilder.DropTable(
                name: "HocSinhThuocLop");

            migrationBuilder.DropTable(
                name: "LichSuGiaoDich");

            migrationBuilder.DropTable(
                name: "LichSuTruyCap");

            migrationBuilder.DropTable(
                name: "LopThuocTag");

            migrationBuilder.DropTable(
                name: "PheDuyet");

            migrationBuilder.DropTable(
                name: "ThichTrang");

            migrationBuilder.DropTable(
                name: "ThoiGianLamBai");

            migrationBuilder.DropTable(
                name: "ThongBao");

            migrationBuilder.DropTable(
                name: "TinNhan");

            migrationBuilder.DropTable(
                name: "TrangThaiNangCap");

            migrationBuilder.DropTable(
                name: "ViNguoiDung");

            migrationBuilder.DropTable(
                name: "XemTrang");

            migrationBuilder.DropTable(
                name: "YeuCauThanhToan");

            migrationBuilder.DropTable(
                name: "CauHoiThi");

            migrationBuilder.DropTable(
                name: "BaiDang");

            migrationBuilder.DropTable(
                name: "Tag");

            migrationBuilder.DropTable(
                name: "GoiNangCap");

            migrationBuilder.DropTable(
                name: "PhongThi");

            migrationBuilder.DropTable(
                name: "LopHoc");

            migrationBuilder.DropTable(
                name: "NguoiDung");

            migrationBuilder.DropTable(
                name: "LoaiND");
        }
    }
}

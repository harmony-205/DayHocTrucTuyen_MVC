using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DayHocTrucTuyen.Migrations
{
    /// <inheritdoc />
    public partial class AddRbacPermissionTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Permission",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                    Group_Name = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Permission", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "VaiTroQuyen",
                columns: table => new
                {
                    Ma_Loai = table.Column<string>(type: "varchar(5)", unicode: false, maxLength: 5, nullable: false),
                    Permission_Id = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VaiTroQuyen", x => new { x.Ma_Loai, x.Permission_Id });
                    table.ForeignKey(
                        name: "FK_VaiTroQuyen_LoaiND",
                        column: x => x.Ma_Loai,
                        principalTable: "LoaiND",
                        principalColumn: "Ma_Loai");
                    table.ForeignKey(
                        name: "FK_VaiTroQuyen_Permission",
                        column: x => x.Permission_Id,
                        principalTable: "Permission",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "UQ_Permission_Code",
                table: "Permission",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_VaiTroQuyen_Permission_Id",
                table: "VaiTroQuyen",
                column: "Permission_Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "VaiTroQuyen");

            migrationBuilder.DropTable(
                name: "Permission");
        }
    }
}

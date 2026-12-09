using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DayHocTrucTuyen.Migrations
{
    /// <inheritdoc />
    public partial class UpdateLichSuTruyCapCompositeKey : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_LichSuTruyCap",
                table: "LichSuTruyCap");

            migrationBuilder.AddPrimaryKey(
                name: "PK_LichSuTruyCap",
                table: "LichSuTruyCap",
                columns: new[] { "Thoi_Gian", "Ma_ND", "Ma_Lop" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropPrimaryKey(
                name: "PK_LichSuTruyCap",
                table: "LichSuTruyCap");

            migrationBuilder.AddPrimaryKey(
                name: "PK_LichSuTruyCap",
                table: "LichSuTruyCap",
                column: "Thoi_Gian");
        }
    }
}

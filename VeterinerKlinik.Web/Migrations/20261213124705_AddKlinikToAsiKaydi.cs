using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinerKlinik.Web.Migrations
{
    /// <inheritdoc />
    public partial class AddKlinikToAsiKaydi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "KlinikId",
                table: "AsiKayitlari",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_AsiKayitlari_KlinikId",
                table: "AsiKayitlari",
                column: "KlinikId");

            migrationBuilder.AddForeignKey(
                name: "FK_AsiKayitlari_Klinikler_KlinikId",
                table: "AsiKayitlari",
                column: "KlinikId",
                principalTable: "Klinikler",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AsiKayitlari_Klinikler_KlinikId",
                table: "AsiKayitlari");

            migrationBuilder.DropIndex(
                name: "IX_AsiKayitlari_KlinikId",
                table: "AsiKayitlari");

            migrationBuilder.DropColumn(
                name: "KlinikId",
                table: "AsiKayitlari");
        }
    }
}

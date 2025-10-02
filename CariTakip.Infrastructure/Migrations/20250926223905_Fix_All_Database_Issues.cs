using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CariTakip.Infrastructure.Migrations
{
    public partial class Fix_All_Database_Issues : Migration
    {
  
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_StokOzetler_Depolar_DepoId1",
                table: "StokOzetler");

            migrationBuilder.DropForeignKey(
                name: "FK_StokOzetler_Urunler_UrunId1",
                table: "StokOzetler");

            migrationBuilder.DropIndex(
                name: "IX_StokOzetler_DepoId1",
                table: "StokOzetler");

            migrationBuilder.DropIndex(
                name: "IX_StokOzetler_UrunId1",
                table: "StokOzetler");

            migrationBuilder.DropColumn(
                name: "DepoId1",
                table: "StokOzetler");

            migrationBuilder.DropColumn(
                name: "UrunId1",
                table: "StokOzetler");
        }
 
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "DepoId1",
                table: "StokOzetler",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<Guid>(
                name: "UrunId1",
                table: "StokOzetler",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_StokOzetler_DepoId1",
                table: "StokOzetler",
                column: "DepoId1");

            migrationBuilder.CreateIndex(
                name: "IX_StokOzetler_UrunId1",
                table: "StokOzetler",
                column: "UrunId1");

            migrationBuilder.AddForeignKey(
                name: "FK_StokOzetler_Depolar_DepoId1",
                table: "StokOzetler",
                column: "DepoId1",
                principalTable: "Depolar",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_StokOzetler_Urunler_UrunId1",
                table: "StokOzetler",
                column: "UrunId1",
                principalTable: "Urunler",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CariTakip.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Fix_BelgeSatir_Nav : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
         /*   migrationBuilder.DropForeignKey(
                name: "FK_BelgeSatirlar_Belgeler_BelgeId1",
                table: "BelgeSatirlar");

            migrationBuilder.DropForeignKey(
                name: "FK_BelgeSatirlar_Depolar_DepoId1",
                table: "BelgeSatirlar");

            migrationBuilder.DropForeignKey(
                name: "FK_BelgeSatirlar_Urunler_UrunId1",
                table: "BelgeSatirlar");

            migrationBuilder.DropIndex(
                name: "IX_BelgeSatirlar_BelgeId1",
                table: "BelgeSatirlar");

            migrationBuilder.DropIndex(
                name: "IX_BelgeSatirlar_DepoId1",
                table: "BelgeSatirlar");

            migrationBuilder.DropIndex(
                name: "IX_BelgeSatirlar_UrunId1",
                table: "BelgeSatirlar");

            migrationBuilder.DropColumn(
                name: "BelgeId1",
                table: "BelgeSatirlar");

           migrationBuilder.DropColumn(
                name: "DepoId1",
                table: "BelgeSatirlar");

           migrationBuilder.DropColumn(
                name: "UrunId1",
                table: "BelgeSatirlar");*/
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "BelgeId1",
                table: "BelgeSatirlar",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "DepoId1",
                table: "BelgeSatirlar",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "UrunId1",
                table: "BelgeSatirlar",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_BelgeSatirlar_BelgeId1",
                table: "BelgeSatirlar",
                column: "BelgeId1");

            migrationBuilder.CreateIndex(
                name: "IX_BelgeSatirlar_DepoId1",
                table: "BelgeSatirlar",
                column: "DepoId1");

            migrationBuilder.CreateIndex(
                name: "IX_BelgeSatirlar_UrunId1",
                table: "BelgeSatirlar",
                column: "UrunId1");

            migrationBuilder.AddForeignKey(
                name: "FK_BelgeSatirlar_Belgeler_BelgeId1",
                table: "BelgeSatirlar",
                column: "BelgeId1",
                principalTable: "Belgeler",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_BelgeSatirlar_Depolar_DepoId1",
                table: "BelgeSatirlar",
                column: "DepoId1",
                principalTable: "Depolar",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_BelgeSatirlar_Urunler_UrunId1",
                table: "BelgeSatirlar",
                column: "UrunId1",
                principalTable: "Urunler",
                principalColumn: "Id");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CariTakip.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Fix_Depoid1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
        name: "FK_BelgeSatirlar_Depolar_DepoId1",
        table: "BelgeSatirlar");

            migrationBuilder.DropIndex(
                name: "IX_BelgeSatirlar_DepoId1",
                table: "BelgeSatirlar");

            migrationBuilder.DropColumn(
                name: "DepoId1",
                table: "BelgeSatirlar");

          /*  migrationBuilder.AddForeignKey(
                name: "FK_BelgeSatirlar_Depolar_DepoId",
                table: "BelgeSatirlar",
                column: "DepoId",
                principalTable: "Depolar",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);*/

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}

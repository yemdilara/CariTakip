using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CariTakip.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Fix_StokOzet_ForeignKeys : Migration
    {
        /// <inheritdoc />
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

            if (migrationBuilder.ActiveProvider == "Npgsql.EntityFrameworkCore.PostgreSQL")
            {
                migrationBuilder.Sql(@"
                    DO $$ 
                    BEGIN
                        IF EXISTS(SELECT 1 FROM information_schema.columns WHERE table_name = 'BelgeSatirlar' AND column_name = 'BelgeId1') THEN
                            ALTER TABLE ""BelgeSatirlar"" DROP COLUMN IF EXISTS ""BelgeId1"";
                        END IF;
                        
                        IF EXISTS(SELECT 1 FROM information_schema.columns WHERE table_name = 'BelgeSatirlar' AND column_name = 'UrunId1') THEN
                            ALTER TABLE ""BelgeSatirlar"" DROP COLUMN IF EXISTS ""UrunId1"";
                        END IF;
                        
                        IF EXISTS(SELECT 1 FROM information_schema.columns WHERE table_name = 'BelgeSatirlar' AND column_name = 'DepoId1') THEN
                            ALTER TABLE ""BelgeSatirlar"" DROP COLUMN IF EXISTS ""DepoId1"";
                        END IF;
                    END $$;
                ");
            }
        }

        /// <inheritdoc />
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
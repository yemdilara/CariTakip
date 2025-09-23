using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CariTakip.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Init_FKFix : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Belgeler",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    No = table.Column<string>(type: "text", nullable: false),
                    BelgeTuru = table.Column<string>(type: "text", nullable: false),
                    CariId = table.Column<Guid>(type: "uuid", nullable: false),
                    Tarih = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Aciklama = table.Column<string>(type: "text", nullable: true),
                    ToplamTutar = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Belgeler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Cariler",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Unvan = table.Column<string>(type: "text", nullable: false),
                    Telefon = table.Column<string>(type: "text", nullable: true),
                    Email = table.Column<string>(type: "text", nullable: true),
                    VergiNo = table.Column<string>(type: "text", nullable: true),
                    Adres = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cariler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Depolar",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Kod = table.Column<string>(type: "text", nullable: false),
                    Ad = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Depolar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Urunler",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Kod = table.Column<string>(type: "text", nullable: false),
                    Ad = table.Column<string>(type: "text", nullable: false),
                    Barkod = table.Column<string>(type: "text", nullable: true),
                    Birim = table.Column<string>(type: "text", nullable: false),
                    Aktif = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Urunler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CariHareketler",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CariId = table.Column<Guid>(type: "uuid", nullable: false),
                    Tarih = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    Tutar = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    IslemTuru = table.Column<string>(type: "text", nullable: false),
                    Aciklama = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CariHareketler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CariHareketler_Cariler_CariId",
                        column: x => x.CariId,
                        principalTable: "Cariler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BelgeSatirlar",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BelgeId = table.Column<Guid>(type: "uuid", nullable: false),
                    UrunId = table.Column<Guid>(type: "uuid", nullable: false),
                    DepoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Miktar = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    BirimFiyat = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    Tutar = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BelgeSatirlar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BelgeSatirlar_Belgeler_BelgeId",
                        column: x => x.BelgeId,
                        principalTable: "Belgeler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_BelgeSatirlar_Depolar_DepoId",
                        column: x => x.DepoId,
                        principalTable: "Depolar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BelgeSatirlar_Urunler_UrunId",
                        column: x => x.UrunId,
                        principalTable: "Urunler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StokHareketler",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UrunId = table.Column<Guid>(type: "uuid", nullable: false),
                    DepoId = table.Column<Guid>(type: "uuid", nullable: false),
                    Tarih = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IslemTuru = table.Column<string>(type: "text", nullable: false),
                    Miktar = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    BirimFiyat = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    Aciklama = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StokHareketler", x => x.Id);
                    table.CheckConstraint("CK_StokHareket_IslemTuru", "(\"IslemTuru\" = 'Giris' OR \"IslemTuru\" = 'Cikis')");
                    table.CheckConstraint("CK_StokHareket_Miktar", "\"Miktar\" > 0");
                    table.ForeignKey(
                        name: "FK_StokHareketler_Depolar_DepoId",
                        column: x => x.DepoId,
                        principalTable: "Depolar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StokHareketler_Urunler_UrunId",
                        column: x => x.UrunId,
                        principalTable: "Urunler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "StokOzetler",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UrunId = table.Column<Guid>(type: "uuid", nullable: false),
                    UrunId1 = table.Column<Guid>(type: "uuid", nullable: false),
                    DepoId = table.Column<Guid>(type: "uuid", nullable: false),
                    DepoId1 = table.Column<Guid>(type: "uuid", nullable: false),
                    Miktar = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    OrtalamaMaliyet = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StokOzetler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_StokOzetler_Depolar_DepoId",
                        column: x => x.DepoId,
                        principalTable: "Depolar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StokOzetler_Depolar_DepoId1",
                        column: x => x.DepoId1,
                        principalTable: "Depolar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_StokOzetler_Urunler_UrunId",
                        column: x => x.UrunId,
                        principalTable: "Urunler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_StokOzetler_Urunler_UrunId1",
                        column: x => x.UrunId1,
                        principalTable: "Urunler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Belgeler_No",
                table: "Belgeler",
                column: "No",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BelgeSatirlar_BelgeId_UrunId_DepoId",
                table: "BelgeSatirlar",
                columns: new[] { "BelgeId", "UrunId", "DepoId" });

            migrationBuilder.CreateIndex(
                name: "IX_BelgeSatirlar_DepoId",
                table: "BelgeSatirlar",
                column: "DepoId");

            migrationBuilder.CreateIndex(
                name: "IX_BelgeSatirlar_UrunId",
                table: "BelgeSatirlar",
                column: "UrunId");

            migrationBuilder.CreateIndex(
                name: "IX_CariHareketler_CariId",
                table: "CariHareketler",
                column: "CariId");

            migrationBuilder.CreateIndex(
                name: "IX_Cariler_Unvan",
                table: "Cariler",
                column: "Unvan");

            migrationBuilder.CreateIndex(
                name: "IX_Depolar_Kod",
                table: "Depolar",
                column: "Kod",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StokHareketler_DepoId",
                table: "StokHareketler",
                column: "DepoId");

            migrationBuilder.CreateIndex(
                name: "IX_StokHareketler_UrunId_DepoId_Tarih",
                table: "StokHareketler",
                columns: new[] { "UrunId", "DepoId", "Tarih" });

            migrationBuilder.CreateIndex(
                name: "IX_StokOzetler_DepoId",
                table: "StokOzetler",
                column: "DepoId");

            migrationBuilder.CreateIndex(
                name: "IX_StokOzetler_DepoId1",
                table: "StokOzetler",
                column: "DepoId1");

            migrationBuilder.CreateIndex(
                name: "IX_StokOzetler_UrunId_DepoId",
                table: "StokOzetler",
                columns: new[] { "UrunId", "DepoId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_StokOzetler_UrunId1",
                table: "StokOzetler",
                column: "UrunId1");

            migrationBuilder.CreateIndex(
                name: "IX_Urunler_Kod",
                table: "Urunler",
                column: "Kod",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BelgeSatirlar");

            migrationBuilder.DropTable(
                name: "CariHareketler");

            migrationBuilder.DropTable(
                name: "StokHareketler");

            migrationBuilder.DropTable(
                name: "StokOzetler");

            migrationBuilder.DropTable(
                name: "Belgeler");

            migrationBuilder.DropTable(
                name: "Cariler");

            migrationBuilder.DropTable(
                name: "Depolar");

            migrationBuilder.DropTable(
                name: "Urunler");
        }
    }
}

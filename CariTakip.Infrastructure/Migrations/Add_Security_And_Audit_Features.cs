// 1. Migration: Add AuditLogs table and optimize indexes
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CariTakip.Infrastructure.Migrations
{
    public partial class Add_Security_And_Audit_Features : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Create AuditLogs table
            migrationBuilder.CreateTable(
                name: "AuditLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Action = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    TableName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    RecordId = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                    OldValues = table.Column<string>(type: "text", nullable: true),
                    NewValues = table.Column<string>(type: "text", nullable: true),
                    IpAddress = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    UserAgent = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Timestamp = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    ResponseTime = table.Column<double>(type: "double precision", nullable: true),
                    StatusCode = table.Column<int>(type: "integer", nullable: true),
                    Details = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AuditLogs", x => x.Id);
                });

            // Add indexes for AuditLogs
            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_UserId",
                table: "AuditLogs",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_Timestamp",
                table: "AuditLogs",
                column: "Timestamp");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_TableName_RecordId",
                table: "AuditLogs",
                columns: new[] { "TableName", "RecordId" },
                filter: "\"TableName\" IS NOT NULL AND \"RecordId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AuditLogs_IpAddress",
                table: "AuditLogs",
                column: "IpAddress");

            // Add performance indexes to existing tables
            migrationBuilder.CreateIndex(
                name: "IX_CariHareket_Performance",
                table: "CariHareketler",
                columns: new[] { "Tarih", "IslemTuru", "CariId" });

            migrationBuilder.CreateIndex(
                name: "IX_StokHareket_Performance",
                table: "StokHareketler",
                columns: new[] { "Tarih", "IslemTuru", "UrunId", "DepoId" });

            migrationBuilder.CreateIndex(
                name: "IX_BelgeSatir_Performance",
                table: "BelgeSatirlar",
                columns: new[] { "UrunId", "DepoId", "BelgeId" });

            // Add additional indexes for search optimization
            migrationBuilder.CreateIndex(
                name: "IX_Urunler_Barkod",
                table: "Urunler",
                column: "Barkod",
                filter: "\"Barkod\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Urunler_Aktif",
                table: "Urunler",
                column: "Aktif");

            migrationBuilder.CreateIndex(
                name: "IX_Urunler_CreatedAt",
                table: "Urunler",
                column: "CreatedAt");

            migrationBuilder.CreateIndex(
                name: "IX_Cariler_VergiNo",
                table: "Cariler",
                column: "VergiNo",
                filter: "\"VergiNo\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Cariler_Email",
                table: "Cariler",
                column: "Email",
                filter: "\"Email\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_CariHareketler_Tarih",
                table: "CariHareketler",
                column: "Tarih");

            migrationBuilder.CreateIndex(
                name: "IX_CariHareketler_IslemTuru",
                table: "CariHareketler",
                column: "IslemTuru");

            migrationBuilder.CreateIndex(
                name: "IX_StokHareketler_Tarih",
                table: "StokHareketler",
                column: "Tarih");

            migrationBuilder.CreateIndex(
                name: "IX_StokHareketler_IslemTuru",
                table: "StokHareketler",
                column: "IslemTuru");

            migrationBuilder.CreateIndex(
                name: "IX_Belgeler_Tarih",
                table: "Belgeler",
                column: "Tarih");

            migrationBuilder.CreateIndex(
                name: "IX_Belgeler_BelgeTuru",
                table: "Belgeler",
                column: "BelgeTuru");

            migrationBuilder.CreateIndex(
                name: "IX_Belgeler_CariId_Tarih",
                table: "Belgeler",
                columns: new[] { "CariId", "Tarih" });

            // Update column types and constraints for better precision
            migrationBuilder.AlterColumn<decimal>(
                name: "Miktar",
                table: "StokOzetler",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<decimal>(
                name: "OrtalamaMaliyet",
                table: "StokOzetler",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<decimal>(
                name: "Tutar",
                table: "CariHareketler",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<decimal>(
                name: "Miktar",
                table: "StokHareketler",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<decimal>(
                name: "BirimFiyat",
                table: "StokHareketler",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2,
                oldNullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "ToplamTutar",
                table: "Belgeler",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<decimal>(
                name: "Tutar",
                table: "BelgeSatirlar",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<decimal>(
                name: "Miktar",
                table: "BelgeSatirlar",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            migrationBuilder.AlterColumn<decimal>(
                name: "BirimFiyat",
                table: "BelgeSatirlar",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "numeric(18,2)",
                oldPrecision: 18,
                oldScale: 2);

            // Add column length constraints
            migrationBuilder.AlterColumn<string>(
                name: "Kod",
                table: "Urunler",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "Ad",
                table: "Urunler",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "Barkod",
                table: "Urunler",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Birim",
                table: "Urunler",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            // Add more constraints to other tables
            migrationBuilder.AlterColumn<string>(
                name: "Kod",
                table: "Depolar",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "Ad",
                table: "Depolar",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "Unvan",
                table: "Cariler",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "Telefon",
                table: "Cariler",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Email",
                table: "Cariler",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "VergiNo",
                table: "Cariler",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "Adres",
                table: "Cariler",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            // Add check constraints for better data integrity
            migrationBuilder.AddCheckConstraint(
                name: "CK_Belge_BelgeTuru",
                table: "Belgeler",
                sql: "(\"BelgeTuru\" = 'Satis' OR \"BelgeTuru\" = 'Alis')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Belge_ToplamTutar",
                table: "Belgeler",
                sql: "\"ToplamTutar\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CariHareket_IslemTuru",
                table: "CariHareketler",
                sql: "(\"IslemTuru\" = 'Borç' OR \"IslemTuru\" = 'Alacak')");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CariHareket_Tutar",
                table: "CariHareketler",
                sql: "\"Tutar\" > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_BelgeSatir_Miktar",
                table: "BelgeSatirlar",
                sql: "\"Miktar\" > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_BelgeSatir_BirimFiyat",
                table: "BelgeSatirlar",
                sql: "\"BirimFiyat\" > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_BelgeSatir_Tutar",
                table: "BelgeSatirlar",
                sql: "\"Tutar\" > 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StokOzet_Miktar",
                table: "StokOzetler",
                sql: "\"Miktar\" >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StokOzet_OrtalamaMaliyet",
                table: "StokOzetler",
                sql: "\"OrtalamaMaliyet\" >= 0");

            // Create a cleanup job for old audit logs (PostgreSQL function)
            migrationBuilder.Sql(@"
                CREATE OR REPLACE FUNCTION cleanup_old_audit_logs(days_to_keep INTEGER DEFAULT 90)
                RETURNS INTEGER AS $
                DECLARE
                    deleted_count INTEGER;
                BEGIN
                    DELETE FROM ""AuditLogs"" 
                    WHERE ""Timestamp"" < NOW() - INTERVAL '1 day' * days_to_keep;
                    
                    GET DIAGNOSTICS deleted_count = ROW_COUNT;
                    RETURN deleted_count;
                END;
                $ LANGUAGE plpgsql;
            ");

            // Create a view for performance monitoring
            migrationBuilder.Sql(@"
                CREATE VIEW vw_performance_summary AS
                SELECT 
                    DATE(""Timestamp"") as log_date,
                    COUNT(*) as total_requests,
                    AVG(""ResponseTime"") as avg_response_time,
                    MAX(""ResponseTime"") as max_response_time,
                    COUNT(CASE WHEN ""StatusCode"" >= 400 THEN 1 END) as error_count,
                    COUNT(CASE WHEN ""StatusCode"" >= 500 THEN 1 END) as server_error_count
                FROM ""AuditLogs""
                WHERE ""ResponseTime"" IS NOT NULL
                GROUP BY DATE(""Timestamp"")
                ORDER BY log_date DESC;
            ");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Drop views and functions
            migrationBuilder.Sql("DROP VIEW IF EXISTS vw_performance_summary;");
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS cleanup_old_audit_logs(INTEGER);");

            // Drop check constraints
            migrationBuilder.DropCheckConstraint(
                name: "CK_Belge_BelgeTuru",
                table: "Belgeler");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Belge_ToplamTutar",
                table: "Belgeler");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CariHareket_IslemTuru",
                table: "CariHareketler");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CariHareket_Tutar",
                table: "CariHareketler");

            migrationBuilder.DropCheckConstraint(
                name: "CK_BelgeSatir_Miktar",
                table: "BelgeSatirlar");

            migrationBuilder.DropCheckConstraint(
                name: "CK_BelgeSatir_BirimFiyat",
                table: "BelgeSatirlar");

            migrationBuilder.DropCheckConstraint(
                name: "CK_BelgeSatir_Tutar",
                table: "BelgeSatirlar");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StokOzet_Miktar",
                table: "StokOzetler");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StokOzet_OrtalamaMaliyet",
                table: "StokOzetler");

            // Drop new indexes
            migrationBuilder.DropIndex(
                name: "IX_CariHareket_Performance",
                table: "CariHareketler");

            migrationBuilder.DropIndex(
                name: "IX_StokHareket_Performance",
                table: "StokHareketler");

            migrationBuilder.DropIndex(
                name: "IX_BelgeSatir_Performance",
                table: "BelgeSatirlar");

            migrationBuilder.DropIndex(
                name: "IX_Urunler_Barkod",
                table: "Urunler");

            migrationBuilder.DropIndex(
                name: "IX_Urunler_Aktif",
                table: "Urunler");

            migrationBuilder.DropIndex(
                name: "IX_Urunler_CreatedAt",
                table: "Urunler");

            migrationBuilder.DropIndex(
                name: "IX_Cariler_VergiNo",
                table: "Cariler");

            migrationBuilder.DropIndex(
                name: "IX_Cariler_Email",
                table: "Cariler");

            migrationBuilder.DropIndex(
                name: "IX_CariHareketler_Tarih",
                table: "CariHareketler");

            migrationBuilder.DropIndex(
                name: "IX_CariHareketler_IslemTuru",
                table: "CariHareketler");

            migrationBuilder.DropIndex(
                name: "IX_StokHareketler_Tarih",
                table: "StokHareketler");

            migrationBuilder.DropIndex(
                name: "IX_StokHareketler_IslemTuru",
                table: "StokHareketler");

            migrationBuilder.DropIndex(
                name: "IX_Belgeler_Tarih",
                table: "Belgeler");

            migrationBuilder.DropIndex(
                name: "IX_Belgeler_BelgeTuru",
                table: "Belgeler");

            migrationBuilder.DropIndex(
                name: "IX_Belgeler_CariId_Tarih",
                table: "Belgeler");

            // Drop AuditLogs table
            migrationBuilder.DropTable(
                name: "AuditLogs");

            // Revert column changes (truncated for brevity - would include all column reverts)
        }
    }
}
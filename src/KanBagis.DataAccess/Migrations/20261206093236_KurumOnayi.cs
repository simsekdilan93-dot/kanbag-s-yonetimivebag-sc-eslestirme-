using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KanBagis.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class KurumOnayi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Kullanici_Rol_Baglantisi",
                table: "Kullanicilar");

            migrationBuilder.AddColumn<string>(
                name: "OnayDurumu",
                table: "Hastaneler",
                type: "TEXT",
                maxLength: 12,
                nullable: false,
                defaultValue: "Onaylandi");

            migrationBuilder.AddColumn<DateTime>(
                name: "OnayTarihi",
                table: "Hastaneler",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RedNedeni",
                table: "Hastaneler",
                type: "TEXT",
                maxLength: 300,
                nullable: true);

            // Bu sürümden önce kaydolmuş kurumlar zaten çalışıyordu: onaylı sayılır (onay tarihi = geçiş anı).
            // Yeni kayıtlar uygulamada "Beklemede" olarak eklenir. Kısıtlar bu güncellemeden SONRA eklenir.
            migrationBuilder.Sql("UPDATE Hastaneler SET OnayDurumu = 'Onaylandi', OnayTarihi = strftime('%Y-%m-%d %H:%M:%S', 'now') WHERE OnayTarihi IS NULL;");

            migrationBuilder.UpdateData(
                table: "Hastaneler",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "OnayDurumu", "OnayTarihi", "RedNedeni" },
                values: new object[] { "Onaylandi", new DateTime(2026, 10, 1, 0, 0, 0, 0, DateTimeKind.Utc), null });

            migrationBuilder.UpdateData(
                table: "Hastaneler",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "OnayDurumu", "OnayTarihi", "RedNedeni" },
                values: new object[] { "Onaylandi", new DateTime(2026, 10, 1, 0, 0, 0, 0, DateTimeKind.Utc), null });

            migrationBuilder.UpdateData(
                table: "Hastaneler",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "OnayDurumu", "OnayTarihi", "RedNedeni" },
                values: new object[] { "Onaylandi", new DateTime(2026, 10, 1, 0, 0, 0, 0, DateTimeKind.Utc), null });

            migrationBuilder.AddCheckConstraint(
                name: "CK_Kullanici_Rol_Baglantisi",
                table: "Kullanicilar",
                sql: "(Rol = 'Bagisci' AND BagisciId IS NOT NULL AND HastaneId IS NULL) OR (Rol = 'Kurum' AND HastaneId IS NOT NULL AND BagisciId IS NULL) OR (Rol = 'Yonetici' AND HastaneId IS NULL AND BagisciId IS NULL)");

            migrationBuilder.CreateIndex(
                name: "IX_Hastaneler_OnayDurumu",
                table: "Hastaneler",
                column: "OnayDurumu");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Hastane_OnayTarihi",
                table: "Hastaneler",
                sql: "(OnayDurumu = 'Beklemede') = (OnayTarihi IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Hastane_RedNedeni",
                table: "Hastaneler",
                sql: "OnayDurumu <> 'Reddedildi' OR (RedNedeni IS NOT NULL AND length(trim(RedNedeni)) > 0)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Eski şemada yönetici rolü yok: geri alırken yönetici hesapları silinir (yoksa rol kısıtı ihlal edilir).
            migrationBuilder.Sql("DELETE FROM Kullanicilar WHERE Rol = 'Yonetici';");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Kullanici_Rol_Baglantisi",
                table: "Kullanicilar");

            migrationBuilder.DropIndex(
                name: "IX_Hastaneler_OnayDurumu",
                table: "Hastaneler");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Hastane_OnayTarihi",
                table: "Hastaneler");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Hastane_RedNedeni",
                table: "Hastaneler");

            migrationBuilder.DropColumn(
                name: "OnayDurumu",
                table: "Hastaneler");

            migrationBuilder.DropColumn(
                name: "OnayTarihi",
                table: "Hastaneler");

            migrationBuilder.DropColumn(
                name: "RedNedeni",
                table: "Hastaneler");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Kullanici_Rol_Baglantisi",
                table: "Kullanicilar",
                sql: "(Rol = 'Bagisci' AND BagisciId IS NOT NULL AND HastaneId IS NULL) OR (Rol = 'Kurum' AND HastaneId IS NOT NULL AND BagisciId IS NULL)");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KanBagis.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class BagisHatirlatmasi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Yeni kayıtlarla aynı: hatırlatma varsayılan olarak açık, bağışçı profilinden kapatabilir.
            migrationBuilder.AddColumn<bool>(
                name: "HatirlatmaIzni",
                table: "Bagiscilar",
                type: "INTEGER",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "SonHatirlatmaTarihi",
                table: "Bagiscilar",
                type: "TEXT",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Bagiscilar",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "HatirlatmaIzni", "SonHatirlatmaTarihi" },
                values: new object[] { true, null });

            migrationBuilder.UpdateData(
                table: "Bagiscilar",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "HatirlatmaIzni", "SonHatirlatmaTarihi" },
                values: new object[] { true, null });

            migrationBuilder.UpdateData(
                table: "Bagiscilar",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "HatirlatmaIzni", "SonHatirlatmaTarihi" },
                values: new object[] { true, null });

            migrationBuilder.UpdateData(
                table: "Bagiscilar",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "HatirlatmaIzni", "SonHatirlatmaTarihi" },
                values: new object[] { true, null });

            migrationBuilder.UpdateData(
                table: "Bagiscilar",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "HatirlatmaIzni", "SonHatirlatmaTarihi" },
                values: new object[] { true, null });

            migrationBuilder.UpdateData(
                table: "Bagiscilar",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "HatirlatmaIzni", "SonHatirlatmaTarihi" },
                values: new object[] { true, null });

            migrationBuilder.UpdateData(
                table: "Bagiscilar",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "HatirlatmaIzni", "SonHatirlatmaTarihi" },
                values: new object[] { true, null });

            migrationBuilder.UpdateData(
                table: "Bagiscilar",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "HatirlatmaIzni", "SonHatirlatmaTarihi" },
                values: new object[] { true, null });

            migrationBuilder.UpdateData(
                table: "Bagiscilar",
                keyColumn: "Id",
                keyValue: 9,
                columns: new[] { "HatirlatmaIzni", "SonHatirlatmaTarihi" },
                values: new object[] { true, null });

            migrationBuilder.UpdateData(
                table: "Bagiscilar",
                keyColumn: "Id",
                keyValue: 10,
                columns: new[] { "HatirlatmaIzni", "SonHatirlatmaTarihi" },
                values: new object[] { true, null });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "HatirlatmaIzni",
                table: "Bagiscilar");

            migrationBuilder.DropColumn(
                name: "SonHatirlatmaTarihi",
                table: "Bagiscilar");
        }
    }
}

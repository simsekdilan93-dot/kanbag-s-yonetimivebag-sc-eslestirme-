using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KanBagis.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class BagisciSilme : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "SilinmeTarihi",
                table: "Bagiscilar",
                type: "TEXT",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "Bagiscilar",
                keyColumn: "Id",
                keyValue: 1,
                column: "SilinmeTarihi",
                value: null);

            migrationBuilder.UpdateData(
                table: "Bagiscilar",
                keyColumn: "Id",
                keyValue: 2,
                column: "SilinmeTarihi",
                value: null);

            migrationBuilder.UpdateData(
                table: "Bagiscilar",
                keyColumn: "Id",
                keyValue: 3,
                column: "SilinmeTarihi",
                value: null);

            migrationBuilder.UpdateData(
                table: "Bagiscilar",
                keyColumn: "Id",
                keyValue: 4,
                column: "SilinmeTarihi",
                value: null);

            migrationBuilder.UpdateData(
                table: "Bagiscilar",
                keyColumn: "Id",
                keyValue: 5,
                column: "SilinmeTarihi",
                value: null);

            migrationBuilder.UpdateData(
                table: "Bagiscilar",
                keyColumn: "Id",
                keyValue: 6,
                column: "SilinmeTarihi",
                value: null);

            migrationBuilder.UpdateData(
                table: "Bagiscilar",
                keyColumn: "Id",
                keyValue: 7,
                column: "SilinmeTarihi",
                value: null);

            migrationBuilder.UpdateData(
                table: "Bagiscilar",
                keyColumn: "Id",
                keyValue: 8,
                column: "SilinmeTarihi",
                value: null);

            migrationBuilder.UpdateData(
                table: "Bagiscilar",
                keyColumn: "Id",
                keyValue: 9,
                column: "SilinmeTarihi",
                value: null);

            migrationBuilder.UpdateData(
                table: "Bagiscilar",
                keyColumn: "Id",
                keyValue: 10,
                column: "SilinmeTarihi",
                value: null);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SilinmeTarihi",
                table: "Bagiscilar");
        }
    }
}

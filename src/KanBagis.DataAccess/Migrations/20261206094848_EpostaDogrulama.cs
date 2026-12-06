using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace KanBagis.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class EpostaDogrulama : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Bu sürümden önce açılmış hesaplar doğrulanmış sayılır (çalışan kullanıcılar kesintiye uğramaz).
            // Yeni kayıtlar uygulamada doğrulanmamış (false) eklenir.
            migrationBuilder.AddColumn<bool>(
                name: "EpostaDogrulandi",
                table: "Kullanicilar",
                type: "INTEGER",
                nullable: false,
                defaultValue: true);

            migrationBuilder.CreateTable(
                name: "DogrulamaKodlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Amac = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    KodHash = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false),
                    SonKullanmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false),
                    DenemeSayisi = table.Column<int>(type: "INTEGER", nullable: false),
                    KapanisTarihi = table.Column<DateTime>(type: "TEXT", nullable: true),
                    KullaniciId = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DogrulamaKodlari", x => x.Id);
                    table.CheckConstraint("CK_DogrulamaKodu_Deneme", "DenemeSayisi >= 0");
                    table.CheckConstraint("CK_DogrulamaKodu_Sure", "SonKullanmaTarihi > OlusturmaTarihi");
                    table.ForeignKey(
                        name: "FK_DogrulamaKodlari_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DogrulamaKodlari_KullaniciId_Amac",
                table: "DogrulamaKodlari",
                columns: new[] { "KullaniciId", "Amac" },
                unique: true,
                filter: "KapanisTarihi IS NULL");

            // "Parolamı unuttum" kodları yeni ortak tabloya taşınır, sonra eski tablo silinir.
            migrationBuilder.Sql(
                "INSERT INTO DogrulamaKodlari (Amac, KodHash, OlusturmaTarihi, SonKullanmaTarihi, DenemeSayisi, KapanisTarihi, KullaniciId) " +
                "SELECT 'ParolaSifirlama', KodHash, OlusturmaTarihi, SonKullanmaTarihi, DenemeSayisi, KapanisTarihi, KullaniciId FROM ParolaSifirlamaKodlari;");

            migrationBuilder.DropTable(
                name: "ParolaSifirlamaKodlari");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ParolaSifirlamaKodlari",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    KullaniciId = table.Column<int>(type: "INTEGER", nullable: false),
                    DenemeSayisi = table.Column<int>(type: "INTEGER", nullable: false),
                    KapanisTarihi = table.Column<DateTime>(type: "TEXT", nullable: true),
                    KodHash = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    OlusturmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false),
                    SonKullanmaTarihi = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParolaSifirlamaKodlari", x => x.Id);
                    table.CheckConstraint("CK_ParolaSifirlama_Deneme", "DenemeSayisi >= 0");
                    table.CheckConstraint("CK_ParolaSifirlama_Sure", "SonKullanmaTarihi > OlusturmaTarihi");
                    table.ForeignKey(
                        name: "FK_ParolaSifirlamaKodlari_Kullanicilar_KullaniciId",
                        column: x => x.KullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ParolaSifirlamaKodlari_KullaniciId",
                table: "ParolaSifirlamaKodlari",
                column: "KullaniciId",
                unique: true,
                filter: "KapanisTarihi IS NULL");

            migrationBuilder.Sql(
                "INSERT INTO ParolaSifirlamaKodlari (KodHash, OlusturmaTarihi, SonKullanmaTarihi, DenemeSayisi, KapanisTarihi, KullaniciId) " +
                "SELECT KodHash, OlusturmaTarihi, SonKullanmaTarihi, DenemeSayisi, KapanisTarihi, KullaniciId FROM DogrulamaKodlari WHERE Amac = 'ParolaSifirlama';");

            migrationBuilder.DropTable(
                name: "DogrulamaKodlari");

            migrationBuilder.DropColumn(
                name: "EpostaDogrulandi",
                table: "Kullanicilar");
        }
    }
}

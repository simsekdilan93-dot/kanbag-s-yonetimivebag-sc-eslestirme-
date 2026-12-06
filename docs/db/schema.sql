CREATE TABLE IF NOT EXISTS "__EFMigrationsHistory" (
    "MigrationId" TEXT NOT NULL CONSTRAINT "PK___EFMigrationsHistory" PRIMARY KEY,
    "ProductVersion" TEXT NOT NULL
);

BEGIN TRANSACTION;
CREATE TABLE "Hastaneler" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Hastaneler" PRIMARY KEY AUTOINCREMENT,
    "Ad" TEXT NOT NULL,
    "Sehir" TEXT NOT NULL,
    "Telefon" TEXT NOT NULL
);

CREATE TABLE "KanGruplari" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_KanGruplari" PRIMARY KEY AUTOINCREMENT,
    "Ad" TEXT NOT NULL
);

CREATE TABLE "Bagiscilar" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Bagiscilar" PRIMARY KEY AUTOINCREMENT,
    "TcKimlikNo" TEXT NOT NULL,
    "Ad" TEXT NOT NULL,
    "Soyad" TEXT NOT NULL,
    "Telefon" TEXT NOT NULL,
    "Eposta" TEXT NULL,
    "DogumTarihi" TEXT NOT NULL,
    "Cinsiyet" TEXT NOT NULL,
    "Sehir" TEXT NOT NULL,
    "KanGrubuId" INTEGER NOT NULL,
    CONSTRAINT "CK_Bagisci_TcKimlikNo_11Hane" CHECK (length(TcKimlikNo) = 11),
    CONSTRAINT "FK_Bagiscilar_KanGruplari_KanGrubuId" FOREIGN KEY ("KanGrubuId") REFERENCES "KanGruplari" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "KanStoklari" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_KanStoklari" PRIMARY KEY AUTOINCREMENT,
    "UniteSayisi" INTEGER NOT NULL,
    "GuncellemeTarihi" TEXT NOT NULL,
    "KanGrubuId" INTEGER NOT NULL,
    CONSTRAINT "CK_KanStok_UniteSayisi_Negatif_Olamaz" CHECK (UniteSayisi >= 0),
    CONSTRAINT "FK_KanStoklari_KanGruplari_KanGrubuId" FOREIGN KEY ("KanGrubuId") REFERENCES "KanGruplari" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "KanTalepleri" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_KanTalepleri" PRIMARY KEY AUTOINCREMENT,
    "UniteSayisi" INTEGER NOT NULL,
    "Aciliyet" TEXT NOT NULL,
    "Durum" TEXT NOT NULL,
    "OlusturmaTarihi" TEXT NOT NULL,
    "HastaneId" INTEGER NOT NULL,
    "KanGrubuId" INTEGER NOT NULL,
    CONSTRAINT "CK_KanTalebi_Aciliyet" CHECK (Aciliyet IN ('Normal', 'Acil')),
    CONSTRAINT "CK_KanTalebi_Durum" CHECK (Durum IN ('Acik', 'Karsilandi', 'Iptal')),
    CONSTRAINT "CK_KanTalebi_UniteSayisi_Pozitif" CHECK (UniteSayisi > 0),
    CONSTRAINT "FK_KanTalepleri_Hastaneler_HastaneId" FOREIGN KEY ("HastaneId") REFERENCES "Hastaneler" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_KanTalepleri_KanGruplari_KanGrubuId" FOREIGN KEY ("KanGrubuId") REFERENCES "KanGruplari" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "Bagislar" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Bagislar" PRIMARY KEY AUTOINCREMENT,
    "BagisTarihi" TEXT NOT NULL,
    "UniteSayisi" INTEGER NOT NULL,
    "BagisciId" INTEGER NOT NULL,
    "HastaneId" INTEGER NOT NULL,
    CONSTRAINT "CK_Bagis_UniteSayisi_Pozitif" CHECK (UniteSayisi > 0),
    CONSTRAINT "FK_Bagislar_Bagiscilar_BagisciId" FOREIGN KEY ("BagisciId") REFERENCES "Bagiscilar" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Bagislar_Hastaneler_HastaneId" FOREIGN KEY ("HastaneId") REFERENCES "Hastaneler" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "Bildirimler" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Bildirimler" PRIMARY KEY AUTOINCREMENT,
    "Mesaj" TEXT NOT NULL,
    "GonderimTarihi" TEXT NOT NULL,
    "Okundu" INTEGER NOT NULL,
    "Yanit" TEXT NOT NULL,
    "BagisciId" INTEGER NOT NULL,
    "KanTalebiId" INTEGER NOT NULL,
    CONSTRAINT "CK_Bildirim_Yanit" CHECK (Yanit IN ('Beklemede', 'Kabul', 'Red')),
    CONSTRAINT "FK_Bildirimler_Bagiscilar_BagisciId" FOREIGN KEY ("BagisciId") REFERENCES "Bagiscilar" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_Bildirimler_KanTalepleri_KanTalebiId" FOREIGN KEY ("KanTalebiId") REFERENCES "KanTalepleri" ("Id") ON DELETE CASCADE
);

INSERT INTO "Hastaneler" ("Id", "Ad", "Sehir", "Telefon")
VALUES (1, 'Örnek Devlet Hastanesi', 'Bingöl', '04260000001');
SELECT changes();

INSERT INTO "Hastaneler" ("Id", "Ad", "Sehir", "Telefon")
VALUES (2, 'Örnek Şehir Hastanesi', 'Elazığ', '04240000002');
SELECT changes();

INSERT INTO "Hastaneler" ("Id", "Ad", "Sehir", "Telefon")
VALUES (3, 'Örnek Üniversite Hastanesi', 'Diyarbakır', '04120000003');
SELECT changes();


INSERT INTO "KanGruplari" ("Id", "Ad")
VALUES (1, 'A Rh+');
SELECT changes();

INSERT INTO "KanGruplari" ("Id", "Ad")
VALUES (2, 'A Rh-');
SELECT changes();

INSERT INTO "KanGruplari" ("Id", "Ad")
VALUES (3, 'B Rh+');
SELECT changes();

INSERT INTO "KanGruplari" ("Id", "Ad")
VALUES (4, 'B Rh-');
SELECT changes();

INSERT INTO "KanGruplari" ("Id", "Ad")
VALUES (5, 'AB Rh+');
SELECT changes();

INSERT INTO "KanGruplari" ("Id", "Ad")
VALUES (6, 'AB Rh-');
SELECT changes();

INSERT INTO "KanGruplari" ("Id", "Ad")
VALUES (7, '0 Rh+');
SELECT changes();

INSERT INTO "KanGruplari" ("Id", "Ad")
VALUES (8, '0 Rh-');
SELECT changes();


INSERT INTO "Bagiscilar" ("Id", "Ad", "Cinsiyet", "DogumTarihi", "Eposta", "KanGrubuId", "Sehir", "Soyad", "TcKimlikNo", "Telefon")
VALUES (1, 'Ayşe', 'Kadin', '1995-04-12', 'ayse.yilmaz@ornek.com', 1, 'Bingöl', 'Yılmaz', '99900000001', '05550000001');
SELECT changes();

INSERT INTO "Bagiscilar" ("Id", "Ad", "Cinsiyet", "DogumTarihi", "Eposta", "KanGrubuId", "Sehir", "Soyad", "TcKimlikNo", "Telefon")
VALUES (2, 'Mehmet', 'Erkek', '1988-09-03', 'mehmet.kaya@ornek.com', 8, 'Bingöl', 'Kaya', '99900000002', '05550000002');
SELECT changes();

INSERT INTO "Bagiscilar" ("Id", "Ad", "Cinsiyet", "DogumTarihi", "Eposta", "KanGrubuId", "Sehir", "Soyad", "TcKimlikNo", "Telefon")
VALUES (3, 'Zeynep', 'Kadin', '2000-01-25', NULL, 3, 'Elazığ', 'Demir', '99900000003', '05550000003');
SELECT changes();

INSERT INTO "Bagiscilar" ("Id", "Ad", "Cinsiyet", "DogumTarihi", "Eposta", "KanGrubuId", "Sehir", "Soyad", "TcKimlikNo", "Telefon")
VALUES (4, 'Ali', 'Erkek', '1992-06-30', 'ali.celik@ornek.com', 1, 'Bingöl', 'Çelik', '99900000004', '05550000004');
SELECT changes();

INSERT INTO "Bagiscilar" ("Id", "Ad", "Cinsiyet", "DogumTarihi", "Eposta", "KanGrubuId", "Sehir", "Soyad", "TcKimlikNo", "Telefon")
VALUES (5, 'Elif', 'Kadin', '1998-11-08', 'elif.sahin@ornek.com', 8, 'Elazığ', 'Şahin', '99900000005', '05550000005');
SELECT changes();

INSERT INTO "Bagiscilar" ("Id", "Ad", "Cinsiyet", "DogumTarihi", "Eposta", "KanGrubuId", "Sehir", "Soyad", "TcKimlikNo", "Telefon")
VALUES (6, 'Mustafa', 'Erkek', '1985-02-14', NULL, 5, 'Diyarbakır', 'Arslan', '99900000006', '05550000006');
SELECT changes();

INSERT INTO "Bagiscilar" ("Id", "Ad", "Cinsiyet", "DogumTarihi", "Eposta", "KanGrubuId", "Sehir", "Soyad", "TcKimlikNo", "Telefon")
VALUES (7, 'Fatma', 'Kadin', '1990-07-19', 'fatma.dogan@ornek.com', 7, 'Bingöl', 'Doğan', '99900000007', '05550000007');
SELECT changes();

INSERT INTO "Bagiscilar" ("Id", "Ad", "Cinsiyet", "DogumTarihi", "Eposta", "KanGrubuId", "Sehir", "Soyad", "TcKimlikNo", "Telefon")
VALUES (8, 'Emre', 'Erkek', '1997-03-05', 'emre.koc@ornek.com', 2, 'Diyarbakır', 'Koç', '99900000008', '05550000008');
SELECT changes();

INSERT INTO "Bagiscilar" ("Id", "Ad", "Cinsiyet", "DogumTarihi", "Eposta", "KanGrubuId", "Sehir", "Soyad", "TcKimlikNo", "Telefon")
VALUES (9, 'Merve', 'Kadin', '2001-12-01', NULL, 4, 'Bingöl', 'Aydın', '99900000009', '05550000009');
SELECT changes();

INSERT INTO "Bagiscilar" ("Id", "Ad", "Cinsiyet", "DogumTarihi", "Eposta", "KanGrubuId", "Sehir", "Soyad", "TcKimlikNo", "Telefon")
VALUES (10, 'Burak', 'Erkek', '1993-08-22', 'burak.ozturk@ornek.com', 8, 'Bingöl', 'Öztürk', '99900000010', '05550000010');
SELECT changes();


INSERT INTO "KanStoklari" ("Id", "GuncellemeTarihi", "KanGrubuId", "UniteSayisi")
VALUES (1, '2026-10-01 09:00:00', 1, 24);
SELECT changes();

INSERT INTO "KanStoklari" ("Id", "GuncellemeTarihi", "KanGrubuId", "UniteSayisi")
VALUES (2, '2026-10-01 09:00:00', 2, 6);
SELECT changes();

INSERT INTO "KanStoklari" ("Id", "GuncellemeTarihi", "KanGrubuId", "UniteSayisi")
VALUES (3, '2026-10-01 09:00:00', 3, 15);
SELECT changes();

INSERT INTO "KanStoklari" ("Id", "GuncellemeTarihi", "KanGrubuId", "UniteSayisi")
VALUES (4, '2026-10-01 09:00:00', 4, 3);
SELECT changes();

INSERT INTO "KanStoklari" ("Id", "GuncellemeTarihi", "KanGrubuId", "UniteSayisi")
VALUES (5, '2026-10-01 09:00:00', 5, 8);
SELECT changes();

INSERT INTO "KanStoklari" ("Id", "GuncellemeTarihi", "KanGrubuId", "UniteSayisi")
VALUES (6, '2026-10-01 09:00:00', 6, 1);
SELECT changes();

INSERT INTO "KanStoklari" ("Id", "GuncellemeTarihi", "KanGrubuId", "UniteSayisi")
VALUES (7, '2026-10-01 09:00:00', 7, 30);
SELECT changes();

INSERT INTO "KanStoklari" ("Id", "GuncellemeTarihi", "KanGrubuId", "UniteSayisi")
VALUES (8, '2026-10-01 09:00:00', 8, 2);
SELECT changes();


INSERT INTO "KanTalepleri" ("Id", "Aciliyet", "Durum", "HastaneId", "KanGrubuId", "OlusturmaTarihi", "UniteSayisi")
VALUES (1, 'Acil', 'Acik', 1, 8, '2026-10-10 08:30:00', 4);
SELECT changes();

INSERT INTO "KanTalepleri" ("Id", "Aciliyet", "Durum", "HastaneId", "KanGrubuId", "OlusturmaTarihi", "UniteSayisi")
VALUES (2, 'Normal', 'Acik', 2, 1, '2026-10-12 14:00:00', 2);
SELECT changes();

INSERT INTO "KanTalepleri" ("Id", "Aciliyet", "Durum", "HastaneId", "KanGrubuId", "OlusturmaTarihi", "UniteSayisi")
VALUES (3, 'Normal', 'Karsilandi', 1, 3, '2026-09-20 11:15:00', 1);
SELECT changes();


INSERT INTO "Bagislar" ("Id", "BagisTarihi", "BagisciId", "HastaneId", "UniteSayisi")
VALUES (1, '2026-03-10 10:00:00', 2, 1, 1);
SELECT changes();

INSERT INTO "Bagislar" ("Id", "BagisTarihi", "BagisciId", "HastaneId", "UniteSayisi")
VALUES (2, '2026-05-02 09:30:00', 3, 2, 1);
SELECT changes();

INSERT INTO "Bagislar" ("Id", "BagisTarihi", "BagisciId", "HastaneId", "UniteSayisi")
VALUES (3, '2026-06-15 13:00:00', 1, 1, 1);
SELECT changes();

INSERT INTO "Bagislar" ("Id", "BagisTarihi", "BagisciId", "HastaneId", "UniteSayisi")
VALUES (4, '2026-07-01 11:00:00', 2, 1, 1);
SELECT changes();

INSERT INTO "Bagislar" ("Id", "BagisTarihi", "BagisciId", "HastaneId", "UniteSayisi")
VALUES (5, '2026-08-20 15:45:00', 7, 1, 1);
SELECT changes();


INSERT INTO "Bildirimler" ("Id", "BagisciId", "GonderimTarihi", "KanTalebiId", "Mesaj", "Okundu", "Yanit")
VALUES (1, 2, '2026-10-10 08:35:00', 1, 'Örnek Devlet Hastanesi''nde acil 0 Rh- kan ihtiyacı var.', 1, 'Kabul');
SELECT changes();

INSERT INTO "Bildirimler" ("Id", "BagisciId", "GonderimTarihi", "KanTalebiId", "Mesaj", "Okundu", "Yanit")
VALUES (2, 5, '2026-10-10 08:35:00', 1, 'Örnek Devlet Hastanesi''nde acil 0 Rh- kan ihtiyacı var.', 1, 'Red');
SELECT changes();

INSERT INTO "Bildirimler" ("Id", "BagisciId", "GonderimTarihi", "KanTalebiId", "Mesaj", "Okundu", "Yanit")
VALUES (3, 10, '2026-10-10 08:35:00', 1, 'Örnek Devlet Hastanesi''nde acil 0 Rh- kan ihtiyacı var.', 0, 'Beklemede');
SELECT changes();

INSERT INTO "Bildirimler" ("Id", "BagisciId", "GonderimTarihi", "KanTalebiId", "Mesaj", "Okundu", "Yanit")
VALUES (4, 1, '2026-10-12 14:05:00', 2, 'Örnek Şehir Hastanesi''nde A Rh+ kan ihtiyacı var.', 0, 'Beklemede');
SELECT changes();

INSERT INTO "Bildirimler" ("Id", "BagisciId", "GonderimTarihi", "KanTalebiId", "Mesaj", "Okundu", "Yanit")
VALUES (5, 4, '2026-10-12 14:05:00', 2, 'Örnek Şehir Hastanesi''nde A Rh+ kan ihtiyacı var.', 0, 'Beklemede');
SELECT changes();


CREATE INDEX "IX_Bagiscilar_KanGrubuId_Sehir" ON "Bagiscilar" ("KanGrubuId", "Sehir");

CREATE UNIQUE INDEX "IX_Bagiscilar_TcKimlikNo" ON "Bagiscilar" ("TcKimlikNo");

CREATE INDEX "IX_Bagislar_BagisciId_BagisTarihi" ON "Bagislar" ("BagisciId", "BagisTarihi");

CREATE INDEX "IX_Bagislar_HastaneId" ON "Bagislar" ("HastaneId");

CREATE UNIQUE INDEX "IX_Bildirimler_BagisciId_KanTalebiId" ON "Bildirimler" ("BagisciId", "KanTalebiId");

CREATE INDEX "IX_Bildirimler_KanTalebiId" ON "Bildirimler" ("KanTalebiId");

CREATE UNIQUE INDEX "IX_Hastaneler_Ad_Sehir" ON "Hastaneler" ("Ad", "Sehir");

CREATE UNIQUE INDEX "IX_KanGruplari_Ad" ON "KanGruplari" ("Ad");

CREATE UNIQUE INDEX "IX_KanStoklari_KanGrubuId" ON "KanStoklari" ("KanGrubuId");

CREATE INDEX "IX_KanTalepleri_Durum_KanGrubuId" ON "KanTalepleri" ("Durum", "KanGrubuId");

CREATE INDEX "IX_KanTalepleri_HastaneId" ON "KanTalepleri" ("HastaneId");

CREATE INDEX "IX_KanTalepleri_KanGrubuId" ON "KanTalepleri" ("KanGrubuId");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261016063707_IlkSema', '10.0.13');

COMMIT;

BEGIN TRANSACTION;
CREATE TABLE "Kullanicilar" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Kullanicilar" PRIMARY KEY AUTOINCREMENT,
    "Eposta" TEXT NOT NULL,
    "ParolaHash" TEXT NOT NULL,
    "Rol" TEXT NOT NULL,
    "BasarisizGirisSayisi" INTEGER NOT NULL,
    "KilitBitisTarihi" TEXT NULL,
    "OlusturmaTarihi" TEXT NOT NULL,
    "SonGirisTarihi" TEXT NULL,
    "BagisciId" INTEGER NULL,
    "HastaneId" INTEGER NULL,
    CONSTRAINT "CK_Kullanici_BasarisizGiris" CHECK (BasarisizGirisSayisi >= 0),
    CONSTRAINT "CK_Kullanici_Rol_Baglantisi" CHECK ((Rol = 'Bagisci' AND BagisciId IS NOT NULL AND HastaneId IS NULL) OR (Rol = 'Kurum' AND HastaneId IS NOT NULL AND BagisciId IS NULL)),
    CONSTRAINT "FK_Kullanicilar_Bagiscilar_BagisciId" FOREIGN KEY ("BagisciId") REFERENCES "Bagiscilar" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_Kullanicilar_Hastaneler_HastaneId" FOREIGN KEY ("HastaneId") REFERENCES "Hastaneler" ("Id") ON DELETE RESTRICT
);

CREATE UNIQUE INDEX "IX_Kullanicilar_BagisciId" ON "Kullanicilar" ("BagisciId");

CREATE UNIQUE INDEX "IX_Kullanicilar_Eposta" ON "Kullanicilar" ("Eposta");

CREATE INDEX "IX_Kullanicilar_HastaneId" ON "Kullanicilar" ("HastaneId");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261022172020_KullaniciVeRoller', '10.0.13');

COMMIT;

BEGIN TRANSACTION;
ALTER TABLE "KanGruplari" ADD "AboGrubu" TEXT NOT NULL DEFAULT '';

ALTER TABLE "KanGruplari" ADD "RhPozitif" INTEGER NOT NULL DEFAULT 0;

ALTER TABLE "Bagiscilar" ADD "Kilo" INTEGER NOT NULL DEFAULT 0;

UPDATE "Bagiscilar" SET "Kilo" = 62
WHERE "Id" = 1;
SELECT changes();


UPDATE "Bagiscilar" SET "Kilo" = 84
WHERE "Id" = 2;
SELECT changes();


UPDATE "Bagiscilar" SET "Kilo" = 55
WHERE "Id" = 3;
SELECT changes();


UPDATE "Bagiscilar" SET "Kilo" = 78
WHERE "Id" = 4;
SELECT changes();


UPDATE "Bagiscilar" SET "Kilo" = 58
WHERE "Id" = 5;
SELECT changes();


UPDATE "Bagiscilar" SET "Kilo" = 91
WHERE "Id" = 6;
SELECT changes();


UPDATE "Bagiscilar" SET "Kilo" = 67
WHERE "Id" = 7;
SELECT changes();


UPDATE "Bagiscilar" SET "Kilo" = 73
WHERE "Id" = 8;
SELECT changes();


UPDATE "Bagiscilar" SET "Kilo" = 52
WHERE "Id" = 9;
SELECT changes();


UPDATE "Bagiscilar" SET "Kilo" = 88
WHERE "Id" = 10;
SELECT changes();


UPDATE "KanGruplari" SET "AboGrubu" = 'A', "RhPozitif" = 1
WHERE "Id" = 1;
SELECT changes();


UPDATE "KanGruplari" SET "AboGrubu" = 'A', "RhPozitif" = 0
WHERE "Id" = 2;
SELECT changes();


UPDATE "KanGruplari" SET "AboGrubu" = 'B', "RhPozitif" = 1
WHERE "Id" = 3;
SELECT changes();


UPDATE "KanGruplari" SET "AboGrubu" = 'B', "RhPozitif" = 0
WHERE "Id" = 4;
SELECT changes();


UPDATE "KanGruplari" SET "AboGrubu" = 'AB', "RhPozitif" = 1
WHERE "Id" = 5;
SELECT changes();


UPDATE "KanGruplari" SET "AboGrubu" = 'AB', "RhPozitif" = 0
WHERE "Id" = 6;
SELECT changes();


UPDATE "KanGruplari" SET "AboGrubu" = 'O', "RhPozitif" = 1
WHERE "Id" = 7;
SELECT changes();


UPDATE "KanGruplari" SET "AboGrubu" = 'O', "RhPozitif" = 0
WHERE "Id" = 8;
SELECT changes();


CREATE UNIQUE INDEX "IX_KanGruplari_AboGrubu_RhPozitif" ON "KanGruplari" ("AboGrubu", "RhPozitif");

CREATE TABLE "ef_temp_Bagiscilar" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Bagiscilar" PRIMARY KEY AUTOINCREMENT,
    "Ad" TEXT NOT NULL,
    "Cinsiyet" TEXT NOT NULL,
    "DogumTarihi" TEXT NOT NULL,
    "Eposta" TEXT NULL,
    "KanGrubuId" INTEGER NOT NULL,
    "Kilo" INTEGER NOT NULL,
    "Sehir" TEXT NOT NULL,
    "Soyad" TEXT NOT NULL,
    "TcKimlikNo" TEXT NOT NULL,
    "Telefon" TEXT NOT NULL,
    CONSTRAINT "CK_Bagisci_Kilo" CHECK (Kilo BETWEEN 30 AND 250),
    CONSTRAINT "CK_Bagisci_TcKimlikNo_11Hane" CHECK (length(TcKimlikNo) = 11),
    CONSTRAINT "FK_Bagiscilar_KanGruplari_KanGrubuId" FOREIGN KEY ("KanGrubuId") REFERENCES "KanGruplari" ("Id") ON DELETE RESTRICT
);

INSERT INTO "ef_temp_Bagiscilar" ("Id", "Ad", "Cinsiyet", "DogumTarihi", "Eposta", "KanGrubuId", "Kilo", "Sehir", "Soyad", "TcKimlikNo", "Telefon")
SELECT "Id", "Ad", "Cinsiyet", "DogumTarihi", "Eposta", "KanGrubuId", "Kilo", "Sehir", "Soyad", "TcKimlikNo", "Telefon"
FROM "Bagiscilar";

COMMIT;

PRAGMA foreign_keys = 0;

BEGIN TRANSACTION;
DROP TABLE "Bagiscilar";

ALTER TABLE "ef_temp_Bagiscilar" RENAME TO "Bagiscilar";

COMMIT;

PRAGMA foreign_keys = 1;

BEGIN TRANSACTION;
CREATE INDEX "IX_Bagiscilar_KanGrubuId_Sehir" ON "Bagiscilar" ("KanGrubuId", "Sehir");

CREATE UNIQUE INDEX "IX_Bagiscilar_TcKimlikNo" ON "Bagiscilar" ("TcKimlikNo");

COMMIT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261030065949_BagisciKiloVeKanGrubuAboRh', '10.0.13');

BEGIN TRANSACTION;
DROP INDEX "IX_KanTalepleri_HastaneId";

ALTER TABLE "KanTalepleri" ADD "Aciklama" TEXT NULL;

ALTER TABLE "KanTalepleri" ADD "KapanisTarihi" TEXT NULL;

ALTER TABLE "Bildirimler" ADD "YanitTarihi" TEXT NULL;

UPDATE "Bildirimler" SET "YanitTarihi" = '2026-10-10 09:10:00'
WHERE "Id" = 1;
SELECT changes();


UPDATE "Bildirimler" SET "YanitTarihi" = '2026-10-10 11:40:00'
WHERE "Id" = 2;
SELECT changes();


UPDATE "Bildirimler" SET "YanitTarihi" = NULL
WHERE "Id" = 3;
SELECT changes();


UPDATE "Bildirimler" SET "YanitTarihi" = NULL
WHERE "Id" = 4;
SELECT changes();


UPDATE "Bildirimler" SET "YanitTarihi" = NULL
WHERE "Id" = 5;
SELECT changes();


UPDATE "KanTalepleri" SET "Aciklama" = NULL, "KapanisTarihi" = NULL
WHERE "Id" = 1;
SELECT changes();


UPDATE "KanTalepleri" SET "Aciklama" = NULL, "KapanisTarihi" = NULL
WHERE "Id" = 2;
SELECT changes();


UPDATE "KanTalepleri" SET "Aciklama" = NULL, "KapanisTarihi" = '2026-09-22 16:00:00'
WHERE "Id" = 3;
SELECT changes();


CREATE INDEX "IX_KanTalepleri_HastaneId_KanGrubuId_Durum" ON "KanTalepleri" ("HastaneId", "KanGrubuId", "Durum");

CREATE INDEX "IX_Bildirimler_BagisciId_Yanit" ON "Bildirimler" ("BagisciId", "Yanit");

CREATE TABLE "ef_temp_KanTalepleri" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_KanTalepleri" PRIMARY KEY AUTOINCREMENT,
    "Aciklama" TEXT NULL,
    "Aciliyet" TEXT NOT NULL,
    "Durum" TEXT NOT NULL,
    "HastaneId" INTEGER NOT NULL,
    "KanGrubuId" INTEGER NOT NULL,
    "KapanisTarihi" TEXT NULL,
    "OlusturmaTarihi" TEXT NOT NULL,
    "UniteSayisi" INTEGER NOT NULL,
    CONSTRAINT "CK_KanTalebi_Aciliyet" CHECK (Aciliyet IN ('Normal', 'Acil')),
    CONSTRAINT "CK_KanTalebi_Durum" CHECK (Durum IN ('Acik', 'Karsilandi', 'Iptal')),
    CONSTRAINT "CK_KanTalebi_KapanisTarihi" CHECK ((Durum = 'Acik' AND KapanisTarihi IS NULL) OR (Durum <> 'Acik' AND KapanisTarihi IS NOT NULL)),
    CONSTRAINT "CK_KanTalebi_UniteSayisi_Pozitif" CHECK (UniteSayisi > 0),
    CONSTRAINT "FK_KanTalepleri_Hastaneler_HastaneId" FOREIGN KEY ("HastaneId") REFERENCES "Hastaneler" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_KanTalepleri_KanGruplari_KanGrubuId" FOREIGN KEY ("KanGrubuId") REFERENCES "KanGruplari" ("Id") ON DELETE RESTRICT
);

INSERT INTO "ef_temp_KanTalepleri" ("Id", "Aciklama", "Aciliyet", "Durum", "HastaneId", "KanGrubuId", "KapanisTarihi", "OlusturmaTarihi", "UniteSayisi")
SELECT "Id", "Aciklama", "Aciliyet", "Durum", "HastaneId", "KanGrubuId", "KapanisTarihi", "OlusturmaTarihi", "UniteSayisi"
FROM "KanTalepleri";

CREATE TABLE "ef_temp_Bildirimler" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Bildirimler" PRIMARY KEY AUTOINCREMENT,
    "BagisciId" INTEGER NOT NULL,
    "GonderimTarihi" TEXT NOT NULL,
    "KanTalebiId" INTEGER NOT NULL,
    "Mesaj" TEXT NOT NULL,
    "Okundu" INTEGER NOT NULL,
    "Yanit" TEXT NOT NULL,
    "YanitTarihi" TEXT NULL,
    CONSTRAINT "CK_Bildirim_Yanit" CHECK (Yanit IN ('Beklemede', 'Kabul', 'Red')),
    CONSTRAINT "CK_Bildirim_YanitTarihi" CHECK ((Yanit = 'Beklemede' AND YanitTarihi IS NULL) OR (Yanit <> 'Beklemede' AND YanitTarihi IS NOT NULL)),
    CONSTRAINT "FK_Bildirimler_Bagiscilar_BagisciId" FOREIGN KEY ("BagisciId") REFERENCES "Bagiscilar" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_Bildirimler_KanTalepleri_KanTalebiId" FOREIGN KEY ("KanTalebiId") REFERENCES "KanTalepleri" ("Id") ON DELETE CASCADE
);

INSERT INTO "ef_temp_Bildirimler" ("Id", "BagisciId", "GonderimTarihi", "KanTalebiId", "Mesaj", "Okundu", "Yanit", "YanitTarihi")
SELECT "Id", "BagisciId", "GonderimTarihi", "KanTalebiId", "Mesaj", "Okundu", "Yanit", "YanitTarihi"
FROM "Bildirimler";

COMMIT;

PRAGMA foreign_keys = 0;

BEGIN TRANSACTION;
DROP TABLE "KanTalepleri";

ALTER TABLE "ef_temp_KanTalepleri" RENAME TO "KanTalepleri";

DROP TABLE "Bildirimler";

ALTER TABLE "ef_temp_Bildirimler" RENAME TO "Bildirimler";

COMMIT;

PRAGMA foreign_keys = 1;

BEGIN TRANSACTION;
CREATE INDEX "IX_KanTalepleri_Durum_KanGrubuId" ON "KanTalepleri" ("Durum", "KanGrubuId");

CREATE INDEX "IX_KanTalepleri_HastaneId_KanGrubuId_Durum" ON "KanTalepleri" ("HastaneId", "KanGrubuId", "Durum");

CREATE INDEX "IX_KanTalepleri_KanGrubuId" ON "KanTalepleri" ("KanGrubuId");

CREATE UNIQUE INDEX "IX_Bildirimler_BagisciId_KanTalebiId" ON "Bildirimler" ("BagisciId", "KanTalebiId");

CREATE INDEX "IX_Bildirimler_BagisciId_Yanit" ON "Bildirimler" ("BagisciId", "Yanit");

CREATE INDEX "IX_Bildirimler_KanTalebiId" ON "Bildirimler" ("KanTalebiId");

COMMIT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261031083903_TalepEslestirmeVeYanit', '10.0.13');

BEGIN TRANSACTION;
ALTER TABLE "Bagislar" ADD "KanTalebiId" INTEGER NULL;

UPDATE "Bagislar" SET "KanTalebiId" = NULL
WHERE "Id" = 1;
SELECT changes();


UPDATE "Bagislar" SET "KanTalebiId" = NULL
WHERE "Id" = 2;
SELECT changes();


UPDATE "Bagislar" SET "KanTalebiId" = NULL
WHERE "Id" = 3;
SELECT changes();


UPDATE "Bagislar" SET "KanTalebiId" = NULL
WHERE "Id" = 4;
SELECT changes();


UPDATE "Bagislar" SET "KanTalebiId" = NULL
WHERE "Id" = 5;
SELECT changes();


CREATE UNIQUE INDEX "IX_Bagislar_BagisciId_KanTalebiId" ON "Bagislar" ("BagisciId", "KanTalebiId") WHERE KanTalebiId IS NOT NULL;

CREATE INDEX "IX_Bagislar_KanTalebiId" ON "Bagislar" ("KanTalebiId");

CREATE TABLE "ef_temp_Bagislar" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Bagislar" PRIMARY KEY AUTOINCREMENT,
    "BagisTarihi" TEXT NOT NULL,
    "BagisciId" INTEGER NOT NULL,
    "HastaneId" INTEGER NOT NULL,
    "KanTalebiId" INTEGER NULL,
    "UniteSayisi" INTEGER NOT NULL,
    CONSTRAINT "CK_Bagis_UniteSayisi_Pozitif" CHECK (UniteSayisi > 0),
    CONSTRAINT "FK_Bagislar_Bagiscilar_BagisciId" FOREIGN KEY ("BagisciId") REFERENCES "Bagiscilar" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Bagislar_Hastaneler_HastaneId" FOREIGN KEY ("HastaneId") REFERENCES "Hastaneler" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Bagislar_KanTalepleri_KanTalebiId" FOREIGN KEY ("KanTalebiId") REFERENCES "KanTalepleri" ("Id") ON DELETE RESTRICT
);

INSERT INTO "ef_temp_Bagislar" ("Id", "BagisTarihi", "BagisciId", "HastaneId", "KanTalebiId", "UniteSayisi")
SELECT "Id", "BagisTarihi", "BagisciId", "HastaneId", "KanTalebiId", "UniteSayisi"
FROM "Bagislar";

COMMIT;

PRAGMA foreign_keys = 0;

BEGIN TRANSACTION;
DROP TABLE "Bagislar";

ALTER TABLE "ef_temp_Bagislar" RENAME TO "Bagislar";

COMMIT;

PRAGMA foreign_keys = 1;

BEGIN TRANSACTION;
CREATE INDEX "IX_Bagislar_BagisciId_BagisTarihi" ON "Bagislar" ("BagisciId", "BagisTarihi");

CREATE UNIQUE INDEX "IX_Bagislar_BagisciId_KanTalebiId" ON "Bagislar" ("BagisciId", "KanTalebiId") WHERE KanTalebiId IS NOT NULL;

CREATE INDEX "IX_Bagislar_HastaneId" ON "Bagislar" ("HastaneId");

CREATE INDEX "IX_Bagislar_KanTalebiId" ON "Bagislar" ("KanTalebiId");

COMMIT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261112154930_BagisTalepBaglantisi', '10.0.13');

BEGIN TRANSACTION;
ALTER TABLE "Bildirimler" ADD "DisKanalDeneme" INTEGER NOT NULL DEFAULT 0;

ALTER TABLE "Bildirimler" ADD "DisKanalDurumu" TEXT NOT NULL DEFAULT 'Yok';

ALTER TABLE "Bildirimler" ADD "DisKanalHata" TEXT NULL;

ALTER TABLE "Bildirimler" ADD "DisKanalTarihi" TEXT NULL;

ALTER TABLE "Bagiscilar" ADD "AnlikBildirimKanali" TEXT NULL;

ALTER TABLE "Bagiscilar" ADD "SmsIzni" INTEGER NOT NULL DEFAULT 0;

UPDATE "Bagiscilar" SET "AnlikBildirimKanali" = NULL, "SmsIzni" = 0
WHERE "Id" = 1;
SELECT changes();


UPDATE "Bagiscilar" SET "AnlikBildirimKanali" = NULL, "SmsIzni" = 0
WHERE "Id" = 2;
SELECT changes();


UPDATE "Bagiscilar" SET "AnlikBildirimKanali" = NULL, "SmsIzni" = 0
WHERE "Id" = 3;
SELECT changes();


UPDATE "Bagiscilar" SET "AnlikBildirimKanali" = NULL, "SmsIzni" = 0
WHERE "Id" = 4;
SELECT changes();


UPDATE "Bagiscilar" SET "AnlikBildirimKanali" = NULL, "SmsIzni" = 0
WHERE "Id" = 5;
SELECT changes();


UPDATE "Bagiscilar" SET "AnlikBildirimKanali" = NULL, "SmsIzni" = 0
WHERE "Id" = 6;
SELECT changes();


UPDATE "Bagiscilar" SET "AnlikBildirimKanali" = NULL, "SmsIzni" = 0
WHERE "Id" = 7;
SELECT changes();


UPDATE "Bagiscilar" SET "AnlikBildirimKanali" = NULL, "SmsIzni" = 0
WHERE "Id" = 8;
SELECT changes();


UPDATE "Bagiscilar" SET "AnlikBildirimKanali" = NULL, "SmsIzni" = 0
WHERE "Id" = 9;
SELECT changes();


UPDATE "Bagiscilar" SET "AnlikBildirimKanali" = NULL, "SmsIzni" = 0
WHERE "Id" = 10;
SELECT changes();


UPDATE "Bildirimler" SET "DisKanalDeneme" = 0, "DisKanalHata" = NULL, "DisKanalTarihi" = NULL
WHERE "Id" = 1;
SELECT changes();


UPDATE "Bildirimler" SET "DisKanalDeneme" = 0, "DisKanalHata" = NULL, "DisKanalTarihi" = NULL
WHERE "Id" = 2;
SELECT changes();


UPDATE "Bildirimler" SET "DisKanalDeneme" = 0, "DisKanalHata" = NULL, "DisKanalTarihi" = NULL
WHERE "Id" = 3;
SELECT changes();


UPDATE "Bildirimler" SET "DisKanalDeneme" = 0, "DisKanalHata" = NULL, "DisKanalTarihi" = NULL
WHERE "Id" = 4;
SELECT changes();


UPDATE "Bildirimler" SET "DisKanalDeneme" = 0, "DisKanalHata" = NULL, "DisKanalTarihi" = NULL
WHERE "Id" = 5;
SELECT changes();


CREATE INDEX "IX_Bildirimler_DisKanalDurumu" ON "Bildirimler" ("DisKanalDurumu");

CREATE TABLE "ef_temp_Bildirimler" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Bildirimler" PRIMARY KEY AUTOINCREMENT,
    "BagisciId" INTEGER NOT NULL,
    "DisKanalDeneme" INTEGER NOT NULL,
    "DisKanalDurumu" TEXT NOT NULL DEFAULT 'Yok',
    "DisKanalHata" TEXT NULL,
    "DisKanalTarihi" TEXT NULL,
    "GonderimTarihi" TEXT NOT NULL,
    "KanTalebiId" INTEGER NOT NULL,
    "Mesaj" TEXT NOT NULL,
    "Okundu" INTEGER NOT NULL,
    "Yanit" TEXT NOT NULL,
    "YanitTarihi" TEXT NULL,
    CONSTRAINT "CK_Bildirim_DisKanalDeneme" CHECK (DisKanalDeneme >= 0),
    CONSTRAINT "CK_Bildirim_DisKanalDurumu" CHECK (DisKanalDurumu IN ('Yok', 'Kuyrukta', 'Gonderildi', 'Basarisiz')),
    CONSTRAINT "CK_Bildirim_Yanit" CHECK (Yanit IN ('Beklemede', 'Kabul', 'Red')),
    CONSTRAINT "CK_Bildirim_YanitTarihi" CHECK ((Yanit = 'Beklemede' AND YanitTarihi IS NULL) OR (Yanit <> 'Beklemede' AND YanitTarihi IS NOT NULL)),
    CONSTRAINT "FK_Bildirimler_Bagiscilar_BagisciId" FOREIGN KEY ("BagisciId") REFERENCES "Bagiscilar" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_Bildirimler_KanTalepleri_KanTalebiId" FOREIGN KEY ("KanTalebiId") REFERENCES "KanTalepleri" ("Id") ON DELETE CASCADE
);

INSERT INTO "ef_temp_Bildirimler" ("Id", "BagisciId", "DisKanalDeneme", "DisKanalDurumu", "DisKanalHata", "DisKanalTarihi", "GonderimTarihi", "KanTalebiId", "Mesaj", "Okundu", "Yanit", "YanitTarihi")
SELECT "Id", "BagisciId", "DisKanalDeneme", "DisKanalDurumu", "DisKanalHata", "DisKanalTarihi", "GonderimTarihi", "KanTalebiId", "Mesaj", "Okundu", "Yanit", "YanitTarihi"
FROM "Bildirimler";

COMMIT;

PRAGMA foreign_keys = 0;

BEGIN TRANSACTION;
DROP TABLE "Bildirimler";

ALTER TABLE "ef_temp_Bildirimler" RENAME TO "Bildirimler";

COMMIT;

PRAGMA foreign_keys = 1;

BEGIN TRANSACTION;
CREATE UNIQUE INDEX "IX_Bildirimler_BagisciId_KanTalebiId" ON "Bildirimler" ("BagisciId", "KanTalebiId");

CREATE INDEX "IX_Bildirimler_BagisciId_Yanit" ON "Bildirimler" ("BagisciId", "Yanit");

CREATE INDEX "IX_Bildirimler_DisKanalDurumu" ON "Bildirimler" ("DisKanalDurumu");

CREATE INDEX "IX_Bildirimler_KanTalebiId" ON "Bildirimler" ("KanTalebiId");

COMMIT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261116201945_TelefonBildirimKanallari', '10.0.13');

BEGIN TRANSACTION;
CREATE TABLE "TahminKayitlari" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_TahminKayitlari" PRIMARY KEY AUTOINCREMENT,
    "Tarih" TEXT NOT NULL,
    "Kaynak" TEXT NOT NULL,
    "Model" TEXT NULL,
    "Istem" TEXT NULL,
    "HamCikti" TEXT NULL,
    "DogrulamaNotlari" TEXT NULL,
    "SonucJson" TEXT NOT NULL,
    "SureMilisaniye" INTEGER NOT NULL,
    CONSTRAINT "CK_TahminKaydi_Sure" CHECK (SureMilisaniye >= 0)
);

CREATE INDEX "IX_TahminKayitlari_Tarih" ON "TahminKayitlari" ("Tarih");

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261116205428_TahminKayitlari', '10.0.13');

COMMIT;

BEGIN TRANSACTION;
ALTER TABLE "KanStoklari" ADD "KritikEsik" INTEGER NOT NULL DEFAULT 0;

ALTER TABLE "KanStoklari" ADD "UyariEsigi" INTEGER NOT NULL DEFAULT 0;

CREATE TABLE "StokHareketleri" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_StokHareketleri" PRIMARY KEY AUTOINCREMENT,
    "Tarih" TEXT NOT NULL,
    "Tur" TEXT NOT NULL,
    "Neden" TEXT NOT NULL,
    "Miktar" INTEGER NOT NULL,
    "OncekiStok" INTEGER NOT NULL,
    "SonrakiStok" INTEGER NOT NULL,
    "Aciklama" TEXT NULL,
    "KanGrubuId" INTEGER NOT NULL,
    "HastaneId" INTEGER NULL,
    "KullaniciId" INTEGER NULL,
    "BagisId" INTEGER NULL,
    CONSTRAINT "CK_StokHareketi_Bagis" CHECK ((Neden = 'Bagis' AND BagisId IS NOT NULL) OR (Neden <> 'Bagis' AND BagisId IS NULL)),
    CONSTRAINT "CK_StokHareketi_Hesap" CHECK ((Tur = 'Giris' AND SonrakiStok = OncekiStok + Miktar) OR (Tur = 'Cikis' AND SonrakiStok = OncekiStok - Miktar)),
    CONSTRAINT "CK_StokHareketi_Miktar_Pozitif" CHECK (Miktar > 0),
    CONSTRAINT "CK_StokHareketi_Neden_Tur" CHECK ((Tur = 'Giris' AND Neden IN ('Bagis','TransferGiris','SayimFazlasi')) OR (Tur = 'Cikis' AND Neden IN ('Transfuzyon','TransferCikis','Imha','SayimEksigi'))),
    CONSTRAINT "CK_StokHareketi_Stok_Negatif_Olamaz" CHECK (OncekiStok >= 0 AND SonrakiStok >= 0),
    CONSTRAINT "FK_StokHareketleri_Bagislar_BagisId" FOREIGN KEY ("BagisId") REFERENCES "Bagislar" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_StokHareketleri_Hastaneler_HastaneId" FOREIGN KEY ("HastaneId") REFERENCES "Hastaneler" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_StokHareketleri_KanGruplari_KanGrubuId" FOREIGN KEY ("KanGrubuId") REFERENCES "KanGruplari" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_StokHareketleri_Kullanicilar_KullaniciId" FOREIGN KEY ("KullaniciId") REFERENCES "Kullanicilar" ("Id") ON DELETE RESTRICT
);

CREATE TABLE "StokUyarilari" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_StokUyarilari" PRIMARY KEY AUTOINCREMENT,
    "Seviye" TEXT NOT NULL,
    "StokDegeri" INTEGER NOT NULL,
    "Esik" INTEGER NOT NULL,
    "AcilisTarihi" TEXT NOT NULL,
    "GuncellemeTarihi" TEXT NOT NULL,
    "KapanisTarihi" TEXT NULL,
    "KanGrubuId" INTEGER NOT NULL,
    CONSTRAINT "CK_StokUyarisi_Seviye" CHECK (Seviye IN ('Dusuk','Kritik')),
    CONSTRAINT "FK_StokUyarilari_KanGruplari_KanGrubuId" FOREIGN KEY ("KanGrubuId") REFERENCES "KanGruplari" ("Id") ON DELETE RESTRICT
);

UPDATE "KanStoklari" SET "KritikEsik" = 8, "UyariEsigi" = 15
WHERE "Id" = 1;
SELECT changes();


UPDATE "KanStoklari" SET "KritikEsik" = 3, "UyariEsigi" = 6
WHERE "Id" = 2;
SELECT changes();


UPDATE "KanStoklari" SET "KritikEsik" = 6, "UyariEsigi" = 12
WHERE "Id" = 3;
SELECT changes();


UPDATE "KanStoklari" SET "KritikEsik" = 2, "UyariEsigi" = 4
WHERE "Id" = 4;
SELECT changes();


UPDATE "KanStoklari" SET "KritikEsik" = 3, "UyariEsigi" = 6
WHERE "Id" = 5;
SELECT changes();


UPDATE "KanStoklari" SET "KritikEsik" = 1, "UyariEsigi" = 2
WHERE "Id" = 6;
SELECT changes();


UPDATE "KanStoklari" SET "KritikEsik" = 10, "UyariEsigi" = 20
WHERE "Id" = 7;
SELECT changes();


UPDATE "KanStoklari" SET "KritikEsik" = 4, "UyariEsigi" = 8
WHERE "Id" = 8;
SELECT changes();


CREATE UNIQUE INDEX "IX_StokHareketleri_BagisId" ON "StokHareketleri" ("BagisId") WHERE BagisId IS NOT NULL;

CREATE INDEX "IX_StokHareketleri_HastaneId" ON "StokHareketleri" ("HastaneId");

CREATE INDEX "IX_StokHareketleri_KanGrubuId_Tarih" ON "StokHareketleri" ("KanGrubuId", "Tarih");

CREATE INDEX "IX_StokHareketleri_KullaniciId" ON "StokHareketleri" ("KullaniciId");

CREATE UNIQUE INDEX "IX_StokUyarilari_KanGrubuId" ON "StokUyarilari" ("KanGrubuId") WHERE KapanisTarihi IS NULL;

INSERT INTO StokUyarilari (KanGrubuId, Seviye, StokDegeri, Esik, AcilisTarihi, GuncellemeTarihi, KapanisTarihi)
SELECT KanGrubuId,
       CASE WHEN UniteSayisi <= KritikEsik THEN 'Kritik' ELSE 'Dusuk' END,
       UniteSayisi,
       CASE WHEN UniteSayisi <= KritikEsik THEN KritikEsik ELSE UyariEsigi END,
       GuncellemeTarihi, GuncellemeTarihi, NULL
FROM KanStoklari
WHERE UniteSayisi <= UyariEsigi;

CREATE TABLE "ef_temp_KanStoklari" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_KanStoklari" PRIMARY KEY AUTOINCREMENT,
    "GuncellemeTarihi" TEXT NOT NULL,
    "KanGrubuId" INTEGER NOT NULL,
    "KritikEsik" INTEGER NOT NULL,
    "UniteSayisi" INTEGER NOT NULL,
    "UyariEsigi" INTEGER NOT NULL,
    CONSTRAINT "CK_KanStok_Esikler" CHECK (KritikEsik >= 0 AND UyariEsigi >= KritikEsik),
    CONSTRAINT "CK_KanStok_UniteSayisi_Negatif_Olamaz" CHECK (UniteSayisi >= 0),
    CONSTRAINT "FK_KanStoklari_KanGruplari_KanGrubuId" FOREIGN KEY ("KanGrubuId") REFERENCES "KanGruplari" ("Id") ON DELETE RESTRICT
);

INSERT INTO "ef_temp_KanStoklari" ("Id", "GuncellemeTarihi", "KanGrubuId", "KritikEsik", "UniteSayisi", "UyariEsigi")
SELECT "Id", "GuncellemeTarihi", "KanGrubuId", "KritikEsik", "UniteSayisi", "UyariEsigi"
FROM "KanStoklari";

COMMIT;

PRAGMA foreign_keys = 0;

BEGIN TRANSACTION;
DROP TABLE "KanStoklari";

ALTER TABLE "ef_temp_KanStoklari" RENAME TO "KanStoklari";

COMMIT;

PRAGMA foreign_keys = 1;

BEGIN TRANSACTION;
CREATE UNIQUE INDEX "IX_KanStoklari_KanGrubuId" ON "KanStoklari" ("KanGrubuId");

COMMIT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261126192338_StokTakipVeUyari', '10.0.13');

BEGIN TRANSACTION;
DROP INDEX "IX_KanTalepleri_HastaneId_KanGrubuId_Durum";

UPDATE KanTalepleri
SET Durum = 'Iptal',
    KapanisTarihi = strftime('%Y-%m-%d %H:%M:%S', 'now'),
    Aciklama = substr(COALESCE(Aciklama || ' ', '') || '[Mükerrer açık talep: otomatik iptal]', 1, 300)
WHERE Durum = 'Acik'
  AND EXISTS (SELECT 1 FROM KanTalepleri d
              WHERE d.Durum = 'Acik' AND d.HastaneId = KanTalepleri.HastaneId
                AND d.KanGrubuId = KanTalepleri.KanGrubuId AND d.Id < KanTalepleri.Id);

CREATE UNIQUE INDEX "UX_KanTalebi_HastaneBasinaTekAcikTalep" ON "KanTalepleri" ("HastaneId", "KanGrubuId") WHERE Durum = 'Acik';

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261126204329_TekAcikTalepKurali', '10.0.13');

COMMIT;

BEGIN TRANSACTION;
CREATE TABLE "ParolaSifirlamaKodlari" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_ParolaSifirlamaKodlari" PRIMARY KEY AUTOINCREMENT,
    "KodHash" TEXT NOT NULL,
    "OlusturmaTarihi" TEXT NOT NULL,
    "SonKullanmaTarihi" TEXT NOT NULL,
    "DenemeSayisi" INTEGER NOT NULL,
    "KapanisTarihi" TEXT NULL,
    "KullaniciId" INTEGER NOT NULL,
    CONSTRAINT "CK_ParolaSifirlama_Deneme" CHECK (DenemeSayisi >= 0),
    CONSTRAINT "CK_ParolaSifirlama_Sure" CHECK (SonKullanmaTarihi > OlusturmaTarihi),
    CONSTRAINT "FK_ParolaSifirlamaKodlari_Kullanicilar_KullaniciId" FOREIGN KEY ("KullaniciId") REFERENCES "Kullanicilar" ("Id") ON DELETE CASCADE
);

CREATE UNIQUE INDEX "IX_ParolaSifirlamaKodlari_KullaniciId" ON "ParolaSifirlamaKodlari" ("KullaniciId") WHERE KapanisTarihi IS NULL;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261128102810_ParolaSifirlamaKodlari', '10.0.13');

COMMIT;

BEGIN TRANSACTION;
ALTER TABLE "Hastaneler" ADD "OnayDurumu" TEXT NOT NULL DEFAULT 'Onaylandi';

ALTER TABLE "Hastaneler" ADD "OnayTarihi" TEXT NULL;

ALTER TABLE "Hastaneler" ADD "RedNedeni" TEXT NULL;

UPDATE Hastaneler SET OnayDurumu = 'Onaylandi', OnayTarihi = strftime('%Y-%m-%d %H:%M:%S', 'now') WHERE OnayTarihi IS NULL;

UPDATE "Hastaneler" SET "OnayDurumu" = 'Onaylandi', "OnayTarihi" = '2026-10-01 00:00:00', "RedNedeni" = NULL
WHERE "Id" = 1;
SELECT changes();


UPDATE "Hastaneler" SET "OnayDurumu" = 'Onaylandi', "OnayTarihi" = '2026-10-01 00:00:00', "RedNedeni" = NULL
WHERE "Id" = 2;
SELECT changes();


UPDATE "Hastaneler" SET "OnayDurumu" = 'Onaylandi', "OnayTarihi" = '2026-10-01 00:00:00', "RedNedeni" = NULL
WHERE "Id" = 3;
SELECT changes();


CREATE INDEX "IX_Hastaneler_OnayDurumu" ON "Hastaneler" ("OnayDurumu");

CREATE TABLE "ef_temp_Kullanicilar" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Kullanicilar" PRIMARY KEY AUTOINCREMENT,
    "BagisciId" INTEGER NULL,
    "BasarisizGirisSayisi" INTEGER NOT NULL,
    "Eposta" TEXT NOT NULL,
    "HastaneId" INTEGER NULL,
    "KilitBitisTarihi" TEXT NULL,
    "OlusturmaTarihi" TEXT NOT NULL,
    "ParolaHash" TEXT NOT NULL,
    "Rol" TEXT NOT NULL,
    "SonGirisTarihi" TEXT NULL,
    CONSTRAINT "CK_Kullanici_BasarisizGiris" CHECK (BasarisizGirisSayisi >= 0),
    CONSTRAINT "CK_Kullanici_Rol_Baglantisi" CHECK ((Rol = 'Bagisci' AND BagisciId IS NOT NULL AND HastaneId IS NULL) OR (Rol = 'Kurum' AND HastaneId IS NOT NULL AND BagisciId IS NULL) OR (Rol = 'Yonetici' AND HastaneId IS NULL AND BagisciId IS NULL)),
    CONSTRAINT "FK_Kullanicilar_Bagiscilar_BagisciId" FOREIGN KEY ("BagisciId") REFERENCES "Bagiscilar" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_Kullanicilar_Hastaneler_HastaneId" FOREIGN KEY ("HastaneId") REFERENCES "Hastaneler" ("Id") ON DELETE RESTRICT
);

INSERT INTO "ef_temp_Kullanicilar" ("Id", "BagisciId", "BasarisizGirisSayisi", "Eposta", "HastaneId", "KilitBitisTarihi", "OlusturmaTarihi", "ParolaHash", "Rol", "SonGirisTarihi")
SELECT "Id", "BagisciId", "BasarisizGirisSayisi", "Eposta", "HastaneId", "KilitBitisTarihi", "OlusturmaTarihi", "ParolaHash", "Rol", "SonGirisTarihi"
FROM "Kullanicilar";

CREATE TABLE "ef_temp_Hastaneler" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Hastaneler" PRIMARY KEY AUTOINCREMENT,
    "Ad" TEXT NOT NULL,
    "OnayDurumu" TEXT NOT NULL,
    "OnayTarihi" TEXT NULL,
    "RedNedeni" TEXT NULL,
    "Sehir" TEXT NOT NULL,
    "Telefon" TEXT NOT NULL,
    CONSTRAINT "CK_Hastane_OnayTarihi" CHECK ((OnayDurumu = 'Beklemede') = (OnayTarihi IS NULL)),
    CONSTRAINT "CK_Hastane_RedNedeni" CHECK (OnayDurumu <> 'Reddedildi' OR (RedNedeni IS NOT NULL AND length(trim(RedNedeni)) > 0))
);

INSERT INTO "ef_temp_Hastaneler" ("Id", "Ad", "OnayDurumu", "OnayTarihi", "RedNedeni", "Sehir", "Telefon")
SELECT "Id", "Ad", "OnayDurumu", "OnayTarihi", "RedNedeni", "Sehir", "Telefon"
FROM "Hastaneler";

COMMIT;

PRAGMA foreign_keys = 0;

BEGIN TRANSACTION;
DROP TABLE "Kullanicilar";

ALTER TABLE "ef_temp_Kullanicilar" RENAME TO "Kullanicilar";

DROP TABLE "Hastaneler";

ALTER TABLE "ef_temp_Hastaneler" RENAME TO "Hastaneler";

COMMIT;

PRAGMA foreign_keys = 1;

BEGIN TRANSACTION;
CREATE UNIQUE INDEX "IX_Kullanicilar_BagisciId" ON "Kullanicilar" ("BagisciId");

CREATE UNIQUE INDEX "IX_Kullanicilar_Eposta" ON "Kullanicilar" ("Eposta");

CREATE INDEX "IX_Kullanicilar_HastaneId" ON "Kullanicilar" ("HastaneId");

CREATE UNIQUE INDEX "IX_Hastaneler_Ad_Sehir" ON "Hastaneler" ("Ad", "Sehir");

CREATE INDEX "IX_Hastaneler_OnayDurumu" ON "Hastaneler" ("OnayDurumu");

COMMIT;

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261206093236_KurumOnayi', '10.0.13');

BEGIN TRANSACTION;
ALTER TABLE "Kullanicilar" ADD "EpostaDogrulandi" INTEGER NOT NULL DEFAULT 1;

CREATE TABLE "DogrulamaKodlari" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_DogrulamaKodlari" PRIMARY KEY AUTOINCREMENT,
    "Amac" TEXT NOT NULL,
    "KodHash" TEXT NOT NULL,
    "OlusturmaTarihi" TEXT NOT NULL,
    "SonKullanmaTarihi" TEXT NOT NULL,
    "DenemeSayisi" INTEGER NOT NULL,
    "KapanisTarihi" TEXT NULL,
    "KullaniciId" INTEGER NOT NULL,
    CONSTRAINT "CK_DogrulamaKodu_Deneme" CHECK (DenemeSayisi >= 0),
    CONSTRAINT "CK_DogrulamaKodu_Sure" CHECK (SonKullanmaTarihi > OlusturmaTarihi),
    CONSTRAINT "FK_DogrulamaKodlari_Kullanicilar_KullaniciId" FOREIGN KEY ("KullaniciId") REFERENCES "Kullanicilar" ("Id") ON DELETE CASCADE
);

CREATE UNIQUE INDEX "IX_DogrulamaKodlari_KullaniciId_Amac" ON "DogrulamaKodlari" ("KullaniciId", "Amac") WHERE KapanisTarihi IS NULL;

INSERT INTO DogrulamaKodlari (Amac, KodHash, OlusturmaTarihi, SonKullanmaTarihi, DenemeSayisi, KapanisTarihi, KullaniciId) SELECT 'ParolaSifirlama', KodHash, OlusturmaTarihi, SonKullanmaTarihi, DenemeSayisi, KapanisTarihi, KullaniciId FROM ParolaSifirlamaKodlari;

DROP TABLE "ParolaSifirlamaKodlari";

INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261206094848_EpostaDogrulama', '10.0.13');

COMMIT;

BEGIN TRANSACTION;
ALTER TABLE "Bagiscilar" ADD "HatirlatmaIzni" INTEGER NOT NULL DEFAULT 1;

ALTER TABLE "Bagiscilar" ADD "SonHatirlatmaTarihi" TEXT NULL;

UPDATE "Bagiscilar" SET "HatirlatmaIzni" = 1, "SonHatirlatmaTarihi" = NULL
WHERE "Id" = 1;
SELECT changes();


UPDATE "Bagiscilar" SET "HatirlatmaIzni" = 1, "SonHatirlatmaTarihi" = NULL
WHERE "Id" = 2;
SELECT changes();


UPDATE "Bagiscilar" SET "HatirlatmaIzni" = 1, "SonHatirlatmaTarihi" = NULL
WHERE "Id" = 3;
SELECT changes();


UPDATE "Bagiscilar" SET "HatirlatmaIzni" = 1, "SonHatirlatmaTarihi" = NULL
WHERE "Id" = 4;
SELECT changes();


UPDATE "Bagiscilar" SET "HatirlatmaIzni" = 1, "SonHatirlatmaTarihi" = NULL
WHERE "Id" = 5;
SELECT changes();


UPDATE "Bagiscilar" SET "HatirlatmaIzni" = 1, "SonHatirlatmaTarihi" = NULL
WHERE "Id" = 6;
SELECT changes();


UPDATE "Bagiscilar" SET "HatirlatmaIzni" = 1, "SonHatirlatmaTarihi" = NULL
WHERE "Id" = 7;
SELECT changes();


UPDATE "Bagiscilar" SET "HatirlatmaIzni" = 1, "SonHatirlatmaTarihi" = NULL
WHERE "Id" = 8;
SELECT changes();


UPDATE "Bagiscilar" SET "HatirlatmaIzni" = 1, "SonHatirlatmaTarihi" = NULL
WHERE "Id" = 9;
SELECT changes();


UPDATE "Bagiscilar" SET "HatirlatmaIzni" = 1, "SonHatirlatmaTarihi" = NULL
WHERE "Id" = 10;
SELECT changes();


INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261206101139_BagisHatirlatmasi', '10.0.13');

COMMIT;

BEGIN TRANSACTION;
ALTER TABLE "Bagiscilar" ADD "SilinmeTarihi" TEXT NULL;

UPDATE "Bagiscilar" SET "SilinmeTarihi" = NULL
WHERE "Id" = 1;
SELECT changes();


UPDATE "Bagiscilar" SET "SilinmeTarihi" = NULL
WHERE "Id" = 2;
SELECT changes();


UPDATE "Bagiscilar" SET "SilinmeTarihi" = NULL
WHERE "Id" = 3;
SELECT changes();


UPDATE "Bagiscilar" SET "SilinmeTarihi" = NULL
WHERE "Id" = 4;
SELECT changes();


UPDATE "Bagiscilar" SET "SilinmeTarihi" = NULL
WHERE "Id" = 5;
SELECT changes();


UPDATE "Bagiscilar" SET "SilinmeTarihi" = NULL
WHERE "Id" = 6;
SELECT changes();


UPDATE "Bagiscilar" SET "SilinmeTarihi" = NULL
WHERE "Id" = 7;
SELECT changes();


UPDATE "Bagiscilar" SET "SilinmeTarihi" = NULL
WHERE "Id" = 8;
SELECT changes();


UPDATE "Bagiscilar" SET "SilinmeTarihi" = NULL
WHERE "Id" = 9;
SELECT changes();


UPDATE "Bagiscilar" SET "SilinmeTarihi" = NULL
WHERE "Id" = 10;
SELECT changes();


INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20261206103559_BagisciSilme', '10.0.13');

COMMIT;


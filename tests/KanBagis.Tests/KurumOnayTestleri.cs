using KanBagis.Business.Guvenlik;
using KanBagis.Business.Kimlik;
using KanBagis.Business.Yonetim;
using KanBagis.DataAccess;
using KanBagis.DataAccess.Repositories;
using KanBagis.Entities;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace KanBagis.Tests;

/// <summary>v1.4.0 — Kurum onayı ve yönetici hesabı.</summary>
public class KurumOnayTestleri : IDisposable
{
    private readonly TestVeritabani _db = new();
    private readonly AyarlanabilirZaman _zaman = new(new DateTimeOffset(2026, 12, 6, 9, 0, 0, TimeSpan.Zero));
    private readonly SahteEposta _eposta = new();
    private readonly KimlikService _kimlik;
    private readonly KurumOnayService _onay;

    public KurumOnayTestleri()
    {
        var hasher = new Pbkdf2ParolaHasher(iterasyon: 1_000);
        var kullanicilar = new KullaniciRepository(_db.Context);
        var hastaneler = new HastaneRepository(_db.Context);
        _kimlik = new KimlikService(kullanicilar, new BagisciRepository(_db.Context), hastaneler, new EfRepository<KanGrubu>(_db.Context), hasher, _zaman);
        _onay = new KurumOnayService(hastaneler, kullanicilar, hasher, _eposta, _zaman);
    }

    public void Dispose() => _db.Dispose();

    private async Task<int> YeniKurumAsync(string eposta = "yeni@hastane.com", string ad = "Yeni Hastane")
    {
        var sonuc = await _kimlik.KurumKaydetAsync(new KurumKayitIstegi(eposta, "Gizli1234", ad, "Bingöl", "04260000000"));
        Assert.True(sonuc.Basarili, sonuc.Hata);
        return sonuc.Kullanici!.HastaneId!.Value;
    }

    private async Task<Hastane> OkuAsync(int id)
    {
        _db.TakibiTemizle();
        return await _db.Context.Hastaneler.SingleAsync(h => h.Id == id);
    }

    [Fact]
    public async Task Yeni_kurum_beklemede_baslar_ve_onayli_sayilmaz()
    {
        var id = await YeniKurumAsync();

        Assert.Equal(KurumOnayDurumu.Beklemede, (await OkuAsync(id)).OnayDurumu);
        Assert.False(await _onay.OnayliMiAsync(id));
        Assert.Equal(1, await _onay.BekleyenSayisiAsync());
        Assert.Contains(await _onay.KurumlarAsync(KurumOnayDurumu.Beklemede), k => k.Hastane.Id == id && k.Epostalar.SequenceEqual(new[] { "yeni@hastane.com" }));
    }

    [Fact]
    public async Task Ornek_veri_hastaneleri_onaylidir()
    {
        Assert.True(await _onay.OnayliMiAsync(1));
        Assert.Equal(0, await _onay.BekleyenSayisiAsync());
    }

    [Fact]
    public async Task Onaylanan_kurum_kullanabilir_ve_eposta_alir()
    {
        var id = await YeniKurumAsync();

        var sonuc = await _onay.OnaylaAsync(id);

        Assert.True(sonuc.Basarili);
        Assert.Contains("e-posta gönderildi", sonuc.Mesaj);
        var h = await OkuAsync(id);
        Assert.Equal(KurumOnayDurumu.Onaylandi, h.OnayDurumu);
        Assert.Equal(_zaman.GetUtcNow().UtcDateTime, h.OnayTarihi);
        Assert.True(await _onay.OnayliMiAsync(id));
        var (alici, konu, _) = Assert.Single(_eposta.Gonderilenler);
        Assert.Equal("yeni@hastane.com", alici);
        Assert.Contains("onaylandı", konu);
    }

    [Fact]
    public async Task Eposta_gonderilemese_de_onay_kaydedilir_ve_uyari_verilir()
    {
        var id = await YeniKurumAsync();
        _eposta.Basarisiz = true;

        var sonuc = await _onay.OnaylaAsync(id);

        Assert.True(sonuc.Basarili);
        Assert.Contains("e-posta gönderilemedi", sonuc.Mesaj);
        Assert.True(await _onay.OnayliMiAsync(id));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Ret_nedeni_zorunludur(string neden)
    {
        var id = await YeniKurumAsync();

        var sonuc = await _onay.ReddetAsync(id, neden);

        Assert.False(sonuc.Basarili);
        Assert.Equal(KurumOnayDurumu.Beklemede, (await OkuAsync(id)).OnayDurumu);
        Assert.Empty(_eposta.Gonderilenler);
    }

    [Fact]
    public async Task Ret_nedeni_300_karakteri_gecemez()
    {
        var id = await YeniKurumAsync();
        Assert.False((await _onay.ReddetAsync(id, new string('a', 301))).Basarili);
        Assert.True((await _onay.ReddetAsync(id, new string('a', 300))).Basarili);
    }

    [Fact]
    public async Task Reddedilen_kurum_nedeni_ve_eposta_ile_bilgilendirilir()
    {
        var id = await YeniKurumAsync();

        var sonuc = await _onay.ReddetAsync(id, "  Kurum telefonu bu adla kayıtlı değil.  ");

        Assert.True(sonuc.Basarili);
        var h = await OkuAsync(id);
        Assert.Equal(KurumOnayDurumu.Reddedildi, h.OnayDurumu);
        Assert.Equal("Kurum telefonu bu adla kayıtlı değil.", h.RedNedeni);
        Assert.False(await _onay.OnayliMiAsync(id));
        Assert.Contains("Kurum telefonu bu adla kayıtlı değil.", Assert.Single(_eposta.Gonderilenler).Metin);
    }

    [Fact]
    public async Task Onayli_kurum_reddedilemez_reddedilen_sonradan_onaylanabilir()
    {
        var a = await YeniKurumAsync("a@hastane.com", "A Hastanesi");
        var b = await YeniKurumAsync("b@hastane.com", "B Hastanesi");
        await _onay.OnaylaAsync(a);
        await _onay.ReddetAsync(b, "Belge eksik");

        Assert.False((await _onay.ReddetAsync(a, "geri al")).Basarili);
        Assert.False((await _onay.OnaylaAsync(a)).Basarili);   // zaten onaylı

        Assert.True((await _onay.OnaylaAsync(b)).Basarili);
        var hb = await OkuAsync(b);
        Assert.Equal(KurumOnayDurumu.Onaylandi, hb.OnayDurumu);
        Assert.Null(hb.RedNedeni);
    }

    [Fact]
    public async Task Olmayan_kurum_icin_islem_hata_doner()
    {
        Assert.False((await _onay.OnaylaAsync(9999)).Basarili);
        Assert.False((await _onay.ReddetAsync(9999, "neden")).Basarili);
        Assert.False(await _onay.OnayliMiAsync(9999));
    }

    [Fact]
    public async Task Veritabani_nedensiz_reddi_ve_tarihsiz_onayi_kabul_etmez()
    {
        var id = await YeniKurumAsync();
        await Assert.ThrowsAsync<SqliteException>(() =>
            _db.Context.Database.ExecuteSqlRawAsync($"UPDATE Hastaneler SET OnayDurumu = 'Reddedildi', OnayTarihi = '2026-12-06 09:00:00' WHERE Id = {id}"));
        await Assert.ThrowsAsync<SqliteException>(() =>
            _db.Context.Database.ExecuteSqlRawAsync($"UPDATE Hastaneler SET OnayDurumu = 'Onaylandi' WHERE Id = {id}"));
    }

    // ---------------- Yönetici hesabı ----------------

    [Fact]
    public async Task Yonetici_hesabi_acilir_ve_giris_yapabilir()
    {
        var sonuc = await _onay.YoneticiEkleAsync("  Yonetici@Ornek.com ", "Yonetim123");

        Assert.True(sonuc.Basarili, sonuc.Hata);
        Assert.Equal(KullaniciRolu.Yonetici, sonuc.Kullanici!.Rol);
        Assert.Null(sonuc.Kullanici.HastaneId);
        Assert.Null(sonuc.Kullanici.BagisciId);
        var giris = await _kimlik.GirisYapAsync("yonetici@ornek.com", "Yonetim123");
        Assert.Equal(GirisDurumu.Basarili, giris.Durum);
    }

    [Theory]
    [InlineData("yonetici", "Yonetim123")]          // e-posta değil
    [InlineData("a@b", "Yonetim123")]               // alan adı yok
    [InlineData("yonetici@ornek.com", "kisa1")]     // zayıf parola
    [InlineData("yonetici@ornek.com", "sadeceharf")]
    public async Task Gecersiz_yonetici_bilgisi_reddedilir(string eposta, string parola)
    {
        Assert.False((await _onay.YoneticiEkleAsync(eposta, parola)).Basarili);
        Assert.False(await _db.Context.Kullanicilar.AnyAsync(k => k.Rol == KullaniciRolu.Yonetici));
    }

    [Fact]
    public async Task Kayitli_epostayla_yonetici_acilamaz()
    {
        await YeniKurumAsync("ortak@ornek.com");
        var sonuc = await _onay.YoneticiEkleAsync("ortak@ornek.com", "Yonetim123");
        Assert.False(sonuc.Basarili);
        Assert.Contains("kayıtlı bir hesap var", sonuc.Hata);
    }

    [Fact]
    public async Task Veritabani_yoneticiyi_hastaneye_baglamaya_izin_vermez()
    {
        var y = (await _onay.YoneticiEkleAsync("yonetici@ornek.com", "Yonetim123")).Kullanici!;
        await Assert.ThrowsAsync<SqliteException>(() =>
            _db.Context.Database.ExecuteSqlRawAsync($"UPDATE Kullanicilar SET HastaneId = 1 WHERE Id = {y.Id}"));
    }

    // ---------------- Migration ----------------

    [Fact]
    public async Task Migration_onceden_kayitli_kurumlari_onayli_sayar()
    {
        using var baglanti = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        baglanti.Open();
        await using var ctx = new KanBagisDbContext(new DbContextOptionsBuilder<KanBagisDbContext>().UseSqlite(baglanti).Options);
        var migrator = ctx.GetService<IMigrator>();

        // v1.3.0 şeması + o sürümde kaydolmuş bir kurum
        await migrator.MigrateAsync("20261128102810_ParolaSifirlamaKodlari");
        await ctx.Database.ExecuteSqlRawAsync("INSERT INTO Hastaneler (Id, Ad, Sehir, Telefon) VALUES (50, 'Eski Kurum', 'Van', '04320000000')");

        await migrator.MigrateAsync();

        var eski = await ctx.Hastaneler.SingleAsync(h => h.Id == 50);
        Assert.Equal(KurumOnayDurumu.Onaylandi, eski.OnayDurumu);
        Assert.NotNull(eski.OnayTarihi);
        Assert.True(await ctx.Hastaneler.AllAsync(h => h.OnayDurumu == KurumOnayDurumu.Onaylandi));
    }
}

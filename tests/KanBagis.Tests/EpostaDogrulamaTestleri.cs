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

/// <summary>v1.5.0 — Kayıtta e-posta doğrulama ve ortak doğrulama kodu tablosu.</summary>
public class EpostaDogrulamaTestleri : IDisposable
{
    private const string Eposta = "yeni@ornek.com";
    private readonly TestVeritabani _db = new();
    private readonly AyarlanabilirZaman _zaman = new(new DateTimeOffset(2026, 12, 6, 10, 0, 0, TimeSpan.Zero));
    private readonly SahteEposta _eposta = new();
    private readonly Pbkdf2ParolaHasher _hasher = new(iterasyon: 1_000);
    private readonly KimlikService _kimlik;
    private readonly EpostaDogrulamaService _dogrulama;
    private readonly ParolaSifirlamaService _sifirlama;
    private readonly int _id;

    public EpostaDogrulamaTestleri()
    {
        var kullanicilar = new KullaniciRepository(_db.Context);
        var kodlar = new DogrulamaKoduRepository(_db.Context);
        _kimlik = new KimlikService(kullanicilar, new BagisciRepository(_db.Context), new HastaneRepository(_db.Context),
            new EfRepository<KanGrubu>(_db.Context), _hasher, _zaman);
        _dogrulama = new EpostaDogrulamaService(kullanicilar, kodlar, _hasher, _eposta, _zaman);
        _sifirlama = new ParolaSifirlamaService(kullanicilar, kodlar, _hasher, _eposta, _zaman);
        _id = _kimlik.BagisciKaydetAsync(new BagisciKayitIstegi(Eposta, "Gizli1234", TestVerisi.GecerliTc(77), "Yeni", "Kişi",
            "05550000077", new DateOnly(1995, 3, 3), Cinsiyet.Erkek, 70, "Bingöl", 1)).Result.Kullanici!.Id;
    }

    public void Dispose() => _db.Dispose();

    private async Task<string> KodIsteAsync()
    {
        Assert.Equal(KodGonderimDurumu.Gonderildi, await _dogrulama.KodGonderAsync(_id));
        return _eposta.SonKod(Eposta)!;
    }

    private async Task<bool> DogrulandiMiAsync()
    {
        _db.TakibiTemizle();
        return (await _db.Context.Kullanicilar.SingleAsync(k => k.Id == _id)).EpostaDogrulandi;
    }

    [Fact]
    public async Task Yeni_kayit_dogrulanmamis_baslar()
    {
        Assert.False(await DogrulandiMiAsync());
        Assert.Null(await _dogrulama.DogrulanmisHesapAsync(_id));
    }

    [Fact]
    public async Task Kod_epostayla_gider_veritabaninda_yalnizca_hash_ve_amac_saklanir()
    {
        var kod = await KodIsteAsync();

        Assert.Matches(@"^\d{6}$", kod);
        var kayit = Assert.Single(_db.Context.DogrulamaKodlari);
        Assert.Equal(KodAmaci.EpostaDogrulama, kayit.Amac);
        Assert.DoesNotContain(kod, kayit.KodHash);
        Assert.Contains("doğrulama kodu", _eposta.Gonderilenler.Single().Konu);
    }

    [Fact]
    public async Task Dogru_kodla_eposta_dogrulanir_kod_bir_daha_kullanilamaz()
    {
        var kod = await KodIsteAsync();

        var sonuc = await _dogrulama.DogrulaAsync(_id, $" {kod[..3]} {kod[3..]} ");

        Assert.Equal(EpostaDogrulamaDurumu.Basarili, sonuc.Durum);
        Assert.True(sonuc.Kullanici!.EpostaDogrulandi);
        Assert.True(await DogrulandiMiAsync());
        Assert.NotNull(await _dogrulama.DogrulanmisHesapAsync(_id));
        Assert.Empty(_db.Context.DogrulamaKodlari.AsNoTracking().Where(k => k.KapanisTarihi == null));
        Assert.Equal(EpostaDogrulamaDurumu.ZatenDogrulanmis, (await _dogrulama.DogrulaAsync(_id, kod)).Durum);
    }

    [Fact]
    public async Task Dogrulanmis_hesaba_yeni_kod_gonderilmez()
    {
        await _dogrulama.DogrulaAsync(_id, await KodIsteAsync());
        _zaman.Ilerlet(TimeSpan.FromMinutes(5));

        Assert.Equal(KodGonderimDurumu.ZatenDogrulanmis, await _dogrulama.KodGonderAsync(_id));
        Assert.Single(_eposta.Gonderilenler);
    }

    [Fact]
    public async Task Parola_sifirlama_kodu_eposta_dogrulamada_gecmez_tersi_de_gecmez()
    {
        await _sifirlama.KodGonderAsync(Eposta);
        var parolaKodu = _eposta.SonKod(Eposta)!;
        Assert.Equal(EpostaDogrulamaDurumu.KodHatali, (await _dogrulama.DogrulaAsync(_id, parolaKodu)).Durum);

        var dogrulamaKodu = await KodIsteAsync();
        Assert.Equal(SifirlamaDurumu.KodHatali, (await _sifirlama.ParolayiYenileAsync(Eposta, dogrulamaKodu, "YeniParola9")).Durum);

        // Her amaç için ayrı bir açık kod tutulur; ikisi de hâlâ kendi akışında geçerli.
        Assert.Equal(2, _db.Context.DogrulamaKodlari.AsNoTracking().Count(k => k.KapanisTarihi == null));
        Assert.Equal(EpostaDogrulamaDurumu.Basarili, (await _dogrulama.DogrulaAsync(_id, dogrulamaKodu)).Durum);
        Assert.Equal(SifirlamaDurumu.Basarili, (await _sifirlama.ParolayiYenileAsync(Eposta, parolaKodu, "YeniParola9")).Durum);
    }

    [Fact]
    public async Task Bes_yanlis_denemede_kod_iptal_olur()
    {
        var dogru = await KodIsteAsync();
        var yanlis = dogru == "000000" ? "111111" : "000000";
        for (var i = 1; i < TekKullanimlikKod.MaksimumDeneme; i++)
            Assert.Equal(EpostaDogrulamaDurumu.KodHatali, (await _dogrulama.DogrulaAsync(_id, yanlis)).Durum);

        Assert.Equal(EpostaDogrulamaDurumu.CokDenendi, (await _dogrulama.DogrulaAsync(_id, yanlis)).Durum);
        Assert.Equal(EpostaDogrulamaDurumu.KodHatali, (await _dogrulama.DogrulaAsync(_id, dogru)).Durum);
        Assert.False(await DogrulandiMiAsync());
    }

    [Fact]
    public async Task Suresi_dolan_kod_reddedilir()
    {
        var kod = await KodIsteAsync();
        _zaman.Ilerlet(TekKullanimlikKod.GecerlilikSuresi + TimeSpan.FromSeconds(1));

        Assert.Equal(EpostaDogrulamaDurumu.KodHatali, (await _dogrulama.DogrulaAsync(_id, kod)).Durum);
        Assert.False(await DogrulandiMiAsync());
    }

    [Fact]
    public async Task Yeni_kod_eskisini_gecersiz_kilar_ve_60_saniyede_bir_gonderilir()
    {
        var eski = await KodIsteAsync();
        Assert.Equal(KodGonderimDurumu.CokSik, await _dogrulama.KodGonderAsync(_id));

        _zaman.Ilerlet(TekKullanimlikKod.IstekAraligi);
        var yeni = await KodIsteAsync();

        if (eski != yeni)
            Assert.Equal(EpostaDogrulamaDurumu.KodHatali, (await _dogrulama.DogrulaAsync(_id, eski)).Durum);
        Assert.Equal(EpostaDogrulamaDurumu.Basarili, (await _dogrulama.DogrulaAsync(_id, yeni)).Durum);
    }

    [Fact]
    public async Task Eposta_gonderilemezse_bildirilir()
    {
        _eposta.Basarisiz = true;
        Assert.Equal(KodGonderimDurumu.Gonderilemedi, await _dogrulama.KodGonderAsync(_id));
    }

    [Fact]
    public async Task Parolami_unuttum_ile_yenileyen_kullanicinin_epostasi_dogrulanmis_sayilir()
    {
        await _sifirlama.KodGonderAsync(Eposta);

        await _sifirlama.ParolayiYenileAsync(Eposta, _eposta.SonKod(Eposta)!, "YeniParola9");

        Assert.True(await DogrulandiMiAsync());
    }

    [Fact]
    public async Task Komutla_acilan_yonetici_dogrulanmis_baslar()
    {
        var onay = new KurumOnayService(new HastaneRepository(_db.Context), new KullaniciRepository(_db.Context), _hasher, _eposta, _zaman);
        Assert.True((await onay.YoneticiEkleAsync("yonetici@ornek.com", "Yonetim123")).Kullanici!.EpostaDogrulandi);
    }

    [Fact]
    public async Task Dogrulanmamis_hesabi_olan_bagisci_eslestirme_adayi_olmaz()
    {
        var bagisciId = (await _db.Context.Kullanicilar.SingleAsync(k => k.Id == _id)).BagisciId!.Value;
        var depo = new BagisciRepository(_db.Context);

        Assert.DoesNotContain(await depo.AdaylariGetirAsync([1], ["Bingöl"]), a => a.Bagisci.Id == bagisciId);

        await _dogrulama.DogrulaAsync(_id, await KodIsteAsync());
        _db.TakibiTemizle();
        Assert.Contains(await depo.AdaylariGetirAsync([1], ["Bingöl"]), a => a.Bagisci.Id == bagisciId);
    }

    [Fact]
    public async Task Veritabani_ayni_amacla_iki_acik_koda_izin_vermez()
    {
        DogrulamaKodu Kod(KodAmaci amac) => new()
        {
            KullaniciId = _id, Amac = amac, KodHash = "x",
            OlusturmaTarihi = _zaman.GetUtcNow().UtcDateTime, SonKullanmaTarihi = _zaman.GetUtcNow().UtcDateTime.AddMinutes(15),
        };
        _db.Context.DogrulamaKodlari.AddRange(Kod(KodAmaci.EpostaDogrulama), Kod(KodAmaci.ParolaSifirlama));
        await _db.Context.SaveChangesAsync();   // farklı amaç: izin var

        _db.Context.DogrulamaKodlari.Add(Kod(KodAmaci.EpostaDogrulama));
        await Assert.ThrowsAsync<DbUpdateException>(() => _db.Context.SaveChangesAsync());
    }

    [Fact]
    public async Task Migration_eski_hesaplari_dogrulanmis_sayar_ve_acik_parola_kodlarini_tasir()
    {
        using var baglanti = new SqliteConnection("Data Source=:memory:;Foreign Keys=True");
        baglanti.Open();
        await using var ctx = new KanBagisDbContext(new DbContextOptionsBuilder<KanBagisDbContext>().UseSqlite(baglanti).Options);
        var migrator = ctx.GetService<IMigrator>();

        // v1.4.0 şeması + bir kurum hesabı ve onun açık "parolamı unuttum" kodu
        await migrator.MigrateAsync("20261206093236_KurumOnayi");
        await ctx.Database.ExecuteSqlRawAsync(
            "INSERT INTO Kullanicilar (Id, Eposta, ParolaHash, Rol, BasarisizGirisSayisi, OlusturmaTarihi, HastaneId) " +
            "VALUES (40, 'eski@ornek.com', 'h', 'Kurum', 0, '2026-11-01 00:00:00', 1);" +
            "INSERT INTO ParolaSifirlamaKodlari (KodHash, OlusturmaTarihi, SonKullanmaTarihi, DenemeSayisi, KullaniciId) " +
            "VALUES ('kodhash', '2026-12-06 09:00:00', '2026-12-06 09:15:00', 2, 40);");

        await migrator.MigrateAsync();

        Assert.True((await ctx.Kullanicilar.SingleAsync(k => k.Id == 40)).EpostaDogrulandi);
        var kod = await ctx.DogrulamaKodlari.SingleAsync();
        Assert.Equal((KodAmaci.ParolaSifirlama, "kodhash", 2, 40), (kod.Amac, kod.KodHash, kod.DenemeSayisi, kod.KullaniciId));
        Assert.Null(kod.KapanisTarihi);
    }
}
